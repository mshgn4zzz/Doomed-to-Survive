"""Rebuild stylised stage props with Blender, in background mode."""
import bpy
import bmesh
import math
import struct
from mathutils import Vector
from pathlib import Path

if not bpy.app.background:
    raise RuntimeError("Run as a Blender background job")

target = Path(__file__).resolve().parents[1] / "Assets/Content/Resources/Paper/Props.bytes"
target.parent.mkdir(exist_ok=True, parents=True)
bpy.ops.wm.read_factory_settings(use_empty=True)
groups = {}
palette = {
    "graphite": ("253040", .47), "oxide": ("434e60", .77), "nickel": ("8795a1", .93),
    "black": ("111722", .3), "teal": ("356365", .49), "gold": ("ca9046", .79),
    "glow": ("ffe499", .95), "frost": ("e7eff3", .97), "steel": ("596773", .79),
    "walnut": ("793f2a", .24), "cherry": ("9a502a", .33), "grain": ("ce8646", .24),
    "wine": ("b53d32", .36), "rust": ("ae522b", .55), "cream": ("d2bf92", .23),
    "glove": ("493e39", .12), "palm": ("302d30", .17), "goldthread": ("ac8057", .12),
    "leather": ("745844", .21), "sleeve": ("253d46", .13), "fold": ("37565b", .12),
    "ribbon": ("d67e42", .15), "skin": ("d19467", .14), "nail": ("f3b982", .14),
    "button": ("292935", .37), "bright": ("e3d2a0", .33),
}

def part(name):
    global bucket
    bucket = groups.setdefault(name, [])

def record(obj, ink, softness=0):
    obj.name=ink
    if softness:
        b = obj.modifiers.new("Light catching edge", "BEVEL")
        b.width = softness
        b.segments = 2
        b.limit_method="ANGLE"
        b.angle_limit=.47
        b.use_clamp_overlap = True
    bucket.append((obj,ink))
    return obj

def surface(vertices, faces, ink, bevel=0):
    mesh=bpy.data.meshes.new("Facet")
    mesh.from_pydata(vertices,[],faces)
    mesh.update()
    bm=bmesh.new()
    bm.from_mesh(mesh)
    bmesh.ops.recalc_face_normals(bm, faces=list(bm.faces))
    bm.to_mesh(mesh)
    bm.free()
    obj=bpy.data.objects.new(ink,mesh)
    bpy.context.collection.objects.link(obj)
    return record(obj,ink,bevel)

def profile(points, width, ink, edge=.002, x=0, plane=0):
    n=len(points)
    vs=[]
    for d in (-width/2,width/2):
        for a,b in points:
            vs.append(((x+d,a,b),(a,x+d,b),(a,b,x+d))[plane])
    fs=[list(reversed(range(n))),list(range(n,n*2))]
    fs.extend((i,(i+1)%n,n+(i+1)%n,n+i) for i in range(n))
    return surface(vs,fs,ink,edge)

def box(pos, size, ink, edge=.001, angle=(0,0,0)):
    x,y,z=size
    obj=profile([(-y/2,-z/2),(y/2,-z/2),(y/2,z/2),(-y/2,z/2)],x,ink,edge)
    obj.location=pos
    obj.rotation_euler=tuple(math.radians(v) for v in angle)
    return obj

def link(a,b,r,ink,end=None,steps=12,edge=.0008):
    a=Vector(a)
    b=Vector(b)
    if end is None:end=r
    dist=(b-a).length
    coords=[]
    for z,rad in ((0,r),(dist,end)):
        for i in range(steps):
            angle=math.tau*i/steps
            coords.append((math.cos(angle)*rad,math.sin(angle)*rad,z))
    faces=[list(reversed(range(steps))),list(range(steps,2*steps))]
    faces.extend((i,(i+1)%steps,steps+(i+1)%steps,steps+i) for i in range(steps))
    obj=surface(coords,faces,ink,edge)
    obj.location=a
    obj.rotation_mode='QUATERNION'
    obj.rotation_quaternion=(b-a).to_track_quat('Z','Y')
    return obj

def oval(p, radii, ink, angle=(0,0,0)):
    bpy.ops.mesh.primitive_uv_sphere_add(segments=16,ring_count=10,radius=1,location=p)
    obj=bpy.context.object
    obj.scale=radii
    obj.rotation_euler=tuple(math.radians(v) for v in angle)
    return record(obj,ink)

