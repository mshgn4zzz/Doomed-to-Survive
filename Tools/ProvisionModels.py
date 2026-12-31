"""Foreground props, authored in metres. Blender in background mode, no open scene required."""
from pathlib import Path
import math
import sys
import bpy
from mathutils import Vector

if not bpy.app.background:
    raise RuntimeError("Run as a Blender background job")

here = Path(__file__).resolve().parent
sys.path.insert(0, str(here))
import Forge as forge
from Forge import part, surface, link, profile, box, oval, finger, seam

forge.target = here.parent / "Assets/Content/Resources/Paper/Handling.bytes"
forge.palette.update({
    "tarnish": ("8b8469", .57), "brass": ("c0a766", .81), "rim": ("c3c4b8", .86),
    "can": ("9a9c92", .69), "chalk": ("eee2c3", .12), "print": ("24283a", .005),
    "blueprint": ("194e85", .005), "redprint": ("ac3921", .005), "whiteprint": ("fbedd7", .005),
    "label": ("dbc89f", .08), "blue": ("326c98", .24), "sky": ("7bb8d1", .23),
    "bottle": ("39737d", .47), "shoulder": ("5396a4", .59), "glaze": ("93c3c7", .55),
    "redcap": ("b24531", .27), "oxideRed": ("7c3121", .27), "coffee": ("572f26", .21),
    "broth": ("a44f21", .18), "fat": ("e7be68", .26), "meat": ("7d3c27", .22),
    "peas": ("879452", .27), "milk": ("f0d091", .27), "butter": ("fff1c4", .19),
    "creamTea": ("da9a53", .17), "seam": ("c9bb9a", .17), "ivory": ("f1dfb9", .14),
    "textile": ("a6997d", .19), "gauze": ("d6cdb1", .16), "linen": ("eee7d2", .1),
    "adhesive": ("b79166", .12), "orange": ("ed6a25", .31), "brick": ("ac3414", .25),
    "plastic": ("ff8e31", .33), "syringe": ("83a0a3", .32), "olive": ("606445", .2),
    "canvas": ("8e8d5f", .18), "army": ("444834", .2), "belt": ("3c302c", .19),
    "light": ("f2e7ac", .05), "lens": ("c5d5b9", .57), "enamel": ("b3c2b9", .16),
    "shade": ("394455", .18), "worn": ("855f42", .21), "chalkblue": ("7ea0a6", .12),
    "tin": ("8e924c", .18), "wrapblue": ("455a79", .24), "loam": ("655744", .14),
})
typeface = bpy.data.fonts.load(str(here.parent / "Assets/Content/Resources/Print/RussoOne-Regular.ttf"))


def lathe(rings, ink, steps=32, centre=(0, 0), close=False):
    """Turn a radial profile with Y towards the scene and Z up."""
    vertices = [(centre[0] + r * math.sin(math.tau * i / steps),
                 centre[1] - r * math.cos(math.tau * i / steps), z)
                for z, r in rings for i in range(steps)]
    faces = []
    for row in range(len(rings) if close else len(rings)-1):
        a = row * steps
        b = ((row + 1) % len(rings)) * steps
        for i in range(steps):
            j = (i + 1) % steps
            faces.append((a+i, a+j, b+j, b+i))
    if not close:
        faces.append(list(reversed(range(steps))))
        faces.append(list(range(len(vertices)-steps, len(vertices))))
    return surface(vertices, faces, ink)


def bead(z, radius, width, ink, steps=32, centre=(0, 0)):
    section = [(z + width * math.sin(math.tau * i / 6),
                radius + width * math.cos(math.tau * i / 6)) for i in range(6)]
    return lathe(section, ink, steps, centre, True)


def ring(z, r, depth, ink, steps=32):
    return link((0, 0, z-depth/2), (0, 0, z+depth/2), r, ink, steps=steps, edge=min(.0007, depth * .21))


def path(points, radius, ink, segments=8):
    for a, b in zip(points, points[1:]):
        link(a, b, radius, ink, steps=segments, edge=0)


