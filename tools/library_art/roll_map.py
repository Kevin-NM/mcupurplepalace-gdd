# Level 02 layout: what every thing is, how big a ball it takes, and where it stands. Writes roll/RollLayout.json, read by the game, by the proof runner and by the tests.
# metres, x right, y up, z forward in the file; here x, y on the floor and z up like the models.    python roll_map.py
import json, math, random, os
from roll_dims import *
R = random.Random(20); PI = math.pi; D = {}
for f, k in (('RollDesk', .01), ('RollStudio', .1), ('RollYard', 1.)):
    for n, q in json.load(open(f'roll/dims-{f}.json')).items(): D[n] = (f, k, [v * k for v in q['lo']], [v * k for v in q['hi']])
TYPES = {}; ITEMS = []; SOLIDS = []; WARN = []
def T(names, label, need, sound, paper=0, boxes=None, shrink=.94):
    """need = ball diameter in centimetres that picks it up. boxes = what it is solid with, (cx, cz, cy, hx, hz, hy) in metres from its foot; without them one box from the model"""
    for n in names.split():
        f, k, lo, hi = D[n]; c = [(a + b) / 2 for a, b in zip(lo, hi)]; h = [(b - a) / 2 for a, b in zip(lo, hi)]
        TYPES[n] = dict(name=n, file=f, scale=k, label=label, need=need / 100, sound=sound, paper=paper, center=[round(v, 5) for v in c], half=[round(max(v, .0005), 5) for v in h],
                        boxes=[dict(c=[b[0], b[2], b[1]], h=[b[3], b[5], b[4]]) for b in boxes] if boxes else [dict(c=[round(v, 5) for v in c], h=[round(max(h[0] * shrink, .0005), 5), round(max(h[1], .0005), 5), round(max(h[2] * shrink, .0005), 5)])])
