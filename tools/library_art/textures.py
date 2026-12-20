import numpy as np, math, random
from PIL import Image, ImageDraw, ImageFilter
R=np.random.default_rng(6)
random.seed(6)
import os; OUT='tex/'; os.makedirs(OUT,exist_ok=True)
def noise(h,w,fy,fx,oct=4):
    # tileable value noise
    out=np.zeros((h,w)); amp=1; tot=0
    for o in range(oct):
        a,b=max(1,int(fy*2**o)),max(1,int(fx*2**o))
        g=R.random((a,b)); g=np.pad(g,((0,1),(0,1)),mode='wrap')
        y=np.linspace(0,a,h,endpoint=False); x=np.linspace(0,b,w,endpoint=False)
        iy,ix=y.astype(int),x.astype(int); ty,tx=y-iy,x-ix
        ty=ty*ty*(3-2*ty); tx=tx*tx*(3-2*tx); ty=ty[:,None]
        v=(g[iy][:,ix]*(1-tx)+g[iy][:,ix+1]*tx)*(1-ty)+(g[iy+1][:,ix]*(1-tx)+g[iy+1][:,ix+1]*tx)*ty
        out+=v*amp; tot+=amp; amp*=.5
    return out/tot
def save(name,rgb,a=None):
    rgb=np.clip(rgb,0,1)
    if a is None: a=np.ones(rgb.shape[:2])
    Image.fromarray((np.dstack([rgb,np.clip(a,0,1)])*255).astype('uint8'),'RGBA').save(OUT+name+'.png')
def poster(v,n): # soft painterly steps
    f=v*n; i=np.floor(f); t=np.clip((f-i-.35)/.3,0,1); return (i+t)/n
def mix(a,b,t): return np.array(a)*(1-t[...,None])+np.array(b)*t[...,None]

# wood: grain runs along V, light so vertex tint does the colour
N=512
warp=noise(N,N,2,3,3)*.22
x=np.linspace(0,1,N,endpoint=False)[None,:]
ring=.5+.5*np.sin(2*np.pi*(x*9+warp*9))
fib=noise(N,N,3,70,2)
v=poster(np.clip(ring*.5+fib*.5,0,1),5)
save('LibWood',mix((.60,.52,.50),(1,.95,.86),v))

# herringbone parquet
N=1024; img=Image.new('RGB',(N,N)); d=ImageDraw.Draw(img); w=64; l=256
tones=[(196,150,112),(176,128,96),(208,166,122),(160,114,92),(188,138,100)]
for i in range(-10,40):
    for j in range(-10,12):
        # classic 4:1 herringbone lattice
        ox=i*w+j*l; oy=i*w-j*l
        for k,(px,py,pw,ph) in enumerate(((ox,oy,l,w),(ox,oy+w,w,l))):
            for tx in (-N,0,N):
                for ty in (-N,0,N):
                    a,b=px+tx,py+ty
                    if a>N or b>N or a+pw<0 or b+ph<0: continue
                    c=tones[(i*7+j*13+k*3)%5]
                    d.rectangle((a,b,a+pw-1,b+ph-1),fill=c,outline=(84,56,58),width=3)
                    hi=tuple(min(255,q+24) for q in c)
                    d.line((a+5,b+5,a+pw-7,b+5),fill=hi,width=2); d.line((a+5,b+5,a+5,b+ph-7),fill=hi,width=2)
f=np.asarray(img)/255.
g=poster(noise(N,N,5,5,5),6)
save('LibFloor',f*(.74+.42*g)[...,None])

