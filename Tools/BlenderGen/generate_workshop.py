"""Workshop meshes in millimetres, relative to the work surface."""
from pathlib import Path
import sys
sys.path.insert(0, str(Path(__file__).resolve().parent))
import geometry as geo
from geometry import node, export

# Thin decals and key caps only need their visible face at room scale.
def b(mat,x,y,z,w,h,d,bevel=0):
    if (h==12 and w==29) or mat.startswith('Print'):
        if h<=min(w,d):
            pts=[(x+i*w/2,y+h/2,z+j*d/2) for i,j in [(-1,-1),(-1,1),(1,1),(1,-1)]]
        elif w<=d:
            pts=[(x-w/2,y+i*h/2,z+j*d/2) for i,j in [(-1,-1),(-1,1),(1,1),(1,-1)]]
        else:
            pts=[(x+i*w/2,y+j*h/2,z-d/2) for i,j in [(-1,-1),(-1,1),(1,1),(1,-1)]]
        geo.solid(mat,pts,[(3,2,1,0)])
    else:
        geo.box(mat,x,y,z,w,h,d,bevel if h==64 or w==710 or (bevel>=8 and min(w,h,d)>42) else 0)

def disc(mat,center,r,depth,hole=0,axis='z',n=12):
    geo.round_part(mat,center,r,depth,hole,axis,min(8,n))

geo.OUT = geo.OUT.parent / 'Workshop'
geo.OUT.mkdir(exist_ok=True)
C,S,A,L,W,T,D = 'Ink','Steel','Amber','LED','Paper','Teal','Oak'
node('Body')
b('Floor',0,-884,-1700,5000,48,4400)
b('Wall',0,1830,-1700,5000,60,4400)
for z in (485,-3890):
    b('Wall',0,470,z,5000,2700,56)
for s in (-1,1):
    b('Wall',2455*s,470,-1700,50,2700,4400)
    b(T,2420*s,-390,-1700,22,920,4400)
    b(A,2404*s,90,-1700,14,34,4400)
    b(C,2395*s,-800,-1700,38,120,4400)
    b(C,1700*s,-800,-3850,1380,120,40)
    for j in range(5):
        b(S,2380*s,470,380-1040*j,74,2660,90)
    # Frosted clerestory and mullions
    b(C,2330*s,1060,-655,40,870,1660)
    b(L,2300*s,1060,-655,25,790,1580)
    for j in range(5):
        b(S,2280*s,1060,-1275+310*j,25,790,24)
    b(S,2275*s,1010,-655,35,26,1600)
    b(S,2290*s,614,-655,120,32,1700)
    for j in range(3):
        z=-400-1300*j
        b(C,1100*s,1650,z,1280,68,155,12)
        for k in (-1,1):
            b(L,1100*s,1610,z+k*35,1190,15,44)
            b(S,1100*s+k*460,1740,z,16,120,16)
    b(A,1900*s,-858,-1800,14,3,2260)
    for z in (-670,-2930):
        b(A,1430*s,-858,z,940,3,14)
    b(S,1120*s,170,-3750,90,2060,130)
    b(A,1120*s,-530,-3670,72,660,30)
    for j in range(4):
        b(C,1120*s,-760+j*150,-3650,72,58,14)
    b(T,1740*s,205,-3830,840,1320,70)
    for j in range(4):
        b(W,1740*s,525-85*j,-3789,550-68*j,32,13)
    for j in range(3):
        b(A,1520*s+210*j*s,-110,-3789,160,260,16)
for j in range(5):
    b(S,0,1755,380-1040*j,4850,90,85)
b(C,0,170,-3800,2230,2060,100)
for j in range(18):
    b(S,0,-799+112*j,-3720,2150,107,60,7)
b(C,0,1220,-3720,2380,180,210,22)
for j in range(5):
    b(L,-820+j*410,432,-3684,336,64,16)
