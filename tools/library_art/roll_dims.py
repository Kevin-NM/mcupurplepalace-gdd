# The three places of level 02 in metres, shared by the models (roll_place.py) and by the layout the game reads (roll_map.py). x right, y forward, z up.
DESK = dict(x=-2.5, y=-5.2, w=2.8, d=1.5, h=.75)                                   # the ball starts here
RAMP = dict(x=-2.5, y0=-4.45, y1=-2.05, w=.86)                                     # drawing board from the edge of the desk to the floor
ROOM = dict(x0=-9., x1=9., y0=-8., y1=10., h=4.6)
STAGE = dict(x0=4.4, x1=8.6, y0=4.4, y1=8.8, h=.26, ramp=1.6)                       # low platform in the gallery, ramp on its south side
DOOR = dict(w=5.4, h=3.9)
YARD = dict(x0=-27., x1=27., y0=10.3, y1=64.)
MOUND = dict(x=0., y=43., a=7., h=1.0, ramp=5.6)                                    # square platform of the sculpture, ramps on four sides
TERRACE = dict(x0=-25., x1=-14., y0=26., y1=40., h=.9, ramp=5.)                     # garden terrace in the west, ramps on its south and north side
ROADS = 19.5                                                                       # the little road runs at |x| = 19.5 .. and y = 59
