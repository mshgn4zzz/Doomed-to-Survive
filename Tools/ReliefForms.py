"""Cross sections for Mila's artwork, in millimetres per metre of body height.

Run with Python, numpy and Pillow. Reads outlines and measures material boundaries
on the source drawings. Only the depths of the control mesh are exported.
"""
import struct
import numpy as np
from PIL import Image
from TurnSurfaces import MILA_SHEETS, ROOT, STILL, smooth, limit_span

COLS, ROWS, ACROSS = 81, 185, 14
OUTPUT = ROOT / 'Paper/MilaForms.bytes'


def drawings(pages_to_read=MILA_SHEETS):
    pages = {}
    for entry in (ROOT / 'Frames/Atlas.txt').read_text().splitlines():
        if not entry.strip():
            continue
        page, name, x, y, w, h, _, *offset = entry.split()
        if page not in pages_to_read:
            continue
        if page not in pages:
            pages[page] = np.asarray(Image.open(ROOT/f'Frames/{page}.png').convert('RGBA'))
        x, y, w, h = map(int, (x, y, w, h))
        y = pages[page].shape[0] - y - h
        pivot = int(offset[0]) if offset else w * .5
        yield name, pages[page][y:y+h, x:x+w], pivot


def distance(mask, dy, dx, radius):
    span_y, span_x = int(radius/dy)+1, int(radius/dx)+1
    mask = np.pad(mask, 1)
    grid = np.arange(mask.shape[0])[:, None]
    top = np.maximum.accumulate(np.where(mask, -span_y, grid), axis=0)
    bottom = np.minimum.accumulate(np.where(mask, grid + span_y, grid)[::-1], axis=0)[::-1]
    vertical = (np.minimum(grid - top, bottom - grid) * dy) ** 2
    field = vertical.copy()
    for step in range(1, span_x):
        offset = (step * dx)**2
        field[:, step:] = np.minimum(field[:, step:], vertical[:, :-step] + offset)
        field[:, :-step] = np.minimum(field[:, :-step], vertical[:, step:] + offset)
    return np.sqrt(field[1:-1, 1:-1])


def cap(squared):
    t = np.maximum(0, 1 - squared)
    return t / np.sqrt(.156 + .844 * t)


def shoulder(a, b, size=11):
    return np.maximum(a, b) + np.maximum(0, size - np.abs(a-b)) ** 2 / (4*size)


# Neck, shoulder, waist, pelvis. The near sleeve and the far hand have
# different depth even where both arms touch the same outline.
TORSO = [
    (   0,   0,  1,   0, 1.00,  0), (  5,  0,   4,  9, .97,  0),
    (   7,  14, 22,  21, .85,   8), ( 18, 30,  26, 13, .78, 16),
    (  12,  22,  4,  -1, .84,   4), ( -2, -1,  -6, -7, .94,  0),
    (   3,   3,  5,   5, 1.00,  0)]
ARMS = [
    [(-77,-86,-106,-119,51), (78,88,113,125,51)],
    [(-76,-78,-94,-96,78), (72,83,103,114,34)],
    [(-34,-34,-39,-44,92), (69,77,93,109,24)],
    [(-2,-6,-12,-12,97)],
    [( 55, 62, 85,  99,91), (-37,-61,-78,-97,29)],
    [( 69, 78, 95, 107,71), (-74,-76,-96,-113,36)],
    [(-74,-87,-110,-123,47), (82,94,119,135,47)]]
LEGS = [
    [(-53,-39,-53,-52,-53,58), (53,39,50,51,53,58)],
    [(-31,-39,-66,-63,-52,65), (60,48,31,34,55,47)],
    [(  6,-11,-44,-43,-21,68), (79,54,24,21,54,41)],
    [( 19,  7,-20,-22, 10,69)],
    [( 42, 30,  6,  4, 44,69), (-46,-43,-59,-65,-33,41)],
    [( 39, 26, 23, 23, 50,64), (-60,-49,-69,-69,-48,48)],
    [(-44,-36,-46,-46,-43,58), (55,52,56,56, 55,58)]]
TAIL = [(-126,488,39,38), (-122,495,39,41), (-86,488,38,43), (-77,476,34,45),
        (-40,493,38,105), (-40,494,37,119), (4,486,37,132)]
