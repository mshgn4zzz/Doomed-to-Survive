"""First-person gestures in the flat and on the landing. Run with blender -b."""
from pathlib import Path
import math
import sys
import bpy
from mathutils import Vector

if not bpy.app.background:
    raise RuntimeError("Run as a Blender background job")

here = Path(__file__).resolve().parent
sys.path.insert(0, str(here))
from ProvisionModels import type_on
import Forge as forge
from Forge import part, surface, link, profile, box, oval

forge.target = here.parent / "Assets/Content/Resources/Paper/Opening.bytes"
forge.palette.update({
    "hand": ("c38d74", .096), "inside": ("be8067", .082), "nail": ("dfa38a", .12),
    "shadow": ("915f50", .08), "crease": ("a26b51", .051), "cuff": ("363640", .16),
    "navy": ("212630", .19), "fleck": ("484957", .1), "wrap": ("354057", .19),
    "print": ("2c2d40", .01), "emboss": ("c19767", .18), "paper": ("e1d7b8", .1),
    "foil": ("c4bcb4", .63), "filter": ("ad6330", .14), "soot": ("534640", .1),
    "ember": ("ff741a", 0), "trace": ("666762", .19), "ash": ("938882", .097)
})


def skin(knots, tone="hand", axis=(0, 0, 1), sides=16, flatten=1):
    """Sweep a continuous surface through measured joint centres and pad widths (mm)."""
    knots = [Vector(k) for k in knots]
    samples = [knots[0]]
    for i in range(len(knots)-1):
        a,b = knots[i:i+2]
        ta = (b-knots[max(0,i-1)])*.42
        tb = (knots[min(i+2,len(knots)-1)]-a)*.42
        for f in (1/3,2/3,1):
            t = f*f*(3-2*f)
            samples.append(a*(1-t) + b*t + ta*(f*(1-f)**2) + tb*(f*f*(f-1)))
    vertices, faces = [], []
    across = Vector(axis)
    for i, point in enumerate(samples):
        tangent = (samples[min(len(samples)-1,i+1)]-samples[max(0,i-1)]).xyz.normalized()
        across = (across - tangent * across.dot(tangent)).normalized()
        under = tangent.cross(across)
        radius = max(.45,point.w)
        for j in range(sides):
            a = math.tau*j/sides
            offset = across*math.cos(a) + under*(flatten*math.sin(a))
            vertices.append(tuple((point.xyz + radius*offset)*.001))
            if i:
                corner = j + (i-1)*sides
                right = (j+1)%sides + (i-1)*sides
                faces.append((corner,right,right+sides,corner+sides))
    faces.extend((list(reversed(range(sides))),list(range(len(vertices)-sides,len(vertices)))))
    mesh=surface(vertices,faces,tone)
    mesh["smooth_skin"] = True


def palm(start, root, mid, distal, end, axis=(0,0,1)):
    skin([start, root, mid, distal, end], axis=axis, flatten=.57, sides=24)


def sculpt():
    """Unify metacarpals and digits, smooth their joins, leave nails and fold lines independent."""
    links = [(m, tone) for m,tone in forge.bucket if tone in ("hand", "inside")]
    forge.bucket[:] = [entry for entry in forge.bucket if entry not in links]
    bpy.ops.object.select_all(action="DESELECT")
    for obj,tone in links:
        obj.select_set(True)
    obj = links[0][0]
    bpy.context.view_layer.objects.active = obj
    bpy.ops.object.join()
    obj.data.remesh_voxel_size = .00135
    obj.data.remesh_voxel_adaptivity = 0
    bpy.ops.object.voxel_remesh()
    fair = obj.modifiers.new("Tendons", "SMOOTH")
    fair.factor = .61
    fair.iterations = 6
    simplify = obj.modifiers.new("Cuff silhouette", "DECIMATE")
    simplify.ratio = .24
    obj["smooth_skin"] = True
    forge.record(obj,"hand")


def creases(segments):
    for a,b in segments:
        link(Vector(a)*.001,Vector(b)*.001,.00051,"crease",.00022,steps=6,edge=0)


