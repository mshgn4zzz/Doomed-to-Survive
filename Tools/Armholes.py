"""Silhouette, seam and occlusion controls for lifting the two drawn arms off
the shirt. The original sprite sheets stay intact. The binary contains only
geometry masks, no RGB data from the drawings. Coordinates are in the local
frame of each pose, from the top left. Run with Python 3 and numpy.
"""
import numpy as np
from TurnSurfaces import ROOT, STILL, ROWS_OF_ART
from MarchingSleeves import following, tuft
import struct

COLUMNS, ROWS, ACROSS = 153, 241, 4
UPPER, LOWER = .238, .701
OUTPUT = ROOT / 'Paper/Armholes.bytes'
ARMED_STEPS = [pose for row in ROWS_OF_ART[4:] for pose in row]
COATS = STILL + ROWS_OF_ART[1] + ARMED_STEPS


def ease(t):
    t = np.clip(t, 0, 1)
    return t*t*(3-2*t)


def band(points, y):
    p = np.asarray(points)
    return [np.interp(y, p[:,0], col) for col in p.T[1:]]


def curve(points, x):
    return band(points, x)[0]


# height, left side, right side, inside of old left and right sleeves.
# Additional internal spans are needed where a wrist covered the shorts.
COAT = {
    'Idle': [
        (232,81,202,67,234),(245,77,221,89,222),(275,81,218,98,214),
        (302,91,217,99,211),(327,96,211,102,205),(349,97,204,104,197),
        (363,98,205,102,199),(382,91,210,97,206),(403,81,218,85,214),
        (428,70,230,75,225),(448,62,236,66,231),(469,55,244,60,238),
        (490,54,245,58,242),(511,56,241,61,239),(527,57,239,62,237),(551,62,234,61,240)],
    'Turn30': [
        (185,66,141,54,175),(195,63,158,78,172),(209,63,169,88,169),
        (230,65,175,88,171),(246,72,177,89,172),(264,79,167,89,161),
        (279,83,161,89,156),(296,78,161,83,157),(317,72,169,78,164),
        (343,65,181,70,174),(360,59,188,65,181),(386,57,191,67,187),
        (400,55,192,69,186),(414,54,191,68,188),(432,52,189,62,189),(441,51,186,52,188)],
    'Turn60': [
        (185,75,104,50,154),(193,69,126,69,157),(211,63,155,97,174),
        (239,68,173,104,176),(250,75,174,106,177),(268,81,160,103,166),
        (285,81,155,94,160),(303,76,156,93,154),(326,67,161,91,160),
        (347,54,170,87,166),(370,46,173,86,168),(389,45,174,91,169),
        (401,45,173,93,168),(422,48,172,94,167),(436,50,169,87,166),(446,51,167,53,169)],
    'Side': [
        (233,99,141,82,185),(253,92,177,126,186),(275,93,204,144,211),
        (303,97,219,145,226),(320,98,216,145,222),(341,100,202,145,208),
        (367,97,196,141,198),(389,86,195,131,197),(405,79,197,130,201),
        (421,68,199,129,201),(444,62,200,125,203),(468,60,193,119,199),
        (488,62,193,127,201),(511,68,189,131,196),(533,71,184,127,190),(550,73,180,73,190)],
    'Turn120': [
        (185,74,119,48,136),(201,50,134,48,102),(222,43,161,51,101),
        (244,50,174,60,108),(258,60,168,67,108),(276,68,148,77,111),
        (297,70,146,78,116),(308,67,146,73,120),(329,52,151,60,128),
        (345,38,154,44,133),(362,30,155,34,136),(387,28,155,34,145),
        (399,29,157,34,147),(417,31,158,36,146),(434,33,160,35,149),(444,34,161,34,164)],
    'Turn150': [
        (181,63,126,43,154),(195,40,143,41,131),(211,33,144,43,117),
        (236,35,145,49,116),(259,47,134,56,116),(277,55,126,63,118),
        (295,57,130,62,129),(313,48,142,54,135),(339,31,151,37,140),
        (365,21,159,27,153),(387,20,164,26,158),(401,19,165,25,158),
        (427,23,163,28,159),(439,25,163,25,165)],
    'Back': [
        (230,76,199,64,241),(247,58,213,65,195),(266,59,212,80,183),
        (290,68,207,88,180),(319,77,197,88,181),(340,83,190,90,178),
        (357,85,190,92,181),(375,81,196,85,188),(394,70,207,77,203),
        (415,59,220,67,213),(438,49,232,53,226),(459,44,238,49,236),
        (481,42,241,45,238),(503,43,238,46,236),(542,51,232,51,237),(553,54,229,50,237)]
}