def type_on(text, centre, width, ink, radius=0, flat=False):
    """Convert the bundled Cyrillic typeface to inlaid contours on a sheet or a label."""
    curve = bpy.data.curves.new("Press", type="FONT")
    curve.body, curve.font = text, typeface
    curve.resolution_u = 3
    curve.extrude = .009
    obj = bpy.data.objects.new("Print", curve)
    bpy.context.collection.objects.link(obj)
    bpy.context.view_layer.update()
    mesh = bpy.data.meshes.new_from_object(obj.evaluated_get(bpy.context.evaluated_depsgraph_get()))
    coords = [v.co.copy() for v in mesh.vertices]
    lo = Vector(tuple(min(c[i] for c in coords) for i in range(3)))
    hi = Vector(tuple(max(c[i] for c in coords) for i in range(3)))
    origin = (lo + hi) / 2
    scale = width / (hi.x - lo.x)
    for vertex, source in zip(mesh.vertices, coords):
        u, v, normal = (source - origin) * scale
        if radius:
            angle = u / radius
            point = ((radius + normal) * math.sin(angle), -(radius + normal) * math.cos(angle), v)
        elif flat:
            point = (u, v, normal)
        else:
            point = (u, -normal, v)
        vertex.co = Vector(centre) + Vector(point)
    mesh.update()
    bpy.data.objects.remove(obj, do_unlink=True)
    bpy.data.curves.remove(curve)
    lettering = bpy.data.objects.new("Printed ink", mesh)
    bpy.context.collection.objects.link(lettering)
    forge.record(lettering, ink)


def raised_star(x, y, z, size, ink, flat=False):
    outline = []
    for i in range(10):
        theta = math.pi * .2 * i
        r = size if i % 2 == 0 else size * .468
        outline.append((x + r * math.sin(theta), (y if flat else z) + r * math.cos(theta)))
    return profile(outline, .00065, ink, 0, z if flat else y, 2 if flat else 1)


def bottle():
    part("WaterBottle")
    lathe([(-.106,.032),(-.103,.039),(-.098,.0415),(-.084,.042),(-.079,.0405),
           (-.062,.041),(.041,.041),(.052,.042),(.061,.0395),(.069,.0385),(.077,.0355),
           (.091,.021),(.096,.018),(.123,.018),(.129,.019),(.134,.018),(.134,.0148),
           (.107,.014),(.106,.011)], "bottle", 36)
    lathe([(.066,.0392),(.075,.037),(.089,.025),(.097,.0185),(.109,.0185)], "shoulder")
    for z, r in [(-.096,.041),(-.088,.0418),(-.075,.041),(-.066,.041),(.041,.041),
                 (.049,.042),(.058,.04),(.068,.0385),(.109,.0185),(.131,.0188)]:
        bead(z, r, .00148, "glaze", 28)
    for i in range(14):
        a = math.tau*i/14
        point = lambda r, z: (math.sin(a)*r, -math.cos(a)*r, z)
        link(point(.036,.076), point(.024,.088), .00112, "glaze", .00068, 6, 0)
    ring(-.004, .04165, .072, "label", 48)
    ring(-.033,.04196,.011,"blue",48)
    ring(.024,.04198,.0115,"blue",48)
    ring(.013,.04192,.0025,"redcap",48)
    type_on("ВОДА", (0,0,.0014), .059, "blueprint", .04238)
    type_on("РОДНИК", (0,0,.0238), .04, "whiteprint", .04232)
    type_on("0,5 Л", (0,0,-.0152), .023, "redprint", .04242)
    bead(.115,.019,.00174,"oxideRed",32)
    ring(.114,.0146,.0017,"graphite",24)
    bead(.131,.0159,.0016,"bottle",32)
    part("BottleCap")
    ring(0,.0214,.0185,"redcap")
    ring(.0098,.0196,.0023,"oxideRed")
    for i in range(24):
        a = math.tau * i / 24
        box((math.sin(a)*.0213, -math.cos(a)*.0213,0),(.0015,.0011,.013),
            "plastic", 0, (0,0,math.degrees(a)))
    bead(.0095, .017, .0012, "redcap", 24)
    raised_star(0,0,.0113,.0105,"redcap",True)