def legs(x, y, z, r, top, tx=None, ty=None): return [(a * x, b * y, z / 2, r, r, z / 2) for a in (-1, 1) for b in (-1, 1)] + [(0, 0, z + top / 2, tx or x + r, ty or y + r, top / 2)]
# ---- desk
T('tack', '圖釘', 2.4, 'metal'); T('clip', '迴紋針', 2.6, 'metal'); T('shaving', '鉛筆屑', 2.2, 'paper'); T('button', '鈕扣', 2.4, 'plastic'); T('bead', '珠子', 2.2, 'plastic'); T('dice', '骰子', 3.0, 'plastic'); T('candy', '糖果', 3.2, 'paper'); T('ladybug', '瓢蟲', 2.8, 'plastic')
T('eraser', '橡皮擦', 4.2, 'rubber'); T('binder', '長尾夾', 4.0, 'metal'); T('sharpener', '削鉛筆器', 4.0, 'metal'); T('block', '積木', 4.2, 'plastic'); T('usb', '隨身碟', 4.4, 'plastic'); T('thread', '線軸', 4.8, 'wood'); T('note0 note1 note2 note3', '便利貼', 5.2, 'paper'); T('seal', '橡皮章', 5.0, 'wood')
T('crayon0 crayon1 crayon2', '蠟筆', 5.0, 'wood'); T('tube0 tube1 tube2 tube3', '顏料管', 5.8, 'metal'); T('pencil0 pencil1 pencil2', '鉛筆', 6.2, 'wood'); T('marker0 marker1', '麥克筆', 6.6, 'plastic'); T('brush', '水彩筆', 7.0, 'wood'); T('glue', '口紅膠', 6.4, 'plastic'); T('ink', '墨水瓶', 6.8, 'glass'); T('tape0 tape1', '紙膠帶', 6.2, 'paper')
T('duck', '黃色小鴨', 7.2, 'rubber'); T('cookie', '餅乾', 6.0, 'paper'); T('scissors', '剪刀', 8.2, 'metal'); T('onigiri', '飯糰', 7.8, 'cloth'); T('crane', '紙鶴', 7.4, 'paper'); T('cube', '魔術方塊', 8.4, 'plastic'); T('setsquare', '三角板', 9.0, 'plastic'); T('ruler', '長尺', 10.0, 'wood'); T('stapler', '釘書機', 9.2, 'metal'); T('calc', '計算機', 10.2, 'plastic')
T('palette', '調色盤', 11.0, 'wood'); T('phone', '手機', 11.0, 'glass'); T('mug', '馬克杯', 11.2, 'glass'); T('coffee', '咖啡', 11.6, 'paper'); T('robot', '發條機器人', 9.4, 'metal'); T('windcar', '發條車', 8.6, 'metal'); T('mouse', '滑鼠', 9.8, 'plastic'); T('dispenser', '膠帶台', 12.4, 'plastic'); T('cactus', '仙人掌', 12.8, 'glass'); T('elephant', '石膏象', 12.6, 'glass')
T('figure', '木頭人偶', 14.6, 'wood', boxes=[(0, 0, .14, .035, .035, .14)]); T('frame', '相框', 14.0, 'wood'); T('penholder', '筆筒', 13.6, 'plastic'); T('headphones', '耳機', 14.8, 'plastic'); T('book0 book2 book6', '小書', 13.0, 'paper'); T('book1 book3 book4 book7', '厚書', 15.0, 'paper'); T('book5', '大書', 16.0, 'paper'); T('foxtoy', '狐狸布偶', 13.0, 'cloth'); T('goosetoy', '鵝布偶', 12.0, 'cloth')
T('upbook0 upbook1 upbook2 upbook3', '書牆', 17.6, 'paper', shrink=1.0); T('gatecard1', '告示牌', 17.0, 'wood'); T('textbooks', '一疊課本', 26, 'paper'); T('laptop', '筆電', 34, 'metal'); T('desklamp', '檯燈', 38, 'metal', boxes=[(0, 0, .02, .09, .09, .02), (-.02, 0, .22, .03, .03, .22)]); T('sleepcat', '睡著的貓', 40, 'cloth')
# ---- studio and gallery
T('minitree', '模型樹', 11, 'paper'); T('minicar0 minicar1 minicar2', '模型車', 12, 'plastic'); T('minihouse0 minihouse1 minihouse2', '模型屋', 17, 'paper'); T('minitower0 minitower1', '模型大樓', 22, 'paper'); T('apple', '蘋果', 11, 'wood'); T('banana', '貼了膠帶的香蕉', 16, 'rubber'); T('can0 can1 can2', '噴漆罐', 18, 'metal'); T('shoe0 shoe1', '球鞋', 21, 'cloth'); T('hand', '石膏手', 24, 'glass'); T('solid0 solid1 solid2', '石膏幾何體', 23, 'glass')
T('bucket0 bucket1', '油漆桶', 25, 'metal'); T('postertube0 postertube1', '海報筒', 27, 'paper'); T('paperbag', '紙袋', 29, 'paper'); T('canvas0 canvas1 canvas2 canvas3 canvas4 canvas5 canvas6 canvas7 canvas8', '畫布', 31, 'cloth'); T('robotvac', '掃地機器人', 33, 'plastic'); T('toolbox', '工具箱', 34, 'metal'); T('pot', '盆栽', 36, 'glass'); T('skateboard', '滑板', 37, 'wood'); T('backpack', '背包', 38, 'cloth'); T('cat', '貓', 38, 'cloth')
T('touch opensign modelsign', '告示牌', 43, 'metal', boxes=[(0, 0, .30, .06, .06, .30)]); T('portfolio', '畫袋', 44, 'cloth'); T('bin', '垃圾桶', 45, 'metal'); T('dino', '恐龍布偶', 44, 'cloth'); T('fan', '電風扇', 46, 'plastic'); T('bust bustcool', '石膏像', 47, 'glass'); T('stool0 stool1', '圓凳', 49, 'wood'); T('suitcase', '行李箱', 52, 'plastic'); T('rope', '圍欄', 56, 'metal'); T('guitar', '吉他', 57, 'wood'); T('gumball', '扭蛋機', 61, 'glass')
T('framed0 framed1 framed2 framed3 framed4 framed5 framed6 framed7 framed8', '大畫框', 63, 'wood'); T('plinth plinthlow', '展示台', 66, 'glass'); T('chair0 chair1', '椅子', 67, 'metal'); T('dressform', '人台', 72, 'cloth', boxes=[(0, 0, .75, .2, .2, .75)]); T('floorlamp', '立燈', 73, 'metal', boxes=[(0, 0, .7, .12, .12, .7)]); T('easel', '畫架', 77, 'wood', boxes=[(0, .02, .75, .30, .24, .75)])
T('kid0 kid1 kid2 kid3 kid4', '同學', 82, 'cloth', 1, boxes=[(0, 0, .7, .26, .20, .7)]); T('keeper', '館長', 88, 'cloth', 1, boxes=[(0, 0, .9, .26, .2, .9)]); T('bigpencil', '巨大鉛筆', 86, 'wood'); T('table', '工作桌', 96, 'wood', boxes=legs(.69, .32, .69, .04, .06, .75, .375)); T('sofa', '沙發', 104, 'cloth'); T('shelf', '書架', 102, 'wood')
dk = DESK; T('bigdesk', '一開始的桌子', 108, 'wood', boxes=[(a * 1.26, b * .63, .345, .05, .05, .345) for a in (-1, 1) for b in (-1, 1)] + [(0, 0, .72, 1.4, .75, .03), (-1.16, .545, .777, .22, .18, .027)]); T('bigramp', '製圖板', 96, 'wood', boxes=[(-.40, .6, .26, .03, .03, .26), (.40, .6, .26, .03, .03, .26)])
# ---- forecourt
T('pigeon', '鴿子', 62, 'cloth'); T('cone', '三角錐', 82, 'rubber'); T('flowerpot0 flowerpot1', '花盆', 92, 'glass'); T('trash', '回收桶', 104, 'plastic'); T('signboard0 signboard1', '立牌', 112, 'wood'); T('bike0 bike1', '腳踏車', 132, 'metal'); T('scooter0 scooter1', '機車', 148, 'metal'); T('pup', '同學', 128, 'cloth', 1, boxes=[(0, 0, .55, .22, .2, .55)]); T('bench', '長椅', 158, 'wood'); T('hedge', '花圃', 166, 'leaf')
T('vending', '販賣機', 188, 'metal'); T('parasol0 parasol1', '陽傘桌', 205, 'cloth', boxes=[(0, 0, .4, .9, .9, .4), (0, 0, 2.3, 1.2, 1.2, .3)]); T('tree0', '小樹', 215, 'leaf', boxes=[(0, 0, .8, .34, .34, .8), (0, 0, 2.4, .6, .6, 1.1)]); T('shard0', '紫霧碎塊', 172, 'glass', shrink=.7); T('bigduck', '大黃鴨', 232, 'rubber', shrink=.85); T('lamppost', '路燈', 240, 'metal', boxes=[(0, 0, 1.9, .16, .16, 1.9)]); T('flag', '旗子', 232, 'cloth', boxes=[(0, 0, 2.3, .2, .2, 2.3)])
T('bigclip', '巨大迴紋針', 262, 'metal'); T('cook octopus', '攤位老闆', 212, 'cloth', 1, boxes=[(0, 0, .8, .4, .3, .8)]); T('shard1', '紫霧碎塊', 262, 'glass', shrink=.7); T('stall0', '小吃攤', 282, 'wood'); T('car0 car1 car2', '汽車', 296, 'metal'); T('billboard', '大看板', 304, 'wood', boxes=[(-1.3, 0, .7, .12, .12, .7), (1.3, 0, .7, .12, .12, .7), (0, 0, 2.3, 1.8, .15, 1.05)]); T('bigchair', '巨人椅', 322, 'wood', boxes=legs(.75, .72, 1.95, .1, .2, .9, .85) + [(0, .72, 3.0, .85, .1, .9)])
T('tree1', '櫻花樹', 330, 'leaf', boxes=[(0, 0, 1.2, .3, .3, 1.2), (0, 0, 3.6, 1.5, 1.5, 1.2)]); T('shard2', '紫霧碎塊', 352, 'glass', shrink=.7); T('tree2', '榕樹', 366, 'leaf', boxes=[(0, 0, 1.2, .36, .36, 1.2), (0, 0, 3.8, 1.7, 1.7, 1.4)]); T('truck', '卡車', 386, 'metal'); T('arch', '迎賓拱門', 376, 'wood', boxes=[(-3, 0, 2.0, .32, .32, 2.0), (3, 0, 2.0, .32, .32, 2.0), (0, 0, 3.25, 3.3, .24, .5)]); T('bus', '校車', 402, 'metal'); T('sculpture', '紫霧雕塑', 440, 'fog', boxes=[(0, 0, .3, 2.0, 2.0, .3), (0, 0, 4.0, 1.5, 1.5, 4.0)])