# damask wallpaper, flat two-tone with painted edge
N=512; S=4
def motif(d,cx,cy,s,c):
    def leaf(a,l,wd):
        pts=[]
        for t in np.linspace(0,1,14): pts.append((l*t,wd*math.sin(math.pi*t**.75)))
        for t in np.linspace(1,0,14): pts.append((l*t,-wd*math.sin(math.pi*t**.75)))
        ca,sa=math.cos(a),math.sin(a)
        d.polygon([(cx+s*(p*ca-q*sa),cy+s*(p*sa+q*ca)) for p,q in pts],fill=c)
    for a,l,wd in ((-90,105,20),(90,78,15),(-52,78,15),(-128,78,15),(-12,62,13),(-168,62,13),(32,52,10),(148,52,10)): leaf(math.radians(a),l,wd)
    for q in (-1,1):
        box=(cx+q*44*s-26*s,cy+12*s,cx+q*44*s+26*s,cy+64*s); d.arc(box,0,360,fill=c,width=int(7*s))
        d.ellipse((cx+q*44*s-7*s,cy+31*s,cx+q*44*s+7*s,cy+45*s),fill=c)
    d.ellipse((cx-15*s,cy-15*s,cx+15*s,cy+15*s),fill=c)
m=Image.new('L',(N*S,N*S)); d=ImageDraw.Draw(m)
for cx,cy in ((.25,.25),(.75,.75)):
    for tx in (-1,0,1):
        for ty in (-1,0,1): motif(d,(cx+tx)*N*S,(cy+ty)*N*S,S*1.12,255)
m=np.asarray(m.resize((N,N),Image.LANCZOS))/255.
g=noise(N,N,6,6,4); stripe=.5+.5*np.cos(np.linspace(0,8*np.pi,N,endpoint=False))[None,:]
base=mix((.30,.36,.50),(.37,.44,.58),np.clip(stripe*.5+g*.5,0,1))
gold=mix((.50,.52,.60),(.74,.72,.66),poster(g,4))
save('LibWall',base*(1-m[...,None])+gold*m[...,None])

# runner rug, 1:3
W,H=512,1536; im=Image.new('RGB',(W*2,H*2),(104,30,62)); d=ImageDraw.Draw(im)
def rr(i,c,r=0): d.rounded_rectangle((i,i,W*2-i,H*2-i),r,fill=c)
rr(14,(222,170,86)); rr(34,(64,32,84));
for k in range(0,H*2,76):
    for X in (84,W*2-84): d.polygon([(X,k-30),(X+26,k),(X,k+30),(X-26,k)],fill=(222,170,86)); d.ellipse((X-8,k-8,X+8,k+8),fill=(156,44,72))
for k in range(0,W*2,76):
    for Y in (84,H*2-84): d.polygon([(k,Y-26),(k+30,Y),(k,Y+26),(k-30,Y)],fill=(222,170,86)); d.ellipse((k-8,Y-8,k+8,Y+8),fill=(156,44,72))
rr(134,(222,170,86)); rr(148,(140,36,66)); rr(176,(116,28,62))
for n in range(5):
    cy=H*2*(n+.5)/5; cx=W
    for r,c in ((250,(222,170,86)),(236,(72,34,92)),(176,(222,170,86)),(164,(150,42,72)),(84,(236,196,120)),(66,(64,32,84))):
        pts=[]
        for t in range(64):
            a=t/64*2*math.pi; q=r*(1+.10*math.cos(8*a)); pts.append((cx+q*math.cos(a),cy+q*1.02*math.sin(a)))
        d.polygon(pts,fill=c)
    # key emblem
    d.ellipse((cx-28,cy-48,cx+28,cy+8),fill=(236,196,120)); d.ellipse((cx-12,cy-32,cx+12,cy-8),fill=(64,32,84)); d.rectangle((cx-7,cy,cx+7,cy+52),fill=(236,196,120)); d.rectangle((cx,cy+30,cx+24,cy+40),fill=(236,196,120)); d.rectangle((cx,cy+44,cx+18,cy+52),fill=(236,196,120))
    if n<4:
        y=cy+H*2/10
        for q in (-1,1): motif(d,cx+q*205,y,.95,(176,66,80))
im=np.asarray(im.resize((W,H),Image.LANCZOS))/255.
g=noise(H,W,60,20,3); save('LibRug',im*(.80+.36*g)[...,None])