def pack():
    part("HomePack")
    box((0,0,-.011),(.058,.024,.066),"wrap",.0011)
    box((0,0,.022),(.056,.022,.021),"foil",.00082)
    box((0,0,.0324),(.054,.0208,.0014),"soot",.00026)
    for i in range(7):
        x=(i-3)*.00742
        for j in range(2):
            if (i,j) in ((0,0),(1,0),(0,1),(3,0)):
                continue
            y=(j-.5)*.008
            z=.041+math.sin(i*1.72+j*2.7)*.00135
            link((x,y,.032),(x,y,z),.00366,"filter",steps=14,edge=.00015)
            link((x,y,z),(x,y,z+.0002),.00323,"paper",steps=14,edge=.00008)
    box((0,-.01201,-.0285),(.056,.00031,.0288),"paper",.00012)
    box((0,-.0122,-.0285),(.0541,.00031,.0269),"print",.00012)
    box((0,-.0124,-.0285),(.0526,.00031,.0254),"paper",.00012)
    type_on("КУРЕНИЕ",(0,-.01271,-.0238),.042,"print")
    type_on("УБИВАЕТ",(0,-.01271,-.0331),.041,"print")
    for y in (.017,-.0114):
        box((0,-.0121,y),(.057,.0004,.00076),"emboss",.0001)
    type_on("МАРЕВО",(0,-.01241,.007),.046,"paper")
    for i in range(9):
        x=(i-4)*.005
        z=-.008+((i*3+1)%5)*.00103
        box((x,-.01222,z),(.0045,.00034,.00131),"emboss",.00008)
        box((x,-.01222,(z-.011)*.5),(.00087,.00031,z+.011),"emboss",.00008)
    for side in (-1,1):
        for i in range(5):
            box((.02895*side,0,.012-i*.0021),(.00044,.011-i*.0005,.00064),"emboss",.00008)
        box((.02891*side,.003,-.012),(.00048,.00141,.017),"emboss",.0001)
    part("HomeLid")
    box((0,-.012,.022),(.058,.024,.00145),"wrap",.00062)
    box((0,-.02352,.011),(.058,.0014,.0215),"wrap",.00055)
    box((0,-.00027,.011),(.058,.0014,.022),"wrap",.00037)
    box((0,-.02415,.0035),(.057,.00035,.00068),"emboss",.0001)
    for side in (-1,1):
        box((side*.02847,-.012,.011),(.00114,.023,.021),"wrap",.00044)
    type_on("20",(0,-.02445,.0116),.0074,"emboss")
    box((0,-.012,.02093),(.055,.020,.00071),"paper",.00023)


def hold_pack():
    part("HomeGrip")
    palm((61,-31,-65,22),(55,-18,-56,30),(48,6,-34,41),(30,26,-18,42),(14,27,-10,32))
    oval((.047,-.007,-.038),(.0188,.020,.031),"inside",(8,-30,-24))
    for i in range(4):
        z=12-i*18.6
        edge=[-39,-41,-39,-34][i]
        girth=[9.4,9.7,9.1,7.8][i]
        skin([(26,27,z-4,girth*1.24),(4,24,z+1,girth),(-16,23,z+2,girth*.97),
              (edge+3,17,z,girth*.95),(edge,3,z-2,girth*.89),
              (edge+2,-8,z-5,girth*.8),(edge+6,-13,z-5,girth*.57),(edge+8,-14,z-5,1.8)])
        oval(((edge+.95)*.001,-.012,.001*(z-5)),(.002,.006,.0054),"nail",(0,0,35))
    skin([(51,-9,-41,18),(43,-20,-26,16.3),(25,-23,-17,13.7),
          (13,-24,-10,12.1),(-1,-23,-5,10.4),(-7,-22,-4,7.1),(-10,-20,-4,2.4)], "hand")
    oval((-.0006,-.0328,-.005),(.0071,.00186,.006),"nail",(9,21,6))
    creases([((15,-35,-6),(11,-35,-13)),((18,-34,-10),(16,-34,-15))])