# ================================================================ putting things down
STAGE_ = [0]
def put(n, x, y, yaw=0., z=None, path=None, speed=0., flee=0, on=-1, jitter=0.):
    z = ground(x, y) if z is None else z; ITEMS.append(dict(type=n, stage=STAGE_[0], x=round(x + R.uniform(-jitter, jitter), 4), y=round(z, 4), z=round(y + R.uniform(-jitter, jitter), 4), yaw=round(-yaw % 360, 1), on=on, speed=speed, flee=flee, path=[round(v, 3) for p in path or [] for v in p])); return len(ITEMS) - 1
def ground(x, y):
    if STAGE_[0] == 0: return DESK['h'] + (.054 if x < -3.44 and y > -4.835 else 0)
    s = STAGE
    if s['x0'] < x < s['x1'] and s['y0'] < y < s['y1']: return s['h']
    t = TERRACE
    if t['x0'] < x < t['x1']:
        if t['y0'] < y < t['y1']: return t['h']
        for a, b in ((t['y0'] - t['ramp'], t['y0']), (t['y1'] + t['ramp'], t['y1'])):
            if min(a, b) <= y <= max(a, b): return t['h'] * (y - a) / (b - a)
    m = MOUND; e = max(0, abs(x - m['x']) - m['a']) + max(0, abs(y - m['y']) - m['a']); return m['h'] * max(0, 1 - e / m['ramp']) if y > 10 else 0
def pick(s): return R.choice(s.split())
def line(names, a, b, n, yaw=None, jitter=0.):
    q = names.split(); f = math.degrees(math.atan2(b[1] - a[1], b[0] - a[0])); [put(q[i % len(q)], a[0] + (b[0] - a[0]) * i / max(1, n - 1), a[1] + (b[1] - a[1]) * i / max(1, n - 1), (f if yaw is None else yaw) + (R.uniform(-8, 8) if jitter else 0), jitter=jitter) for i in range(n)]
def ring(names, c, r, n, a0=0., a1=360., face=None, jitter=0.):
    q = names.split()
    for i in range(n): a = math.radians(a0 + (a1 - a0) * i / (n if a1 - a0 == 360 else max(1, n - 1))); put(q[i % len(q)], c[0] + r * math.cos(a), c[1] + r * math.sin(a), math.degrees(a) + (90 if face is None else face), jitter=jitter)
def size(n): h = TYPES[n]['half']; b = TYPES[n]['boxes'][0]['h']; return max(math.hypot(h[0], h[2]) * .72, .002)
def heap(names, box, n, gap=1.25):
    """a loose handful inside a rectangle, never on top of something else"""
    done = 0
    for _ in range(n * 60):
        if done == n: break
        k = pick(names); x, y = R.uniform(box[0], box[2]), R.uniform(box[1], box[3]); r = size(k)
        if all(math.hypot(x - i['x'], y - i['z']) > (r + size(i['type'])) * gap for i in ITEMS if i['stage'] == STAGE_[0]) and clear(x, y, r): put(k, x, y, R.uniform(0, 360)); done += 1
    if done < n: WARN.append(f'heap {names[:20]} {done}/{n}')
KEEP = []
def clear(x, y, r): return all(not (a - r < x < c + r and b - r < y < d + r) for a, b, c, d in KEEP)