# book spines: 8 designs. alpha = how much of the vertex tint applies (foil stays gold)
W,H=1024,512; cw=W//8; S=2
rgb=Image.new('RGB',(W*S,H*S),(235,235,235)); a=Image.new('L',(W*S,H*S),255); dr,da=ImageDraw.Draw(rgb),ImageDraw.Draw(a)
gold=(236,186,92); cream=(236,220,184)
def foil(fn,*args,c=gold,**k): getattr(dr,fn)(*args,fill=c,**k); getattr(da,fn)(*args,fill=0,**k)
for i in range(8):
    x0=i*cw*S; x1=x0+cw*S; mid=(x0+x1)/2; h=H*S
    def band(y,t,c=gold): foil('rectangle',(x0,y*h,x1,y*h+t),c=c)
    def emboss(y):
        dr.rectangle((x0,y*h-16,x1,y*h+16),fill=(255,255,255)); dr.rectangle((x0,y*h+10,x1,y*h+18),fill=(150,150,150))
    if i==0: [emboss(q) for q in (.16,.34,.66,.84)]; band(.12,6); band(.875,6); foil('rectangle',(x0+44,.41*h,x1-44,.43*h)); foil('rectangle',(x0+64,.47*h,x1-64,.485*h))
    if i==1: band(.1,22); band(.15,6); band(.86,22); band(.82,6); foil('polygon',[(mid,.38*h),(mid+54,.5*h),(mid,.62*h),(mid-54,.5*h)])
    if i==2: foil('rounded_rectangle',(x0+30,.2*h,x1-30,.46*h),c=cream,radius=10); [dr.rectangle((x0+56,(.25+k*.05)*h,x1-56-(k%2)*30,(.265+k*.05)*h),fill=(90,60,60)) for k in range(4)]; band(.74,10); band(.78,10)
    if i==3: [emboss(q) for q in (.12,.31,.5,.69,.88)]; [foil('ellipse',(mid-20,(q)*h-20,mid+20,q*h+20)) for q in (.215,.405,.595,.785)]
    if i==4: band(.08,8); band(.91,8); [foil('rectangle',(mid-14,(.2+k*.085)*h,mid+14,(.245+k*.085)*h)) for k in range(6)]
    if i==5: band(.22,60,c=cream); band(.2,8); band(.3,8); foil('ellipse',(mid-40,.6*h-40,mid+40,.6*h+40)); dr.ellipse((mid-22,.6*h-32,mid+36,.6*h+26),fill=(235,235,235)); da.ellipse((mid-22,.6*h-32,mid+36,.6*h+26),fill=255)
    if i==6: [band(q,5) for q in (.1,.13,.5,.53,.87,.9)]
    # i==7 stays plain leather for covers
rgb=np.asarray(rgb.resize((W,H),Image.LANCZOS))/255.; a=np.asarray(a.resize((W,H),Image.LANCZOS))/255.
g=poster(noise(H,W,10,24,4),5); wear=np.clip(1-np.minimum(np.linspace(0,1,H),np.linspace(1,0,H))*16,0,1)[:,None]*.25
save('LibBooks',rgb*(.72+.36*g+wear)[...,None],a)

# velvet: folds are geometry, texture adds nap
g=noise(256,256,4,30,3); save('LibCloth',mix((.70,.70,.74),(1,1,1),g))