# Head axis, brow line, centre of face, muzzle, ear anchors.
HEAD = [
    (  1,160,  3,  3,(-60,98),( 62,98)), (-14,168,18, 26,(-58,97),(61,96)),
    (-10,166, 49, 73,(-11,96),( 87,99)), ( -1,165,65, 92,( 18,95),None),
    ( -4,170, None,0,( 61,96),None), ( -3,168,None,0,( 52,94),(-74,101)),
    (  4,162, None,0,( 60,93),(-54,93))]
ANGLED = {name:i for i, name in enumerate(STILL)}
ANGLED.update({'Smile':0, 'Hi':0})


# Hair centre, hair radius, cheek centre, eye line and chin, in 500-high drawings.
# The fringe and the jaw occupy different depths even on the same scanline.
# A missing cheek denotes a view from behind.
PORTRAITS = {
    'LandFront1': (82, 72, 89, 87, 126),
    'LandNear1': (103, 67, 124, 91, 130),
    'LandSide1': (87, 64, 123, 93, 131),
    'LandFar1': (93, 65, None, 88, 130),
    'LandBack1': (80, 72, None, 89, 128),
    'LandFront2': (95, 72, 99, 88, 128),
    'LandNear2': (98, 68, 124, 91, 131),
    'LandSide2': (89, 64, 124, 95, 131),
    'LandFar2': (92, 66, None, 89, 130),
    'LandBack2': (82, 73, None, 89, 128),
    'RunFront1': (122, 82, 120, 108, 144),
    'RunFront2': (102, 81, 102, 108, 143),
    'RunFront3': (99, 83, 97, 106, 142),
    'RunFront4': (119, 82, 119, 106, 142),
    'RunBack1': (103, 77, None, 92, 134),
    'RunBack2': (114, 80, None, 97, 135),
    'RunBack3': (104, 78, None, 92, 133),
    'RunBack4': (99, 78, None, 95, 134),
    'RunNear1': (196, 94, 238, 124, 165),
    'RunNear2': (186, 86, 216, 125, 166),
    'RunNear3': (247, 92, 281, 132, 171),
    'RunNear4': (186, 87, 220, 125, 162),
    'RunFar1': (217, 96, None, 126, 164),
    'RunFar2': (182, 83, None, 104, 152),
    'RunFar3': (248, 79, None, 103, 146),
    'RunFar4': (180, 81, None, 103, 148),
    'Sprint1': (240, 91, 272, 117, 163),
    'Sprint2': (180, 81, 219, 111, 155),
    'Sprint3': (257, 88, 295, 114, 158),
    'Sprint4': (199, 84, 236, 112, 161),
    'ProwlFront1': (139, 98, 151, 141, 188),
    'ProwlFront2': (146, 101, 162, 141, 189),
    'ProwlFront3': (158, 100, 171, 144, 187),
    'ProwlFront4': (139, 99, 150, 143, 188),
    'ProwlNear1': (249, 99, 297, 136, 184),
    'ProwlNear2': (186, 100, 231, 138, 185),
    'ProwlNear3': (271, 104, 312, 143, 193),
    'ProwlNear4': (202, 100, 248, 139, 190),
    'ProwlFar1': (231, 94, None, 112, 172),
    'ProwlFar2': (179, 97, None, 115, 173),
    'ProwlFar3': (192, 97, None, 111, 164),
    'ProwlFar4': (167, 97, None, 110, 169),
    'ProwlBack1': (129, 97, None, 129, 171),
    'ProwlBack2': (129, 100, None, 129, 176),
    'ProwlBack3': (121, 97, None, 115, 174),
    'ProwlBack4': (127, 97, None, 120, 171),
    'LowFront': (110, 102, 122, 141, 188),
    'LowNear': (170, 99, 202, 141, 188),
    'LowSide': (170, 97, 219, 141, 188),
    'LowFar': (147, 95, None, 137, 186),
    'LowBack': (114, 103, None, 137, 186),
    'Near1': (125, 65, 144, 91, 126),
    'Near2': (81, 64, 99, 91, 126),
    'Near3': (148, 63, 166, 90, 124),
    'Near4': (70, 65, 88, 91, 126),
    'Far1': (140, 67, None, 95, 137),
    'Far2': (79, 65, None, 96, 135),
    'Far3': (145, 63, None, 94, 131),
    'Far4': (71, 66, None, 97, 136),
    'PistolNear': (74, 61, 92, 92, 126),
    'PistolSide': (64, 59, 92, 92, 126),
    'PistolFar': (65, 58, 103, 93, 125),
    'PistolBack': (69, 63, None, 95, 130),
    'RifleNear': (75, 61, 91, 92, 126),
    'RifleSide': (64, 58, 92, 91, 126),
    'RifleFar': (65, 58, 103, 92, 125),
    'RifleBack': (71, 64, None, 94, 130),
    'Ready': (108, 66, 110, 88, 122),
    'BraceFront': (106, 70, 95, 89, 131),
    'BraceNear': (148, 68, 95, 92, 131),
    'BraceSide': (111, 69, 94, 93, 131),
    'BraceFar': (124, 70, 96, 89, 131),
    'BraceBack': (105, 69, 97, 90, 133),
    'BraceRifleFront': (102, 70, 98, 93, 129),
    'BraceRifleNear': (139, 68, 94, 91, 132),
    'BraceRifleSide': (131, 68, 93, 93, 132),
    'BraceRifleFar': (128, 70, 98, 90, 130),
    'BraceRifleBack': (102, 69, 99, 91, 133),
    'ReloadFront': (95, 65, 95, 93, 128),
    'ReloadSide': (65, 63, 93, 93, 127),
    'ReloadFar': (88, 63, 118, 94, 129),
    'ReloadBack': (92, 65, None, 87, 126),
    'ReloadRifleFront': (92, 66, 92, 95, 129),
    'ReloadRifleSide': (68, 63, 97, 96, 129),
    'ReloadRifleFar': (85, 64, 118, 96, 128),
    'ReloadRifleBack': (94, 65, None, 85, 129),
    'AimFront': (93, 66, 95, 93, 123),
    'AimSide': (64, 61, 97, 96, 129),
    'AimFar': (85, 62, 123, 98, 128),
    'AimBack': (93, 65, None, 87, 126),
    'AimRifleFront': (94, 66, 96, 91, 125),
    'AimRifleSide': (65, 62, 96, 96, 126),
    'AimRifleFar': (87, 62, 121, 96, 127),
    'AimRifleBack': (94, 65, None, 88, 129),
    'Aim': (96, 67, 117, 91, 122),
    'LeanIn': (128, 92, 130, 144, 183),
    'TakeHold': (132, 90, 136, 140, 185),
    'LiftUp': (108, 75, 112, 114, 151),
    'ReleaseGrip': (89, 65, 92, 98, 128),
    'AskForHelp': (159, 101, 165, 154, 203),
    'CatchHold': (132, 87, 136, 132, 176),
    'RiseUp': (112, 74, 116, 113, 151),
    'GetBalance': (86, 64, 88, 96, 127),
    'HoldOn': (161, 89, 163, 144, 188),
    'RiseToKnee': (113, 74, 115, 120, 158),
    'StepThrough': (103, 65, 105, 104, 138),
    'BraceFoot': (141, 83, 141, 143, 184),
    'ShiftWeight': (128, 74, 131, 121, 159),
    'PushAhead': (113, 66, 115, 109, 144),
    'AcceptSmall': (79, 62, 79, 93, 121),
    'WeighSmall': (77, 62, 74, 97, 126),
    'InspectSmall': (77, 62, 72, 100, 128),
    'ApproveSmall': (75, 62, 89, 89, 117),
    'OfferBoth': (79, 62, 79, 94, 122),
    'HeavyLoad': (77, 62, 78, 90, 118),
    'CountLoad': (73, 62, 75, 95, 124),
    'BigThanks': (72, 62, 72, 93, 122),
    'LevelStock': (79, 62, 79, 94, 122),
    'TiltStock': (72, 62, 81, 95, 123),
    'SightStock': (72, 62, 61, 97, 125),
    'TeaseStock': (68, 62, 85, 88, 117),
    'SortSmall': (80, 62, 80, 95, 123),
    'PickSmall': (77, 62, 77, 97, 126),
    'TasteSmall': (75, 62, 74, 94, 122),
    'SipSmall': (77, 62, 77, 93, 122),
    'PourReady': (79, 62, 80, 95, 123),
    'PourTilt': (76, 62, 79, 94, 122),
    'PourWatch': (76, 62, 78, 94, 122),
    'PourCheck': (73, 62, 75, 93, 122),
    'SpotFind': (201, 108, 233, 164, 207),
    'ReachFind': (213, 108, 243, 177, 221),
    'GripFind': (212, 108, 241, 188, 232),
    'CheckFind': (183, 108, 215, 159, 203),
    'SpotShelf': (71, 59, 101, 88, 120),
    'ReachShelf': (104, 59, 137, 97, 129),
    'HighShelf': (86, 59, 121, 90, 122),
    'CheckShelf': (70, 59, 95, 96, 128),
    'ListenClose': (75, 62, 81, 91, 119),
    'Troubled': (80, 62, 83, 94, 122),
    'CrossArms': (79, 62, 80, 94, 122),
    'EaseUp': (76, 62, 76, 92, 120),
    'RailLean1': (78, 59, 108, 88, 118),
    'RailLean2': (72, 60, 98, 92, 122),
    'RailLean3': (73, 60, 102, 95, 126),
    'RailLean4': (74, 61, 104, 95, 126),
    'RailListen': (69, 61, 99, 92, 124),
    'RailDraw': (68, 61, 95, 101, 132),
    'RailExhale': (68, 61, 98, 95, 127),
    'RailWarn': (70, 61, 99, 95, 126),
    'RailChat': (69, 61, 99, 92, 123),
    'RailGrin': (68, 61, 95, 97, 129),
    'RailLaugh': (68, 61, 98, 93, 125),
    'RailAlarm': (70, 61, 99, 93, 125),
    'RailLift': (69, 61, 99, 99, 131),
    'RailLight': (68, 61, 95, 103, 135),
    'RailKindle': (68, 61, 98, 99, 131),
    'RailRest': (70, 61, 99, 103, 134),
    'Care': (128, 90, 135, 120, 162),
    'Walk1': (133, 64, 165, 104, 139),
    'Walk2': (80, 62, 111, 102, 136),
    'Walk3': (143, 64, 174, 103, 140),
    'Walk4': (66, 63, 97, 102, 137),
    'Front1': (78, 68, 79, 88, 122),
    'Front2': (100, 68, 100, 88, 122),
    'Front3': (95, 67, 96, 88, 122),
    'Front4': (83, 68, 85, 88, 122),
    'Away1': (85, 68, None, 89, 127),
    'Away2': (75, 66, None, 89, 126),
    'Away3': (73, 67, None, 89, 129),
    'Away4': (80, 67, None, 89, 129),
    'Sneak1': (280, 92, 326, 130, 173),
    'Sneak2': (207, 90, 251, 129, 175),
    'Sneak3': (289, 93, 334, 132, 178),
    'Sneak4': (200, 92, 244, 129, 174),
    'Crouch': (189, 108, 220, 151, 201),
    'Kneel': (143, 102, 180, 139, 190),
    'Reload': (77, 70, 99, 103, 132),
    'Push': (203, 76, 234, 103, 137),
    'Scavenge': (236, 110, 262, 166, 204),
    'Drink': (98, 92, 112, 97, 143),
    'WatchRifle': (76, 64, 94, 94, 128),
    'AimRifle': (77, 67, 106, 98, 125),
    'KneelRifle': (162, 87, 201, 121, 164),
    'ReloadRifle': (82, 69, 100, 103, 132),
    'Give': (76, 68, 81, 91, 128),
    'Blink': (85, 70, 86, 93, 131),
    'Speak': (86, 70, 86, 93, 131),
    'Alarm': (93, 73, 96, 101, 138),
    'Spring': (193, 72, 232, 95, 135),
    'Land': (151, 80, 182, 122, 163),
    'CheckPills': (94, 71, 84, 103, 138),
    'Dispense': (92, 71, 83, 103, 138),
    'Dose': (90, 71, 81, 103, 138),
    'Wrap1': (80, 65, 92, 99, 130),
    'Wrap2': (76, 66, 87, 99, 130),
    'Wrap3': (74, 66, 85, 99, 130),
    'AidKit1': (74, 66, 84, 99, 130),
    'AidKit2': (74, 67, 86, 99, 130),
    'AidKit3': (73, 67, 85, 99, 130),
    'PrepareAid': (87, 73, 97, 99, 135),
    'OfferAid': (120, 85, 131, 117, 152),
    'Bind': (131, 88, 145, 124, 160),
    'KneelRoll': (127, 93, 147, 123, 164),
}