# ---------------- 1: the desk.  x -3.9 .. -1.1,  y -5.95 .. -4.45
X0, Y0 = -3.9, -5.95; START = (-3.62, -5.70); KEEP += [(-3.72, -5.80, -3.52, -5.62), (-3.45, -4.85, -3.05, -4.46), (-2.95, -4.72, -2.05, -4.45), (-3.46, -4.87, -3.42, -4.45)]
line('tack clip', (-3.62, -5.56), (-3.62, -5.24), 7); ring('button bead', (-3.40, -5.48), .085, 9); line('clip', (-3.50, -5.72), (-3.12, -5.72), 9, 90)                                # paper clips on parade
put('sharpener', -3.24, -5.52, 30); [put('shaving', -3.24 + .055 * math.cos(a) + R.uniform(-.01, .01), -5.52 + .055 * math.sin(a), R.uniform(0, 360)) for a in (0, .8, 1.7, 2.5, 3.4, 4.3, 5.2)]
line('dice', (-3.72, -5.10), (-3.60, -4.98), 4, jitter=.004); ring('candy', (-3.30, -5.16), .06, 6)
for k in range(5): put('ladybug', -3.1 + k * .035, -5.32, 0, path=[(-3.12 + .10 * math.cos(a + k * -.32), -5.30 + .07 * math.sin(a + k * -.32)) for a in [j * PI / 6 for j in range(12)]], speed=.035)
line('eraser', (-3.02, -5.66), (-2.84, -5.52), 3); line('block', (-3.52, -5.33), (-3.40, -5.33), 3, 90); line('binder', (-2.96, -5.42), (-2.80, -5.42), 4, 90); line('note0 note1 note2 note3', (-2.72, -5.76), (-2.36, -5.76), 4, 0); ring('crayon0 crayon1 crayon2', (-2.96, -5.14), .085, 6, face=0)
line('seal', (-3.50, -4.98), (-3.36, -4.98), 3); put('usb', -2.66, -5.60, 40); put('usb', -2.58, -5.55, 100); put('thread', -2.84, -5.28, 0); put('thread', -2.76, -5.24, 60); put('thread', -2.73, -5.31, 200)
line('pencil0 pencil1 pencil2', (-2.66, -5.42), (-2.66, -5.20), 6, 0); line('tube0 tube1 tube2 tube3', (-3.24, -4.94), (-2.90, -4.94), 5, 90)
put('duck', -2.42, -5.50, 180); line('duck', (-2.42, -5.36), (-2.42, -5.02), 4, 180); put('goosetoy', -2.24, -5.62, 160)                      # ducklings follow the goose
put('onigiri', -2.10, -5.38, 20); put('onigiri', -2.02, -5.44, 70); ring('cookie', (-2.12, -5.22), .062, 5); line('glue', (-2.74, -5.02), (-2.60, -5.02), 3); put('ink', -2.22, -5.06, 0); put('ink', -2.13, -5.00, 30); put('marker0', -2.28, -4.90, 80); put('marker1', -2.23, -4.90, 95); put('brush', -2.02, -5.00, 60); put('brush', -1.97, -5.03, 70); line('tape0 tape1', (-2.56, -4.90), (-2.40, -4.88), 3)
line('crane', (-1.92, -5.80), (-1.62, -5.80), 3, 200); put('cube', -1.90, -5.62, 15); put('scissors', -2.06, -5.80, 40); put('setsquare', -2.24, -5.84, 0); put('ruler', -1.86, -5.24, 80); put('stapler', -1.74, -5.48, 30); put('calc', -1.70, -4.98, 10); put('phone', -1.84, -4.86, -20)
put('dice', -3.70, -4.62, 10); put('cube', -3.62, -4.72, 40); put('cube', -3.76, -4.72, 70); put('palette', -3.62, -4.56, 0)                      # up on the atlas
put('robot', -2.86, -4.98, 0, path=[(-3.02, -5.00), (-2.62, -5.08), (-2.62, -5.14), (-3.02, -5.06)], speed=.05); put('windcar', -1.8, -5.1, 0, path=[(-1.95, -5.12), (-1.95, -5.60), (-2.30, -5.70), (-2.34, -5.30), (-2.18, -5.12)], speed=.12)
put('laptop', -1.42, -5.34, -78); put('mouse', -1.56, -5.62, -100); put('mug', -1.62, -5.10 + .02, 40); put('coffee', -1.30, -5.02, 0); put('desklamp', -1.24, -5.78, 150); put('headphones', -1.44, -5.82, 10); put('cactus', -1.30, -4.90, 0); put('sleepcat', -1.40, -4.66, 8)
put('penholder', -3.74, -5.42, 0); put('dispenser', -3.76, -5.24, 90); put('elephant', -3.12, -5.86, 90); put('frame', -2.74, -5.88, 180); put('book0', -1.70, -4.66 + .02, 80); put('foxtoy', -3.76, -4.98 + .02, 90)
put('figure', -3.02, -4.62, 200); put('figure', -1.96, -4.60, 160); put('gatecard1', -2.50, -4.70, 0); [put(f'upbook{k % 4}', -2.92 + k * .0352, -4.555, R.uniform(-1.5, 1.5)) for k in range(25)]
# the middle sizes: enough of them that half would do
heap('book1 book3 book4 book7 book5', (-3.66, -5.72, -1.30, -4.68), 4, 1.0); heap('book0 book2 book6 frame penholder', (-3.80, -5.88, -1.20, -4.56), 8, 1.0); heap('mug coffee dispenser cactus elephant foxtoy goosetoy', (-3.80, -5.88, -1.20, -4.56), 15, 1.0); heap('calc phone palette robot stapler cube mouse', (-3.80, -5.88, -1.20, -4.56), 13, 1.0); heap('onigiri crane duck scissors cube ink windcar', (-3.80, -5.88, -1.20, -4.56), 14, 1.0)
heap('tack clip button bead shaving', (-3.80, -5.90, -2.90, -5.00), 46, 1.2); heap('tack bead button candy dice', (-3.00, -5.90, -2.10, -4.90), 26, 1.15); heap('dice candy eraser binder block', (-3.80, -5.90, -2.20, -4.80), 22, 1.15); heap('eraser binder usb seal crayon0 crayon1 note1 note2', (-3.0, -5.90, -1.60, -4.60), 20, 1.12); heap('tube0 tube1 tube2 tube3 glue tape0 tape1 cookie crayon2', (-3.80, -5.90, -1.50, -4.60), 18, 1.1); heap('duck ink cookie crane onigiri tape1', (-3.0, -5.85, -1.20, -4.60), 10, 1.08)