# ancestral portrait
W,H=512,640; S=2; im=Image.new('RGB',(W*S,H*S)); px=np.linspace(-1,1,W*S)[None,:]; py=np.linspace(-1,1,H*S)[:,None]
r=np.clip(np.sqrt(px**2+(py+.1)**2)/1.35,0,1); bg=mix((.36,.40,.30),(.07,.07,.12),r); bg*=(.8+.4*noise(H*S,W*S,9,7,5))[...,None]
im=Image.fromarray((np.clip(bg,0,1)*255).astype('uint8')); d=ImageDraw.Draw(im); X=W*S//2
def el(x,y,rx,ry,c): d.ellipse((X+x-rx,y-ry,X+x+rx,y+ry),fill=c)
el(0,1180,400,420,(54,26,50)); el(0,1180,380,400,(88,36,64))
d.polygon([(X-120,820),(X+120,820),(X,1200)],fill=(226,214,190))
for k in range(9): el(-240+k*60,830+abs(k-4)*-6+14,52,44,(206,192,176)); el(-240+k*60,820+abs(k-4)*-6+10,44,36,(240,230,208))
d.polygon([(X-230,330),(X-300,130),(X-90,240)],fill=(70,44,42)); d.polygon([(X+230,330),(X+300,130),(X+90,240)],fill=(70,44,42))
el(0,540,270,290,(92,58,50)); el(0,570,236,240,(120,78,60))
for q in (-1,1):
    el(q*112,520,146,150,(196,160,116)); el(q*112,520,124,128,(228,200,154)); el(q*112,520,76,78,(34,22,34))
d.polygon([(X-44,600),(X+44,600),(X,720)],fill=(214,142,52)); d.polygon([(X-44,600),(X,600),(X,720)],fill=(240,176,80))
for q in (-1,1): d.polygon([(X+q*20,700),(X+q*190,760),(X+q*210,712),(X+q*120,690)],fill=(232,222,206))
d.rectangle((X-250,250,X+250,290),fill=(40,24,48)); d.rectangle((X-160,60,X+160,260),fill=(48,30,58)); d.rectangle((X-160,206,X+160,246),fill=(198,148,70))
im=im.filter(ImageFilter.GaussianBlur(1.5)); t=np.asarray(im.resize((W,H),Image.LANCZOS))/255.
save('LibPortrait',t*(.78+.40*poster(noise(H,W,22,12,4),5))[...,None])

# footprint mask (ghostly bird tracks), and soft disc
im=Image.new('L',(512,512)); d=ImageDraw.Draw(im)
for a in (-38,0,38):
    q=math.radians(a); p=(256+190*math.sin(q),330-210*math.cos(q)); d.line((256,330,*p),fill=255,width=54); d.ellipse((p[0]-34,p[1]-34,p[0]+34,p[1]+34),fill=255)
d.line((256,330,256,430),fill=255,width=46); d.ellipse((222,296,290,364),fill=255); d.ellipse((233,407,279,453),fill=255)
b=np.asarray(im.filter(ImageFilter.GaussianBlur(26)))/255.; c=np.asarray(im.filter(ImageFilter.GaussianBlur(3)))/255.
save('LibTrack',np.dstack([np.clip(c*.8+b*.7,0,1)]*3),np.clip(c*.8+b*.7,0,1))
yy,xx=np.mgrid[-1:1:128j,-1:1:128j]; s=np.clip(1-np.sqrt(xx**2+yy**2),0,1)**2; save('LibSoft',np.dstack([s]*3),s)

# HUD art: owl face in three moods, book, rounded card, ring
def hud(name,fn,n=256):
    S=4; im=Image.new('RGBA',(n*S,n*S),(0,0,0,0)); d=ImageDraw.Draw(im); fn(d,S); im.resize((n,n),Image.LANCZOS).save(OUT+name+'.png')