def bolt(y,z,r=.005,w=.069):
    link((-w*.5,y,z),(w*.5,y,z),r,"black",steps=10)
    link((-w*.51,y,z),(w*.51,y,z),r*.63,"nickel",steps=8,edge=.00025)
    box((0,y,z),(w*1.04,r*1.22,r*.32),"graphite",.0001,(32,0,0))

def sights(rear, end, top, base,paint="gold"):
    box((0,rear,base+.004),(.054,.021,.009),"graphite",.0017)
    for s in [-1,1]:
        box((s*.017,rear,(base+top)/2),(.015,.018,top-base),"black",.0022)
        box((s*.016,rear-.0091,top-.0045),(.005,.0019,.0045),"glow",.0007)
    box((0,end,base+.005),(.023,.026,.01),"black",.0017)
    box((0,end,(base+top)/2),(.008,.015,top-base),"graphite",.0016)
    box((0,end-.0076,top-.003),(.005,.002,.006),paint,.0007)

def finger(knots, girths, pad="glove", nail=None):
    """Three phalanges with the pads turned toward the grasped object."""
    for i, (start, end) in enumerate(zip(knots, knots[1:])):
        ink = ["glove", "leather", pad][i]
        link(start, end, girths[i], ink, girths[i+1], 10, .0009)
        oval(start, (girths[i]*1.05, girths[i]*1.03, girths[i]), ink)
    oval(knots[-1], (girths[-1],girths[-1]*1.07,girths[-1]), pad)
    if nail:
        pos, radius, angles = nail
        oval(pos, radius, "nail", angles)


def seam(start, end, ink="goldthread"):
    a = Vector(start)
    d = Vector(end)-a
    for i in range(5):
        link(a + d*i*.2,a + d*(i+.58)*.2,.00115,ink,steps=6,edge=0)


def grip(long=False):
    w=.047
    profile([(-.059,-.069),(.004,-.071),(.035,.058),(.008,.079),(-.029,.073)],w,"black",.006)
    profile([(-.055,-.065),(-.001,-.064),(.025,.051),(-.022,.052)],w+.005,
            "graphite" if long else "walnut",.006)
    for i in range(11):
        z=-.05+i*.009
        box((0,-.015+z*.22,z),(.054,.042,.003),"black" if long else "cherry",.001,(-6,0,0))
    bolt(-.02,-.045,.004,.056)
    bolt(.0,.032,.004,.056)
    link((0,.024,.002),(0,.08,.008),.006,"graphite",.005)
    link((0,.08,.008),(0,.087,.054),.005,"graphite")
    link((0,.04,.056),(0,.046,.026),.006,"black")
    link((0,.046,.026),(0,.056,.021),.005,"steel",.003)

