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
from Forge import part, surface, link, oval, box
from ProvisionModels import type_on, lathe

forge.target = here.parent / "Assets/Content/Resources/Paper/Partner.bytes"
forge.palette.update({
    "hand": ("ffb791", .064), "inside": ("e69379", .072), "nail": ("ffd3b3", .155),
    "shadow": ("b96959", .085), "crease": ("bc7764", .047), "cuff": ("242229", .08),
    "roll": ("39353b", .086), "shirt": ("39343b", .089), "trim": ("fcdfc6", .13),
    "stitch": ("1b171e", .052), "hem": ("454149", .06),
    "board":("ae8c5a",.09), "newedge":("ceb789",.075), "bluepack":("273744",.119),
    "news":("ded0b0",.095), "lot":("39352d",.137), "greenpack":("3b5439",.088),
    "redpack":("802f2e",.14),"brasscap":("b58b48",.42),"neck":("835d31",.37)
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


def palm_up():
    part("MilaOpen")
    palm((0,-20,-2,8),(2,0,0,28),(3,39,-1,42),(-1,74,1,39),(-7,91,3,17),axis=(1,0,0))
    skin([(9,7,3,17),(25,32,8,19),(37,48,15,16),(52,59,25,12),(58,73,36,9),
          (59,81,39,6),(58,84,38,3)],axis=(0,0,1))
    for j in range(4):
        x=26-19*j
        dx=(1.5-j)*6
        length=(83,92,87,68)[j]
        curl=14+j*3
        skin([(x*.8,54,1,15),(x,77,2,12),(x+dx*.5,78+length*.41,3,10.2-j*.47),
              (x+dx,75+length*.74,curl*.51,9.5-j*.4),(x+dx,70+length,curl,8.5-j*.51),
              (x+dx,74+length,curl+4,6.6-j*.45),(x+dx,77+length,curl+4,2)])
        oval(((x+dx)*.001,(65+length)*.001,(curl-10+j*.45)*.001),(.006,.009,.0014),
             "nail",(25,-2,0))
    sculpt()
    oval((.063,.075,.034),(.002,.008,.006),'nail',(21,-9,2))
    creases([((-29,62,15),(-4,57,20)),((-15,41,20),(11,28,21)),((9,68,22),(22,74,17))])


def clasp():
    # Right hand around the side of a cup, wrist behind its centre.
    part("MilaClasp")
    palm((56,-81,-32,11),(54,-65,-24,31),(49,-33,-8,40),(51,3,-7,43),(49,25,-5,25))
    skin([(53,-61,-19,21),(50,-32,6,25),(41,-22,27,19),(28,-34,32,14),
          (5,-45,35,12),(-10,-47,34,10),(-16,-47,34,5)])
    for i in range(4):
        z=21-18.7*i
        y=19-2*i
        x=6+3*i
        skin([(49,-6,z-2,14),(51,y,z,13),(41,38-2*i,z+2,11-i*.5),
              (19,49-2*i,z,10.2-i*.47),(x-8,53-3*i,z+1,9-i*.56),
              (x-18,50-3*i,z+1,7-i*.49),(x-20,49-3*i,z,4)])
        oval(((x-11)*.001,(59-i*3.5)*.001,(z+1)*.001),(.008,.002,.006),'nail',(0,-7,15))
    sculpt()
    oval((-.004,-.055,.036),(.009,.0018,.006),"nail",(6,-8,7))


def touch():
    # A gentle grip, index and thumb parted for the little case from the orange kit.
    part("MilaPinch")
    palm((99,-84,-38,12),(92,-66,-32,30),(74,-37,-20,40),(60,-6,-9,36),(47,5,-11,19))
    skin([(87,-62,-23,21),(62,-44,-11,23),(42,-36,3,18),(23,-22,4,12),
          (2,-18,0,9),(-5,-19,0,5)])
    skin([(68,-20,8,16),(55,12,16,13),(36,24,17,11),(12,23,11,10),
          (1,18,3,9),(-4,17,1,6),(-6,16,0,3)])
    for i in range(3):
        z=-5-i*18
        y=24-i*4
        skin([(80,-26,z-8,16),(63,4,z,13),(51,y,z+1,11-i*.8),(34,y-2,z,10.6-i*.8),
              (28,y-16,z+1,10-i*.9),(39,y-31,z+3,8-i*.8),(43,y-33,z+4,4)])
    sculpt()
    oval((.003,.026,.008),(.008,.002,.006),'nail',(19,-34,19))
    oval((.007,-.026,.001),(.008,.002,.006),'nail',(0,-3,6))


def gesture(name,rest=False,point=False):
    # Stable wrist for all gestures. In her palm-local coordinates the finger
    # axis is +Y and the thumb is on +X. The hand is open toward +Z.
    part(name)
    palm((0,-15,-1,12),(.8,2,0,27),(2,36,-1,40),(-1,72,1,39),(-6,88,3,18),axis=(1,0,0))
    if rest:
        thumb=[(9,8,2,17),(25,33,7,18),(33,46,16,15),(42,58,27,12),
               (43,70,38,10),(41,79,42,7),(39,81,43,3)]
    elif point:
        thumb=[(9,7,4,17),(23,34,8,18),(29,47,19,16),(30,63,29,13),
               (23,78,33,11),(18,87,36,9),(16,91,36,4)]
    else:
        thumb=[(9,7,4,17),(25,29,8,18),(33,39,19,15),(36,55,26,13),
               (29,68,31,11),(16,75,35,10),(7,75,36,4)]
    skin(thumb,axis=(0,0,1))
    for j in range(4):
        x=26-19*j
        dx=(1.5-j)*2.3
        r=10.4-j*.51
        lines=[(x*.8,54,1,14),(x,77,2,12)]
        if point and not j:
            lines += [(x+1,108,0,10.2),(x+3,136,2,8.9),(x+3.4,155,4,8.3),
                      (x+3.1,161,4.6,6),(x+3,163,4.4,2)]
            oval(((x+3)*.001,.151,-.0046),(.0061,.0076,.0014),"nail",(9,0,1))
        elif rest:
            length=(80,89,85,66)[j]
            y=76+length*(.992-j*.044)
            z=28+j*6.6
            lines += [(x+dx*.5,78+length*.412,7+2*j,r),(x+dx,75+length*(.79-j*.031),z*.63,r-1),
                      (x+dx,y-3,z,r-1.6),(x+dx,y,z+3,r-3.1),(x+dx,y+2,z+5,2)]
            oval(((x+dx)*.001,(y-6)*.001,(z-11)*.001),(.006,.0077,.00135),
                 "nail",(29+j*5.2,0,-1))
        else:
            y=103-j*3
            lines += [(x+dx,y+4,8,r+1.3),(x+dx,y+11,21,r+.5),
                      (x+dx,y+9,37,r-.22),(x+dx,y-6,43,r-.93),
                      (x+dx,y-16,35,r-1.6),(x+dx,y-22,22,r-2.7),(x+dx,y-24,18,3)]
        skin(lines)
    sculpt()
    if rest:
        oval((.050,.069,.036),(.0018,.0081,.0062),'nail',(21,-9,2))
    elif point:
        oval((.026,.085,.043),(.0045,.0085,.0013),'nail',(0,-22,27))
    else:
        oval((.019,.075,.045),(.0082,.0055,.0016),'nail',(0,-6,9))
    creases([((-26,56,15),(-6,52,19)),((-13,40,20),(9,29,21))])


def carton(title, caliber, material, width, length, radius, count):
    part(title)
    # A folded printed carton and three exposed case heads.
    box((0,0,0),(width,length,.055),"board",.0019)
    for side in (-1,1):
        box((side*(width*.5-.001),0,0),(.0023,length+.001,.053),material,.0004)
        box((0,side*(length*.5+.0001),0),(width-.002,.0012,.047),"newedge",.00036)
    box((0,-length*.5-.0009,.001),(width*.93,.0007,.041),material,.0003)
    box((0,length*.5+.0009,.001),(width*.91,.0006,.041),material,.0003)
    box((-.009,0,.0278),(width-.021,length+.0002,.0016),"news",.00046)
    type_on(caliber,(0,-length*.5-.00138,.005),width*.655,"news")
    type_on("ПАТРОНЫ",(0,-length*.5-.00141,-.0125),width*.57,"news")
    type_on("ГПЗ",(-.016,.0057,.0289),width*.46,material,flat=True)
    type_on(count,(-.016,-.0095,.0289),width*.58,"lot",flat=True)
    for k in range(3):
        at=(.5*width-.0102,(k-1)*radius*2.35)
        lathe([(.025,radius),(.0283,radius),(.0285,radius*.86),(.029,radius*.86)],"brasscap",18,at)
        lathe([(.029,radius*.49),(.0292,radius*.49)],"neck",14,at)
        lathe([(.0292,radius*.37),(.0294,radius*.34)],"newedge",14,at)


def kit():
    part("SidePocket")
    # Local +Y along the barrel. The open top leaves room for the slide to clear.
    for sign in (-1, 1):
        x = sign*.039
        shape=[(.036,.131),(.065,.141),(.198,.139),(.214,.121),(.21,.057),
               (.178,.034),(.125,.021),(.068,.007),(.044,.018),(.039,.039)]
        forge.profile(shape,.011,"leather",.0035,x)
        if sign == 1:
            outer=[(.046,.124),(.178,.131),(.198,.118),(.198,.062),(.175,.047),
                   (.124,.033),(.067,.017),(.054,.025)]
            forge.profile(outer,.008,"belt",.0026,x+.006)
            forge.profile([(.047,.122),(.047,.096),(.199,.09),(.198,.113),(.18,.128)],
                          .003,"oxide",.001,x+.011)
            for i in range(10):
                y=.058+.013*i
                box((x+.011,y,.061+(y-.127)*.303),(.003,.0056,.0016),"goldthread",.0003,(17,0,0))
            for y,z in [(.075,.111),(.174,.113),(.148,.065)]:
                link((x+.01,y,z),(x+.014,y,z),.005,"brasscap",steps=9)
    box((0,.129,.135),(.076,.153,.009),"leather",.003)
    box((0,.178,.044),(.081,.056,.011),"belt",.002,(32,0,0))
    box((0,.209,.09),(.078,.01,.065),"leather",.002)
    box((-.044,.059,.006),(.016,.09,.04),"graphite",.0036)
    box((-.061,.036,.009),(.029,.044,.061),"belt",.003)
    part("SlingStrip")
    box((0,.5,0),(.026,1.005,.0046),"belt",.0007)
    for x in (-.011,.011):
        box((x,.5,0),(.0023,1.002,.0056),"greenpack",.0005)
    part("SlingHook")
    box((0,0,0),(.034,.024,.009),"steel",.002)
    box((0,.001,.005),(.025,.013,.003),"black",.001)
    box((0,.002,.006),(.032,.003,.004),"brasscap",.001)
    for sign in (-1,1):
        link((.013*sign,-.007,0),(.013*sign,-.035,0),.002,"nickel",steps=9)
    link((.013,-.035,0),(-.013,-.035,0),.002,"oxide",steps=9)


if __name__ == "__main__":
    kit()
    limb()
    trigger()
    steady()
    brace()
    load()
    palm_up()
    clasp()
    touch()
    gesture("MilaSoft",rest=True)
    gesture("MilaTense")
    gesture("MilaPoint",point=True)
    carton("PistolBox","9 мм","bluepack",.102,.055,.0055,"ПСТ • 08")
    carton("RifleBox","5,45","greenpack",.122,.068,.0051,"ГЖ • 11")
    carton("PumpBox","12/70","redpack",.108,.076,.0081,"№ 3")
    forge.export()
