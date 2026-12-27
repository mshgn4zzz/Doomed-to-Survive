"""Mila's sleeves and working grips. Local axes match the authored gun parts.
Run blender -b --factory-startup --python-exit-code 1 --python Tools/PartnerModels.py
"""
from pathlib import Path
import math
import sys
import bpy
from mathutils import Vector

if not bpy.app.background:
    raise RuntimeError("Run as a Blender background job")

here = Path(__file__).resolve().parent
sys.path.insert(0, str(here))
from OpeningModels import skin, palm, sculpt, creases
import Forge as forge
from Forge import part, surface, link, oval

forge.target = here.parent / "Assets/Content/Resources/Paper/Partner.bytes"
forge.palette.update({
    "hand": ("ffb791", .064), "inside": ("e69379", .072), "nail": ("ffd3b3", .155),
    "shadow": ("b96959", .085), "crease": ("bc7764", .047), "cuff": ("242229", .08),
    "roll": ("39353b", .086), "shirt": ("39343b", .089), "trim": ("fcdfc6", .13),
    "stitch": ("1b171e", .052), "hem": ("454149", .06)
})


def ring(z0,z1,a,b,tone,skew=0.0,phase=0.0):
    # The upper and lower surfaces of each fold follow the same cross section.
    vertices=[]
    faces=[]
    sides=32
    for z,radius in ((z0,a),(z1,b)):
        for j in range(sides):
            ang=math.tau*j/sides
            r=radius * (1+.028*math.sin(5*ang+phase)+.014*math.cos(3*ang+phase))
            vertices.append((r*math.cos(ang)*.001,(z+math.sin(ang)*skew)*.001,r*math.sin(ang)*.001))
    for j in range(sides):
        right=(j+1)%sides
        faces.append((j,j+sides,right+sides,right))
    faces.extend((list(range(sides)),list(reversed(range(sides,2*sides)))))
    surface(vertices,faces,tone)


def limb():
    part("MilaUpper")
    skin([(0,-36,0,9),(0,-16,0,38),(0,0,0,47),(0,53,-3,49),
          (0,167,2,43),(0,245,0,37),(0,298,-1,35),(0,321,0,28),(0,332,0,9)],
         flatten=.98, sides=24)
    # A turn-up and two cream stripes continue the lines in the hand drawings.
    skin([(0,-59,0,8),(0,-48,0,36),(0,-24,0,53),(0,2,0,63),
          (0,59,0,62),(0,104,0,59),(0,144,0,56),(0,161,0,51)],'shirt',sides=28)
    for z0,z1,r,r2,dye in ((97,111,59,62,'roll'),(111,114,62,62,'stitch'),
        (114,125,62,62.5,'trim'),(125,134,62.5,63,'shirt'),(134,144,63,64,'trim'),
        (144,156,64,65,'cuff'),(156,159,65,66,'hem'),(159,164,66,65,'stitch'),
        (164,165,65,43,'cuff')):
        ring(z0,z1,r,r2,dye,3.8,.4)
    for j in range(4):
        theta=.68+1.6*j
        x=60*math.cos(theta)
        z=60*math.sin(theta)
        skin([(x*.92,8,z*.91,1),(x,43,z,2.2),(x*.95-4,75,z*.98,3.6),
              (x,111,z,.4)],'roll',sides=8)
    part("MilaForearm")
    skin([(0,-31,0,9),(0,-20,0,28),(0,1,1,35),(0,36,3,38),(0,68,4,36),
          (0,139,3,31),(0,208,0,26),(0,248,0,25),(0,270,0,27),(0,287,0,19),
          (0,294,0,6)],flatten=.94,sides=23)


