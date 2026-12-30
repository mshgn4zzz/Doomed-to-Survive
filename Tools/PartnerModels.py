"""Mila's travel gear and the ammunition cartons shared with the player.
Run blender -b --factory-startup --python-exit-code 1 --python Tools/PartnerModels.py
"""
from pathlib import Path
import sys
import bpy

if not bpy.app.background:
    raise RuntimeError("Run as a Blender background job")

here = Path(__file__).resolve().parent
sys.path.insert(0, str(here))
import Forge as forge
from Forge import part, link, box
from ProvisionModels import type_on, lathe

forge.target = here.parent / "Assets/Content/Resources/Paper/Partner.bytes"
forge.palette.update({
    "board":("ae8c5a",.09), "newedge":("ceb789",.075), "bluepack":("273744",.119),
    "news":("ded0b0",.095), "lot":("39352d",.137), "greenpack":("3b5439",.088),
    "redpack":("802f2e",.14),"brasscap":("b58b48",.42),"neck":("835d31",.37)
})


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
    carton("PistolBox","9 мм","bluepack",.102,.055,.0055,"ПСТ • 08")
    carton("RifleBox","5,45","greenpack",.122,.068,.0051,"ГЖ • 11")
    carton("PumpBox","12/70","redpack",.108,.076,.0081,"№ 3")
    forge.export()