def owl(m):
    def f(d,s):
        e=lambda x,y,rx,ry,c:d.ellipse(((x-rx)*s,(y-ry)*s,(x+rx)*s,(y+ry)*s),fill=c)
        pl=lambda p,c:d.polygon([(x*s,y*s) for x,y in p],fill=c)
        ink=(38,22,52,255)
        pl([(30,96),(34,14),(104,52)],ink); pl([(226,96),(222,14),(152,52)],ink); e(128,138,108,104,ink)
        pl([(44,92),(44,34),(98,62)],(138,92,120,255)); pl([(212,92),(212,34),(158,62)],(138,92,120,255)); e(128,138,96,92,(138,92,120,255))
        for q in (-1,1):
            x=128+q*44; e(x,130,48,50,(244,220,176,255))
            if m==0: d.arc(((x-28)*s,112*s,(x+28)*s,152*s),10,170,fill=ink,width=9*s)
            elif m==1 and q<0: d.arc(((x-28)*s,112*s,(x+28)*s,152*s),10,170,fill=ink,width=9*s)
            else:
                e(x,130,32,33,(255,196,64,255) if m==1 else (255,96,72,255)); e(x,130,15,17,ink); e(x+6,122,6,6,(255,255,255,255))
                if m==2: pl([(x-q*-46,84),(x-q*46,112),(x-q*46,88),(x-q*-40,66)],ink)
        pl([(110,160),(146,160),(128,198)],(236,150,52,255))
    return f
for i in range(3): hud(f'LibOwl{i}',owl(i))
def book(d,s):
    d.rounded_rectangle((48*s,22*s,212*s,234*s),18*s,fill=(255,255,255,255)); d.rectangle((72*s,22*s,82*s,234*s),fill=(180,180,180,255)); d.rounded_rectangle((104*s,60*s,188*s,108*s),8*s,fill=(170,170,170,255)); d.rectangle((60*s,208*s,208*s,222*s),fill=(225,225,225,255))
hud('LibBookIcon',book)
hud('LibCard',lambda d,s:d.rounded_rectangle((0,0,63*s,63*s),26*s,fill=(255,255,255,255)),64)

# ---------- levels 04 and 05 ----------
N=1024; g=poster(noise(N,N,14,14,5),5); blade=noise(N,N,150,60,2); stripe=(np.floor(np.arange(N)/N*4)%2)[:,None]*np.ones((1,N))
save('LibPitch',mix((.055,.30,.15),(.11,.44,.20),np.clip(stripe*.62+(g-.5)*.8+(blade-.5)*.5+.16,0,1)))
N=1024; im=np.zeros((N,N,3)); P=16; w=N//P
for i in range(P):
    y=int(R.integers(0,N)); cuts=sorted(((y+int(c*N))%N) for c in (0,.3,.62))
    col=np.zeros((N,3)); tone=[np.array(mix((.78,.50,.26),(.95,.72,.42),np.array([[v]]))[0,0]) for v in R.random(3)]
    for k in range(3):
        a,b=cuts[k],cuts[(k+1)%3]; idx=np.arange(a,b if b>a else b+N)%N; col[idx]=tone[k]; col[np.arange(a,a+3)%N]*=.55
    im[:,i*w:(i+1)*w]=col[:,None]; im[:,i*w:i*w+2]*=.62; im[:,i*w+2:i*w+5]*=1.08
