# Where every print of level 15 sits in LibStopPrint.png (2048 x 2048, pixels from the top left: x, y, width, height).
# Shared by stop_tex.py (paints them) and stop.py (maps them onto the models).
SIZE = 2048
REG = dict(
    disc=(0, 0, 384, 384), route=(384, 0, 384, 512), howto=(768, 0, 256, 384), board=(1024, 0, 768, 192),
    led0=(1024, 192, 512, 96), led1=(1024, 288, 512, 96), led2=(1024, 384, 512, 96), led3=(1536, 192, 512, 96), led5=(1536, 288, 512, 96), led4=(1536, 384, 512, 96),
    side0=(0, 512, 768, 160), side2=(768, 512, 768, 160), side5=(0, 672, 768, 160), side1=(768, 672, 512, 160), side3=(1280, 672, 768, 160),
    crowd=(0, 832, 1024, 192), mask=(0, 1024, 1024, 416), maskface=(1024, 1024, 416, 416), vending=(1440, 1024, 256, 448), stall=(1024, 832, 512, 128), menu=(1536, 512, 256, 160),
    scr_idle=(1696, 1024, 160, 160), scr_ok=(1856, 1024, 160, 160), scr_no=(1696, 1184, 160, 160), plate=(1856, 1184, 160, 80),
    card=(256, 1440, 256, 160), tea=(1536, 832, 512, 128), flyer=(256, 1600, 256, 384))


def uv(name, pad=2):
    """(u0, v0, du, dv) with v upwards, slightly inside the print"""
    x, y, w, h = REG[name]
    return ((x + pad) / SIZE, 1 - (y + h - pad) / SIZE, (w - 2 * pad) / SIZE, (h - 2 * pad) / SIZE)
