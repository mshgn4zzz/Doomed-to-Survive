"""Anatomical profiles in millimetres at unit height for the two residents.

The ribcage is behind the mouth. The hand with the rope must come towards
the player at contact. Neither helper writes to the original sprite sheets.
"""
import numpy as np
from ReliefForms import Form, ROOT, ROWS, COLS, write_forms, shoulder, distance
from TurnSurfaces import limit_span
from ShadowVolumes import axes, limit, outlines, section, surface, write_bank

PAGES = set("Hook Heave Howl Lumber Sway Broken ThroatFall Charge".split())
VOCAL = set("Announcer Tune Shout DriftA DriftB DriftC Stunned Fold Lost".split())
FALLEN = set("Fallen Knees Lost Fold".split())
# Fist, knuckles and raised forearm. X measured from the artwork's pivot, Y from top.
HAND = {
    'Porter':(199,835,106,164,101), 'Wind':(264,149,127,116,123),
    'Swing':(73,442,267,241,172), 'Drag':(316,778,147,149,151),
    'Brace':(276,783,127,188,119),'Ram':(187,545,158,218,162),
    'MarchA':(208,739,110,162,100),'MarchB':(159,837,118,180,118),
    'MarchC':(240,672,123,164,105), 'RushA':(194,627,161,201,146),
    'RushB':(234,524,148,190,152),'RushC':(197,594,148,192,159)
}
# Skull, upper sternum, larynx and upper lip of the open throat.
CORE = {
    'Announcer':(-82,78,-18,227,29,60), 'Tune':(0,68,0,208,37,106),
    'Shout':(-15,56,-1,205,49,133), 'DriftA':(-95,76,-26,213,27,84),
    'DriftB':(-2,81,3,226,33,90), 'DriftC':(-113,90,-32,211,37,84),
    'Stunned':(-82,70,-24,196,33,94)
}


class ThreatForm(Form):
    def __init__(self, data, pivot):
        super().__init__(data,pivot)
        h,w = data.shape[:2]
        rows = np.linspace(0, h-1, ROWS).round().astype(int)
        cols = np.linspace(0, w-1, COLS).round().astype(int)
        r,g,b,a = data[rows][:,cols].astype(float).transpose(2,0,1)
        self.bridges = self.solid & (r > 79) & (r-b > 13)
        self.rim = self.solid & (g > 122) & (r > 140)
        self.rent = self.solid & (r > 52) & (r > 2.67*g) & (g < 59)

    def jaw(self, name):
        x,y,c,d,rx,ry = CORE[name]
        brow = self.oval(x,y,59,71) * 84
        throat = self.oval(c,d,rx+31,ry+53) * 91
        recess = self.oval(c,d,rx,ry) * 57
        nodule = self.oval(c,d+ry*.28,rx*.61,ry*.242)*38
        neck = self.strip([(49,x,12,0),(126,x*.6,62,55),(241,c,87,68),
                           (328,0,62,56),(404,4,43,47),(654,14,92,55),
                           (780,17,85,31),(875,22,44,0)])
        body = shoulder(shoulder(neck,throat,14),brow,11)
        return body - recess + nodule

    def bulk(self, name):
        face = 145
        if name == 'Wind':
            face = 198
        if name in ('Brace','MarchB'):
            face = 236
        torso = self.strip([(8,0,130,0),(85,0,155,66),(246,0,198,92),
                            (421,10,109,91),(591,13,153,75),(850,15,51,0)])
        head = self.oval(-3,face-33,79,99)*122
        shoulder_line = self.oval(-12, face+59,214,106)*102
        body = shoulder(shoulder(torso,shoulder_line,21),head,22)
        chest = self.oval(11,face+109,68,94)*48
        if name == 'Reel':
            return self.oval(85,221,186,146)*116
        body -= chest
        if name in HAND:
            x,y,w,h,z = HAND[name]
            body = shoulder(body,self.oval(x,y,w,h)*z,23)
        return body

    def measure(self, name):
        hull = self.smooth(self.hull,7.3)
        opening = self.smooth(self.rent.astype(float),9)
        texture = self.smooth(distance(self.bridges, self.dy, self.dx, 37), 6.2)
        band = self.smooth(distance(self.rim,self.dy,self.dx,21),5.65)
        boundary = self.smooth(self.solid.astype(float), 9)
        radius = np.minimum(127, 145*(1-np.exp(-hull/73)))
        if name in FALLEN:
            height = radius + .648*texture + .36*band
        else:
            body = self.jaw(name) if name in CORE else self.bulk(name)
            width = 47 if name in VOCAL else 72
            base = radius*.91
            blend = np.minimum(1, hull / width)
            height = base + (body-base) * blend
            height = np.maximum(radius*.68,height)
            height += (.382*texture + .49*band - 13*opening)
        height = np.minimum(height, 173) * np.clip(.46 + .74*boundary,0,1)
        height = limit_span(height, 1, self.dx * 1.36)
        height = limit_span(height, 0, self.dy * 1.445)
        height = self.smooth(height, 5)
        assert np.isfinite(height).all() and height.max() < 175
        return np.rint(height[::-1] * 65535 / 200).astype('<u2')


def shadows():
    shapes = outlines(PAGES)
    for name in sorted(shapes):
        samples = 113
        a,pivot = shapes[name]
        w = max(pivot, a.shape[1] - pivot) / a.shape[0]
        x, y, z = axes(w, .34, samples)
        profile = section(shapes[name],x,y,samples)[:,:,None]
        factor = .14 if name in VOCAL else .197
        radius = np.sqrt(np.maximum(0,profile)*factor) + .008
        radius = np.minimum(radius,.184)
        depth = 0.
        if name in HAND:
            px,py,rx,ry,rz = HAND[name]
            q = ((x[:,None]*1000-px)/rx)**2 + (((1-y[None,:])*1000-py)/ry)**2
            toward = np.exp(-.92*q)[:,:,None]
            depth = toward * (rz / 1000)
        if name == 'Shout':
            depth = np.clip((y[None,:,None] - .36)*.17,0,.104)
        field = limit(profile,radius-np.abs(z[None,None,:]+depth),.021)
        yield name, surface(field,samples,.43)


if __name__ == '__main__':
    write_forms(PAGES,ThreatForm,ROOT/'Paper/ThreatForms.bytes',6)
    write_bank(shadows,ROOT/'Paper/ThreatShadows.bytes')