def pistol():
    part("Pistol")
    grip()
    profile([(-.061,.05),(-.05,.081),(.19,.084),(.169,.047),(.065,.039),(.04,.033),
             (.023,.038),(-.031,.055)],.057,"teal",.005)
    box((0,.077,.064),(.059,.19,.018),"graphite",.003)
    link((0,.124,.091),(0,.209,.091),.017,"steel",steps=18)
    link((0,.209,.091),(0,.211,.091),.012,"black",steps=18)
    box((0,-.054,.077),(.032,.024,.037),"black",.004,(-28,0,0))
    for p in [(-.022,.059,.006),(.032,.055,.004)]:
        bolt(*p,.061)
    box((-.031,.021,.072),(.009,.051,.011),"gold",.002)
    part("Pistol.Mag")
    box((0,-.026,-.074),(.051,.07,.011),"graphite",.002,(-3,0,0))
    profile([(-.051,-.073),(.000,-.073),(.028,.046),(-.012,.045)],.035,"oxide",.002)
    profile([(-.045,-.065),(-.026,-.065),(.001,.036),(-.011,.036)],.038,"steel",.0012)
    for i in range(6):
        z=-.053+i*.015
        y=-.015+z*.22
        link((-.019,y,z),(.019,y,z),.0033,"black",steps=9,edge=.00025)
        if i<4:
            link((-.0192,y,z),(.0192,y,z),.002,"gold",steps=8,edge=.0002)
    for side in (-1,1):
        box((side*.016,.006,.045),(.006,.044,.014),"graphite",.0009,(-5,0,0))
    link((0,-.014,.045),(0,.018,.045),.009,"gold")
    link((0,.018,.045),(0,.029,.045),.009,"bright",.005)
    link((0,-.016,.045),(0,-.014,.045),.0095,"cream")
    part("Pistol.Slide")
    profile([(-.056,.077),(-.056,.101),(-.046,.117),(.171,.116),(.199,.105),
             (.199,.08),(.191,.075)],.056,"oxide",.004)
    box((0,.064,.115),(.038,.222,.006),"steel",.002)
    for s in [-1,1]:
        box((.028*s,.079,.102),(.003,.19,.003),"nickel",.0006)
        for i in range(8):
            box((.028*s,-.048+i*.007,.092),(.003,.0033,.028),"graphite",.0005,(19,0,0))
        for i in range(4):
            box((.028*s,.148+i*.008,.09),(.003,.004,.02),"black",.0007,(17,0,0))
    box((0,-.056,.088),(.039,.003,.022),"black",.001)
    box((0,-.058,.09),(.024,.002,.012),"steel",.002)
    box((.009,.063,.117),(.031,.055,.004),"black",.001)
    box((.01,.045,.119),(.027,.009,.003),"graphite",.001)
    part("Pistol")
    box((.01,.071,.1187),(.025,.037,.0026),"steel",.00095)
    box((.011,.055,.1194),(.024,.005,.0028),"nickel",.0004)
    for side in (-1,1):
        box((side*.0287,.084,.057),(.003,.084,.0025),"walnut",.0004)
    part("Pistol.Slide")
    for x in (-.011,-.006,-.001):
        box((x,.123,.1184),(.002,.059,.001),"graphite",.0003)
    sights(-.031,.185,.139,.118,"wine")
    for n in range(3):
        box((-.022+n*.01,-.057,.104),(.006,.002,.002),"cream",.0003)

def stock():
    profile([(-.303,-.002),(-.31,.072),(-.097,.094),(-.051,.086),(-.04,.05),
             (-.093,.049),(-.138,.052),(-.232,.013)],.055,"walnut",.006)
    profile([(-.29,.041),(-.296,.063),(-.124,.083),(-.151,.053),(-.232,.023)],.057,"cherry",.004)
    box((0,-.304,.034),(.06,.018,.087),"palm",.003)
    for i in range(3):
        box((0,-.107+.009*i,.072),(.058,.006,.045),"graphite",.001,(-6,0,0))
    bolt(-.153,.069,.004,.06)