def register_front_poses():
    pupils = {}
    for entry in (ROOT / 'Paper/MilaPupils.txt').read_text().splitlines():
        name, *coords = entry.split()
        pupils[name] = tuple(map(float, coords))

    for entry in (ROOT / 'Frames/Atlas.txt').read_text().splitlines():
        page, name, _, _, _, h, _, *offset = entry.split()
        if not page.startswith(('Pass', 'Meal')) or page == 'Passage':
            continue
        scale = 500 / int(h)
        axis = int(offset[0])
        x1, y1, x2, y2 = pupils.get(name, (axis-22, 163, axis+22, 163))
        face = (x1 + x2) * .5
        if x1 == x2:
            face = x1 + (22 if x1 < axis else -22)
        height = (y1 + y2) * .5
        centre = .66 * axis + .34 * face
        PORTRAITS[name] = tuple(round(v * scale) for v in (centre, 109, face, height, height+49))


register_front_poses()


class Form:
    def __init__(self, data, pivot):
        h,w = data.shape[:2]
        self.dx, self.dy = 1000*w/h/(COLS-1), 1000/(ROWS-1)
        self.origin = pivot * 1000/h
        self.x = (np.linspace(0, w, COLS)[None,:] - pivot) * 1000/h
        self.y = np.linspace(0, 1000, ROWS)[:,None]
        rows = np.linspace(0, h-1, ROWS).round().astype(int)
        cols = np.linspace(0, w-1, COLS).round().astype(int)
        r,g,b,a = data[rows][:,cols].astype(float).transpose(2,0,1)
        self.solid = a > 168
        self.skin = self.solid & (r > 181) & (g > 99) & (r - b > 32)
        self.thread = self.solid & (r+g+b > 103)
        self.hull = distance(self.solid, self.dy, self.dx, 114)

    def oval(self, across, height, rx, ry):
        return cap(((self.x - across) / rx)**2 + ((self.y - height)/ry)**2)

    def strip(self, rings):
        y, x, radius, depth = np.array(rings).T
        axis = np.interp(self.y, y, x)
        width = np.interp(self.y, y, radius)
        height = np.interp(self.y, y, depth)
        return cap(((self.x-axis)/width)**2) * height

    def chest(self, index):
        neck, top, waist, hip, width, side = TORSO[index]
        body = self.strip([(190,neck,35,0),(228,neck,33,48),(250,neck,44,46),
                           (277,top,91*width,58),(336,top+side,101*width,77),
                           (393,waist,90*width,67),(439,waist,89*width,60),
                           (499,hip,113*width,72),(526,hip,115*width,67),
                           (560,hip,109*width,53),(605,hip,93*width,0)])
        body += 6 * self.oval(top,318,77,59)
        body += 3 * self.oval(hip,462,92,18)
        return body

    def forearm(self, shoulder_x, elbow, palm, tips, height):
        return self.strip([(249,shoulder_x,21,0),(278,shoulder_x,33,height*.8),
                           (324,shoulder_x,38,height),(364,elbow,35,height),
                           (379,elbow,34,height*.97),(390,elbow,26,height*.87),
                           (403,elbow,25,height*.86),(456,(elbow+palm)/2,26,height*.88),
                           (511,palm,19,height*.78),(543,tips,26,height*.86),
                           (580,tips,22,height*.7),(615,tips+3,17,0)])

    def leg(self, thigh, knee, calf, ankle, toe, height):
        return self.strip([(416,thigh,39,0),(483,thigh,53,height*.92),
                           (551,thigh,56,height),(594,thigh,54,height*.93),
                           (680,knee,40,height*.77),(701,knee,38,height*.85),
                           (733,(calf+knee)/2,40,height*.75),(766,calf,42,height*.76),
                           (802,calf,38,height*.71),(859,ankle,27,height*.49),
                           (902,ankle,30,height*.54),(922,ankle,40,height*.71),
                           (953,toe,46,height*1.08),(978,toe,50,height*1.08),(1003,toe,45,17)])

    def head(self, index):
        centre, brow, face, nose, first, last = HEAD[index]
        skull = self.oval(centre, brow-14, 146, 121) * 106
        if face is not None:
            skull += self.oval(face, brow+15, 70, 65) * 11
            skull += self.oval(nose, brow+22, 15, 15) * 1.75
        for ear in (first,last):
            if ear is None:
                continue
            x, y = ear
            skull += self.oval(x, y, 44, 56) * 18
        return skull

    def rest(self, name):
        index = ANGLED[name]
        shape = self.chest(index)
        for leg in LEGS[index]:
            shape = shoulder(shape,self.leg(*leg),14)
        arms = ARMS[index]
        if name == 'Smile':
            arms = [(-91,-128,-59,-34,73), (84,96,129,144,51)]
        if name == 'Hi':
            arms = [arms[1]]
        for arm in arms:
            if name == 'Smile' and arm[0] < 0:
                reach = self.strip([(249,-89,38,0),(301,-99,44,49),(358,-132,34,58),
                                    (381,-123,38,68),(415,-74,49,82),(429,-49,48,84),
                                    (456,-36,38,0)])
                shape = shoulder(shape,reach,11)
            else:
                shape = shoulder(shape,self.forearm(*arm),11)
        x,y,r,z = TAIL[index]
        tail = self.oval(x,y,r,51)*z
        shape = shoulder(shape,tail,11)
        return shoulder(shape,self.head(index),16)

    def get_skull(self, name):
        if name in ('Down','Sleep','Camp','Tuck','Unroll'):
            return np.zeros_like(self.hull)
        width = smooth(self.solid.sum(1).astype(float),0,3)
        peak = int(np.argmax(width[19:45])) + 19
        neck = min(peak+9,62)
        end = min(peak+30,78)
        bottom = neck + int(np.argmin(width[neck:end]))
        centre = np.nonzero(self.solid[peak-9:peak+4])[1]
        if len(centre) == 0:
            return np.zeros_like(self.hull)
        x = self.x[0,round(float(np.median(centre)))]
        y = (bottom * .593) * self.dy
        radius = np.clip(width[peak]*.563*self.dx, 89, 231)
        return self.oval(x,y,radius,bottom*self.dy*.504) * min(139, radius*.77)

    def fit_head(self, name, height, silhouette, inner):
        cx, radius, face, eyes, chin = PORTRAITS[name]
        r = 2 * radius
        axis = 2 * cx - self.origin
        brow = 2 * eyes
        base = 2 * chin
        z = min(r * .754, 138)
        centre = brow - .266*r
        top = self.oval(axis, centre, 1.18*r, r*1.065) * z
        top += inner*.11
        if face is not None:
            # Give the eyes, cheeks and jaw one curved surface. In low poses
            # these pixels occupy the same vertical band as the forearms do
            # in an upright pose, so they cannot inherit arm thickness.
            plane = 2*face - self.origin
            dx = (self.x - plane) / r
            dy = (self.y - (brow + .104*r)) / r
            dist = dx*dx*.87 + dy*dy
            smooth_face = z*(.988 - .55*dist)
            mask = np.clip((.586 - dist)/.359, 0, 1)
            mask = mask*mask*(3 - 2*mask)
            top += mask*(smooth_face-top)
        top = np.maximum(top, .67*silhouette)
        band = np.clip((base + 13 - self.y) / 31, 0, 1)
        horizontal = np.clip((1.17*r - np.abs(self.x-axis)) / (.25*r), 0, 1)
        amount = band*band*(3-2*band)*horizontal
        return height + amount * (top-height)

    def smooth(self, value, reach):
        return smooth(smooth(value,0,max(1,round((reach/self.dy)**2))),
                      1,max(1,round((reach/self.dx)**2)))

    def parcel(self, name):
        if name.startswith(('PassBundle','PassFood','PassHot','PassFull','PassTools','PassMedical','PassAmmo')):
            return self.strip([(288,0,66,0), (331,0,95,115), (379,0,111,148),
                               (435,0,114,151), (478,0,106,135), (519,0,94,0)])
        if name.startswith('PassBedroll'):
            return self.strip([(263,0,83,0), (324,0,115,126), (383,0,130,141),
                               (420,0,129,129), (467,0,98,0)])
        if name.startswith('PassMedkit'):
            return self.strip([(321,0,69,0), (388,0,111,126), (440,0,112,144),
                               (479,0,97,128), (517,0,85,0)])
        if name.startswith(('PassCarbine','PassPump')):
            return self.strip([(298,0,141,0), (366,0,159,119), (416,0,164,132),
                               (445,0,147,111), (496,0,120,0)])
        if name == 'PassPistol3':
            return 151 * self.oval(-29, 348, 71, 103)
        if name == 'PassLamp3':
            return 139 * self.oval(-68, 282, 64, 82)
        if name.startswith(('Broth','Sweet','Milk','Stew')) or name in ('Uncap','Raise','Swallow','WaterFinish'):
            if name in ('BrothSip','SweetSip','MilkTaste','StewEat','Swallow'):
                return 129 * self.oval(-21, 264, 87, 107)
            return 134 * self.oval(-31, 371, 85, 110)
        return None

    def measure(self, name):
        gap = self.smooth(self.hull, 9)
        silhouette = np.minimum(110, 110*(1-np.exp(-gap/48)))
        warm = self.smooth(distance(self.skin, self.dy, self.dx, 54), 6)
        inner = self.smooth(distance(self.thread, self.dy, self.dx, 31), 6)
        garment = self.smooth(self.skin.astype(float), 10)
        boundary = self.smooth(self.solid.astype(float), 13)
        if name in ANGLED:
            pattern = self.rest(name)
            grasp = np.clip((self.y-242)/64,0,1)*np.clip((568-self.y)/71,0,1)
            if name == 'Hi':
                pattern = np.maximum(pattern,grasp*garment*93)
            height = .84 * pattern + .16 * silhouette
            height = np.maximum(height,silhouette*.88)
            height += (.18*inner + .156*warm) * np.clip((self.y-180)/110,0,1)
            height += np.clip((281-self.y)/76,0,1)*(.315*inner - 1.5*garment)
        else:
            skull = self.get_skull(name)
            height = .85*silhouette + .33*inner
            height = shoulder(height,skull,14)
            arm = warm * np.clip((self.y-240)/92,0,1)*np.clip((748-self.y)/195,0,1)
            height += np.minimum(25,arm*1.12)
            height += inner*.16
            height -= np.clip((290-self.y)/140,0,1)*garment*2
            if name in PORTRAITS:
                height = self.fit_head(name, height, silhouette, inner)
            front = self.parcel(name)
            if front is not None:
                height = shoulder(height, front + .17*inner, 12)
        height *= .62 + .38 * np.clip((boundary-.23)/.758, 0,1)
        height = limit_span(height, 1, self.dx * 1.37)
        height = limit_span(height, 0, self.dy * 1.48)
        height = self.smooth(height, 5)
        assert np.isfinite(height).all() and height.max() < 175
        return np.rint(height[::-1] * 65535 / 200).astype('<u2')


def write_forms(pages_to_read=MILA_SHEETS, constructor=Form, output=OUTPUT, across=ACROSS):
    keys, control = [], []
    for name,data,pivot in drawings(pages_to_read):
        form = constructor(data,pivot)
        keys.append(name)
        control.append(form.measure(name))
    control.extend(np.zeros_like(control[0]) for _ in range(-len(keys) % across))
    forms = np.stack(control).reshape(-1,across,ROWS,COLS)
    with output.open('wb') as bank:
        bank.write(struct.pack('<4s4H',b'FRM1',COLS,ROWS,across,len(keys)))
        for key in keys:
            bank.write(struct.pack('B',len(key)) + key.encode('ascii'))
        bank.write(forms.transpose(0,2,1,3).tobytes())
    print(f'{len(keys)} body surfaces, {forms.size} control vertices, {forms.nbytes} bytes')


if __name__ == '__main__':
    write_forms()
