"""Body-space controls for swinging the illustrated arms out of the way.

Each row is expressed in a 500-unit pose, Y from the crown and X from the
loaded sprite pivot. These coordinates stay independent of sheet packing.
The last two columns locate the inside edge of a sleeve or the wrist that
crosses the front of the shirt. The knee and tail have their own limits.
"""
import numpy as np


FRONT = [
    (124,-36,37,-31,39),(137,-39,45,-27,44),(153,-40,47,-28,43),
    (164,-39,44,-26,40),(182,-35,35,-28,32),(199,-29,30,-25,27),
    (213,-34,33,-29,30),(227,-43,43,-39,40),(240,-49,48,-46,45),
    (251,-52,52,-48,48),(267,-55,56,-51,53),(280,-55,55,-52,53)
]
BACK = [
    (124,-33,33,-39,35),(136,-41,43,-37,33),(156,-39,44,-28,32),
    (175,-35,35,-28,29),(196,-26,31,-22,27),(210,-28,36,-24,31),
    (230,-39,47,-35,43),(249,-47,55,-43,52),(264,-51,59,-48,55),
    (287,-49,57,-47,58)
]
NEAR_WIDE = [
    (127,-28,27,-25,34),(146,-31,44,-8,44),(165,-30,51,-11,52),
    (185,-27,46,-7,44),(200,-24,37,-11,34),(215,-29,35,-17,33),
    (232,-35,38,-30,37),(246,-40,41,-37,44),(263,-42,39,-39,37),
    (278,-38,37,-35,33),(292,-37,38,-35,36)
]
NEAR_SMALL = [
    (126,-22,34,-13,36),(145,-30,44,-5,46),(163,-30,54,-2,53),
    (182,-26,53,1,51),(201,-21,39,1,37),(214,-24,37,2,35),
    (230,-34,44,5,39),(247,-39,49,10,46),(263,-39,52,16,49),
    (282,-35,52,21,49),(295,-31,53,20,50),(309,-26,54,10,52),
    (319,-25,55,-17,52)
]
WIDE = [
    (145,-15,17,-14,18),(157,-19,27,6,31),(174,-20,45,11,45),
    (193,-21,50,8,47),(207,-20,41,12,39),(221,-23,34,4,30),
    (236,-27,36,-8,32),(251,-32,37,-24,36),(271,-37,37,-33,34),
    (287,-38,40,-32,38),(302,-43,46,-39,44),(318,-48,56,-47,56)
]
SMALL = [
    (144,-12,16,-7,19),(158,-18,28,5,32),(177,-23,45,13,48),
    (193,-23,49,13,49),(206,-18,40,11,39),(218,-17,37,12,35),
    (232,-24,35,13,34),(248,-32,37,15,34),(264,-36,42,19,37),
    (280,-36,41,25,38),(297,-31,45,25,40),(315,-23,52,21,52),
    (326,-19,54,4,52)
]
FAR = [
    (131,-23,31,-34,27),(142,-36,35,-35,18),(159,-40,33,-38,14),
    (176,-32,33,-27,10),(195,-21,32,-20,12),(214,-22,33,-18,26),
    (228,-29,37,-26,30),(242,-34,38,-29,35),(258,-34,39,-32,36),
    (277,-37,37,-36,36),(299,-40,37,-39,33)
]
PASS = [
    (136,-30,36,-33,29),(146,-40,32,-41,21),(162,-42,32,-41,9),
    (181,-34,28,-33,9),(197,-30,28,-27,6),(213,-31,28,-28,13),
    (232,-39,32,-33,19),(248,-44,39,-39,26),(260,-48,44,-44,31),
    (279,-47,49,-44,36),(294,-46,48,-44,43),(307,-36,46,-35,45)
]


def sample(points, y):
    p = np.array(points)
    return [np.interp(y, p[:,0], col) for col in p.T[1:]]


def curve(points, x):
    return sample(points, x)[0]