def tin(condensed):
    part("MilkTin" if condensed else "StewTin")
    r = .0475
    rim = "rim" if condensed else "tarnish"
    lathe([(-.057,r-.003),(-.055,r),(.051,r),(.053,r-.001),(.053,r-.003),(.032,r-.003)], "can", 40)
    for z in (-.054,-.049,.045,.052):
        bead(z,r,.0018,rim,32)
    ring(-.003, .0478, .082, "chalk" if condensed else "label", 44)
    ink = "blue" if condensed else "redcap"
    for z in (-.036,.030):
        ring(z,.0481,.014,ink,44)
    ring(.018,.0481,.003,"sky" if condensed else "oxideRed",44)
    if condensed:
        for i in range(16):
            t = math.tau * i / 16
            x, y = math.sin(t)*.04814, -math.cos(t)*.04814
            box((x,y,.029),(.009,.0006,.009),"sky",0,(0,45,math.degrees(t)))
        type_on("МОЛОКО",(0,0,.006),.079,"blueprint",.04858)
        type_on("СГУЩЁННОЕ",(0,0,-.011),.062,"blueprint",.04849)
        type_on("8,5%",(0,0,-.036),.023,"whiteprint",.04858)
    else:
        type_on("ГОВЯДИНА",(0,0,.005),.094,"redprint",.04853)
        type_on("ТУШЁНАЯ",(0,0,-.011),.061,"print",.04865)
        type_on("ВЫСШИЙ СОРТ",(0,0,-.036),.059,"whiteprint",.04861)
        raised_star(0,-.04874,.030,.006,"whiteprint")
    ring(.038,.0442,.011,"milk" if condensed else "meat",32)
    if condensed:
        for i in range(2):
            bead(.0434,.017+i*.015,.00079,"butter",24)
    else:
        for i in range(15):
            a = math.tau*i/9
            dist = .032 if i < 9 else .012
            oval((math.sin(a)*dist,math.cos(a)*dist,.0425),(.011,.009,.006),
                 ["broth","meat","fat","meat","meat"][i%5], (0,7,i*29))
    part("PullTop" if not condensed else "MilkTop")
    bead(0,.0422,.0014,rim,32)
    ring(-.0009,.0425,.0029,rim)
    bead(-.0022,.033,.0012,"can",32)
    bead(-.0022,.025,.0012,"can",32)
    bead(.0007,.034,.0013,"can",32)
    bead(.0011,.022,.0009,"can",32)
    ring(.0014,.004,.002,"steel",12)
    if not condensed:
        points = [(.007*math.cos(a), -.014+.011*math.sin(a), .004)
                  for a in (math.tau*i/14 for i in range(15))]
        path(points, .0023, "rim")
    else:
        oval((0,-.031,.0016),(.009,.006,.0016),"coffee")
        oval((.002,-.033,.0029),(.006,.003,.0014),"milk")
        oval((0,.027,.0017),(.004,.003,.0013),"coffee")


def spoon():
    part("DiningSpoon")
    profile([(-.105,-.003),(-.016,-.002),(.016,.000),(.103,.001),(.104,.006),
             (.02,.005),(-.01,.003),(-.105,.003)], .011, "rim", .0013)
    oval((0,-.096,.0009),(.011,.028,.004),"nickel")
    oval((0,-.1,.0036),(.007,.017,.002),"steel")
    oval((0,.105,-.0045),(.025,.037,.0095),"rim",(-7,0,0))
    oval((0,.104,-.0012),(.022,.034,.0081),"steel",(-7,0,0))
    part("StewBite")
    oval((0,.107,.004),(.020,.028,.0090),"broth")
    oval((-.004,.103,.009),(.013,.017,.0069),"meat")
    oval((.009,.097,.009),(.006,.008,.004),"fat")
    part("SoupBite")
    oval((0,.107,.004),(.021,.028,.0065),"broth")
    oval((-.006,.11,.008),(.008,.010,.0059),"meat")
    oval((.011,.101,.008),(.0045,.005,.0045),"peas")


def cup(soup):
    name = "BrothCup" if soup else "SweetCup"
    part("MessMug" if soup is None else name)
    lathe([(-.053,.046),(-.048,.052),(.040,.054),(.048,.0549),(.048,.051),
           (-.038,.047),(-.045,.044)], "enamel")
    bead(.048,.054,.0025,"blue",32)
    bead(-.046,.052,.0021,"chalkblue",32)
    for i in range(12):
        t = i / 11
        x = -.051 - .036*math.sin(t*math.pi)**.72
        z = .031 - .061*t
        if i:
            link(last, (x,0,z), .0063, "chalk", steps=10, edge=.0003)
        last=(x,0,z)
    if soup is not None:
        fill_cup(soup)
    type_on("№ 42", (0,0,0), .048,"blueprint",.05446)
    type_on("СТОЛОВАЯ", (0,0,-.013), .039,"blueprint",.0543)
    for a, z in [(.032,.019),(-.026,-.036),(-.033,.011)]:
        oval((a,-math.sqrt(.0533**2-a*a),z),(.003,.0011,.00198),"loam")


def fill_cup(soup):
    ring(.033,.0508,.009,"broth" if soup else "creamTea",32)
    if soup:
        for i in range(14):
            a = i * 2.384
            radius = .042*(i+1)/15
            oval((math.cos(a)*radius,math.sin(a)*radius,.0375),(.006,.004,.004),
                 ["fat","meat","peas","meat"][i%4],(0,10,i*17))
    else:
        bead(.037,.045,.0019,"milk",32)


