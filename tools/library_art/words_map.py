# Where every print of level 01 sits in its atlas (pixels from the top left), shared by words_tex.py and words.py
SIZE = 2048
REG = dict(face0=(0, 0, 640, 470), face1=(660, 0, 640, 470), face2=(1320, 0, 640, 470), face3=(0, 490, 640, 470), banner=(660, 490, 1300, 200), sheet=(660, 710, 640, 250), memo=(1320, 710, 300, 250),
           poster0=(0, 980, 420, 560), poster1=(440, 980, 420, 560), poster2=(880, 980, 420, 560), galley=(1320, 980, 620, 560), clock=(0, 1560, 300, 300), keys=(320, 1560, 620, 220), label=(320, 1800, 620, 90), printer=(960, 1560, 460, 160), ruler=(0, 1900, 1900, 110), mug=(1440, 1560, 260, 260), book=(1720, 1560, 220, 260))
def uv(n): x, y, w, h = REG[n]; e = 2; return (x + e) / SIZE, 1 - (y + h - e) / SIZE, (w - 2 * e) / SIZE, (h - 2 * e) / SIZE
GLYPH = '熊霧門箱是我停贏推'
def tile(k): c, r = k % 3, k // 3; e = .006; return c / 3 + e, 1 - (r + 1) / 3 + e, 1 / 3 - 2 * e, 1 / 3 - 2 * e
