# Stamps for the campus album: three seals, their empty outlines and the sticker for a full book.
# python tools/library_art/album_tex.py   writes straight into Starter/Assets/LibraryHall/Resources (keeps existing .meta files)
import math, os, uuid
from PIL import Image, ImageDraw, ImageFilter, ImageFont, ImageChops
OUT = os.path.join(os.path.dirname(__file__), '../../Starter/Assets/LibraryHall/Resources/')
S = 4; INK = (58, 38, 88); CREAM = (255, 248, 228); MINT = (34, 138, 92); GOLD = (244, 168, 40); ROSE = (214, 66, 62); PLUM = (104, 62, 168)
def ring(n, r, k, bumps, turn=0): return [(n / 2 + (r + k * math.cos(bumps * a)) * math.cos(a + turn), n / 2 + (r + k * math.cos(bumps * a)) * math.sin(a + turn)) for a in (i * math.tau / 720 for i in range(720))]
def star(cx, cy, r, inner=.44, points=5, turn=-math.pi / 2): return [(cx + (r if i % 2 == 0 else r * inner) * math.cos(turn + i * math.pi / points), cy + (r if i % 2 == 0 else r * inner) * math.sin(turn + i * math.pi / points)) for i in range(points * 2)]
def shade(c, k): return tuple(int(max(0, min(255, v * k))) for v in c)
SHAPES = {1: lambda n, r: ring(n, r, 0, 1), 2: lambda n, r: ring(n, r * .955, r * .055, 12), 3: lambda n, r: star(n / 2, n / 2, r * 1.03, .84, 12)}
def seal(kind, col, size=192):
    n = size * S; im = Image.new('RGBA', (n, n)); r = n * .455; make = SHAPES[kind]
    m = Image.new('L', (n, n)); ImageDraw.Draw(m).polygon(make(n, r), fill=255); s = Image.new('RGBA', (n, n), INK + (0,)); s.putalpha(ImageChops.offset(m, 0, 5 * S).filter(ImageFilter.GaussianBlur(3 * S)).point(lambda v: int(v * .35))); im.alpha_composite(s)
    d = ImageDraw.Draw(im); d.polygon(make(n, r), fill=CREAM); d.polygon(make(n, r * .90), fill=col); d.polygon(make(n, r * .76), fill=shade(col, 1.22)); q = r * .69; d.ellipse((n / 2 - q, n / 2 - q, n / 2 + q, n / 2 + q), fill=CREAM); c = n / 2
    for i in range(36): a = i * math.tau / 36; p = r * .825; d.ellipse((c + p * math.cos(a) - 1.6 * S, c + p * math.sin(a) - 1.6 * S, c + p * math.cos(a) + 1.6 * S, c + p * math.sin(a) + 1.6 * S), fill=CREAM)
    if kind == 2:       # a jar with three finds in it
        w, h = r * .40, r * .42; d.rounded_rectangle((c - w, c - h * .62, c + w, c + h * 1.12), r * .13, fill=(226, 240, 246), outline=INK, width=4 * S); d.rounded_rectangle((c - w * .84, c - h * 1.02, c + w * .84, c - h * .62), r * .05, fill=col, outline=INK, width=4 * S)
        for x, y, k, f in ((-.42, .62, .20, ROSE), (.40, .60, .21, MINT), (0, .02, .24, col)): d.polygon(star(c + w * x, c + h * y, r * k), fill=f)
    if kind == 3:       # a cup
        w = r * .36; d.arc((c - w * 1.55, c - r * .34, c + w * 1.55, c + r * .16), 0, 360, fill=INK, width=6 * S); d.pieslice((c - w, c - r * .84, c + w, c + r * .22), 0, 180, fill=GOLD, outline=INK, width=4 * S); d.rectangle((c - w, c - r * .42, c + w, c - r * .30), fill=GOLD); d.line([(c - w, c - r * .42), (c + w, c - r * .42)], fill=INK, width=4 * S); [d.line([(x, c - r * .42), (x, c - r * .28)], fill=INK, width=4 * S) for x in (c - w, c + w)]
        d.rectangle((c - r * .06, c + r * .20, c + r * .06, c + r * .36), fill=INK); d.rounded_rectangle((c - r * .25, c + r * .34, c + r * .25, c + r * .48), 4 * S, fill=INK); d.polygon(star(c, c - r * .15, r * .19), fill=CREAM)
    return im.resize((size, size), Image.LANCZOS)