# ---------------- 2: studio and gallery.  x -9 .. 9,  y -8 .. 10
STAGE_[0] = 1; KEEP[:] = [(-3.1, -4.6, -1.9, -1.6), (-4.0, -6.1, -1.0, -4.3), (-3.0, -2.2, -2.0, 2.2), (4.2, 2.6, 8.8, 9.0), (-2.6, 8.4, 2.6, 10.4)]
DESK_ID = put('bigdesk', dk['x'], dk['y'], z=0.); RAMP_ID = put('bigramp', dk['x'], RAMP['y0'], z=0., on=-1)
put('modelsign', -4.9, -2.35, 0)                                                                                                                # a cardboard campus right where the ramp ends: the first thing to trample
for gx in range(8):
    for gy in range(6):
        x = -5.0 + gx * .66 + (.10 if gx > 3 else 0); y = -1.45 + gy * .62
        if abs(x + 2.5) < .30: continue
        put(('minihouse0', 'minitower0', 'minihouse1', 'minihouse2', 'minitower1')[(gx * 2 + gy * 3) % 5], x, y, (0, 90, 180, 270)[(gx + gy) % 4]); (gx + gy) % 2 and put('minitree', x + .30, y + .28); (gx * gy) % 3 == 1 and put('minitree', x + .32, y - .02)
line('minitree', (-2.86, -1.7), (-2.86, 1.9), 8); line('minitree', (-2.14, -1.7), (-2.14, 1.9), 8); line('minicar0 minicar1 minicar2', (-2.62, -1.5), (-2.62, 1.6), 6, 0); [put(f'minicar{k % 3}', -2.36, -1.2 + k * .6, 180) for k in range(5)]
[put(f'minicar{k}', 0, 0, path=[(-5.35, -1.78), (.28, -1.78), (.28, 1.98), (-5.35, 1.98)][k:] + [(-5.35, -1.78), (.28, -1.78), (.28, 1.98), (-5.35, 1.98)][:k], speed=.30) for k in range(3)]
# painters' corner: easels round a still life
C = (4.6, -1.6); ring('easel', C, 1.75, 6, 20, 320, face=-90); put('solid0', *C, 10); ring('apple', C, .34, 7); put('solid1', C[0] + .5, C[1] + .1); put('solid2', C[0] - .45, C[1] - .30); put('hand', C[0] + .1, C[1] - .5, 0); ring('stool0', C, 2.45, 4, 40, 300, jitter=.05); ring('kid3 kid1 kid4', C, 3.0, 3, 55, 285)
# benches of the workshop
for k, (x, y, a) in enumerate(((3.6, -6.5, 0), (6.4, -6.5, 0), (7.9, -4.2, 90))):
    t = put('table', x, y, a); q = [(-.5, .1, 'can0'), (-.36, -.05, 'can1'), (-.22, .1, 'can2'), (.1, 0, 'hand'), (.42, .05, 'bucket1')] if k != 1 else [(-.45, .05, 'bust'), (.05, .05, 'apple'), (.2, -.1, 'apple'), (.48, 0, 'solid2')]
    [put(n, x + (u if a == 0 else -v), y + (v if a == 0 else u), R.uniform(0, 360), z=.75, on=t) for u, v, n in q]
heap('can0 can1 can2 bucket0 bucket1 shoe0 shoe1', (2.2, -7.6, 8.4, -5.0), 26); line('stool0 stool1', (2.9, -5.5), (7.0, -5.5), 4, jitter=.05); put('bin', 1.9, -7.4); put('bin', 8.5, -7.5); put('toolbox', 5.0, -5.6, 20); put('toolbox', 8.4, -2.4, 80); put('fan', 1.1, -7.5, 200)
line('portfolio', (-8.4, -7.3), (-5.2, -7.5), 4, 0); line('postertube0 postertube1', (-8.5, -6.4), (-8.5, -4.6), 6, 0); line('pot', (-8.6, -4.0), (-8.6, 1.4), 6); line('canvas0 canvas1 canvas2 canvas3 canvas4 canvas5 canvas6 canvas7', (-7.7, -5.9), (-7.7, -2.8), 8, 90)
line('framed0 framed1 framed2 framed3 framed4 framed6', (-6.6, 3.0), (-3.9, 3.0), 6, 78)                                                          # a row of frames leaning like dominoes
line('dressform', (-7.2, -1.2), (-7.2, 1.4), 3, 90); line('paperbag', (-6.3, -1.0), (-6.3, 1.2), 5, 270); put('skateboard', .9, -5.0, 60); put('skateboard', 1.4, -4.4, 100); line('backpack', (.5, -6.6), (1.4, -6.2), 3, 160); put('suitcase', -.4, -7.3, 10); put('suitcase', .1, -7.4, 0)
put('dino', .2, -3.6, 200); put('guitar', .75, -3.4, 190); put('stool1', 1.3, -3.5, 0); line('shoe0 shoe1', (-.1, -3.0), (1.4, -2.9), 5, 0)                              # the band and its fans
heap('stool0 suitcase bin dino fan backpack bust', (-8.2, -7.4, 8.4, 3.0), 16, 1.0); heap('chair0 chair1 gumball plinthlow', (-8.2, -7.4, 8.4, 3.0), 6, 1.0); heap('pot toolbox canvas3 canvas6 bucket0', (-8.2, -7.4, 8.4, 3.0), 12, 1.0); heap('shoe0 can1 can0 canvas8 paperbag solid1 hand', (.7, -2.6, 3.0, 1.4), 12); heap('bucket0 can2 postertube1 shoe1 toolbox', (-8.2, -7.0, -4.4, -2.7), 12); heap('apple can0 can2 minitree', (-.9, -7.6, 1.8, -2.4), 16)
[put('shelf', 8.72, y, -90) for y in (-1.4, -.2, 1.0)]
# gallery: heads along the wall, the famous banana and the people who came for it
for k in range(5): x, y = -7.9, 3.9 + k * 1.2; t = put('plinth', x, y, 90); put('bustcool' if k == 3 else 'bust', x, y, 90, z=.84, on=t)
t = put('plinthlow', -4.4, 8.6, 0); put('banana', -4.4, 8.6, 20, z=.44, on=t); put('rope', -4.4, 7.7, 0); put('touch', -5.4, 8.3, 0); line('kid0 kid2 kid4 kid1', (-4.5, 6.9), (-4.1, 4.8), 4, 180)
put('sofa', .6, 7.3, 180); put('floorlamp', 1.9, 7.4, 0); put('sofa', .6, 4.6, 0); put('floorlamp', -.8, 4.4, 180); ring('paperbag shoe0', (.6, 6.0), .8, 6); put('backpack', -.2, 5.4, 40); put('cat', .2, 5.9, 0, path=[(.2, 5.9), (2.6, 5.0), (3.0, 1.8), (1.2, 2.4), (-1.6, 3.4), (-1.4, 5.8)], speed=.55, flee=1)
put('bigpencil', 6.5, 7.9, 0); put('gumball', 5.0, 6.8, 0); put('gumball', 5.6, 6.9, 0); put('gumball', 8.0, 6.7, 0); line('canvas2 canvas7 canvas5 canvas0', (5.0, 5.4), (8.0, 5.4), 4, 0); [put(f'chair{(i + j) % 2}', 5.0 + i * .95, 1.2 + j * .8 - .5, 180) for i in range(4) for j in range(2)]
put('keeper', -5.6, 6.0, 0, path=[(-6.4, 4.4), (-6.4, 9.2), (-3.0, 9.2), (-3.0, 4.2)], speed=.65); put('robotvac', 2.6, 3.4, 0, path=[(2.8, 3.2), (3.4, 8.6), (2.6, 8.6), (2.0, 3.4), (-2.6, 3.2), (-2.6, 2.7)], speed=.42); put('kid2', 3.4, 2.0, 0, path=[(3.4, 2.2), (3.6, 9.0), (3.9, 9.0), (3.8, 2.2)], speed=.8, flee=1)
put('opensign', -2.9, 9.3, 0); put('opensign', 2.9, 9.3, 0); line('pot', (3.4, 9.5), (8.4, 9.5), 4); put('pot', -8.5, 9.6); put('bin', -7.4, 9.5); heap('paperbag postertube0 canvas6 canvas3 shoe1 backpack', (-3.4, 3.4, 3.8, 8.4), 12); heap('minitree minicar1 apple can1 shoe0', (-8.4, 2.2, 3.8, 4.4), 14)