b(C,0,1390,413,940,380,70)
for j in range(8):
    b(S,0,1255+39*j,366,880,19,32)
for s in (-1,1):
    b(A,s*1410,1400,406,1880,29,34)
    b(S,s*1410,1490,406,1880,29,34)
    b(S,s*1380,1270,400,34,460,34)
# Roller tracks, overhead pipe runs, collars and skirting.
for s in (-1,1):
    for dx in (-43,43):
        b(C,(1120+dx)*s,160,-3670,14,2050,22)
        b(S,(1120+dx)*s,1320,-2630,17,51,2080)
    for z in (-3450,-2700,-1800):
        b(S,1120*s,1535,z,28,409,28)
    for j in range(2):
        x=s*(1960+j*110)
        disc(A if j==0 else S,(x,1615,-1700),32,4270,axis='z',n=10)
        for z in range(-3600,401,1600):
            disc(C,(x,1615,z),44,36,axis='z',n=10)
    b(S,s*2369,-742,-1700,20,22,4380)
    b(S,s*1730,-742,-3823,1380,22,22)
    if s<0: continue
    for z in (-1120,-2220,-3280):
        b(S,0,1701,z,4780,18,104)
        b(C,0,1665,z,4780,55,24)
        b(S,0,1629,z,4780,18,104)
# Assembly blueprint and red tool locker, above the terminals.
b(C,-965,1330,362,611,455,40)
b('Schematic',-965,1330,338,586,431,10)
b(C,2180,830,338,366,765,173,10)
for j in range(6):
    b(A,2180,530+j*119,238,334,109,32,4)
    b(S,2180,549+j*119,212,216,16,24)
    b(W,2075,508+j*119,220,66,22,6)
# Bin beside the desk within the north furniture boundary.
disc(S,(2235,-655,-156),151,410,axis='y',n=16)
disc(C,(2235,-445,-156),160,30,123,'y',16)
disc(C,(2235,-453,-156),124,10,axis='y',n=16)
disc(A,(2235,-540,-156),153,26,axis='y',n=16)
b('Mat',0,-856,-669,1380,8,583,3)
for i in range(14):
    b(C,-585+90*i,-851,-669,22,3,507)
export('room_garage')


def table(width, bench=False):
    b(D,0,-32,41,width,64,792,10)
    b(C,0,-86,41,width-22,44,770)
    for s in (-1,1):
        x=s*(width/2-62)
        for z in (-286,360):
            b(S,x,-482,z,72,748,72)
            b(C,x,-830,z,90,60,90)
        b(S,x,-715,37,70,50,650)
    b(S,0,-620,352,width-100,67,48)
    b(C,0,908,328,width-82,332,205,12)
    for s in (-1,1):
        b(T if bench else S,s*width*.232,908,215,width*.452,308,35,6)
        b(C,s*width*.232,795,190,224,18,16)
    b('Warm' if bench else L,0,734,240,width-150,16,60)
    b(A,0,-84,-350,width-45,12,8)


table(1350,True)
node('ESDMat')
b('Mat',0,2.8,-20,1170,5.6,580,2)
for s in (-1,1):
    b(W,s*565,6,-20,3,1,540)
    b(W,0,6,-20+s*270,1130,1,3)
node('Body')
for s in (-1,1):
    b(C,455*s,-475,10,360,734,643,8)
    for j in range(5):
        y=-185-142*j
        b(A if j==0 else S,455*s,y,-320,349,132,22,4)
        b(C,455*s,y+28,-340,260,18,22)
        b(W,455*s-104,y-27,-333,58,18,4)
b('Peg',0,380,426,1320,675,40)
for i in range(7):
    x=-548+i*61
    b('Alloy',x,435,383,10,226,14)
    b(A if i%2 else C,x,309,380,32,110,36,7)
    b(S,x,359,379,40,13,39)