def kitchen():
    cup(None)
    part("SoupFill")
    fill_cup(True)
    part("MilkFill")
    fill_cup(False)
    part("WaterFill")
    ring(.033,.0508,.009,"glaze",36)
    bead(.037,.046,.00125,"shoulder",30)
    bead(.0372,.018,.00077,"chalkblue",18,(.018,0))
    part("DrinkingFilter")
    lathe([(-.049,.011),(-.011,.013),(.018,.054),(.034,.058),(.034,.054),
           (.021,.051),(-.005,.014),(-.049,.008)],"tarnish",32,close=True)
    bead(.033,.056,.003,"rim")
    bead(-.041,.011,.0017,"rim")
    lathe([(.006,.026),(.024,.051),(.037,.057),(.039,.054),(.021,.034),(.015,.021)],
          "linen",24)
    ring(.019,.022,.006,"loam",26)
    for i in range(15):
        a = i * 2.4
        r = (i+1)/15*.025
        oval((math.sin(a)*r,math.cos(a)*r,.023),(.004,.006,.003),
             ["loam","shade","coffee"][i%3],(0,0,i*16))
    link((-.049,.0,.026),(-.145,.0,.026),.008,"worn",.011)
    link((-.048,.0,.026),(-.079,.0,.026),.009,"tarnish")
    link((-.14,.0,.026),(-.151,.0,.026),.012,"tarnish")
    part("PourStream")
    lathe([(0,.005),(.08,.0048),(.24,.0051),(.48,.0045),(.88,.0036),(1,.0039)],"glaze",10)
    oval((.0031,.001,.396),(.0019,.0019,.178),"chalkblue")
    part("PipeWater")
    lathe([(-.105,.036),(-.098,.041),(-.048,.043),(.043,.043),(.072,.037),
           (.093,.021),(.096,.018),(.123,.018),(.129,.019),(.134,.018),(.134,.0148),
           (.106,.011)],"olive",36)
    for z,r in [(-.094,.041),(-.089,.041),(-.069,.043),(-.061,.043),
                (.041,.043),(.048,.043),(.061,.041),(.127,.018),(.131,.0188)]:
        bead(z,r,.0015,"army")
    ring(-.004,.0436,.056,"textile",36)
    type_on("НЕ ПИТЬ", (0,0,-.0046), .072,"redprint",.0442)
    type_on("БЕЗ ОЧИСТКИ", (0,0,-.017), .06,"print",.04436)
    ring(.013,.044,.006,"brick",40)