# Two seams. The top hem follows the fabric above the waistband. The bottom
# hem overlays the old hand where the thumb overlaps the edge of the thigh.
SEAMS = {
    'Idle': ([(54,444),(141,454),(235,442)],[(54,504),(103,498),(148,504),(190,499),(242,505)]),
    'Turn30': ([(55,351),(117,356),(184,352)],[(54,400),(98,397),(125,401),(158,394),(191,396)]),
    'Turn60': ([(45,351),(75,350),(151,361),(171,356)],[(44,398),(75,394),(132,400),(167,396)]),
    'Side': ([(59,439),(87,433),(152,441),(202,457)],[(63,507),(97,500),(151,499),(191,503)]),
    'Turn120': ([(30,350),(84,346),(133,356),(161,357)],[(30,399),(80,402),(123,397),(159,400)]),
    'Turn150': ([(17,357),(85,345),(153,355)],[(18,399),(81,402),(126,396),(169,398)]),
    'Back': ([(47,457),(135,431),(236,456)],[(44,506),(100,501),(141,507),(191,499),(239,505)])
}

# Visible tuft to the left of the hip, kept on the original sheet.
TAIL = {
    'Idle': [(395,0),(409,32),(431,37),(449,34),(462,34),(479,0)],
    'Turn30': [(310,0),(326,26),(349,37),(373,38),(389,0)],
    'Turn60': [(310,0),(334,40),(351,49),(365,53),(384,49),(392,0)],
    'Side': [(359,0),(387,59),(419,72),(447,62),(473,62),(482,0)]
}


def shoulder_y(name):
    if name.startswith('Low'):
        return LOW[name][0][0]
    return COAT[name][0][0]


def body(name, x, y):
    points = COAT[name]
    left,right,near,far=band(points,y)
    seam, hem = [curve(points,x) for points in SEAMS[name]]
    shirt = np.minimum(x-left,right-x)
    if name in TAIL:
        tail = curve(TAIL[name],y)-x
        tail=np.where((y>TAIL[name][0][0])&(y<TAIL[name][-1][0]),tail,-100)
        shirt = np.maximum(shirt,tail)
    old = np.maximum(near-x,x-far)
    if name=='Side':
        old=np.minimum(old, x-curve([(229,81),(317,79),(371,81),(437,82),(512,80),(550,75)],y))
        old=np.where((y<405)&(x<101),near-x,old)
    if name=='Turn120':
        old=np.where((y<272)&(x>curve([(183,142),(231,155),(270,147)],y)), -20, old)
    if name in TAIL:
        old=np.where(tail>-2, -15, old)
    # Protect the leg below the old finger tips until the whole original
    # outline has ended. The shadow detail ends gradually inside the cloth.
    height={'Idle':915,'Side':914,'Back':914}.get(name,715)
    if name in ('Turn30','Turn60','Side'):
        extra={'Turn30':73,'Turn60':96,'Side':133}[name]
        old=np.where(y>.524*height,np.maximum(old,extra-x),old)
    if name=='Side':
        old=np.where((y>.552*height)&(x<76),np.minimum(old,x-68),old)
    if name in ('Turn30','Turn60','Side'):
        # Continue the leg contour inwards below the hem.
        inner={'Turn30':[(400,50),(434,47),(447,48),(471,54)],
               'Turn60':[(399,45),(426,47),(440,50),(473,60)],
               'Side':[(494,62),(532,71),(562,75),(604,85)]}[name]
        shirt = np.where(y>inner[0][0], np.minimum(shirt, x-curve(inner,y)),shirt)
    reveal = np.minimum(y-points[0][0], height*.653-y)
    return shirt,old,seam,hem,reveal

