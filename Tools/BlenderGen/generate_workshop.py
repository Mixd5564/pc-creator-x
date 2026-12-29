"""Workshop meshes in millimetres, relative to the work surface."""
from pathlib import Path
import sys
sys.path.insert(0, str(Path(__file__).resolve().parent))
import geometry as geo
from geometry import node, export

# Thin decals only need their visible face at room scale.
def b(mat,x,y,z,w,h,d,bevel=0):
    if mat.startswith('Print'):
        if h<=min(w,d):
            pts=[(x+i*w/2,y+h/2,z+j*d/2) for i,j in [(-1,-1),(-1,1),(1,1),(1,-1)]]
        elif w<=d:
            pts=[(x-w/2,y+i*h/2,z+j*d/2) for i,j in [(-1,-1),(-1,1),(1,1),(1,-1)]]
        else:
            pts=[(x+i*w/2,y+j*h/2,z-d/2) for i,j in [(-1,-1),(-1,1),(1,1),(1,-1)]]
        geo.solid(mat,pts,[(3,2,1,0)])
    else:
        geo.box(mat,x,y,z,w,h,d,min(bevel,min(w,h,d)*.38) if min(w,h,d)>=12 else 0)

def disc(mat,center,r,depth,hole=0,axis='z',n=12):
    geo.round_part(mat,center,r,depth,hole,axis,min(16 if r>=18 else 10,n))

geo.OUT = geo.OUT.parent / 'Workshop'
geo.OUT.mkdir(exist_ok=True)
C,S,A,L,W,T,D = 'Ink','Steel','Amber','LED','Paper','Teal','Oak'
node('Body')
E,F,H='Enamel','Linen','Ash'
b('Floor',0,-884,-2743,7660,48,6460)
b('Wall',0,1830,-2743,7660,60,6460)
for z in (485,-5971):
    b('Wall',0,470,z,7660,2700,56)
    b(C,0,-799,z+(51 if z<0 else -51),7600,122,46)
for s in (-1,1):
    b('Wall',3825*s,470,-2743,50,2700,6460)
    b(T,3790*s,-370,-2743,24,980,6400)
    b(H,3770*s,117,-2743,24,33,6400)
    b(C,3760*s,-805,-2743,38,110,6400)
    for z in (-740,-3130,-5160):
        b(S,0,1734,z,7580,83,56)
        for x in (-1650,1650):
            b(C,x,1668,z,1360,59,228,10)
            b('Ceiling',x,1630,z,1300,19,183)
        for j in range(2):
            x=s*(3350+j*135)
            if z==-740:
                disc(A if j==0 else S,(x,1615,-2743),32,6390)
            disc(C,(x,1615,z),46,45)
            b(S,x,1680,z,29,133,32)
    for z in (-1380,-4640):
        b(S,s*3750,470,z,77,2660,84)
node('Outer')
# Industrial roller door and side rails on the east wall.
b(C,3750,196,-2830,110,2112,2520)
for j in range(18):
    b(S,3686,-799+112*j,-2830,32,106,2370)
for z in (-4050,-1610):
    b(C,3660,200,z,132,2120,78)
    b(A,3590,-491,z,12,730,76)
    for i in range(4):
        b(C,3581,-210-i*171,z,9,65,75)
b(C,3640,1280,-2830,244,148,2660,18)
for j in range(5):
    b('LED',3665,675,-3650+410*j,16,92,336)
# Clerestory, wooden sill, slatted accent wall and a pair of sockets.
b(C,-3730,932,-390,95,1150,1440)
b(L,-3678,932,-390,17,1070,1360)
for j in range(4):
    b(S,-3660,932,-1050+440*j,35,1100,30)
b(S,-3656,1110,-390,39,26,1388)
b(H,-3660,340,-390,246,49,1510)
b(T,-1060,472,-5900,3600,2656,67)
for j in range(21):
    b(H,-2780+61*j,470,-5856,36,2660,38)
