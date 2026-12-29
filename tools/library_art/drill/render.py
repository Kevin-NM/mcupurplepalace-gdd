"""練習卡的圖：Gemini Neon 畫的 SVG，用 Edge 的無視窗模式算成 PNG，放進 PaperGate/Resources。
用法：python tools/library_art/drill/render.py"""
import pathlib, re, subprocess, tempfile
from PIL import Image
here=pathlib.Path(__file__).parent; out=here.parents[2]/'Starter/Assets/PaperGate/Resources'
edge=r'C:\Program Files (x86)\Microsoft\Edge\Application\msedge.exe'
size={'card':3,'corner':1,'stamp':.5,'slot':.5,'key-wide':.5,'good':.75}          # 輸出是畫布的幾倍；其餘 0.5
for f in sorted(here.glob('*.svg')):
    svg=f.read_text(encoding='utf-8'); w,h=[float(x) for x in re.search(r'viewBox="0 0 ([\d.]+) ([\d.]+)"',svg).groups()]; k=size.get(f.stem,.5); W,H=round(w*k),round(h*k)
    with tempfile.TemporaryDirectory(ignore_cleanup_errors=True) as t:
        page=pathlib.Path(t)/'a.html'; shot=pathlib.Path(t)/'a.png'; big=4
        page.write_text(f'<style>html,body{{margin:0;background:transparent;overflow:hidden}}svg{{display:block;width:{W}px;height:{H}px}}</style>'+svg[svg.index('<svg'):],encoding='utf-8')
        subprocess.run([edge,'--headless=new','--disable-gpu','--hide-scrollbars','--default-background-color=00000000',f'--force-device-scale-factor=2',f'--window-size={max(W,520)},{max(H,400)}',f'--user-data-dir={t}/p',f'--screenshot={shot}',page.as_uri()],check=True,capture_output=True,timeout=60)
        im=Image.open(shot).convert('RGBA').crop((0,0,W*2,H*2)).resize((W,H),Image.LANCZOS)
    name='LibDrill'+''.join(p.capitalize() for p in f.stem.split('-')); im.save(out/(name+'.png'),optimize=True); print(name,im.size,im.getbbox())