b(S,-365,375,392,470,21,30)
# Parts bin and screws
b(S,-405,38,110,220,64,140,8)
b(C,-405,71,110,205,4,126)
for i in range(8):
    disc('Alloy',(-480+21*i,76,103+i%3*21),9,7,axis='y',n=6)
b(A,-405,38,38,98,25,6)
node('AirCan',(462,239,124))
disc(W,(492,108,124),39,204,axis='y',n=16)
disc(T,(492,112,124),40,102,axis='y',n=16)
disc(A,(492,223,124),30,26,axis='y')
b(C,462,239,124,80,10,10)
node('Body')
# Task light with a folded arm
disc(C,(500,12,300),89,24,axis='y',n=16)
b(S,500,219,300,24,414,24)
b(S,385,421,300,250,24,24)
disc(A,(500,421,300),25,36)
b(C,252,408,300,164,50,135,12)
b('Warm',252,379,300,136,9,110)
# Solder station, LED readout, dial, iron and coiled holder
b(C,382,56,-153,171,101,178,9)
b(S,382,56,-245,152,85,11)
b('Warm',352,65,-252,63,29,4)
disc(C,(427,57,-260),25,20)
b(W,427,69,-271,4,14,3)
b(S,547,20,-158,95,28,164,5)
for j in range(0,6,2):
    disc('Alloy',(547,65,-198+14*j),32,7,26,n=10)
disc(A,(547,66,-236),19,110,n=10)
disc(S,(547,66,-135),9,104,n=8)
# Hanging multimeter, insulated probes and two leads.
b(A,390,518,366,125,198,62,12)
b(C,390,518,333,104,181,9,5)
b(T,390,570,326,90,44,7)
disc(S,(390,492,316),34,18)
b(W,390,511,306,6,22,4)
for s in (-1,1):
    x=390+s*90
    b(C if s<0 else A,x,497,341,20,99,24)
    b('Alloy',x,573,341,7,60,7)
    b(C,x,414,341,8,70,8)
    b(C,x-s*28,379,341,64,8,8)
    b(C,x-s*56,401,341,8,44,8)
# Mains rail and routed cables
b(W,0,-184,292,470,72,48,8)
for i in range(5):
    disc(C,(-172+75*i,-184,266),28,8)
    for dx in (-10,10):
        disc(S,(-172+75*i+dx,-184,260),5,6,n=6)
b('Warm',195,-184,265,30,44,8)
for x in (-172,-97,53):
    b(C,x,-184,242,42,42,46,5)
    b(C,x,-279,218,11,190,11)
    b(C,x+25,-375,218,61,11,11)
    b(C,x+50,-222,218,11,306,11)
b(C,612,14,-175,9,10,310)
b(C,581,14,-325,70,10,10)
b(C,547,39,-325,10,60,10)
b(C,547,66,-305,10,10,45)
export('workbench')

# USB-A plug points down. Origin is the insertion plane.
b(A,0,20,0,19,40,9,2)
b(C,0,35,0,20,5,10)
b('Alloy',0,-6,0,13,12,5)
b(C,0,-6,-2.7,7,3,.6)
export('usb_drive')

table(1330)
b(C,-460,-453,30,300,680,600,6)
for i in range(3):
    b(S,-460,-225-210*i,-282,288,198,26)
    b(C,-460,-170-210*i,-303,182,21,16)
export('desk_terminal')

# Freestanding displays, with the origin at the base.
node('TestMonitor')
b(C,0,9,0,154,18,104,5)
b(S,0,82,11,36,128,26,4)
b(C,0,195,0,314,197,26,7)
b(S,0,101,-15,292,9,5)
b(A,131,101,-19,14,4,3)
node('TestScreen')
b('Ink',0,200,-15,296,170,4)
export('test_monitor')

b(C,0,18,0,306,36,225,7)
b(S,0,144,25,56,238,54)
b(C,0,334,0,710,420,53,11)
node('Screen')
b('ScreenBlue',0,334,-29,678,385,7)
export('personal_monitor')

