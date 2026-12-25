# python icon.py <小熊.png>：合成 Assets/Icon 的三張圖。icon-pc=Icon、icon-back=IconBack、icon-fore=IconFront；sheet.png 用來看縮小後的樣子
import sys,math,numpy as np
from PIL import Image,ImageDraw,ImageFilter
N=1024; S=2048
def lerp(a,b,t): return a+(b-a)*t[...,None]
y,x=np.mgrid[0:S,0:S]/S-.5; y=y+.02; r=np.hypot(x,y); th=np.arctan2(y,x)
sw=.5+.5*np.sin(5*th+22*np.sqrt(r+.004)); band=np.clip((sw-.5)*6+.5,0,1); thin=np.clip((sw-.86)*14,0,1)
a=np.array([74,34,140.]); b=np.array([138,78,226.]); c=np.array([222,190,255.])
bg=lerp(a,b,band); bg=lerp(bg,c,thin*.75)
glow=np.clip(1-r/.62,0,1)**1.4; bg=lerp(bg,np.array([236,170,255.]),glow*.70); edge=np.clip((r-.42)/.30,0,1); bg=lerp(bg,np.array([44,18,92.]),edge*.75)
bg=Image.fromarray(np.clip(bg,0,255).astype('uint8')).convert('RGBA')
def crystal(im,cx,base,w,h,lean):
    d=ImageDraw.Draw(im); tip=(cx+lean,base-h); k=9
    d.polygon([(cx-w-k*2,S+20),(tip[0],tip[1]-k*4),(cx+w+k*2,S+20)],fill=(255,244,218,255)); d.polygon([(cx-w,S+20),tip,(cx+w*.2,S+20)],fill=(206,164,255,255)); d.polygon([(cx+w*.2,S+20),tip,(cx+w,S+20)],fill=(150,92,236,255))
def bear(path,width,cx,bottom):
    im=Image.open(path).convert('RGBA'); im=im.crop(im.getbbox()); im=im.resize((width,round(im.height*width/im.width)),Image.LANCZOS); lay=Image.new('RGBA',(S,S)); lay.paste(im,(cx-width//2,bottom)); return lay
def cut(lay,px):   # cream paper rim and a soft shadow, like the cut-outs in the game
    al=lay.split()[3].point(lambda v:255 if v>90 else 0); big=al.filter(ImageFilter.GaussianBlur(px)).point(lambda v:0 if v<26 else 255 if v>44 else (v-26)*14)
    rim=Image.new('RGBA',(S,S),(255,244,218,255)); rim.putalpha(big); sh=Image.new('RGBA',(S,S),(30,8,66,255)); sh.putalpha(big.filter(ImageFilter.GaussianBlur(26)).point(lambda v:int(v*.55)))
    out=Image.new('RGBA',(S,S)); 
    out.alpha_composite(sh.transform((S,S),Image.AFFINE,(1,0,0,0,1,-28))); out.alpha_composite(rim); out.alpha_composite(lay); return out
def scene(path,scale,top,rim):
    f=Image.new('RGBA',(S,S)); w=int(S*scale)
    c=Image.new('RGBA',(S,S)); 
    for q in [(int(S*.5-w*.58),S-120,150,640,-20),(int(S*.5-w*.43),S-60,110,330,-30),(int(S*.5+w*.58),S-120,150,570,20),(int(S*.5+w*.42),S-60,110,290,30)]: crystal(c,*q)
    f.alpha_composite(c); f.alpha_composite(cut(bear(path,w,S//2,int(S*top)),rim)); return f
if __name__=='__main__':
    p=sys.argv[1]
    full=bg.copy(); full.alpha_composite(scene(p,.80,.115,30)); m=Image.new('L',(S,S)); ImageDraw.Draw(m).rounded_rectangle([0,0,S-1,S-1],radius=int(S*.21),fill=255); sq=full.copy(); full.putalpha(m); full.resize((N,N),Image.LANCZOS).save('icon-pc.png'); sq.convert('RGB').resize((N,N),Image.LANCZOS).save('icon-square.png')
    fg=scene(p,.52,.245,24); fg.resize((N,N),Image.LANCZOS).save('icon-fore.png'); bg.convert('RGB').resize((N,N),Image.LANCZOS).save('icon-back.png')
    both=bg.copy(); both.alpha_composite(fg); k=int(S*(1-2/3)/2); view=both.crop((k,k,S-k,S-k)).resize((N,N),Image.LANCZOS); cm=Image.new('L',(N,N)); ImageDraw.Draw(cm).ellipse([0,0,N-1,N-1],fill=255); rd=view.copy(); rd.putalpha(cm)
    sheet=Image.new('RGB',(1560,820),(236,238,242)); ImageDraw.Draw(sheet).rectangle([0,620,1560,820],fill=(30,32,40))
    for i,im in enumerate([full.resize((N,N),Image.LANCZOS),rd]): t=im.resize((560,560),Image.LANCZOS); sheet.paste(t,(20+i*600,30),t)
    X=20
    for im in [full.resize((N,N),Image.LANCZOS),rd]:
        for s in (128,64,48,32,24,16): t=im.resize((s,s),Image.LANCZOS); sheet.paste(t,(X,650),t); X+=s+20
        X+=60
    sheet.save('sheet.png')