def cigarette():
    part("Ember")
    start=Vector((.007,-.017,-.005))
    direction=Vector((-.824,.554,.061)).normalized()
    def section(a,b,r,ink,end=None):
        link(start+direction*a,start+direction*b,r,ink,end,steps=16,edge=.00022)
    section(0,.021,.0041,"filter")
    section(0,.0007,.00381,"paper")
    section(.021,.0226,.00429,"emboss")
    section(.0226,.058,.00408,"paper")
    section(.058,.06,.00416,"soot")
    section(.06,.063,.0041,"ember",.00391)
    section(.063,.071,.00386,"ash",.00326)
    section(.067,.068,.00382,"trace")
    section(.071,.073,.0032,"ash",.00093)


def smoking_hand():
    part("SmokeGrip")
    palm((83,-38,-53,26),(74,-29,-42,31),(61,-15,-22,40),(48,-5,-11,39),(34,0,-9,31))
    skin([(51,-3,14,11),(33,0,14,10.2),(9,-5,10,9.2),(-9,-7,8,8.5),
          (-26,-3,7,7.3),(-31,0,6,4.4),(-33,0,6,1.4)])
    oval((-.024,-.0103,.008),(.0061,.00163,.005),"nail",(3,-8,-16))
    skin([(48,-3,-5,11.3),(24,-6,-5,10.7),(1,-7,-15,9.3),(-18,-5,-14,8.77),
          (-32,5,-15,7.3),(-37,12,-16,4),(-39.6,13,-16,1.1)])
    oval((-.032,-.002,-.014),(.006,.0017,.0053),"nail",(0,-11,-19))
    for i in range(2):
        z=-26-i*17
        a=i*9
        skin([(53,-8,z,10.4-i),(32+a,-11,z-1,9.8-i),(16+a,-6,z-8,9.2-i),
              (9+a,8,z-9,8.1-i),(15+a,18,z-4,7.2-i),(21+a,19,z-2,3.8),(22+a,17,z-2,1)])
    skin([(62,7,-24,18),(50,19,-15,15),(35,21,-4,12.1),
          (23,19,3,11.1),(14,14,4,8.7),(11,12,4,4.7),(11,11,4,1.1)])
    creases([((8,-14,8),(10,-14,15)),((5,-16,-10),(8,-16,-16)),
             ((22,-19,-36),(19,-18,-31)),((49,-28,-41),(50,-26,-20))])

def lighter():
    part("StrikeGrip")
    # Origin is the nozzle. The left forefinger and thumb close around the hood.
    box((-.006,0,-.045),(.026,.015,.066),"teal",.0037)
    box((-.006,0,-.077),(.0256,.0153,.003),"black",.0012)
    box((-.006,0,-.015),(.0266,.0164,.0056),"steel",.0009)
    box((.001,0,-.007),(.0138,.0156,.014),"nickel",.00145)
    box((-.006,0,-.009),(.007,.0156,.009),"graphite",.0008)
    box((-.014,0,-.012),(.011,.013,.0076),"wine",.0016)
    link((.001,0,-.001),(.001,0,.0013),.002,"gold",steps=16,edge=.00028)
    for side in (-1,1):
        for x in (-.003,.001,.005):
            for z in (-.0038,-.009):
                link((x,.0075*side,z),(x,.0081*side,z),.00121,"black",steps=12,edge=.00018)
    link((-.008,-.0085,-.003),(-.008,.0085,-.003),.00381,"steel",steps=18,edge=.00034)
    for y in (-.006,.006):
        link((-.008,y-.00155,-.003),(-.008,y+.00155,-.003),.0042,"foil",steps=20,edge=.00035)
    palm((-63,-29,-84,26),(-54,-15,-76,32),(-48,0,-55,38),(-38,14,-43,36),(-29,19,-42,31))
    for i, size in enumerate((9.1,9.3,8.7,7.8)):
        z=-24-i*17
        end=17-abs(i-1)*1.8
        skin([(-32,16,z-2,size*1.35),(-15,19,z,size),(2,17,z+1,size),
              (end-4,10,z+2,size*.94),(end,0,z+2,size*.91),
              (end-4,-11,z+1,size*.8),(end-13,-15,z,size*.68),(end-18,-16,z,2.1)])
        oval(((end-10)*.001,-.0206,(z+.5)*.001),(.0061,.00171,.0055),"nail",(0,0,14))
    skin([(-46,-14,-56,19),(-41,-20,-42,17),(-34,-20,-25,14),
          (-23,-17,-15,11.9),(-18,-10,-8,9.8),(-17,-5,-6,9),(-15,-2,-4,4.8)])
    oval((-.024,-.014,-.006),(.0068,.004,.0061),"nail",(-12,-27,33))
    creases([((-32,-31,-35),(-27,-28,-26)),((-42,-32,-44),(-36,-32,-40))])
    sculpt()
    part("FlintGlow")
    skin([(1,0,0,.8),(1,0,3,2.8),(1,0,7,3.8),(1.2,0,13,2.25),
          (2.1,0,18,1.3),(2.5,0,22,.62)],"ember",axis=(1,0,0),sides=14)
    oval((.001,-.0022,.0068),(.0022,.0023,.0059),"glow")