def following(pose,x,y):
    i = int(pose[-1])
    end = 274
    if pose.startswith("Front"):
        coat = FRONT
        left,right,near,far = sample(coat,y)
        hem = 280 + 3*np.sin(.048*x)
        seam = 252 + 2.5*np.cos(.076*x)
        if i==1:
            near = np.maximum(near,curve([(133,-33),(154,-10),(187,-6),(206,-19),(223,-29),(246,-46)],y))
        elif i in (2,3):
            far = np.minimum(far,curve([(149,34),(168,13),(181,3),(195,2),(208,8),(218,30),(232,46)],y))
        else:
            far = np.minimum(far,curve([(218,36),(234,35),(244,29),(255,34),(268,51)],y))
    elif pose.startswith("Away"):
        coat = BACK
        left,right,near,far = sample(coat,y)
        hem = 286 + 3*np.cos(.057*x)
        seam = 247 + 4*np.cos(.098*x)
        end=285
    elif pose.startswith("Near"):
        coat = NEAR_WIDE if i % 2 else NEAR_SMALL
        left,right,near,far = sample(coat,y)
        hem = 276 + 5.5*np.sin(.043*x+.78)
        seam = 249 + .092*x
        end = 309 if i % 2 else 323
        if i==3:
            far=np.minimum(far,curve([(139,29),(164,-3),(186,-15),(213,-6),(225,10),(241,38)],y))
        if i==2:
            hem = curve([(-40,286),(-23,278),(0,274),(11,274),(24,275),(36,280)],x)
            near = np.maximum(near,curve([(244,10),(269,13),(282,19),(297,22),(305,17),(314,10)],y))
        if i==4:
            near=np.minimum(near,14.)
            right=np.maximum(right,curve([(258,43),(269,59),(281,80),(290,85),(311,93)],y))
            far=np.where(y>269,right+6,far)
            hem=279-.125*x
            left=curve([(126,-22),(144,-30),(156,-31),(182,-26),(200,-21),(214,-24),
                        (230,-34),(248,-39),(263,-41),(283,-37),(298,-35),(322,-30)],y)
    elif pose.startswith("Walk"):
        coat = WIDE if i % 2 else SMALL
        left,right,near,far = sample(coat,y)
        hem = 301 - .052*x
        seam = 269 + 5*np.sin(.068*x)
        end = (328,328,311,325)[i-1]
        if i==3:
            far=np.minimum(far,curve([(146,25),(178,2),(197,-16),(214,-1),(239,5),(259,47)],y))
        if i==2:
            right=np.minimum(right,curve([(175,49),(198,53),(220,36),(245,37),(262,38),(282,37),(300,48),(314,53)],y))
            hem=curve([(-39,303),(-22,298),(4,295),(27,297),(47,295)],x)
        if i==4:
            near = np.maximum(near,curve([(150,-19),(218,20),(266,37),(284,45),(300,56),(316,58)],y))
            extra = curve([(260,30),(266,41),(280,58),(295,71),(319,84)],y)
            right = np.maximum(right,extra)
            far = np.where(y>274,right+5,far)
            hem=curve([(-41,298),(-14,295),(8,297),(24,291),(38,282),(51,282)],x)
            left=np.minimum(left,curve([(158,-9),(226,-12),(247,-22),(264,-32),(282,-40),
                                        (296,-36),(320,-31),(329,-30)],y))
    else:
        coat = FAR if i % 2 else PASS
        left,right,near,far = sample(coat,y)
        end = (312,321,312,326)[i-1]
        seam = 249+.025*x
        hem = 284+.052*x
        if i==4:
            extra=curve([(244,36),(257,39),(274,47),(284,59),(302,74),(315,77)],y)
            right=np.maximum(right,extra)
            far=np.where(y>278,curve([(278,33),(288,26),(302,29),(314,35)],y),far)
            hem=curve([(-55,295),(-32,294),(-28,291),(12,294),(25,289),(37,279)],x)
            left=np.minimum(left,curve([(265,-44),(279,-57),(309,-52)],y))
            near=np.where(y>281,left-3,near)
    shirt=np.minimum(x-left,right-x)
    old=np.maximum(near-x,x-far)
    if i % 2 == 1 and pose.startswith(("Walk","Near","Far")):
        knees = {
            'Near1':[(275,-40,37),(285,-37,37),(300,-40,41),(309,-44,44)],
            'Near3':[(274,-36,36),(281,-39,35),(293,-48,41),(309,-56,46)],
            'Walk1':[(275,-33,39),(289,-36,43),(303,-46,50),(317,-50,57)],
            'Walk3':[(276,-33,39),(287,-38,45),(303,-44,53),(318,-52,60)],
            'Far1':[(274,-39,39),(285,-38,39),(296,-41,40),(314,-47,51)],
            'Far3':[(274,-36,35),(284,-43,43),(298,-46,50),(314,-53,57)]
        }
        lo,hi=sample(knees[pose],y)
        clear = np.minimum.reduce([y-275,x-lo,hi-x])
        shirt = np.maximum(shirt,clear)
        old=np.where(clear>0,-41,old)
        shirt = np.where(y>281, np.minimum(x-lo,hi-x),shirt)
    if i == 4 and pose.startswith(("Walk","Near","Far")):
        rear = curve([(247,-36),(265,-39),(285,-38),(299,-35),(316,-32)],y)
        if pose=="Far4":
            rear-=23
        shirt=np.maximum(shirt,np.minimum.reduce([y-281,x-rear,-14-x]))
    if pose[:4] in ("Walk","Near","Far2","Far4") and i % 2 == 0:
        a,b = (225,276)
        if pose.startswith("Walk"):
            a,b = (228,290)
        if pose.startswith("Far"):
            a,b = (221,282)
        tail=curve([(a,-38),(a+7,-36),((a+b)*.5,-28),(b-8,-34),(b,-37)],y)
        if pose in ("Near1","Near2","Near3","Near4","Far1","Far2","Far3","Far4"):
            tail-=5
        inside=(y>a)&(y<b)&(x<tail)&(x>-66)
        old=np.where(inside,-14,old)
        shirt=np.maximum(shirt,np.minimum.reduce([y-a,b-y,x+66,tail-x]))
    if i % 2 and pose.startswith(("Near","Walk","Far")):
        edge, _ = tuft(pose,x,y)
        shirt = np.maximum(shirt, edge)
    return shirt,old,seam,hem,np.minimum(y-coat[0][0],end-y)


def tuft(pose,x,y):
    base=-35
    top=221
    if pose.startswith('Walk'):
        top=232
        base=-32
    if pose.startswith('Far'):
        top=228
        base=-31
    px=x-base
    py=y-top
    left,right=sample([(0,-19,-18),(5,-24,-17),(11,-27,-14),(15,-30,-12),(22,-31,-7),
                       (28,-32,1),(34,-30,3),(43,-23,5),(49,-13,3),(51,-7,0)],py)
    middle=np.minimum.reduce([px-left,right-px,py,51-py])
    tip=(py>=10)&(py<=27)
    edge=np.maximum(middle,np.where(tip,np.minimum(px+33-(py-15)*.29,-px-20),-10))
    tint=np.clip(.476+.128*np.clip((px+32)/14,0,1)+.047*np.sin(.097*py),.456,.658)
    return edge,tint