for x in (-3100,2650):
    b(W,x,-250,-5904,210,120,40)
    for dx in (-44,44):
        disc(S,(x+dx,-250,-5879),36,12)
        for dot in (-12,12):
            disc(C,(x+dx+dot,-250,-5871),6,6)
# Personnel door beside the two work switches.
b(C,-3170,224,418,1002,2168,77)
b(T,-3170,198,371,904,2116,42)
b(C,-3170,713,334,691,610,44)
b(S,-3170,713,306,622,551,21)
b('Alloy',-2840,206,315,66,201,56)
b('Alloy',-2910,218,263,193,31,42)
for y in (-566,-486,-406):
    b(C,-3170,y,344,669,38,18)
node('Body')
# Workshop wall and continuous light strip.
b(T,0,550,445,4260,2330,23)
b(C,0,1185,396,4300,92,76)
b('Neon',0,1185,353,4250,36,16)
for x in (-2070,2070):
    b('Neon',x,829,353,28,680,16)
b(C,-965,1470,362,611,409,40)
b('Schematic',-965,1470,338,586,385,10)
b(C,0,1460,390,922,322,70)
for j in range(7):
    b(S,0,1340+39*j,345,880,19,32)
b(C,2160,783,329,292,680,174,10)
for j in range(5):
    b(A,2160,521+j*130,229,270,121,32)
    b(S,2160,546+j*130,207,194,16,21)
disc(S,(-3520,-655,-156),151,410,axis='y')
disc(C,(-3520,-445,-156),160,30,123,'y')
disc(A,(-3520,-540,-156),153,26,axis='y')
b('Mat',0,-856,-669,1380,8,583)
for i in range(14):
    b(C,-585+90*i,-851,-669,22,3,507)
export('room_garage')

geo.box('Enamel',0,0,-13,162,200,26,8)
b(C,0,0,-28,133,172,8)
node('Rocker',(0,0,-35))
geo.box(W,0,0,-35,118,153,23,7)
b('RGB',0,43,-47,44,7,3)
export('light_switch')

# Lounge, low pile rug with woven borders, and a draped throw.
soft=geo.box
b('Throw',-802,-852,-4330,3230,14,2440)
b(F,-802,-843,-4330,3090,6,2300)
for i in (-1,1):
    for j in range(3):
        b(H,-802+i*(1490-46*j),-839,-4330,15,2,2240)
        b(H,-802,-839,-4330+i*(1100-46*j),3000,2,15)
for x in (-2120,-280):
    for z in (-5700,-5050):
        b(C,x,-774,z,80,170,80)
soft(T,-1200,-620,-5380,2190,282,876,54)
soft(F,-1200,-251,-5730,2190,814,217,72)
for x in (-2180,-220):
    soft(F,x,-382,-5350,235,540,929,69)
for x in (-1630,-770):
    soft(F,x,-466,-5240,844,193,712,54)
    soft(F,x,-101,-5540,844,563,251,87)
def cushion(x,z,mat,angle):
    from mathutils import Matrix
    rot=Matrix.Rotation(-.19,3,'X') @ Matrix.Rotation(angle,3,'Z')
    # Sewn perimeter and bulging panels, tucked in slightly at the corners.
    points,faces=[],[]
    n=9
    for side in (-1,1):
        for j in range(n):
            for i in range(n):
                u,v=i/4-1,j/4-1
                puff=(1-u*u)*(1-v*v)
                p=(u*(196+17*v*v),v*(196+17*u*u),side*(10+102*puff**.6))
                points.append(rot @ geo.Vector(p)+geo.Vector((x,-137,z)))
                k=len(points)-1
                if i and j: faces.append((k-1,k,k-n,k-n-1))
    border=[*range(8),*range(8,80,9),*range(80,72,-1),*range(72,0,-9)]
    for i,j in zip(border,border[1:]+border[:1]):
        faces.append((i,j,j+n*n,i+n*n))
    geo.solid(mat,points,faces)