# Squatting also exposes the top outline of the knees when both hands lift.
LOW = {
    'LowFront': [
        (260,86,216,68,227),(277,71,242,94,244),(298,69,248,99,249),
        (320,76,239,100,232),(346,81,232,99,222),(370,78,230,101,220),
        (388,71,235,96,196),(402,65,241,185,173),(415,51,246,225,129),
        (430,40,257,260,131),(449,28,270,258,59),(462,20,272,260,143)],
    'LowNear': [
        (255,171,274,145,300),(278,154,303,185,302),(297,154,305,201,308),
        (326,149,302,204,295),(349,134,296,194,289),(372,123,283,185,278),
        (387,114,277,204,195),(401,107,265,233,193),(416,96,345,263,158),
        (432,91,357,260,183),(450,76,363,176,269)],
    'LowSide': [
        (260,193,240,143,269),(287,173,269,225,269),(307,159,272,247,276),
        (335,140,283,246,291),(362,125,287,238,290),(379,116,272,242,262),
        (396,102,243,250,176),(419,86,345,293,168),(436,76,371,241,148),
        (449,73,373,150,219)],
    'LowFar': [
        (257,141,238,106,267),(271,136,260,130,219),(284,133,259,129,212),
        (317,114,244,109,206),(346,104,235,100,192),(375,96,227,92,190),
        (394,73,220,82,184),(417,61,340,65,182),(435,51,349,69,186),
        (444,41,354,33,188)],
    'LowBack': [
        (259,79,235,45,250),(284,64,240,72,223),(309,61,241,81,215),
        (349,68,230,87,211),(379,75,225,94,203),(409,73,233,100,215),
        (435,49,250,88,219),(450,42,265,78,230),(463,36,272,72,231)]
}

KNEES = {
    'LowFront':[
        [(20,467),(45,440),(82,417),(113,412),(136,418),(153,435),(172,463),(183,464)],
        [(173,464),(181,439),(205,420),(230,412),(250,418),(274,449),(283,480)]],
    'LowNear':[
        [(86,495),(142,442),(193,421),(233,409),(260,410),(285,432),(293,449)],
        [(197,441),(253,418),(297,404),(326,402),(350,422),(367,448)]],
    'LowSide':[
        [(142,476),(183,453),(220,436),(274,417),(305,410),(336,412),(358,422),(376,445)]],
    'LowFar':[
        [(201,469),(223,445),(266,424),(295,409),(318,412),(333,420),(356,448)]],
    'LowBack':[]
}


def folded(name,x,y):
    points=LOW[name]
    left,right,near,far=band(points,y)
    shirt=np.minimum(x-left,right-x)
    if name=='LowSide':
        near=np.minimum.reduce([y*0+136, np.maximum(0,(y-278)*1.25+94)])
        old=np.minimum(x-near, np.maximum(far-x,ease((y-374)/8)*210-45))
        old=np.where((y<381)&(x>220),np.minimum(old,244-x),old)
    else:
        old=np.maximum(near-x,x-far)
    if name in ('LowFront','LowNear'):
        old=np.where((y>387)&(x>90)&(x<265),np.maximum(old,y-381),old)
    if name=='LowFar':
        old=np.where(x<147,-21,old)
    reveal = np.minimum(y-points[0][0],points[-1][0]-y)
    level=x*0+1600
    joint=x*0-600
    for points in KNEES[name]:
        curve_y=curve(points,x)
        knee=np.maximum(points[0][0]-x, x-points[-1][0])
        arc=np.maximum(curve_y-y,knee)
        joint=np.maximum(joint,np.minimum(-level, -arc))
        level=np.minimum(level,arc)
    if name=='LowFront':
        base=curve([(8,472),(18,450),(38,433),(75,429),(106,422),(229,420),(259,430),(277,450),(292,486)],x)
        shirt=np.maximum(shirt,y-base)
        old=np.where((y>414)&(x<46),np.minimum(old,451-y),old)
        level=np.maximum(level,curve([(0,522),(53,449),(81,427),(106,416),(232,413),(274,449),(304,519)],x)-y)
        joint=np.minimum(joint,4-np.abs(x-174))
    if name=='LowNear':
        joint=np.minimum(joint,3-np.abs(x-curve([(408,249),(418,267),(431,283),(449,293)],y)))
        shirt=np.maximum(shirt,np.minimum(83-x,y-386))
        old=np.where(x<87,-17,old)
    if name=='LowSide':
        shirt=np.maximum(shirt,np.minimum(95-x,y-388))
        opening=curve([(229,391),(240,408),(283,416),(319,410),(339,412),(369,429),(376,445)],x)
        shirt=np.minimum(shirt, np.maximum(right-x,y-opening))
        old=np.where(x<117,-24,old)
    if name=='LowFar':
        shirt=np.maximum(shirt,np.minimum(93-x,y-408))
        old=np.where(x<119,-28,old)
    if name=='LowBack':
        knees=curve([(0,487),(17,453),(26,439),(42,430),(73,417),(225,417),(269,438),(287,453),(304,488)],x)
        shirt=np.maximum(shirt, y-knees)
        old=np.where(y>431, np.minimum(old, 442-y),old)
        level=np.where((x<47)|(x>267),knees-y,level)
    shirt=np.maximum(shirt,-level)
    return shirt,old,joint+y,level+y,reveal