save('LibCourt',im*(.84+.28*poster(noise(N,N,5,48,4),5))[...,None])
W,H=1024,512; u=(np.arange(W)+.5)/W*2*np.pi; v=((np.arange(H)+.5)/H-.5)*np.pi; U,V_=np.meshgrid(u,-v); D=np.dstack([np.cos(U)*np.cos(V_),np.sin(V_),np.sin(U)*np.cos(V_)])
ax=[(0,1,0)]+[(.8944*math.cos(i*math.pi*.4),.4472,.8944*math.sin(i*math.pi*.4)) for i in range(5)]
dots=np.sort(np.abs(np.dstack([D@np.array(a) for a in ax])),axis=2); m=dots[...,-1]; seam=np.abs(dots[...,-1]-dots[...,-2])
f=np.ones((H,W,3))*np.array((.95,.94,.88)); f[seam<.012]=(.55,.56,.62); f[m>.925]=(.45,.45,.52); f[m>.935]=(.07,.07,.16); save('LibFootball',f*(.9+.14*noise(H,W,12,24,3))[...,None])
b=np.ones((H,W,3))*np.array((.86,.36,.10)); lon=(U%(2*np.pi)); line=(np.abs(D[...,1])<.022)|(np.abs(D[...,0])<.022)|(np.abs(np.abs(D[...,2])-.62-.22*D[...,1]**2*0)<.018); b*=(.84+.26*(R.random((H//4,W//4)).repeat(4,0).repeat(4,1)>.5))[...,None]**.5; b[line]=(.10,.05,.07); save('LibBasket',b)
H,W=512,1024; y=np.linspace(1,0,H)[:,None]*np.ones((1,W)); cl=poster(noise(H,W,7,5,5),5); sky=mix((.62,.16,.34),(.045,.05,.17),np.clip(y*1.5-.05,0,1)**.65); sky+=((cl>.5)*np.clip(cl-.45,0,1)*np.clip(1-y*1.1,0,1)*1.1)[...,None]*np.array((.75,.26,.30)); st=(R.random((H,W))>.9992)*np.clip(y*2-.7,0,1); sky+=st[...,None]*.9; save('LibDusk',sky)
sky=mix((.72,.90,1.0),(.22,.56,.94),y); cl=noise(H,W,5,4,5); puff=np.clip((cl-.52)*9,0,1); sky=sky*(1-puff[...,None])+mix((.80,.88,.98),(1,1,1),np.clip((cl-.55)*6,0,1))*puff[...,None]; save('LibDay',sky)
yy,xx=np.mgrid[-1:1:256j,-1:1:256j]; q=np.sqrt(xx**2+yy**2); a=np.clip(1-np.abs(q-.78)/.10,0,1)+np.clip(1-np.abs(q-.45)/.05,0,1)*.5; save('LibRing',np.dstack([a]*3),a)
an=np.arctan2(yy,xx); spike=.50+.40*np.abs(((an*7/np.pi)%2)-1)**.8; a=np.clip((spike-q)*14,0,1); save('LibBurst',np.dstack([a]*3),a)

def poly(d,s,p,c): d.polygon([(x*s,y*s) for x,y in p],fill=c)
def heart(d,s): d.ellipse((24*s,44*s,136*s,156*s),fill=(255,255,255,255)); d.ellipse((120*s,44*s,232*s,156*s),fill=(255,255,255,255)); poly(d,s,[(33,128),(223,128),(128,226)],(255,255,255,255)); d.ellipse((56*s,70*s,90*s,104*s),fill=(255,255,255,150))
def starry(d,s): poly(d,s,[(128+(118 if i%2==0 else 58)*math.sin(i*math.pi/5),136-(118 if i%2==0 else 58)*math.cos(i*math.pi/5)) for i in range(10)],(255,255,255,255))
def coin(d,s): d.ellipse((18*s,18*s,238*s,238*s),fill=(176,92,26,255)); d.ellipse((30*s,30*s,226*s,226*s),fill=(255,186,58,255)); d.ellipse((52*s,52*s,204*s,204*s),outline=(206,116,32,255),width=9*s); d.line((128*s,56*s,128*s,200*s),fill=(206,116,32,255),width=9*s); d.line((56*s,128*s,200*s,128*s),fill=(206,116,32,255),width=9*s)
def flag(d,s): d.rectangle((62*s,24*s,80*s,236*s),fill=(255,255,255,255)); poly(d,s,[(80,32),(214,66),(80,128)],(255,255,255,255))
def shield(d,s): poly(d,s,[(128+116*math.cos(math.pi/8+k*math.pi/4),128+116*math.sin(math.pi/8+k*math.pi/4)) for k in range(8)],(255,255,255,255)); poly(d,s,[(128+(62 if i%2==0 else 28)*math.sin(i*math.pi/5),130-(62 if i%2==0 else 28)*math.cos(i*math.pi/5)) for i in range(10)],(120,120,120,255))
for n_,f_ in (('LibHeart',heart),('LibStar',starry),('LibCoin',coin),('LibFlag',flag),('LibShield',shield)): hud(n_,f_)