# ---------------- 3: the forecourt.  x -26 .. 26,  y 10.3 .. 63
STAGE_[0] = 2; m = MOUND; KEEP[:] = [(-2.6, 10.0, 2.6, 15), (-13.2, 29.8, 13.2, 56.2), (-19.4, 10, -19.0, 60), (19, 10, 23.2, 62), (-23.2, 10, -19.0, 21), (-23.2, 45, -19, 62), (-24, 56.8, 24, 61.4), (-25.4, 20.8, -13.6, 45.2)]
[put('pigeon', x, y, R.uniform(0, 360)) for x, y in [(-2.0 + R.gauss(0, 1.0), 15.4 + R.gauss(0, .8)) for _ in range(9)] + [(6 + R.gauss(0, .9), 19 + R.gauss(0, .9)) for _ in range(8)]]
for sx in (-1, 1):
    line('cone', (sx * 3.4, 12.0), (sx * 7.4, 12.0), 6); line('flowerpot0 flowerpot1', (sx * 5.6, 14.6), (sx * 5.6, 28.4), 11); line('lamppost', (sx * 7.4, 15.0), (sx * 7.4, 28.6), 4, 90); line('bench', (sx * 6.9, 16.8), (sx * 6.9, 25.0), 3, -90 * sx); line('flag', (sx * 3.6, 17.5), (sx * 3.6, 28.0), 3, 0); line('hedge', (sx * 9.6, 13.4), (sx * 17.4, 13.4), 4, 0)