def marks(name,x,y):
    if name in LOW:
        return folded(name,x,y)
    return body(name,x,y)


def controls(name,w,h,pivot):
    y,x=np.meshgrid(np.linspace(LOWER,UPPER,ROWS)*h,np.linspace(0,w,COLUMNS),indexing='ij')
    if name in ARMED_STEPS:
        x=(x-pivot)*(500/h)
        y=y*(500/h)
        h=500
        outer,old,seam,hem,middle=following(name,x,y)
    else:
        outer,old,seam,hem,middle=marks(name,x,y)
    ready=ease(middle/(.020*h))
    edge=np.clip(outer,-10,10)
    coverage=ease(middle/(.021*h))
    if name not in LOW:
        coverage*=ease((h*.659-y)/(.04*h))
    lift=ease(.5+old/11)*coverage
    lift*=ease((outer+7)/7)
    if name in TAIL:
        # Never extrude an arm over the leftmost tip of the tuft.
        lift=np.where((y<TAIL[name][-1][0]+4)&(x<curve(COAT[name],y)-1),0,lift)
    exposed=np.where(hem<y,-1,1)
    if name in LOW:
        hem=np.minimum(hem-y,60)
        seam=np.minimum(-seam+y,100)
        shadow=np.minimum(hem, seam)
        rim=np.minimum(abs(hem),abs(seam))
    else:
        shadow=seam-y
        rim=np.minimum(abs(hem-y),abs(seam-y))
    seam_width=.0032*h
    blend=np.where(exposed<0,1,np.clip(shadow*.13+.5,0,1)*.34)
    trim=np.minimum(outer,rim)
    pen=1-ease((trim-.28*seam_width)/(seam_width*.97))
    if name in ('Idle','Turn30'):
        # Continue the tuft under the former elbow to the outer hip seam.
        extent = ([(27,410,470),(40,427,475),(66,432,473),(87,448,464)] if name=='Idle' else
                  [(23,319,382),(38,337,387),(57,340,383),(74,354,371)])
        start, end = band(extent,x)
        join = np.minimum.reduce([y-start,end-y,x-curve(TAIL[name],y),curve(COAT[name],y)-x+4])
        join=np.minimum(join,x-extent[0][0])
        bridge = ease((join+1.6)/2.75)
        lift = np.maximum(lift,bridge)
        blend = np.where(bridge>.24,.61,blend)
        edge = np.maximum(edge,np.minimum(10,join))
        pen = np.where(bridge>.24,(1-ease((np.minimum(y-start,end-y)-1)/2)),pen)
    if name in ARMED_STEPS and name.startswith(('Near','Far','Walk')) and name[-1] in '13':
        edge_tail,tint=tuft(name,x,y)
        fill=edge_tail>-.6
        lift=np.where(fill,1,lift)
        blend=np.where(fill,tint,blend)
        pen=np.where(fill,1-ease((edge_tail-.8)/2.1),pen)
    if name in LOW:
        # Keep a softly shaded top plane between the chin, cuff and belt.
        zone=np.maximum(0,1-np.abs(x/w-.545)*1.46)
        folds=(np.sin(y*.092+x*.022)*.44+np.cos(y*.159-x*.033)*.27)
        cloth=np.minimum(.33,.145+(.127+.073*folds)*zone)
        blend=np.where((blend>.279)&(blend<.37), cloth, blend)
    return np.uint8(np.rint(np.stack([
        (edge*ready+(1-ready)*10)*.05+.5, lift,blend,pen
    ],axis=2)*255))


def main():
    grid=np.zeros((ROWS*(len(COATS)//ACROSS),COLUMNS*ACROSS,4),'u1')
    atlas=(ROOT / 'Frames/Atlas.txt').read_text().splitlines()
    rects={p[1]:(int(p[4]),int(p[5]),int(p[7]) if len(p)>7 else .5*int(p[4]))
           for p in (line.split() for line in atlas) if p}
    with OUTPUT.open('wb') as stream:
        stream.write(struct.pack('<4s4H',b'SEW1',COLUMNS,ROWS,ACROSS,len(COATS)))
        for i,name in enumerate(COATS):
            stream.write(bytes([len(name)])+name.encode())
            y,x=divmod(i,ACROSS)
            grid[y*ROWS:(y+1)*ROWS,x*COLUMNS:(x+1)*COLUMNS]=controls(name,*rects[name])
        stream.write(grid.tobytes())
    print(OUTPUT, 'controls:', grid.shape[0]*grid.shape[1])


if __name__=='__main__':
    main()