def rifle():
    part("Carbine")
    grip(True)
    stock()
    profile([(-.075,.046),(-.071,.11),(-.016,.134),(.22,.128),(.225,.053),(.164,.038),
             (.064,.041)],.064,"graphite",.004)
    box((0,.095,.102),(.066,.232,.029),"oxide",.0023)
    link((0,-.027,.109),(0,.19,.109),.033,"oxide",steps=12,edge=.0031)
    for i in range(6):
        box((0,-.05+i*.021,.103),(.068,.005,.037),"steel",.001,(13,0,0))
    box((0,.11,.14),(.034,.12,.008),"black",.001)
    for i in range(10):
        box((0,.06+.011*i,.145),(.041,.006,.005),"steel",.0008)
    for y,z in [(-.033,.072),(.011,.081),(.103,.061),(.188,.054)]:
        bolt(y,z)
    box((-.035,.095,.078),(.007,.112,.012),"steel",.002,(5,0,0))
    box((-.038,.14,.08),(.006,.023,.019),"wine",.002)
    link((0,.165,.099),(0,.56,.099),.0165,"graphite",steps=16)
    link((0,.195,.125),(0,.385,.125),.013,"oxide")
    profile([(.185,.061),(.192,.091),(.25,.095),(.36,.087),(.379,.071),(.345,.045),
             (.227,.046)],.069,"cherry",.004)
    box((0,.269,.121),(.059,.159,.036),"walnut",.006)
    for i in range(7):
        box((0,.209+i*.022,.119),(.061,.007,.012),"black",.0017,(9,0,0))
        box((0,.225+i*.021,.066),(.071,.004,.03),"walnut",.001,(15,0,0))
    for y in [.187,.355,.383,.457,.525]:
        link((0,y,.099),(0,y+.014,.099),.022,"steel",steps=16)
    link((0,.535,.099),(0,.613,.099),.023,"oxide",steps=14)
    link((0,.613,.099),(0,.614,.099),.016,"black",steps=16)
    for y in [.557,.574,.591]:
        box((0,y,.105),(.047,.01,.01),"black",.001)
    profile([(.442,.096),(.455,.145),(.475,.148),(.463,.096)],.024,"graphite",.002)
    sights(.004,.462,.171,.143,"glow")
    box((-.033,.112,.108),(.006,.116,.024),"black",.003)
    box((-.035,.111,.094),(.005,.126,.004),"steel",.0009)
    box((-.034,.094,.069),(.004,.062,.007),"black",.0015)
    for x in (-.034,.034):
        link((x,.013,.105),(x*1.065,.013,.105),.008,"black",.007)
        link((x*1.05,.013,.105),(x*1.09,.013,.105),.005,"steel")
    part("Carbine.Bolt")
    link((-.034,.154,.108),(-.079,.154,.108),.008,"black",.009)
    box((-.073,.154,.108),(.019,.024,.022),"graphite",.004)
    box((-.0375,.132,.108),(.006,.061,.019),"steel",.002)
    box((-.039,.158,.108),(.006,.011,.019),"nickel",.0008)
    for i in range(5):
        box((-.075,.147+i*.0037,.108),(.021,.0015,.019),"oxide",.0006,(4,0,0))
    part("Carbine.Mag")
    profile([(.083,.054),(.172,.054),(.188,-.035),(.224,-.103),(.149,-.14),
             (.105,-.061)],.049,"teal",.004)
    for i in range(4):
        y=.099+i*.016
        profile([(y,.031),(y+.006,.031),(y+.021,-.045),(y+.052,-.102+i*.006),
                 (y+.045,-.104+i*.006),(y+.014,-.049)],.051,"graphite",.001)
    box((0,.184,-.122),(.054,.09,.013),"oxide",.002,(25,0,0))
    box((0,.158,-.064),(.054,.09,.023),"cream",.002,(14,0,0))
    box((0,.169,-.069),(.055,.014,.025),"rust",.001,(15,0,0))
    box((0,.128,.045),(.051,.092,.019),"graphite",.002)
    link((-.009,.09,.054),(-.009,.147,.054),.0098,"gold",.0093)
    link((-.009,.147,.054),(-.009,.174,.054),.0093,"bright",.0038)
    link((-.009,.085,.054),(-.009,.091,.054),.0105,"cream")
    for x in (-.022,.022):
        box((x,.115,.056),(.006,.057,.014),"steel",.001)
    for i in range(4):
        box((0,.117+i*.013,.023),(.052,.006,.003),"nickel",.0008)