def blank(kind, size=192):      # a dashed outline waiting for its stamp; tinted in the game
    n = size * S; im = Image.new('RGBA', (n, n), (255, 255, 255, 0)); d = ImageDraw.Draw(im); r = n * .455 * .93; p = SHAPES[kind](n, r); d.polygon(p, fill=(255, 255, 255, 46)); fine = []
    for (ax, ay), (bx, by) in zip(p, p[1:] + p[:1]): k = max(1, int(math.hypot(bx - ax, by - ay) / 3)); fine += [(ax + (bx - ax) * i / k, ay + (by - ay) * i / k) for i in range(k)]
    step = len(fine) / 24
    for i in range(24): a = int(i * step); d.line([fine[k % len(fine)] for k in range(a, int(a + step * .58))], fill=(255, 255, 255, 255), width=5 * S, joint='curve')
    return im.resize((size, size), Image.LANCZOS)
def grand(size=384):            # for a full book: a rosette with ribbons
    n = size * S; im = Image.new('RGBA', (n, n)); d = ImageDraw.Draw(im); c = n / 2; y = n * .39; r = n * .335
    for s in (-1, 1): d.polygon([(c + s * r * .10, y + r * .5), (c + s * r * .92, y + r * 1.38), (c + s * r * .56, y + r * 1.34), (c + s * r * .40, y + r * 1.62), (c - s * r * .34, y + r * .74)], fill=CREAM, outline=CREAM, width=14 * S); d.polygon([(c + s * r * .14, y + r * .5), (c + s * r * .84, y + r * 1.31), (c + s * r * .52, y + r * 1.27), (c + s * r * .38, y + r * 1.50), (c - s * r * .26, y + r * .74)], fill=ROSE if s > 0 else PLUM)
    def at(shape): return [(x, v - n / 2 + y) for x, v in shape]
    d.polygon(at(ring(n, r, r * .05, 16)), fill=CREAM); d.polygon(at(ring(n, r * .92, r * .05, 16)), fill=GOLD); d.polygon(at(ring(n, r * .76, 0, 1)), fill=shade(GOLD, .86)); d.polygon(at(ring(n, r * .72, 0, 1)), fill=CREAM)
    d.polygon(star(c, y - r * .10, r * .50), fill=GOLD, outline=INK, width=5 * S)
    f = ImageFont.truetype('C:/Windows/Fonts/msjhbd.ttc', int(r * .27)); d.text((c, y + r * .47), '集滿了', font=f, fill=INK, anchor='mm')
    m = im.split()[3]; s = Image.new('RGBA', (n, n), INK + (0,)); s.putalpha(ImageChops.offset(m, 0, 7 * S).filter(ImageFilter.GaussianBlur(5 * S)).point(lambda v: int(v * .35))); s.alpha_composite(im); return s.resize((size, size), Image.LANCZOS)
def save(im, name):
    p = OUT + name + '.png'; im.save(p)
    if not os.path.exists(p + '.meta'): t = open(OUT + 'LibMenuTape.png.meta', encoding='utf8').read().split('\n'); t[1] = 'guid: ' + uuid.uuid4().hex; open(p + '.meta', 'w', encoding='utf8', newline='\n').write('\n'.join(t))
if __name__ == '__main__':
    for k, col in ((1, MINT), (2, GOLD), (3, ROSE)): save(seal(k, col), f'LibSeal{k}'); save(blank(k), f'LibSealBlank{k}')
    save(grand(), 'LibSealAll')
