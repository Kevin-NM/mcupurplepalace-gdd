# Where every print of level 16 sits in LibFoldPrint.png (2048 x 2048, pixels from the top left: x, y, width, height).
# Shared by side_tex.py (paints them) and side.py (maps them onto the models).
SIZE = 2048
REG = dict(
    shopA=(0, 0, 330, 720), shopB=(330, 0, 340, 820), shopC=(670, 0, 340, 820), page1=(1010, 0, 205, 1000), page2=(1215, 0, 225, 1000), page3=(1440, 0, 225, 1000), page4=(1665, 0, 225, 1000), page5=(1890, 0, 150, 1000),
    plate=(0, 830, 1000, 170), ruler=(0, 1000, 760, 48), rulertop=(0, 1048, 760, 154), pencil=(760, 1000, 760, 48), penciltop=(760, 1048, 760, 154), eraser=(1520, 1000, 520, 48), erasertop=(1520, 1048, 520, 154),
    shutter=(0, 1210, 360, 360), desk=(360, 1210, 240, 210), cart=(600, 1210, 320, 200), sign=(920, 1210, 360, 74), awning=(920, 1284, 360, 74), shelf=(920, 1358, 480, 52), pole=(1290, 1210, 100, 140), booth=(1400, 1210, 260, 380), route=(1660, 1210, 380, 380),
    house=(0, 1580, 60, 460), stripe=(60, 1580, 300, 460), wheel=(360, 1590, 450, 450), notice=(820, 1420, 280, 190), fence=(820, 1620, 560, 200), post1=(1110, 1420, 140, 190), post2=(1250, 1420, 140, 190), swing=(820, 1830, 480, 100), arrow=(1390, 1620, 400, 200), kidA=(1390, 1830, 200, 200), roof=(820, 1940, 560, 100))


def uv(name, pad=1.5):
    """(u0, v0, du, dv) with v upwards, slightly inside the print"""
    x, y, w, h = REG[name]; return ((x + pad) / SIZE, 1 - (y + h - pad) / SIZE, (w - 2 * pad) / SIZE, (h - 2 * pad) / SIZE)
if __name__ == '__main__':  # no two prints may share a pixel
    r = list(REG.items())
    for i, (n, a) in enumerate(r):
        assert a[0] + a[2] <= SIZE and a[1] + a[3] <= SIZE, n
        for m, b in r[i + 1:]: assert a[0] + a[2] <= b[0] or b[0] + b[2] <= a[0] or a[1] + a[3] <= b[1] or b[1] + b[3] <= a[1], (n, m)
    print('atlas ok')