def trigger():
    part("MilaTrigger")
    # Wrist centre under the stock, palm folds around the grip, index off the other fingers.
    palm((36,-111,-33,14),(39,-87,-26,36),(41,-44,-14,44),(40,-4,-10,46),
         (38,17,-8,24),axis=(0,0,1))
    skin([(39,-107,-33,24),(36,-80,-19,34),(24,-51,9,27),(9,-39,19,21),(-16,-32,23,17),
          (-34,-15,25,14),(-37,14,24,12),(-35,25,25,6)])
    skin([(45,-28,13,16),(42,3,19,16),(32,34,25,13),(17,56,30,11),
          (3,55,26,10),(-1,46,24,8),(-1,43,23,5)])
    for i in range(3):
        z=2-i*21
        y=23-i*4
        skin([(43,-18,z-4,17),(39,y-14,z,15),(24,y+4,z+1,13),(-8,y+7,z+1,11),
              (-26,y+1,z,10),(-34,y-12,z+3,9),(-34,y-19,z+3,6)],axis=(0,0,1))
        oval((-.042,(y-12)*.001,(z+2)*.001),(.0018,.008,.006),'nail',(5,2,-13))
    sculpt()
    oval((-.047,.013,.024),(.0018,.009,.006),'nail',(3,3,0))
    creases([((57,-32,-20),(55,-15,-19)),((46,-64,10),(56,-46,6))])


def brace():
    part("MilaSupport")
    palm((-31,-108,-69,20),(-37,-73,-59,37),(-30,-31,-54,45),(-20,21,-45,42),
         (-12,44,-39,24),axis=(0,0,1))
    skin([(-32,-76,-57,29),(-48,-34,-43,26),(-55,4,-10,18),(-55,43,12,15),
          (-47,73,18,11),(-45,81,18,6)])
    for i in range(4):
        y=38-i*23
        depth=3-4*i
        skin([(-34,y,-41,18),(-5,y+5,-45,16),(21,y+8,-35,14),
              (40,y+6,-21,13),(47,y+4,depth,11),(45,y+1,depth+13,9),(42,y,depth+19,5)],
             axis=(0,1,0))
        oval((.055,(y+2)*.001,(depth+6)*.001),(.0018,.006,.008),'nail',(6,-6,-2))
    sculpt()
    oval((-.056,.072,.020),(.002,.009,.007),'nail',(7,0,-13))


def steady():
    part("MilaBrace")
    palm((-55,-108,-45,17),(-53,-76,-32,33),(-47,-31,-24,42),(-34,4,-16,43),
         (-28,26,-11,28),axis=(0,0,1))
    skin([(-54,-75,-35,29),(-57,-37,-16,21),(-60,-8,12,16),(-56,18,27,13),
          (-45,47,28,12),(-44,57,29,6)])
    for i in range(4):
        z=4-i*20
        y=26-4*i
        skin([(-53,-10,z-3,16),(-44,y,z,13),(-28,y+15,z+1,12),(-4,y+19,z+3,11),
              (16,y+18,z+5,10),(31,y+11,z+6,10),(37,y,z+6,6)])
        oval((.030,(y+15)*.001,(z+7)*.001),(.007,.005,.006),'nail',(0,-8,-43))
    sculpt()
    oval((-.056,.043,.028),(.002,.009,.006),'nail',(7,0,-21))


def load():
    part("MilaMagazine")
    palm((-65,-64,-77,14),(-63,-50,-65,34),(-55,-26,-35,40),(-37,9,-24,39),
         (-29,23,-14,24),axis=(0,0,1))
    skin([(-62,-60,-67,25),(-52,-53,-22,19),(-44,-54,9,15),
          (-23,-51,21,13),(-10,-49,29,11),(-4,-49,31,6)])
    for i in range(4):
        z=6-i*20
        y=39-abs(i-1)*5
        skin([(-46,-14,z,16),(-42,y-23,z,16),(-29,y+2,z+2,12),(-7,y+11,z+3,11),
              (11,y+9,z+8,10),(26,y-3,z+11,8),(27,y-9,z+13,4)])
        oval((.023,(y+3)*.001,(z+11)*.001),(.005,.007,.006),'nail',(6,4,-16))
    sculpt()
    oval((-.014,-.059,.028),(.008,.002,.006),'nail',(2,-17,0))


if __name__ == "__main__":
    limb()
    trigger()
    steady()
    brace()
    load()
    forge.export()