def pump():
    part("Pump")
    grip()
    stock()
    profile([(-.063,.041),(-.083,.076),(-.047,.118),(.171,.118),(.218,.092),
             (.193,.046)],.073,"oxide",.006)
    box((0,.077,.055),(.075,.187,.016),"graphite",.002)
    link((0,.026,.106),(0,.632,.106),.023,"graphite",steps=20)
    link((0,.173,.059),(0,.572,.059),.017,"steel",steps=16)
    link((0,.55,.059),(0,.594,.059),.021,"black")
    link((0,.624,.106),(0,.647,.106),.026,"oxide",steps=18)
    link((0,.647,.106),(0,.648,.106),.02,"black",steps=18)
    for y in [.185,.406,.536]:
        box((0,y,.084),(.05,.022,.079),"graphite",.005)
    box((0,.283,.13),(.017,.699,.007),"steel",.002)
    for i in range(15):
        box((0,.043+.038*i,.132),(.018,.012,.005),"graphite",.001)
    sights(.002,.618,.151,.133,"wine")
    bolt(-.024,.078,.007,.075)
    bolt(.14,.07,.006,.075)
    box((-.038,.048,.095),(.006,.105,.032),"black",.003)
    box((-.042,.044,.094),(.004,.067,.024),"steel",.002)
    for i in range(3):
        y=-.043+.04*i
        link((.049,y,.048),(.049,y,.121),.014,"wine")
        link((.049,y,.108),(.049,y,.122),.015,"gold")
        link((.049,y,.122),(.049,y,.125),.008,"graphite")
    box((.052,0,.071),(.035,.125,.027),"palm",.002)
    box((0,.119,.043),(.064,.119,.011),"black",.003)
    for x in (-.026,.026):
        box((x,.122,.035),(.009,.122,.014),"oxide",.002)
        box((x,.123,.028),(.005,.096,.003),"steel",.0008)
    box((0,.120,.038),(.04,.11,.004),"palm",.001)
    box((0,.083,.034),(.035,.008,.006),"steel",.001)
    box((0,.176,.035),(.041,.025,.009),"graphite",.003)
    part("Pump.Guard")
    link((0,.219,.062),(0,.393,.062),.041,"cherry",.037,16,.003)
    for i in range(12):
        y=.231+i*.013
        link((0,y,.062),(0,y+.006,.062),.042-i*.0003,"walnut",steps=16)
    box((0,.31,.033),(.053,.151,.014),"leather",.003)
    part("Pump.Shell")
    link((0,.079,-.009),(0,.158,-.009),.014,"wine",steps=20)
    link((0,.101,-.009),(0,.107,-.009),.0143,"bright",steps=20)
    link((0,.142,-.009),(0,.145,-.009),.0143,"cream",steps=20)
    link((0,.156,-.009),(0,.159,-.009),.0141,"rust",.0135,steps=20)
    link((0,.159,-.009),(0,.160,-.009),.009,"leather",.008,steps=12)
    link((0,.079,-.009),(0,.093,-.009),.0155,"gold")
    link((0,.078,-.009),(0,.081,-.009),.0165,"bright",steps=20)
    link((0,.077,-.009),(0,.078,-.009),.007,"graphite")
    link((0,.0763,-.009),(0,.077,-.009),.005,"gold")

def knife():
    part("Knife")
    link((0,0,-.091),(0,0,.079),.022,"walnut",.017,10)
    for i in range(10):
        z=-.076+i*.014
        link((0,0,z),(0,0,z+.007),.023-i*.0005,"glove",steps=10)
    link((0,0,-.093),(0,0,-.084),.024,"steel")
    box((0,.004,.079),(.037,.095,.013),"gold",.004,(-8,0,0))
    profile([(-.021,.078),(-.022,.302),(-.015,.348),(.011,.308),(.03,.257),
             (.032,.107),(.021,.097),(.021,.078)],.014,"steel",.0009)
    profile([(-.015,.348),(.012,.311),(.031,.259),(.032,.109),(.025,.109),(.022,.251),
             (.004,.302)],.0145,"frost",.0005)
    profile([(-.014,.104),(-.014,.292),(-.007,.28),(-.004,.26),(-.004,.104)],.0155,"oxide",.0005)
    for i in range(6):
        box((0,-.021,.13+i*.014),(.015,.006,.007),"graphite",.0006,(18,0,0))
    bolt(.0,.095,.003,.017)

def hatchet():
    part("Hatchet")
    profile([(-.041,-.183),(-.039,-.1),(-.021,.01),(-.01,.167),(-.022,.36),(.022,.36),
             (.035,.167),(.023,-.01),(.01,-.109),(.017,-.178)],.039,"cherry",.008)
    for i in range(13):
        z=-.13+.014*i
        box((0,z*.13,z),(.042,.051,.01),"glove",.003,(6,0,0))
    box((0,.018,.21),(.045,.054,.056),"rust",.003,(4,0,0))
    for i in range(4):
        box((0,.018,.19+.013*i),(.047,.054,.003),"cream",.001,(3,0,0))
    profile([(-.061,.274),(-.06,.354),(.078,.352),(.17,.371),(.176,.303),(.166,.23),(.123,.167),
             (.095,.243),(.064,.269),(.036,.278)],.049,"oxide",.004)
    profile([(.09,.348),(.17,.371),(.176,.30),(.166,.23),(.123,.167),(.107,.217),
             (.126,.269),(.131,.331)],.051,"nickel",.002)
    profile([(.158,.368),(.17,.371),(.176,.303),(.166,.23),(.123,.167),(.118,.182),
             (.154,.235),(.163,.30)],.052,"frost",.0007)
    box((0,-.06,.312),(.054,.015,.082),"graphite",.002)
    for i in range(3):
        box((0,.027+.01*i,.315),(.052,.006,.029),"rust",.001,(-22,0,0))
    bolt(-.012,.302,.008,.057)
    bolt(-.012,.335,.008,.057)