cushion(-1820,-5230,'Throw',.24)
cushion(-630,-5230,'Linen',-.23)
# Fold over the front edge of the seat.
from math import cos, sin, tau
curve=[(-344,-5420),(-341,-5110),(-342,-4962),(-352,-4900),(-379,-4863),
       (-440,-4852),(-550,-4850),(-640,-4830)]
for j in range(20):
    def fold(i,k):
        y,z=curve[k]
        wave=13*sin(i*1.24+k*.22)
        return (-1300+(i-10)*24,y+wave*(k<4),z+wave*(k>=3))
    edge=[fold(j,k) for k in range(8)]+[fold(j+1,k) for k in range(8)]
    faces=[(k,k+1,k+9,k+8) for k in range(7)]
    shell=edge+[(x,y-12,z-10) for x,y,z in edge]
    geo.solid(W if j in (1,3,16,18) else 'Throw',shell,
              faces+[(a+16,b+16,c+16,d+16) for a,b,c,d in faces]+
              [(k,k+1,k+17,k+16) for k in (*range(7),*range(8,15))]+
              [(0,8,24,16),(7,15,31,23)])
# Coffee table with tray, books, cup and remote.
soft(H,-1010,-430,-3835,1150,67,548,19)
for x in (-1490,-530):
    for z in (-4040,-3630):
        b(C,x,-651,z,46,378,46)
b(D,-1010,-721,-3835,992,31,423)
for i in range(3):
    b((A,T,W)[i],-810,-677+i*42,-3812,274,42,185)
b(C,-785,-385,-3760,168,24,61)
for i in range(6):
    b(A if i==0 else S,-846+23*i,-371,-3760,14,4,36)
def mug(x,y,z,mat):
    geo.round_part(mat,(x,y+51,z),45,101,39,'y',24)
    geo.round_part(mat,(x,y+101,z),46,4,38,'y',24)
    disc(C,(x,y+90,z),39,4,axis='y',n=16)
    disc(mat,(x+48,y+52,z),32,15,21)
mug(-1310,-396,-3840,E)
# Brass reading lamp with a tapered linen diffuser.
disc(C,(-2620,-843,-5230),184,34,axis='y')
disc('Copper',(-2620,-94,-5230),19,1498,axis='y')
def ring(x,y,z,r,n=20):
    return [(x+cos(i*tau/n)*r,y,z+sin(i*tau/n)*r) for i in range(n)]
geo.prism('Shade',ring(-2620,461,-5230,243),ring(-2620,823,-5230,138))
for y,r in ((462,244),(821,140)):
    geo.round_part('Copper',(-2620,y,-5230),r,16,axis='y',n=20)
# Floating shelf, books and framed landscape above the sofa.
b(H,-850,654,-5740,2280,48,304)
for x in (-1710,-305):
    b(C,x,562,-5800,29,192,185)
for j in range(8):
    h=178+29*(j%4)
    b((A,T,E,C)[j%4],-1870+61*j,678+h/2,-5730,56,h,162)
    b(W,-1870+61*j,716,-5646,54,9,6)
b(C,-620,1040,-5810,912,662,44)
b('Landscape',-620,1040,-5780,860,610,18)
def plant(x,y,z):
    geo.prism(E,ring(x,y,z,78,10),ring(x,y+143,z,109,10))
    disc(C,(x,y+146,z),96,6,axis='y')
    for j in range(11):
        a=j*2.4
        reach=152-9*j
        def leaf(u,v,h):
            return (x+u*cos(a)-v*sin(a),y+h,z+u*sin(a)+v*cos(a))
        geo.solid('Sage' if j%2 else F,[leaf(9,0,148),leaf(reach*.56,39,233+j*12),
            leaf(reach,0,254+j*23),leaf(reach*.56,-39,233+j*12),leaf(reach*.53,0,264+j*12)],
            [(0,1,4),(1,2,4),(2,3,4),(3,0,4),(0,3,2,1)])