put('signboard0', -3.1, 13.4, 0); put('signboard1', 3.1, 13.4, 0); line('trash', (-8.6, 11.6), (8.6, 11.6), 2); line('vending', (10.6, 11.3), (13.4, 11.3), 3, 180)
line('bike0 bike1', (-17.8, 15.4), (-11.0, 15.4), 11, 12); line('scooter0 scooter1', (10.4, 15.2), (17.8, 15.2), 9, -10)                                          # both rows are waiting to be dominoes
for i, (x, y) in enumerate(((10.4, 19.2), (13.6, 20.2), (16.6, 18.8), (11.2, 23.2), (14.8, 24.0), (17.4, 22.6))): put(f'parasol{i % 2}', x, y, i * 40); i % 2 == 0 and put(('kid0', 'pup', 'kid3')[i // 2], x + 1.5, y - .9, 0)
line('hedge', (9.4, 27.2), (17.6, 27.2), 4, 0); [put('stall0', 16.2, 31.4 + k * 4.2, 90) for k in range(4)]; put('cook', 14.2, 31.4, 0); put('octopus', 14.2, 39.8, 0); line('trash', (17.6, 29.2), (17.6, 46.6), 3, 90); heap('cone signboard0 trash', (12.4, 47.0, 18.4, 55.0), 6); line('parasol1 parasol0', (15.4, 49.0), (15.4, 53.6), 2)
put('bigduck', -10.8, 19.4, 160); put('bigclip', -13.4, 18.2, 30); put('bigchair', -11.6, 24.4, 140); put('billboard', -9.6, 29.0, 8); put('billboard', 9.8, 28.8 + .2, -8); line('hedge', (-10.0, 21.8), (-13.0, 21.8), 2, 0)
T0 = TERRACE; line('tree1', (-23.2, 28.0), (-23.2, 38.4), 4); line('tree1', (-16.0, 28.2), (-16.0, 38.0), 3); line('bench', (-20.6, 28.4), (-20.6, 38.0), 4, 90); line('flowerpot1', (-18.4, 27.0), (-18.4, 39.2), 6); put('pup', -19.4, 33, 0)
[put('tree2', sx * 24.9, y, R.uniform(0, 360)) for sx in (1,) for y in (14, 21, 28, 35, 42, 49, 56)]; [put('tree2', -24.9, y, R.uniform(0, 360)) for y in (13, 18, 49, 55)]; [put('tree0', sx * 18.2, y) for sx in (-1, 1) for y in (49.6, 52.6, 55.4)]; [put('tree0', -12.6 - 1.6 * k, 47 + 2.6 * (k % 2)) for k in range(4)]; line('tree0', (-15, 62.2), (15, 62.2), 8)
for a, n in ((45, 'shard2'), (135, 'shard2'), (225, 'shard2'), (315, 'shard2')): put(n, m['x'] + 7.6 * math.cos(math.radians(a)) * 1.2, m['y'] + 7.6 * math.sin(math.radians(a)) * 1.2, a)
ring('shard1', (m['x'], m['y']), 5.4, 6, 30, 390 - 60, face=0); ring('shard0', (m['x'], m['y']), 11.6, 10, 18, 342, face=0); heap('shard0', (-12, 27.6, -8.2, 27.8), 0); put('sculpture', m['x'], m['y'], 0); SCULPT = len(ITEMS) - 1
put('arch', 0, 30.4, 0); line('car0 car1 car2', (-17.4, 44.8 + 1.2), (-17.4, 46.0), 0); [put(f'car{k % 3}', x, 54.9, 90) for k, x in enumerate((-15.4, -10.4, 10.4))]
LOOP = [(-21.3, 12.4), (-21.3, 59.0), (21.3, 59.0), (21.3, 12.4), (21.3, 59.0), (-21.3, 59.0)]; LOOP = [(-20.4, 12.4), (-20.4, 59.9), (20.4, 59.9), (20.4, 12.4), (22.2, 12.4), (22.2, 58.1), (-22.2, 58.1), (-22.2, 12.4)]
def at_loop(t, P):
    L_ = [math.dist(P[i], P[(i + 1) % len(P)]) for i in range(len(P))]; t = t % 1 * sum(L_); i = 0
    while t > L_[i]: t -= L_[i]; i += 1
    return P[i:] + P[:i], t / L_[i]
for k, (n, t) in enumerate((('bus', .02), ('car0', .2), ('car1', .36), ('truck', .52), ('car2', .68), ('car0', .84))): P, f = at_loop(t, LOOP); a, b = P[0], P[1]; s = (a[0] + (b[0] - a[0]) * f, a[1] + (b[1] - a[1]) * f); put(n, *s, 0, path=[s] + P[1:] + [P[0]], speed=3.2)
for k, (n, P) in enumerate((('kid1', [(-6.4, 30), (-6.4, 14.4), (-4.6, 14.4), (-4.6, 30)]), ('kid3', [(4.6, 15), (4.6, 29), (6.4, 29), (6.4, 15)]), ('pup', [(-12, 26.4), (8, 26.4), (8, 25.4), (-12, 25.4)]), ('kid4', [(12, 17), (18, 17), (18, 25.6), (12, 25.6)]), ('kid0', [(-18.6, 23), (-9, 23), (-9, 17), (-18.6, 17.4)]), ('kid2', [(13, 29.4), (13, 46), (12.4, 46), (12.4, 29.4)]), ('pup', [(-13, 46), (-13, 56), (-18, 56), (-18, 46.4)]))): put(n, *P[0], 0, path=P, speed=1.25, flee=1)
heap('pigeon cone flowerpot0 trash signboard1', (-18.4, 23.2, -9.6, 27.0), 8); heap('pigeon pigeon cone', (-4, 18, 4, 29), 12); heap('bike0 scooter1 signboard0 trash cone', (-18.4, 46.0, -13.6, 55.0), 8); heap('pigeon cone', (8.4, 16.5, 18, 26.6), 8); heap('flowerpot0 flowerpot1 bench hedge', (-12, 57 - .6, 12, 56.6), 0)

# ================================================================ what never moves: boxes (centre, half, yaw, pitch about the box's own x axis)
def solid(x0, x1, y0, y1, z0, z1, group='', wall=0): SOLIDS.append(dict(c=[(x0 + x1) / 2, (z0 + z1) / 2, (y0 + y1) / 2], h=[(x1 - x0) / 2, (z1 - z0) / 2, (y1 - y0) / 2], yaw=0, pitch=0, group=group, wall=wall))
def ramp(x0, x1, y0, z0, y1, z1, t=.4, group=''):
    """a slab whose top runs from (y0, z0) to (y1, z1)"""
    L_ = math.hypot(y1 - y0, z1 - z0); a = math.atan2(z1 - z0, y1 - y0); ym, zm = (y0 + y1) / 2 + math.sin(a) * t / 2, (z0 + z1) / 2 - math.cos(a) * t / 2; SOLIDS.append(dict(c=[(x0 + x1) / 2, zm, ym], h=[(x1 - x0) / 2, t / 2, L_ / 2], yaw=0, pitch=-math.degrees(a), group=group, wall=0))
r = ROOM; solid(r['x0'] - 2, r['x1'] + 2, r['y0'] - 2, 12, -2, 0); solid(-40, 40, 12, 80, -2, 0)
solid(r['x0'] - 1, r['x0'], r['y0'] - 1, r['y1'] + .3, 0, 9, wall=1); solid(r['x1'], r['x1'] + 1, r['y0'] - 1, r['y1'] + .3, 0, 9, wall=1); solid(r['x0'], r['x1'], r['y0'] - 1, r['y0'], 0, 9, wall=1)
dw = DOOR['w'] / 2; solid(-20, -dw, r['y1'], r['y1'] + .3, 0, 14, wall=1); solid(dw, 20, r['y1'], r['y1'] + .3, 0, 14, wall=1); solid(-dw, dw, r['y1'], r['y1'] + .3, DOOR['h'], 14, wall=1); solid(-dw, dw, r['y1'], r['y1'] + .3, 0, DOOR['h'], group='door', wall=1)
s = STAGE; solid(s['x0'], s['x1'], s['y0'], s['y1'], -1, s['h']); ramp(s['x0'], s['x1'], s['y0'] - s['ramp'], 0, s['y0'], s['h'], .3)
# the desk wears invisible rails, open only above the ramp; both leave together with the desk
x0, x1, y0, y1, h = dk['x'] - dk['w'] / 2, dk['x'] + dk['w'] / 2, dk['y'] - dk['d'] / 2, dk['y'] + dk['d'] / 2, dk['h']; rw = RAMP['w'] / 2
solid(x0 - .3, x0, y0 - .3, y1 + .3, h, h + 1.2, 'desk'); solid(x1, x1 + .3, y0 - .3, y1 + .3, h, h + 1.2, 'desk'); solid(x0, x1, y0 - .3, y0, h, h + 1.2, 'desk'); solid(x0, dk['x'] - rw, y1, y1 + .3, h, h + 1.2, 'desk'); solid(dk['x'] + rw, x1, y1, y1 + .3, h, h + 1.2, 'desk')
ramp(dk['x'] - rw, dk['x'] + rw, RAMP['y0'], h, RAMP['y1'], 0, .024, 'ramp'); SOLIDS.append(dict(c=[-3.25, .7625, -4.655], h=[.19, .01, .16], yaw=0, pitch=0, roll=-7.95, group='desk', wall=0))
for q in (-1, 1): L_ = math.hypot(2.4, .75); a = math.atan2(-.75, 2.4); SOLIDS.append(dict(c=[dk['x'] + q * (rw + .05), .375 + .35, -3.25], h=[.05, .40, L_ / 2], yaw=0, pitch=-math.degrees(a), group='ramp', wall=0))
y = YARD; solid(-28, -26.3, 9, 65, 0, 30, wall=1); solid(26.3, 28, 9, 65, 0, 30, wall=1); solid(-28, 28, 63.3, 65, 0, 30, wall=1); t = TERRACE; solid(t['x0'], t['x1'], t['y0'], t['y1'], -1, t['h']); ramp(t['x0'], t['x1'], t['y0'] - t['ramp'], 0, t['y0'], t['h'], .6); ramp(t['x0'], t['x1'], t['y1'], t['h'], t['y1'] + t['ramp'], 0, .6)

def corners(i, k=1.): t = TYPES[i['type']]; b = t['boxes'][0]; a = -math.radians(i['yaw']); hx, hz = b['h'][0] * k, b['h'][2] * k; return [(i['x'] + (u * hx + b['c'][0]) * math.cos(a) - (v * hz + b['c'][2]) * math.sin(a), i['z'] + (u * hx + b['c'][0]) * math.sin(a) + (v * hz + b['c'][2]) * math.cos(a)) for u, v in ((-1, -1), (1, -1), (1, 1), (-1, 1))]
def apart(P, Q):
    for A, B in ((P, Q), (Q, P)):
        for i in range(4):
            nx, ny = A[(i + 1) % 4][1] - A[i][1], A[i][0] - A[(i + 1) % 4][0]; p = [x * nx + y * ny for x, y in A]; q = [x * nx + y * ny for x, y in B]
            if max(p) <= min(q) or max(q) <= min(p): return True
    return False
def thin():
    """two loose things that ended up inside each other: the later one goes. nothing with a job (path, passenger, landmark) is touched"""
    out = set()
    for _ in range(3):
        for a, b in check(True):
            if a not in out and b not in out and not any(i['on'] in (a, b) for i in ITEMS): out.add(b)
    keep = [k for k in range(len(ITEMS)) if k not in out]; at = {k: n for n, k in enumerate(keep)}; new = [dict(ITEMS[k], on=at.get(ITEMS[k]['on'], -1)) for k in keep]; ITEMS[:] = new; return at
def check(pairs=False):
    live = [(k, i) for k, i in enumerate(ITEMS) if i['on'] < 0 and not i['path'] and i['type'] not in ('bigdesk', 'bigramp', 'sculpture', 'arch')]; bad = []
    for a in range(len(live)):
        for b in range(a + 1, len(live)):
            i, j = live[a][1], live[b][1]
            if i['stage'] != j['stage'] or math.hypot(i['x'] - j['x'], i['z'] - j['z']) > 4: continue
            if not apart(corners(i, .9), corners(j, .9)): bad.append((live[a][0], live[b][0]) if pairs else f"{i['type']}@{i['x']:.2f},{i['z']:.2f} x {j['type']}@{j['x']:.2f},{j['z']:.2f}")
    return bad
if __name__ == '__main__':
    at = thin(); DESK_ID, RAMP_ID, SCULPT = at[DESK_ID], at[RAMP_ID], at[SCULPT]; bad = check(); used = sorted({i['type'] for i in ITEMS}); order = {n: k for k, n in enumerate(used)}
    out = dict(types=[TYPES[n] for n in used], items=[dict(i, type=order[i['type']]) for i in ITEMS], solids=[dict(dict(roll=0), **s) for s in SOLIDS], start=[START[0], DESK['h'], START[1]], mound=[m['x'], m['y'], m['a'], m['h'], m['ramp']], desk=DESK_ID, ramp=RAMP_ID, sculpture=SCULPT, goals=[.18, 1.10, 4.40])
    json.dump(out, open('roll/RollLayout.json', 'w'), separators=(',', ':'), ensure_ascii=False)
    print('LAYOUT', len(ITEMS), 'things of', len(used), 'kinds; per stage', [sum(i['stage'] == k for i in ITEMS) for k in range(3)], 'unused', sorted(set(TYPES) - set(used)), 'overlaps', len(bad)); [print('  ', b) for b in bad[:60]]; print('\n'.join(WARN))
    ns = [sorted(TYPES[i['type']]['need'] for i in ITEMS if i['stage'] == k) for k in range(3)]; print([[f'{n[int(len(n) * f)]:.2f}' for f in (0, .25, .5, .75, .99)] for n in ns])