def pipe():
    part("Pipe")
    link((0,0,-.14),(0,0,.526),.023,"steel",steps=16)
    for i in [-.13,.052,.364,.474,.49,.517]:
        link((0,0,i),(0,0,i+.022),.028,"oxide",steps=12)
    link((0,0,.377),(0,0,.438),.037,"rust",steps=8,edge=.002)
    link((0,0,.44),(0,0,.47),.034,"graphite",steps=8,edge=.002)
    for i in range(14):
        z=-.12+i*.014
        link((0,0,z),(0,0,z+.013),.026,"cream" if i%5==1 else "palm")
    for i in range(3):
        link((0,0,.25+i*.018),(0,0,.26+i*.018),.024,"wine")
    oval((0,0,.524),(.034,.034,.034),"steel")
    link((0,0,.524),(0,.109,.524),.03,"oxide",steps=16)
    link((0,.064,.524),(0,.12,.524),.036,"rust",steps=10)
    link((0,.121,.524),(0,.126,.524),.032,"nickel")
    link((0,.126,.524),(0,.127,.524),.023,"black")
    link((0,0,-.141),(0,0,-.14),.018,"black")

def sleeve(start, end):
    a=Vector(start)
    b=Vector(end)
    d=b-a
    link(a,b,.094,"sleeve",.063,12,.006)
    for t,r in [(.42,.091),(.59,.085),(.72,.084),(.81,.078)]:
        link(a+d*t,a+d*(t+.081),r,"fold",r-.014,12,.003)
    link(a+d*.88,b,.071,"palm",.059,12,.002)
    link(a+d*.921,a+d*.943,.074,"ribbon",.072)
    link(a+d*.963,b,.068,"glove",.065)
    link(a+d*.993,b+d*.1,.052,"leather",.048)

def leather_grip(is_trigger):
    part("TriggerPalm" if is_trigger else "Fist")
    # Palm wraps a wider, sloped grip on a firearm. Its index is released.
    heel=-.056 if is_trigger else -.032
    oval((.044,heel,-.017),(.036,.054,.054),"glove",(-13,9,21))
    oval((.058,heel+.007,-.013),(.027,.051,.048),"palm",(-8,24,17))
    oval((.047,heel+.034,-.012),(.021,.048,.050),"leather",(-14,4,-21))
    box((.076,heel+.006,-.013),(.013,.055,.054),"glove",.006,(-14,-3,-9))
    oval((.021,heel-.003,.016),(.039,.035,.035),"glove",(-11,21,24))
    oval((.023,heel-.01,-.013),(.039,.039,.037),"leather",(-14,0,9))
    seam((.081,heel-.019,.009),(.081,heel+.013,.018))
    seam((.079,heel-.012,-.038),(.083,heel+.019,-.034))
    for j in range(3):
        link((.081,heel+.005,-.004+j*.006),(.084,heel+.015,-.003+j*.006),.0011,"leather",steps=7)
    for i in range(4):
        z=.024-.023*i
        end_ink="glove"
        if i==0:
            end_ink="skin"
        y=.026-.003*i
        if is_trigger:
            y+=.005+z*.23
            if i==0:
                finger([(.046,.016,.026),(.034,.051,.034),(.01,.06,.029),(-.003,.049,.026)],
                       [.015,.0125,.011,.0102],"skin",((-.004,.053,.035),(.008,.007,.003),(16,-24,8)))
                continue
        finger([(.047,y-.018,z),(.028,y+.011,z+.002),(-.012,y+.013,z+.002),(-.034,y-.008,z)],
               [.015,.0132,.0116,.0101],end_ink)
        oval((.05,y-.013,z),(.014,.019,.0123),"palm",(0,13,6))
    root=heel-.011
    finger([(.017,root,.013),(-.015,root+.003,.029),(-.036,heel+.022,.033),
            (-.042,heel+.048,.027)],[.024,.019,.015,.013],"skin",
           ((-.054,heel+.047,.028),(.0038,.009,.007),(0,-6,9)))