def medicine():
    part("Blister")
    box((0,0,0),(.077,.105,.0046), "rim", .002)
    box((0,0,-.0024),(.073,.101,.0011),"enamel",.0003)
    for i in range(9):
        x, y = (i%3-1)*.024, (i//3-1)*.024+.01
        link((x,y,.002),(x,y,.0032),.0111,"can",steps=14,edge=.00015)
        if i not in (0,1,7):
            oval((x,y,.003),(.0095,.0095,.0054),"linen")
            box((x,y,.0084),(.012,.0009,.00045),"seam",0,(0,0,i*22))
        else:
            oval((x,y,.0021),(.0095,.0095,.0029),"steel")
            oval((x-.001,y,.0037),(.0065,.0074,.0016),"palm")
            box((x+.005,y,.005),(.007,.009,.0008),"rim",.0003,(0,-22,i*8))
    box((0,-.038,.0026),(.07,.018,.0011),"blue",.00048)
    type_on("УГОЛЬ", (0,-.038,.00349),.046,"whiteprint",flat=True)
    part("Tablet")
    ring(0,.0095,.0048,"graphite",16)
    box((0,0,.00252),(.017,.0008,.00038),"nickel",0)
    part("MedicineBox")
    box((0,0,-.011),(.168,.104,.026),"brick",.007)
    box((0,0,-.004),(.17,.107,.016),"orange",.004)
    box((0,0,.004),(.155,.094,.009),"brick",.002)
    for x in (-.072,-.015,.026,.076):
        box((x,0,.008),(.004,.098,.014),"plastic",.0012)
    for i, x in enumerate([-.06,-.044,-.028,.002,.047,.063]):
        ink = ["linen","plastic","blue","linen","syringe","linen"][i]
        link((x,-.032,.011),(x,.022,.011),.0072,ink)
        link((x,.023,.011),(x,.036,.011),.0077,"redcap" if i%2 else "blue")
        link((x,-.019,.011),(x,.006,.011),.00748,"chalk",steps=10)
        link((x,-.011,.011),(x,-.008,.011),.0076,"redcap")
    for x in (-.074,.042):
        link((x,.052,.014),(x+.032,.052,.014),.006,"plastic")
    box((0,-.056,-.001),(.044,.008,.02),"brick",.002)
    box((0,-.06,.007),(.034,.009,.009),"plastic",.002)
    part("MedicineLid")
    box((0,-.052,.007),(.171,.106,.017),"orange",.005)
    for y in (-.013,-.089):
        box((0,y,.016),(.148,.0025,.0019),"brick",.0004)
    for x in (-.075,.075):
        box((x,-.051,.016),(.002,.079,.0019),"brick",.0004)
    box((-.039,-.05,.017),(.016,.052,.003),"ivory",.0006)
    box((-.039,-.05,.017),(.052,.016,.0031),"ivory",.0006)
    type_on("АИ",(.029,-.039,.0163),.038,"whiteprint",flat=True)
    type_on("АПТЕЧКА",(.026,-.068,.01646),.065,"redprint",flat=True)
    for x in (-.066,.066):
        box((x,-.048,-.0025),(.002,.079,.0016),"brick",.0004)
    for x in (-.04,.008):
        link((x,0,.001),(x+.031,0,.001),.006,"orange")
    box((0,-.048,-.002),(.113,.063,.0016),"label",.0004)
    for i, width in enumerate([.043,.091,.087,.094,.069,.076]):
        ink = "redprint" if i==0 else "loam"
        box((-.046 + width*.5, -.029-i*.0072,-.0031),(width,.0016,.0005),ink,0)
    part("MedicineVial")
    link((0,-.053,0),(0,.037,0),.0105,"ivory",steps=16)
    link((0,-.047,0),(0,-.035,0),.0116,"blue",steps=16)
    link((0,-.007,0),(0,.029,0),.0109,"syringe",steps=16)
    link((0,.027,0),(0,.039,0),.0114,"redcap",steps=16)
    link((0,.032,0),(0,.055,0),.0078,"redcap",.0035)
    for i in range(5):
        box((.001,-.002+i*.005,.0109),(.007-i%2*.0025,.0011,.001),"print",0)


def wraps():
    part("BandageRoll")
    link((-.034,0,0),(.034,0,0),.034,"gauze",steps=24)
    for i in range(8):
        y = (i - 3.5)*.0085
        link((y-.00054,0,0),(y+.00054,0,0),.03432,"linen",steps=22,edge=0)
    for side in (-1,1):
        for i in range(5):
            r = .031-i*.0046
            link((side*(.033+i*.00048),0,0),(side*(.0345+i*.00048),0,0),r,
                 "textile" if i%2 else "linen",steps=24,edge=.00025)
        link((side*.036,0,0),(side*.037,0,0),.009,"palm",steps=20)
    part("Wrap")
    for i in range(5):
        y = -.009-i*.014
        ink = ["textile","gauze","ivory","gauze","linen"][i]
        r = .069+(i-2)*.0016
        link((0,y-.011,.0006*i),(0,y+.01,0),r,ink,r-.001,20,.0012)
    for i in range(3):
        box((0,-.027-i*.013,.069),(.039,.010,.003),"adhesive",.0006,(0,0,-19))
    part("LooseBandage")
    box((0,.50,0),(.060,1.0,.0036),"gauze",.001)
    for x in (-.025,-.018,.021,.025):
        box((x,.50,.002),(.0016,1,.00085),"linen",0)
    part("DressingRoll")
    link((-.036,0,0),(.036,0,0),.036,"ivory",steps=24)
    for x in (-.026,.018):
        link((x,0,0),(x+.009,0,0),.0368,"wrapblue",steps=24)
    for i in range(4):
        x = .036+i*.00046
        link((x,0,0),(x+.00062,0,0),.031-i*.007,"textile" if i%2 else "linen",steps=20,edge=0)
    box((0,-.036,0),(.022,.002,.007),"redcap",.00046)
    box((0,-.036,0),(.007,.002,.022),"redcap",.00046)
    part("DressingClasp")
    box((0,-.006,.0002),(.022,.015,.0038),"wrapblue",.0012)
    for x in (-.009,.009):
        box((x,.001,.0009),(.0032,.019,.0047),"tarnish",.0012)
        link((x,-.0046,.0027),(x,-.0046,.0039),.0014,"rim",steps=14,edge=.00015)
    for y in (-.0068,.0018,.0092):
        box((0,y,.0018),(.021,.0029,.0038),"rim",.0009)
    for x in (-.005,.005):
        box((x,.0058,.0014),(.0023,.0078,.0028),"can",.0007,(0,0,-12))
    box((0,-.0103,.002),(.012,.0021,.0011),"sky",.00034)
    part("Fastener")
    for y in (-.054,-.032,-.01):
        link((0,y,0),(0,y+.013,0),.073,"wrapblue",.0715,20,.0014)
    box((0,-.024,.072),(.046,.036,.004),"can",.0015,(0,0,-6))
    box((0,-.024,.074),(.037,.025,.002),"wrapblue",.0006,(0,0,-6))


def sleep_bag():
    part("SleepingRoll")
    link((-.166,0,0),(.166,0,0),.078,"army",steps=24,edge=.008)
    parts = [-.154,-.118,-.083,-.045,-.012,.025,.061,.099,.139]
    for i, x in enumerate(parts):
        r = .082 + math.cos(i*1.52)*.003
        link((x-.0165,.0012,0),(x+.0175,-.0015,.0015),r,
             "canvas" if i%3==1 else "olive",r+.0009,20,.0043)
    for side in (-1,1):
        for i in range(7):
            x = .149 + .0048*i
            link((side*x,0,0),(side*(x+.0067),0,0),.079-i*.0092,
                 ["army","canvas","olive"][i%3],steps=28,edge=.0017)
        link((side*.171,0,0),(side*.186,0,0),.009,"glove")
    box((0,-.084,.009),(.093,.002,.049),"textile",.0014,(-7,0,0))
    type_on("СПАЛЬНИК",(0,-.087,.015),.079,"print")
    type_on("№ 084 / 3",(0,-.0857,-.001),.051,"redprint")
    for i in range(12):
        box((-.041+i*.0073,-.0868,-.01),(.0048,.0012,.0014),"chalk",0)
    part("RollStraps")
    for x in (-.103,.103):
        link((x-.014,0,0),(x+.014,0,0),.088,"belt",steps=26,edge=.001)
        box((x,-.086,.024),(.042,.014,.037),"tarnish",.003,(-18,0,0))
        box((x,-.093,.025),(.027,.008,.021),"glove",.0012,(-18,0,0))
        box((x,-.092,-.005),(.025,.01,.067),"leather",.002,(-3,0,0))
        for i in range(3):
            oval((x,-.098,-.011-i*.009),(.0028,.0019,.0028),"palm")
    part("BedSheet")
    box((0,.317,0),(.369,.634,.019),"army",.008)
    for i in range(10):
        y = .034 + i*.0613
        box((0,y,.012),(.356,.061,.024),"olive" if i%2 else "canvas",.011)
    for sign in (-1,1):
        box((sign*.174,.317,.011),(.014,.63,.021),"belt",.004)
        box((sign*.172,.317,.021),(.003,.628,.007),"tarnish",.0018)


def torch():
    part("PocketTorch")
    link((0,-.097,0),(0,.045,0),.032,"graphite",steps=24,edge=.002)
    link((0,-.105,0),(0,-.081,0),.034,"black",steps=20,edge=.0031)
    link((0,.039,0),(0,.077,0),.034,"tin",.046,20,.002)
    link((0,.072,0),(0,.110,0),.046,"olive",steps=24,edge=.003)
    link((0,.103,0),(0,.113,0),.0468,"rim",steps=24,edge=.0019)
    link((0,.109,0),(0,.114,0),.042,"lens",steps=24)
    link((0,.111,0),(0,.117,0),.011,"light",steps=16)
    for i in range(10):
        y = -.078+.0071*i
        link((0,y,0),(0,y+.0029,0),.0335,"shade",steps=20,edge=.00055)
    for i in range(12):
        a = i * math.tau/12
        pos = (.046*math.sin(a),.089,.046*math.cos(a))
        box(pos,(.0022,.020,.0018),"tarnish",.0005,(0,math.degrees(a),0))
    box((0,.012,.030),(.032,.041,.013),"black",.0026)
    box((0,.012,.036),(.022,.034,.005),"palm",.0011)
    part("Switch")
    box((0,0,0),(.021,.017,.007),"redcap",.002)
    for i in range(3):
        box((0,(i-1)*.004,.003),(.017,.0018,.0016),"orange",.00053)
    part("Indicator")
    oval((.019,.012,.029),(.0034,.0042,.0038),"light")


def rattle():
    part("Rattle")
    lathe([(-.051,.035),(-.048,.038),(.04,.038),(.047,.0365),(.052,.035)],"can")
    for z in (-.049,-.038,-.023,-.010,.012,.023,.041,.05):
        bead(z,.0378,.0018,"rim",26)
    for z in (-.022,.028):
        ring(z,.0396,.017,"blue",28)
    for i in range(5):
        a = math.tau*i/5
        x, y = math.sin(a)*.021,math.cos(a)*.021
        link((x,y,.049),(x,y,.055),.0078,"tarnish",steps=6)
        link((x,y,.054),(x,y,.056),.005,"steel",steps=8)
    for i in range(4):
        x, z = (i-1.5)*.011,math.cos(i*1.8)*.005
        box((x,-.038,z),(.004,.006,.019),"graphite",.00085,(0,-15,2))
    link((0,-.03,.057),(0,.033,.059),.0052,"leather")
    link((0,-.032,.057),(0,.031,.061),.0032,"ribbon")
    ring(.056,.013,.009,"rust",16)


def carry():
    part("Cradle")
    oval((-.073,-.015,-.018),(.033,.065,.060),"glove",(1,0,9))
    oval((-.085,-.006,-.013),(.020,.053,.048),"leather",(13,0,4))
    oval((-.089,-.045,-.032),(.043,.047,.049),"palm",(-7,-5,9))
    box((-.092,-.041,-.020),(.025,.038,.058),"glove",.008,(0,-8,-16))
    seam((-.107,-.048,-.04),(-.104,-.041,.005))
    seam((-.097,.002,-.038),(-.1,.012,.02))
    for i in range(4):
        z=.019-i*.024
        finger([(-.066,.023,z),(-.041,.050,z+.004),(-.009,.060,z+.006),(.016-.006*abs(i-1),.057,z+.004)],
               [.015,.013,.0117,.0105],"skin" if i==0 else "glove")
    oval((-.065,-.042,-.021),(.025,.031,.033),"leather",(8,12,16))
    finger([(-.07,-.044,-.018),(-.054,-.057,.001),(-.035,-.058,.014),(-.014,-.054,.0215)],
           [.022,.018,.0148,.0128],"skin",((-.014,-.064,.026),(.0095,.004,.0076),(18,-9,12)))


def touch():
    # The ungloved fingertip is 190 mm forward of the cuff.
    part("Touch")
    link((0,-.013,0),(0,.039,-.002),.042,"palm",.045,14,.002)
    link((0,.003,0),(0,.019,-.001),.045,"glove",.046,14,.001)
    link((0,.016,-.001),(0,.019,-.001),.0464,"goldthread",.046,14,.0003)
    oval((.002,.064,-.003),(.052,.073,.028),"glove",(1,0,0))
    oval((-.004,.071,-.011),(.047,.054,.023),"palm")
    oval((0,.069,.009),(.049,.048,.019),"leather",(0,4,-4))
    box((0,.054,.025),(.062,.009,.006),"palm",.002,(0,3,-8))
    box((-.022,.049,.029),(.009,.009,.003),"goldthread",.001,(0,4,-8))
    for j in range(6):
        box((-.032+j*.012,.082,.026-j*.0006),(.007,.0016,.0015),
            "goldthread",.0002,(0,4,-8))
    for i in range(3):
        x=-.039+i*.025
        y=.125+i*.005
        finger([(x,.094,.003),(x-.002,y,-.005),(x+.003,y+.009,-.039),(x+.008,y-.01,-.054)],
               [.0152,.0131,.0112,.0098])
        oval((x,.104,.007),(.014,.018,.012),"palm")
        seam((x-.009,.115,.008),(x+.008,.118,.007))
    finger([(.036,.096,.003),(.043,.136,.004),(.043,.162,.003),(.043,.18,-.002)],
           [.0152,.0127,.011,.0102],"skin",((.043,.18,.0066),(.0071,.0082,.003),(-15,3,-5)))
    link((.042,.149,.003),(.043,.155,.003),.0118,"glove",.0116,12,.0003)
    oval((.038,.052,-.014),(.029,.039,.022),"palm",(14,0,-12))
    finger([(.048,.051,-.017),(.071,.077,-.029),(.065,.098,-.047),(.044,.109,-.052)],
           [.0195,.0164,.015,.013],"skin",((.042,.117,-.049),(.01,.004,.0076),(28,12,-24)))


def pinch():
    part("Pinch")
    oval((.083,-.018,-.022),(.056,.037,.053),"glove",(19,-17,16))
    oval((.105,-.051,-.041),(.048,.045,.045),"palm",(0,15,4))
    oval((.103,-.041,-.017),(.036,.038,.037),"leather")
    box((.114,-.065,-.012),(.048,.029,.021),"glove",.006,(0,3,-19))
    seam((.087,-.066,0),(.125,-.080,0))
    seam((.093,-.059,.010),(.124,-.054,.001))
    finger([(.074,.006,.011),(.047,.031,.021),(.019,.032,.016),(.003,.022,.005)],
           [.0154,.0138,.0119,.0107],"skin",((.002,.027,.012),(.008,.0065,.0041),(16,28,12)))
    for i in range(3):
        z=-.009-i*.022
        finger([(.071,.011,z),(.041,.023,z),(.028,.009,z-.004),(.043,-.004,z-.006)],
               [.014,.013,.0115,.0103])
    oval((.064,-.037,-.014),(.030,.029,.028),"leather")
    finger([(.072,-.042,-.011),(.045,-.042,-.002),(.023,-.031,.003),(.004,-.019,-.0002)],
           [.022,.0175,.014,.012],"skin",((.004,-.029,.005),(.009,.0041,.0078),(16,20,-28)))


def tighten():
    part("ThreadGrip")
    oval((.074,-.028,-.012),(.048,.044,.046),"glove",(10,-3,19))
    oval((.090,-.064,-.029),(.043,.044,.044),"palm",(0,10,26))
    oval((.075,-.033,.013),(.038,.037,.027),"leather",(5,-12,14))
    seam((.063,-.051,.032),(.095,-.039,.037))
    for i in range(4):
        x,z = .034+i*.019,.009-i*.018
        finger([(x,-.008,z),(x-.008,.016,z+.014),(x-.028,.026,z+.009),(x-.036,.012,z-.008)],
               [.014,.0124,.0114,.0096],"skin" if i==0 else "glove")
    finger([(.071,-.042,.002),(.045,-.031,.009),(.022,-.021,.001),(.003,-.014,-.007)],
           [.019,.016,.014,.012],"skin",((.003,-.024,-.003),(.008,.0042,.007),(23,19,-13)))


def map_grip():
    part("PaperPalm")
    oval((.036,.005,-.022),(.041,.032,.058),"glove",(4,-18,0))
    oval((.045,-.012,-.036),(.037,.032,.046),"leather",(10,-38,3))
    oval((.022,-.017,-.01),(.029,.024,.044),"glove",(12,-32,7))
    oval((.061,-.026,-.06),(.042,.039,.048),"palm",(0,18,-14))
    oval((.053,-.042,-.059),(.032,.021,.034),"glove",(6,-26,-17))
    box((.069,-.051,-.052),(.044,.018,.033),"leather",.006,(-4,37,8))
    seam((.048,-.061,-.049),(.076,-.063,-.069))
    link((.064,-.059,-.058),(.064,-.063,-.058),.0062,"button",steps=14)
    for i in range(4):
        z=.019-i*.023
        length=.009*abs(i-1)
        finger([(.028,.018,z),(.004,.037,z+.008),(-.029+length,.032,z+.012),
                (-.056+length,.019,z+.013)],
               [.0155,.0133,.0117,.0107],"skin" if i==0 else "glove")
    seam((.046,-.034,.007),(.057,-.034,-.02))
    seam((.048,-.04,-.026),(.034,-.046,-.008))
    link((.025,-.054,-.041),(.049,-.057,-.027),.002,"palm")
    seam((.027,-.055,-.04),(.048,-.059,-.028))
    part("PaperThumb")
    oval((.02,-.029,-.011),(.026,.023,.032),"leather",(0,-16,11))
    finger([(.022,-.033,-.017),(.006,-.028,.002),(-.016,-.021,.016),(-.037,-.013,.028)],
           [.023,.019,.016,.0131],"skin",((-.036,-.027,.027),(.008,.0024,.0066),(-10,28,-14)))
    link((0,-.026,.007),(-.004,-.024,.009),.019,"palm",.017,steps=14)
    seam((.011,-.042,.006),(-.002,-.038,.017))


if __name__ == "__main__":
    bottle()
    tin(False)
    tin(True)
    spoon()
    cup(True)
    cup(False)
    kitchen()
    medicine()
    wraps()
    sleep_bag()
    torch()
    rattle()
    carry()
    touch()
    pinch()
    tighten()
    map_grip()
    forge.export()