def reflex():
    part("HaltPalm")
    palm((0,-45,-64,21),(0,-31,-54,29),(0,-6,-26,40),
         (-1,10,7,43),(-5,17,18,31),axis=(1,0,0))
    oval((-.017,.004,-.026),(.024,.017,.033),"inside",(21,-33,0))
    for i in range(4):
        x=-31+i*20
        spread=(i-1.42)*9.1
        h=[94,102,91,67][i]
        girth=[9.4,10.1,9.3,7.8][i]
        bow=[-4,2,8,16][i]
        skin([(x*.92,6,6,girth*1.16),(x,12,17,girth*1.07),
              (x+spread*.42,17,h*.5,girth*.97),(x+spread*.7,19+bow*.34,h*.73,girth*.92),
              (x+spread,28+bow,h-9,girth*.831),(x+spread,32+bow,h-3,girth*.61),
              (x+spread,34+bow,h,1.4)], axis=(1,0,0))
        oval(((x+spread)*.001,.0217+.001*bow,.001*(h-9)),(.00595,.0021,.0065),"nail",(-29,0,2))
    skin([(-16,-11,-30,18),(-33,-5,-20,16),(-51,4,-15,13),(-65,16,-7,11.5),
          (-72,23,2,9.5),(-74,27,6,6.1),(-74,29,8,1.4)], axis=(0,0,1))
    oval((-.073,.016,.005),(.0057,.002,.0066),"nail",(-27,-23,14))
    creases([((-24,-17,-17),(-17,-34,-48)),((14,-15,-13),(6,-34,-46))])


def sleeve():
    part("HomeSleeve")
    # Wrist is at the origin. Negative Y extends toward the elbow behind the camera.
    skin([(0,-306,0,47),(0,-215,0,49),(0,-138,1,39),(0,-99,1,45),(0,-69,0,39),
          (0,-48,0,41),(0,-36,0,31)],"navy",sides=20)
    link((0,-.061,0),(0,-.009,0),.0285,"hand",.0269,steps=24,edge=.002)
    link((0,-.052,0),(0,-.022,0),.033,"cuff",.0315,steps=24,edge=.0031)
    link((0,-.022,0),(0,-.015,0),.032,"fleck",.0315,steps=24,edge=.0017)
    link((0,-.018,0),(0,.018,0),.029,"hand",.0241,steps=24,edge=.002)
    for i in range(32):
        a=i*math.tau/32
        factor=Vector((math.cos(a),0,math.sin(a)))
        link(factor*.0329+Vector((0,-.048,0)),factor*.0311+Vector((0,-.021,0)),
             .00095,"fleck",steps=7,edge=0)
    for z in (-.009,-.0056):
        link((0,z,0),(0,z+.0024,0),.0292,"oxideRed",.0295,steps=26,edge=.00066)
    oval((.0211,-.005,.0205),(.005,.006,.0035),"oxideRed")
    for x in (-1,1):
        link((.02,-.005,.02),(.021+x*.008,-.017,.026),.0014,"oxideRed",steps=8,edge=.00036)


if __name__ == "__main__":
    pack()
    hold_pack()
    sculpt()
    cigarette()
    smoking_hand()
    sculpt()
    reflex()
    sculpt()
    sleeve()
    lighter()
    forge.export()