def catch_magazine():
    # The origin sits on the floorplate. Both hands have a true wrist socket.
    part("MagazineGrip")
    oval((-.046,-.016,-.026),(.039,.048,.044),"glove",(17,0,-13))
    oval((-.067,-.028,-.033),(.031,.048,.041),"palm",(12,-4,-12))
    oval((-.072,-.013,-.024),(.021,.038,.033),"leather",(10,0,-8))
    box((-.092,-.018,-.029),(.009,.038,.04),"glove",.004,(9,3,-11))
    seam((-.095,-.031,-.013),(-.093,-.002,-.009))
    seam((-.096,-.027,-.045),(-.089,.002,-.039))
    for i in range(4):
        z=.001-i*.021
        y=.039-abs(i-1)*.006
        finger([(-.049,.011,z),(-.032,y,z+.003),(-.003,y+.015,z+.003),(.019,y+.009,z+.008)],
               [.014,.012,.011,.0097],"skin" if i==0 else "glove")
    finger([(-.057,-.039,-.026),(-.041,-.052,-.007),(-.027,-.055,.005),
            (-.021,-.05,.026)],[.022,.018,.0148,.0128],"skin",
           ((-.027,-.06,.025),(.0078,.004,.009),(9,-19,-22)))


def feed_shell():
    part("FeedShell")
    oval((.034,-.038,-.049),(.058,.046,.039),"glove",(7,-16,11))
    oval((.047,-.057,-.058),(.046,.041,.039),"palm",(13,-8,13))
    oval((.036,-.018,-.059),(.044,.045,.02),"leather",(4,-14,22))
    box((.048,-.041,-.085),(.046,.04,.008),"glove",.003,(3,-13,28))
    seam((.018,-.036,-.083),(.053,-.023,-.082))
    for i in range(4):
        x=-.009+.021*i
        y=.028-.009*i
        finger([(x,-.013,-.041),(x-.012,y-.009,-.032),(x-.007,y+.003,-.02),(x+.008,y-.004,-.016)],
               [.0135,.012,.0108,.0094],"skin" if i==0 else "glove")
    finger([(.053,-.046,-.033),(.041,-.061,-.021),(.018,-.061,-.008),(.002,-.052,-.002)],
           [.023,.018,.0148,.012],"skin",((.002,-.057,-.014),(.009,.007,.004),(-28,-14,-9)))


def support():
    part("Support")
    oval((-.031,-.015,-.048),(.049,.067,.028),"glove",(7,5,-11))
    oval((-.048,-.035,-.054),(.041,.045,.029),"leather",(18,6,6))
    oval((-.049,.009,-.025),(.026,.05,.034),"palm",(24,5,-3))
    finger([(-.047,-.023,-.022),(-.057,.011,.007),(-.052,.042,.022),(-.046,.072,.028)],
           [.023,.018,.015,.0128],"skin",((-.057,.072,.031),(.0035,.009,.007),(4,16,-7)))
    for i in range(4):
        y=.038-i*.024
        finger([(-.002,y,-.047),(.031,y+.003,-.042),(.052,y+.003,-.016),(.046,y-.002,.009)],
               [.015,.013,.0118,.0106],"skin" if i==0 else "glove")
    seam((-.072,-.03,-.034),(-.07,.009,-.015))
    seam((-.07,-.052,-.049),(-.082,-.032,-.032))