plant(148,678,-5730)
plant(-3430,225,-1900)
# Compact galley. Countertop is built around a recessed steel basin.
b(T,-3460,-462,-3070,546,766,1930)
for i in range(4):
    z=-3790+480*i
    soft('Sage',-3176,-438,z,36,755,471,11)
    b('Copper',-3142,-128,z,36,22,233)
for z in (-3725,-2415):
    soft(H,-3450,6,z,628,95,625,12)
for x in (-3715,-3185):
    b(H,x,6,-3070,98,95,693)
b('Alloy',-3450,-82,-3070,440,23,689)
for x in (-3662,-3238):
    b('Alloy',x,0,-3070,21,121,692)
for z in (-3407,-2733):
    b('Alloy',-3450,0,z,440,121,24)
disc(C,(-3450,-66,-3070),47,8,axis='y')
disc('Alloy',(-3710,203,-3070),21,305,axis='y')
disc('Alloy',(-3600,351,-3070),21,240,axis='x')
disc('Alloy',(-3494,317,-3070),22,94,axis='y')
b('Alloy',-3684,126,-3070,94,16,24)
# Refrigerator, microwave, kettle and crockery.
soft(E,-3446,-316,-1895,603,1082,622,38)
for y,h in ((-463,742),(79,294)):
    soft(E,-3134,y,-1895,60,h,599,22)
    b(S,-3096,y+h/2-70,-1895,39,32,475)
# Open cavity with a tinted pane, turntable and emissive liner.
soft(C,-3645,237,-3724,75,354,549,18)
for y in (90,384):soft(C,-3400,y,-3724,444,60,549,12)
for z,w in ((-3970,57),(-3524,144)):soft(S,-3400,237,z,444,245,w,9)
b('Glass',-3174,238,-3769,6,238,350)
for y in (124,353):b(C,-3166,y,-3769,19,21,353)
node('OvenLight')
b('RGB',-3604,236,-3769,12,249,351)
b('RGB',-3393,350,-3769,426,12,351)
b('RGB',-3393,124,-3769,426,8,351)
for z in (-3940,-3599):b('RGB',-3393,236,z,420,239,5)
node('Plate',(-3378,140,-3769))
disc(E,(-3378,139,-3769),149,16,axis='y',n=16)
mug(-3378,148,-3789,A)
disc('Copper',(-3330,159,-3698),38,23,axis='y')
node('Body')
b(E,-3151,236,-3618,46,242,22)
b('RGB',-3178,323,-3513,15,28,61)
for y in (159,239):
    disc(C,(-3172,y,-3516),28,26,axis='x')
disc(C,(-3435,74,-2343),118,42,axis='y')
geo.prism('Alloy',ring(-3435,95,-2343,111,12),ring(-3435,313,-2343,79,12))
disc(C,(-3435,318,-2343),84,18,axis='y')
disc(C,(-3435,203,-2431),91,29,66,'x')
b('Alloy',-3435,274,-2250,65,57,76)
b(C,-3339,162,-2343,18,109,32)
node('KettleLED')
b('RGB',-3326,160,-2343,12,84,14)
node('Coffee')
disc(C,(-3260,60,-2574),91,12,axis='y')
mug(-3260,66,-2574,A)
disc('Copper',(-3260,159,-2574),33,4,axis='y')
node('Body')
for y in (662,1101):
    b(H,-3580,y,-3010,374,48,1840)
    for z in (-3800,-2220):
        b(C,-3698,y-103,z,145,200,26)
for i in range(4):
    mug(-3540,686,-3640+i*198,(E,T,A,E)[i])
    disc(E,(-3540,707+i*31,-2470),136,22,axis='y')
    disc((T,E,A,C)[i],(-3540,1221,-3540+i*331),86,192,axis='y')
    disc(H,(-3540,1325,-3540+i*331),91,20,axis='y')
export('living')

