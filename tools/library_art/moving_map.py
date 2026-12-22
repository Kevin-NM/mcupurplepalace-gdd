# Where every print of level 13 sits in LibMovePrint.png (2048 x 2048, pixels from the top left: x, y, width, height).
# Shared by moving_tex.py (paints them) and moving.py (maps them onto the models).
SIZE = 2048
REG = dict(
    noodle_top=(0, 0, 512, 512), noodle_side=(512, 0, 512, 256), cooker=(512, 256, 256, 128), zzz=(768, 256, 256, 256), cover=(1024, 0, 256, 512),
    spine0=(512, 384, 256, 32), spine1=(512, 416, 256, 32), spine2=(512, 448, 256, 32), spine3=(512, 480, 256, 32),
    fragile=(1280, 0, 192, 192), upright=(1472, 0, 192, 192), fox=(1280, 192, 192, 192), star=(1472, 192, 128, 128), mug=(1664, 0, 256, 256),
    fan=(1664, 256, 256, 64), amp=(1664, 320, 256, 64), amplogo=(1664, 384, 256, 96), swirl=(1280, 384, 128, 128), quilt=(1408, 384, 256, 128),
    st_plane=(0, 512, 192, 192), st_tower=(192, 512, 192, 192), st_bear=(384, 512, 192, 192), st_mcu=(576, 512, 192, 192), board=(1856, 512, 192, 1024),
    truck=(0, 704, 1024, 384), rear=(0, 1088, 1024, 128), banner=(0, 1216, 1792, 200), sign_t=(1024, 512, 384, 128), sign_o=(1408, 512, 384, 128),
    care=(1024, 640, 512, 256), logo=(1024, 896, 512, 256), notice=(1536, 640, 320, 448), news=(0, 1416, 512, 512), tape=(512, 1416, 1024, 64), stamp=(512, 1480, 320, 320),
    slip=(832, 1480, 576, 360), lay1=(1216, 1840, 128, 128), lay2=(1920, 384, 128, 128), lay3=(1920, 256, 128, 128), plate=(1408, 1576, 256, 128), bike=(1664, 1576, 192, 128),
    menu=(1408, 1704, 256, 320), poster2=(1664, 1704, 256, 320), radio=(512, 1840, 320, 160), goose=(832, 1840, 192, 192), dino=(1024, 1840, 192, 192))


def uv(name, pad=2):
    """(u0, v0, du, dv) with v upwards, slightly inside the print"""
    x, y, w, h = REG[name]
    return ((x + pad) / SIZE, 1 - (y + h - pad) / SIZE, (w - 2 * pad) / SIZE, (h - 2 * pad) / SIZE)
