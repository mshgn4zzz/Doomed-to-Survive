"""Cross sections for Mila's artwork, in millimetres per metre of body height.

Run with Python, numpy and Pillow. Reads outlines and measures material boundaries
on the source drawings. Only the depths of the control mesh are exported.
"""
import struct
import numpy as np
from PIL import Image
from TurnSurfaces import ROOT, STILL, smooth, limit_span

COLS, ROWS, ACROSS = 81, 185, 15
PAGES = set('Mila MilaTurn MilaLow MilaStride MilaPass MilaGuard Talk Armed Step Stride DashInk Cover '
            'Partner Reflex Rations Remedies FirstAid Passage Balustrade'.split())
OUTPUT = ROOT / 'Paper/MilaForms.bytes'


def drawings(pages_to_read=PAGES):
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
ANGLED.update({'Smile':0, 'Hi':0, 'Light':0, 'Draw':0, 'Exhale':0})


class Form:
    def __init__(self, data, pivot):
        h,w = data.shape[:2]
        self.dx, self.dy = 1000*w/h/(COLS-1), 1000/(ROWS-1)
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
        if name in ('Hi','Draw'):
            arms = [arms[1]]
        if name != 'Light':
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

    def smooth(self, value, reach):
        return smooth(smooth(value,0,max(1,round((reach/self.dy)**2))),
                      1,max(1,round((reach/self.dx)**2)))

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
            holding = name in ('Hi','Light','Draw','Exhale')
            if holding:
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
        height *= .62 + .38 * np.clip((boundary-.23)/.758, 0,1)
        height = limit_span(height, 1, self.dx * 1.37)
        height = limit_span(height, 0, self.dy * 1.48)
        height = self.smooth(height, 5)
        assert np.isfinite(height).all() and height.max() < 175
        return np.rint(height[::-1] * 65535 / 200).astype('<u2')


def write_forms(pages_to_read=PAGES, constructor=Form, output=OUTPUT, across=ACROSS):
    keys, control = [], []
    for name,data,pivot in drawings(pages_to_read):
        form = constructor(data,pivot)
        keys.append(name)
        control.append(form.measure(name))
    forms = np.stack(control).reshape(-1,across,ROWS,COLS)
    with output.open('wb') as bank:
        bank.write(struct.pack('<4s4H',b'FRM1',COLS,ROWS,across,len(keys)))
        for key in keys:
            bank.write(struct.pack('B',len(key)) + key.encode('ascii'))
        bank.write(forms.transpose(0,2,1,3).tobytes())
    print(f'{len(keys)} body surfaces, {forms.size} control vertices, {forms.nbytes} bytes')


if __name__ == '__main__':
    write_forms()