# Clock face, one pair of hour digits for each work shift.
b(C,0,0,0,710,234,55)
b('Carbon',0,0,-29,672,196,6)
def segment(x,y,w,h):
    pts=[(x+i*w/2,y+j*h/2,-34) for i,j in [(-1,-1),(-1,1),(1,1),(1,-1)]]
    geo.solid('RGB',pts,[(0,1,2,3)])
def digit(x,value):
    bars={0:'abcdef',1:'bc',2:'abged',5:'afgcd',9:'abcdfg'}
    for key,(a,b) in zip('abcdefg',[(0,76),(46,38),(46,-38),(0,-76),(-46,-38),(-46,38),(0,0)]):
        if key in bars[value]:segment(x+a,b,17 if a else 81,62 if a else 16)
digit(101,0)
digit(245,0)
for y in (32,-32):segment(0,y,18,18)
for hour in (9,12,15):
    node('Hour'+str(hour))
    digit(-245,hour//10)
    digit(-101,hour%10)
def face_clock(obj,label):
    # Disconnected segments have no closed volume to orient their normals.
    mesh=obj.data
    # Keep the readout and case together at a 270 mm overall width.
    for vertex in mesh.vertices:vertex.co*=.38
    for face in mesh.polygons:
        if mesh.materials[face.material_index].name=='RGB' and face.normal.y<0:
            face.flip()
    mesh.update()
export('wall_clock',face_clock)
assert geo.counts['wall_clock']<=200

# Tool origin is the bit, +Y points up the shank.
for mat,y,r,h in [(S,6,3,12),('Alloy',56,5,92),(C,104,14,9),(A,154,18,94),
                  (C,156,19,53),(A,208,19,10),(A,216,16,6)]:
    geo.round_part(mat,(0,y,0),r,h,axis='y',n=12)
for side in [-1,1]:b('Amber',side*18,156,0,4,47,7)
export('driver')

# TV opposite the sofa. Local front is -Z.
for x in (-683,683):
    for z in (-156,156):
        b(C,x,-792,z,48,134,48)
    b(H,x,-453,0,45,520,416)
for y in (-724,-425,-176):
    soft(H,0,y,0,1460,52,440,9)
b(T,0,-449,205,1341,530,18)
b(H,0,-452,0,32,510,418)
for x in (-336,336):
    soft(E,x,-575,0,544,216,382,12)
    b(C,x,-549,-198,167,34,14)
soft(C,-311,-329,0,453,105,327,16)
b('RGB',-311,-327,-166,346,5,5)
for i in range(5):
    b((A,S,C,E,T)[i],241+i*44,-312,0,39,171,284)
for x in (-442,442):
    b(C,x,-135,0,164,29,211)
    b(S,x,-20,0,32,230,41)
soft(C,0,410,0,1210,703,67,13)
b('Sunset',0,410,-35,1160,650,6)
node('Standby')
b('RGB',510,74,-37,24,9,6)
export('television')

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
        for dx in (-97,97):
            b(C,s*width*.232+dx,795,184,15,18,38)
        b('Alloy',s*width*.232,795,163,218,14,16)
    b('Warm' if bench else 'Ceiling',0,734,240,width-150,16,60)
    b(A,0,-84,-350,width-45,12,8)


table(1350,True)
node('ESDMat')
b('Mat',0,2.8,-20,1330,5.6,612,2)
for s in (-1,1):
    b(W,s*650,6,-20,3,1,582)
    b(W,0,6,-20+s*291,1300,1,3)
node('Body')
for s in (-1,1):
    b(C,455*s,-475,10,360,734,643,8)
    for j in range(5):
        y=-185-142*j
        b(A if j==0 else S,455*s,y,-320,349,132,22,4)
        for dx in (-108,108):
            b(C,455*s+dx,y+28,-345,17,18,34)
        geo.box('Alloy',455*s,y+28,-362,237,14,13,3)
        b(W,455*s-104,y-27,-333,58,18,4)
b('Peg',0,380,426,1320,675,40)
for i in range(7):
    x=-548+i*61
    b('Alloy',x,435,383,10,226,14)
    geo.box(A if i%2 else T,x,309,380,34,110,36,7)
    for y in (276,294,312,330):
        b(C,x,y,361,22,6,3)
    disc('Alloy',(x,548,383),7,18,axis='y',n=10)
    geo.box('Alloy',x,560,383,10,8,2,1)
    for y in (263,348):disc(C,(x,y,380),19,6,axis='y',n=14)
    b(S,x,359,379,40,13,39)
b(S,-365,375,392,470,21,30)
# Parts bin and screws
b(S,-405,38,313,220,64,140,8)
b(C,-405,71,313,205,4,126)
for i in range(8):
    x,z=-480+21*i,287+i%3*21
    disc('Alloy',(x,77,z),9,8,axis='y',n=10)
    for w,d in ((12,2),(2,12)):b(C,x,81,z,w,1,d)
for z in (247,379):geo.box(S,-405,82,z,217,23,6,2)
for x in (-511,-299):geo.box(S,x,82,313,6,23,129,2)
b(A,-405,38,241,98,25,6)
node('AirCan',(577,239,308))
disc(W,(607,108,308),39,204,axis='y',n=16)
disc(T,(607,112,308),40,102,axis='y',n=16)
disc(A,(607,223,308),30,26,axis='y')
b(C,577,239,308,80,10,10)
node('Body')
# Keep the luminous lip visible from eye level, even beside a full-height PC.
disc(C,(500,12,315),68,24,axis='y')
b(S,500,304,315,24,572,24)
b(S,325,590,315,370,24,24)
disc(A,(500,590,315),25,36)
geo.box(C,128,576,315,205,58,136,12)
geo.box('TaskBulb',128,538,310,191,28,133,8)
b('TaskBulb',128,552,244,172,10,6)
node('Solder')
# Solder station, LED readout, dial, iron and coiled holder
b(C,382,56,-153,171,101,178,9)
b(S,382,56,-245,152,85,11)
b('Warm',352,65,-252,63,29,4)
disc(C,(427,57,-260),25,20)
b(W,427,69,-271,4,14,3)
b(S,547,20,-158,95,28,164,5)
for j in range(5):b(C,323+j*13,65,-255,5,17,2)
for j in range(6):
    disc('Alloy',(547,65,-198+14*j),32,7,26,n=10)
disc(A,(547,66,-236),19,110,n=10)
disc(S,(547,66,-135),9,104,n=8)
for v in geo.bm.verts:
    v.co+=geo.point((-207,0,456))
node('Body')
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
export('workbench')

# USB-A plug points down. Origin is the insertion plane.
b(A,0,20,0,19,40,9,2)
b(C,0,35,0,20,5,10)
b('Alloy',0,-6,0,13,12,5)
b(C,0,-6,-2.7,7,3,.6)
export('usb_drive')

table(1330)
# Cable feed-throughs at the back edge of each terminal.
for x in (-539,539):
    geo.round_part('Rubber',(x,5,392),34,10,23,'y',24)
    geo.round_part(C,(x,3,392),23,6,axis='y',n=20)
    geo.box(S,x,7,392,44,5,18,1)
b(C,-460,-453,30,300,680,600,6)
for i in range(3):
    b(S,-460,-225-210*i,-282,288,198,26,4)
    b(C,-460,-170-210*i,-303,182,21,16)
export('desk_terminal')

# Freestanding displays, with the origin at the base.
node('TestMonitor')
geo.box(S,0,9,0,198,18,124,5)
b(S,0,82,11,36,128,26,4)
geo.box(S,0,195,0,332,214,44,6)
b(C,0,100,-24,301,13,6)
b(C,131,101,-28,20,7,3)
node('TestScreen')
b('Ink',0,200,-23,296,170,4)
export('test_monitor')

from generate_parts import peripherals
peripherals(geo)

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

# Garage LOD1 uses the same mounts and silhouettes, without internal fasteners or fins.
geo.OUT = geo.OUT.parent / 'LOD'
geo.OUT.mkdir(exist_ok=True)
for style in ('office','acrylic','panorama','mid'):
    geo.chassis(walk_fan,True,'mesh' if style=='mid' else style)
    export('lod_case_'+style)
for kind,length,count,height in [('base',260,2,35),('pro',302,3,44),('blower',212,1,29),
                                  ('dual',254,2,34),('wide',287,2,44),('flagship',334,3,47)]:
    mid=length/2-92
    b('Alloy',mid,2,-66,length,5,116)
    b('Carbon',mid,-height/2,-65,length,height,110)
    b('RGB' if height>40 else S,mid,-height+3,-122,length-12,5,4)
    for j in range(count):
        walk_fan((-92+length*(j+.5)/count,-height-5,-65),46,'y','',False)
    export('lod_gpu_'+kind)
for kind in ('air_box','air_twin','cooler_base','cooler_pro'):
    twin=kind in ('air_twin','cooler_pro')
    b('Alloy',0,0,-42,111,113,80)
    if twin:b('Carbon',-63,0,-42,15,113,80)
    walk_fan((0,0,-89),51,'z','',twin)
    export('lod_'+kind)
for count in (2,3):
    disc('Powder',(0,0,-24),35,38)
    disc('RGB',(0,0,-44),33,3,29)
    b('Carbon',64,133,-70,120*count+12,23,116)
    for j in range(count):
        walk_fan((64+(j-(count-1)/2)*120,111,-70),52,'y','')
    export('lod_aio_'+str(count*120))
for kind,w,h,t in [('hdd',100,76,26),('sata',90,61,9)]:
    b('Powder',259,15,-55,108,h,8)
    b('Alloy',259,15,-77,w,h,t)
    b('DriveLabel',235,15,-78-t/2,w*.38,h*.66,1)
    export('lod_drive_'+kind)
for kind in ('m2','sink'):
    b('PCB',54,0,-2,108,23,4)
    b('FlashLabel' if kind=='m2' else 'Carbon',54,0,-6,94,19,4)
    export('lod_ssd_'+kind)
geo.OUT = geo.OUT.parent / 'Workshop'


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

# Steel uprights, return lips and a top shelf for completed towers.
for x in (-177,177):
    for z in (-658,658):
        geo.box(S,x,218,z,36,2156,42,6)
        b(C,x,-823,z,69,74,71)
        for i in range(10):
            b(C,x-19,-732+i*209,z,3,33,12)
for i in range(4):
    y=-811+600*i
    geo.box(S,0,y,0,400,36,1370,5)
    b(A,-201,y,0,8,32,1364)
export('shelf_parts')

# No extra tower on the shelf. Reserve all four surfaces for the player's inventory.
from generate_parts import keys
geo.box(S,0,10,0,460,20,152,5)
for text,x,z,w,d in keys():
    geo.box('Keys',x,24+z*.035,z,w,11,d,1.3)
export('office_keyboard')
for y,w,d in ((7,64,104),(16,69,107),(24,63,94),(31,51,67)):
    geo.box(S,0,y,-5,w,13,d,6)
b(C,0,30,27,4,8,40)
disc(C,(0,34,25),9,7,axis='x')
export('office_mouse')

# Include the starter set, both store tiers, boxes, cable hardware and the largest preview.
total=sum(geo.counts.values())+sum(geo.counts[k] for k in ('desk_terminal','tower','monitor','keyboard','mouse'))
total+=2*geo.counts['light_switch']+15*geo.counts['part_box']+60+560+230
peak=total+max(geo.counts[k]+(96 if k=='tower' else 0) for k in ('tower','keyboard','mouse','monitor'))+12000
print('WORKSHOP TOTAL',total,'PEAK',peak)
assert peak<=100000
from occlusion import bake_floor
bake_floor()