b(C,0,12,0,462,24,158,5)
for j in range(4):
    for i in range(13):
        b(A if i==0 and j==3 else S,-204+i*34,29,-51+j*34,29,12,28)
export('keyboard')
b(S,0,20,0,74,40,118,16)
b(C,0,40,27,5,4,56)
b(A,0,42,16,10,7,22)
export('mouse')

# Both views share the same chassis. Keep interchangeable modules as separate nodes.
def walk_fan(center,r,axis,suffix,light=True):
    geo.round_part('RGB' if light else S,center,r,6,.83*r,axis,10)
    geo.round_part(C,center,r*.28,9,axis=axis,n=6)
    from math import tau, cos, sin
    for j in range(7):
        pts=[geo.radial(center,axis,r*k*cos(j*tau/7+a),r*k*sin(j*tau/7+a),0)
             for k,a in ((.22,0),(.84,.24),(.81,.8),(.23,.48))]
        geo.solid(S,pts,[(0,1,2,3)])

geo.chassis(walk_fan,True)
node('Board')
b('PCB',-57,261,64,258,278,10)
b(S,-64,288,53,60,62,12)
b(C,-169,320,31,34,152,47)
for i in range(3): b('Alloy',-57,132+19*i,50,187,8,11)
node('CPU')
b('Alloy',-64,288,41,38,38,6)
node('SSD')
b(C,-123,205,41,84,24,7)
b(W,-125,205,37,48,14,2)
node('Cooler')
b('Alloy',-64,288,-5,114,115,91)
for j in range(5): b(C,-64,247+j*20,-52,106,5,3)
disc(S,(-64,288,-62),49,16,38,n=10)
disc(C,(-64,288,-62),19,15,n=8)
node('CoolerPro')
b(C,-133,288,0,22,121,119)
for i in range(4):
    node('DIMM'+str(i))
    b('Teal',14+i*16,296,29,11,139,49)
    b('RGB',14+i*16,296,3,10,133,4)
node('GPU')
b('Carbon',-51,166,-4,279,45,161)
b(S,-51,159,-86,274,10,4)
b('RGB',-46,177,-88,189,4,3)
node('GPUPro')
b(S,99,166,-4,21,45,161)
b(C,-51,136,-4,284,14,161)
node('PSU')
b(C,-112,64,-6,161,67,171)
b(A,-116,64,-93,83,27,3)
node('Leads')
for i in range(3):
    b('Carbon',88+i*9,244,34,7,93,12)
    b('Carbon',79+i*9,200,2,7,10,68)
export('tower')

geo.box('Paper',0,61,0,167,122,120,4)
export('part_box')

b('Mat',0,2,0,1310,4,690)
for side in (-1,1):
    b(A,side*644,5,0,13,2,648)
    b(A,0,5,side*319,1299,2,10)
for j in range(8):
    b(A,-545+j*153,5,269,87,2,9)
b(S,0,220,393,1160,425,35,8)
export('intake')

# Local -X faces the aisle. Turn the left unit 180 degrees.
for x in (-177,177):
    for z in (-658,658):
        b(S,x,-30,z,36,1660,42)
for i in range(5):
    y=-811+380*i
    b(S,0,y,0,400,36,1370)
    b(A,-201,y,0,8,32,1364)
    for j in range(4):
        z=-465+j*310
        kind=(i+j)%4
        h=(180,300,233,325)[kind]
        b((C,T,S,C)[kind],0,y+18+h/2,z,342,h,284)
        b(('PrintGPU','PrintMB','PrintPSU','PrintCASE')[kind],-173,y+18+h/2,z,6,h-6,278)

export('shelf_parts')
total=sum(geo.counts.values())+sum(geo.counts[k] for k in ('desk_terminal','shelf_parts','tower','keyboard','mouse'))+60
total+=geo.counts['tower']+15*geo.counts['part_box']+560
print('WORKSHOP TOTAL',total)
assert total<=18000