def offer_hand():
    part("OpenPalm")
    link((0,-.013,0),(0,.031,0),.044,"palm",.041,12,.003)
    link((0,.001,0),(0,.015,0),.046,"glove",.046,12,.002)
    link((0,.013,0),(0,.017,0),.046,"goldthread",.045,12,.0003)
    oval((.002,.066,-.004),(.055,.067,.027),"glove",(1,0,0))
    oval((.004,.074,-.014),(.052,.049,.021),"palm")
    oval((-.004,.071,.011),(.045,.047,.015),"leather",(0,4,-4))
    box((0,.052,.025),(.062,.009,.006),"palm",.002,(0,3,-8))
    box((-.022,.049,.029),(.009,.009,.003),"goldthread",.001,(0,4,-8))
    for j in range(6):
        box((-.032+j*.012,.082,.026-j*.0006),(.007,.0016,.0015),
            "goldthread",.0002,(0,4,-8))
    for x,dx,length,drop in [(-.039,-.021,.067,.034),(-.014,-.008,.088,.028),
                              (.012,.003,.095,.023),(.037,.013,.087,.015)]:
        base=Vector((x,.098-abs(x)*.13,.003))
        flex=base+Vector((dx*.64,length*.50,.005))
        joint=base+Vector((dx*.91,length*.79,-drop*.23))
        tip=base+Vector((dx,length,-drop))
        link(base,flex,.0148,"glove",.0121,10,.0014)
        oval(base,(.015,.021,.013),"leather")
        oval(flex,(.0123,.014,.012),"palm")
        link(flex,joint,.0117,"leather",.0104,10,.0016)
        oval(joint,(.0105,.012,.0108),"glove")
        ink="glove"
        if x>.02:ink="skin"
        link(joint,tip,.0102,ink,.0091,10,.0006)
        oval(tip,(.0091,.011,.0091),ink)
        if ink=="skin":
            oval(tip+Vector((0,.001,.0068)),(.0067,.009,.003),"nail",(-25,0,-12))
    oval((.045,.055,-.008),(.023,.037,.023),"leather",(13,0,-25))
    link((.046,.048,-.008),(.076,.097,-.018),.019,"glove",.015,12,.002)
    oval((.075,.096,-.019),(.015,.018,.016),"leather")
    link((.075,.095,-.019),(.079,.119,-.039),.013,"skin",.012)
    oval((.079,.119,-.039),(.012,.013,.012),"skin")
    oval((.088,.12,-.033),(.004,.009,.008),"nail",(-26,18,0))

def casing():
    part("Casing")
    link((0,0,0),(0,0,.038),.008,"gold",.007)
    link((0,0,0),(0,0,.003),.009,"nickel")
    link((0,0,.038),(0,0,.039),.006,"black")

def export():
    bpy.context.view_layer.update()
    graph=bpy.context.evaluated_depsgraph_get()
    with target.open("wb") as file:
        file.write(b"L9PM")
        file.write(struct.pack("<I",len(groups)))
        for key,objects in groups.items():
            vertices={}
            indices=[]
            for obj,ink in objects:
                evalobj=obj.evaluated_get(graph)
                mesh=evalobj.to_mesh()
                mesh.calc_loop_triangles()
                matrix=evalobj.matrix_world
                nm=matrix.inverted_safe().transposed().to_3x3()
                hexcode, rough=palette[ink]
                col=bytes.fromhex(hexcode)+bytes([int(255*rough)])
                for tri in mesh.loop_triangles:
                    if tri.area <= 1e-13 or tri.normal.length_squared < .98:
                        continue
                    normal=(nm @ tri.normal).normalized()
                    for i in reversed(tri.vertices):
                        pos=matrix @ mesh.vertices[i].co
                        litnormal=normal
                        if len(mesh.vertices)==146 or obj.get("smooth_skin"):
                            litnormal=(nm @ mesh.vertices[i].normal).normalized()
                        data=struct.pack("<6f",pos.x,pos.z,pos.y,litnormal.x,litnormal.z,litnormal.y)+col
                        if data not in vertices:
                            vertices[data]=len(vertices)
                        indices.append(vertices[data])
                evalobj.to_mesh_clear()
            assert len(vertices)<65535
            ident=key.encode()
            file.write(struct.pack("<B",len(ident))+ident)
            file.write(struct.pack("<II",len(vertices),len(indices)))
            file.write(b''.join(vertices.keys()))
            file.write(struct.pack("<%dH"%len(indices),*indices))
            print(key,len(vertices),"vertices,",len(indices)//3,"triangles")
    print("Wrote",target)

if __name__ == "__main__":
    pistol()
    rifle()
    pump()
    knife()
    hatchet()
    pipe()
    leather_grip(False)
    leather_grip(True)
    support()
    catch_magazine()
    feed_shell()
    part("Sleeve")
    sleeve((0,-.48,0),(0,0,0))
    casing()
    offer_hand()
    export()
