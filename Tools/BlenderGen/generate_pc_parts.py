"""Generate all PC modules from the project root using Blender in background mode."""
import sys
from pathlib import Path
from math import cos, sin, tau
from mathutils import Vector

sys.path.insert(0, str(Path(__file__).resolve().parent))
from geometry import box, counts, export, node, prism, radial, round_part, solid

def fan(center, r, axis='z', suffix='', light=True):
    round_part('Carbon', center, r, 10, .87*r, axis, 32)
    if light:
        sign = 1 if axis=='x' else -1
        round_part('RGB', radial(center,axis,0,0,5.6*sign), .97*r, 1, .9*r, axis, 32)
    node('FanBlade'+suffix, center)
    round_part('Alloy', center, .22*r, 9, axis=axis, n=16)
    for i in range(9):
        def blade(t):
            return [radial(center,axis,r*s*cos(a+i*tau/9),r*s*sin(a+i*tau/9),t+pitch)
                    for s,a,pitch in [(.18,0,1),(.51,.08,1),(.84,.34,1),
                                      (.81,.72,-1),(.48,.49,-1),(.18,.36,-1)]]
        prism('Carbon', blade(-.9), blade(.9))
    node('Body')


C, A, P, K = 'Carbon', 'Alloy', 'PCB', 'Copper'
node('Body')
# Chassis. Feet touch the bench, tray face at z=78, glass inner face at -105.
box(C,0,232,86,410,414,16,3)
for s in (-1,1):
    box(C,0,232+s*210,0,424,16,208,3)
    box(A,0,232+s*210,-105,414,4,2)
    if s>0:
        box(C,202,232,0,14,410,196,2)
    else:
        box(C,-202,268,0,14,338,196,2)
        for side in (-1,1):
            box(C,-202,65,side*90,14,70,16,2)
    for j in (-1,1):
        box(C,s*170,7,j*75,48,14,36,3)
for i in range(32):
    box(A,-175+i*10,450.6,0,3,1,145)
round_part('RGB',(174,451,-60),9,2,6,'y',20)
box(C,0,103,0,390,6,194,1)
box(C,146,65,-89,93,70,12,2)
for i in range(10):
    box(A,110+i*8,65,-96,2,43,2)
for x in (-182,-54,68):
    for y in (126,260,395):
        round_part(K,(x,y,69),4,18,n=8)
for i in range(3):
    y = 99+132*i
    for j in (-1,1):
        for k in (-1,1):
            round_part(A,(211,y+j*54,k*54),3,4,axis='x',n=8)
    fan((216,y,0),60,'x','_Front'+str(i))
for i in range(13):
    box(C,224,232,-84+14*i,1,412,1)
for i in range(19):
    box(C,225,43+i*21,0,1,1,172)
for s in (-1,1):
    box(C,218,232,s*91,20,416,10,2)
# Exhaust on rear wall
fan((-188,343,-17),50,'x','_Rear',False)
node('GlassPanel')
box('Glass',0,232,-107,394,393,4,1)
for side in (-1,1):
    box('Ink',side*201,232,-107,9,421,5,1)
    box('Ink',0,232+side*203,-107,394,13,5,1)
box(A,-196,232,-110,1.3,390,1)
export('case_mid')

# Board datum is the middle of the mounting plane (-57,261,60).
for pro in (False,True):
    box(P,0,0,-3,266,292,6,1)
    for x in (-125,3,125):
        for y in (-135,-1,134):
            if x==3 or y==-1:
                round_part(A,(x,y,-7),4,2,n=8)
    box(A if pro else C,-105,68,-24,42,110,36,4)
    for i in range(6):
        box(A,-105,35+i*12,-43,32,3,2)
    box(C,-20,113,-17,119,28,22,3)
    for i in range(16):
        box(A if pro else C,-73+i*7,113,-30,3,24,5)
    for i in range(9):
        round_part(A,(-70,-12+i*12,-13),4,14,n=8)
    box(A,-7,27,-10,76,76,8,2)
    box(K,-7,27,-15,64,64,2)
    for x in (56,72,88,104):
        box(C,x,35,-12,11,152,12)
        box(A,x,35,-19,3,140,2)
        for s in (-1,1):
            box(A,x,35+s*74,-21,10,6,6)
    for y in (-96,-123):
        box(A,-37,y,-13,149,11,14,1)
        box(C,-37,y,-21,138,5,2)
    box(C,-65,-56,-12,10,26,12)
    box(C,122,35,-15,14,57,18,1)
    for i in range(12):
        for x in (119,125):
            box(K,x,10+i*4.5,-25,2,2,2)
    box(A if pro else C,84,-87,-14,58,58,16,4)
    for i in range(8):
        box(C,64+i*6,-87,-23,3,42,2)
    for i in range(18):
        box(A,-121+9*i,-77,-6.5,5,2,1)
        box(C,-121+9*i,-83,-8,6,4,4)
    if pro:
        box('Amber',-105,68,-45,6,104,2)
        box('Amber',84,-87,-25,54,7,2)
        box('Amber',-20,103,-34,110,4,2)
    box(C,-91,133,-14,31,16,16)
    for i in range(4):
        box(K,-103+i*8,133,-23,4,9,2)
    export('mb_pro' if pro else 'mb_base')

box(P,0,0,-2,61,61,4)
box(A,0,0,-7,54,54,6,2)
export('cpu')
round_part('Compound',(0,0,-1),10,2,n=16)
export('paste')

for pro in (False,True):
    box(P,0,0,-19,4,138,38)
    box(C,0,0,-24,11,139,36,2)
    for i in range(8):
        box(A,0,-57+i*16,-31,12,4,20)
    if pro:
        node('RGBStrip')
        box('RGB',0,0,-45,9,133,6,2)
    export('ram_pro' if pro else 'ram_base')

box(P,54,0,-2,108,23,4)
for x in (16,42,68,91):
    box(C,x,0,-6,18,18,4)
box(A,60,0,-9,64,20,2)
for i in range(9):
    box(C,32+i*7,0,-11,3,18,2)
round_part(A,(105,0,-6),4,4,2,n=8)
export('ssd_m2')

for pro in (False,True):
    box(A,0,0,-5,51,51,10,2)
    # Air enters on +X next to the DIMMs, flows between fins towards the rear.
    for i in range(6 if pro else 4):
        x=(i-(2.5 if pro else 1.5))*8
        round_part(K,(x,0,-13),3,64,axis='y',n=8)
        for side in (-1,1):
            round_part(K,(x,side*32,-58),3,94,n=8)
    layers=22 if pro else 16
    for i in range(layers):
        box(A,-5,0,-22-i*76/(layers-1),81,92,1.65)
    box(C,-5,0,-100,82,94,3,1)
    for i in range(6):
        box('Amber' if pro else A,-31+10*i,0,-102,4,31,1)
    for side in (-1,1):
        box(A,37,side*39,-60,5,7,78)
    fan((43,0,-60),44,'x')
    export('cooler_pro' if pro else 'cooler_base')

# PCIe connector datum. Both cards share the same power lead location.
for pro in (False,True):
    length = 326 if pro else 260
    mid = length/2-92
    box(P,0,0,-5,134,4,10)
    box(A,mid,2,-66,length,5,116,2)
    box(C,mid,-14,-65,length,27,110,4)
    for i in range(40):
        box(A,-85+i*(length-14)/39,-12,-122,3,21,6)
    box(C,mid,-20,-128,length,15,7,2)
    box(C,mid,-29,-65,length,5,116,1)
    box(C,148,5,-112,26,12,21,2)
    for i in range(8):
        box(C,-66+i*10,5,-65,4,1,82)
    for i in range(3 if pro else 2):
        fan((-36+i*(107 if pro else 134),-38,-65),50,'y','_'+str(i),False)
    node('RGBStrip')
    box('RGB',mid,-13,-132,length-24,3,2)
    export('gpu_pro' if pro else 'gpu_base')

for pro in (False,True):
    box(C,90,34,0,180,68,162,4)
    # Rear I/O projects through the dedicated chassis opening.
    node('RearIO')
    box(C,-8,34,0,16,66,158,2)
    disc=(-17,34,34)
    round_part('Ink',disc,27,3,axis='x',n=24)
    for i in range(-4,5):
        box(A,-19,34,34+i*5,2,2*(26**2-(i*5)**2)**.5,2)
    box('Ink',-18,34,-11,5,24,16,2)
    box(A,-21,40,-11,1,6,3)
    box(A,-17,34,-46,3,29,39,1)
    box('Ink',-19,34,-46,3,24,34,1)
    for i in (-1,0,1):
        box(K,-21,31+6*(i==0),-46+9*i,2,8,2)
    node('Body')
    # Printed power label and modular connectors facing the service panel.
    box('Ink',53,34,-82,84,47,2)
    box('Amber' if pro else A,19,34,-84,6,40,2)
    for i,w in enumerate((53,35,46)):
        box(A,29+w/2,44-i*8,-84,w,3,2)
    for i in range(3):
        box('Amber' if pro else C,32+i*9,19,-84,6,6,2)
        for j in range(2):
            box('Ink',119+i*18,24+j*20,-86,15,14,6,1)
            for k in (-1,1):
                box(K,119+i*18+k*3,24+j*20,-90,3,7,2)
    export('psu_pro' if pro else 'psu_base')


def cable(path, mat):
    points = list(map(Vector,path))
    verts, faces = [], []
    for i,p in enumerate(points):
        tangent = (points[min(i+1,len(points)-1)]-points[max(i-1,0)]).normalized()
        u = Vector((1,0,0)) if p.y<200 else Vector((0,1,0))
        v = tangent.cross(u).normalized()
        ring = [p+2.1*(u*cos(tau*j/6)+v*sin(tau*j/6)) for j in range(6)]
        verts.extend(ring)
        if i:
            for j in range(6):
                a, b = 6*i+j, 6*i+(j+1)%6
                faces.append((a-6,b-6,b,a))
    faces.extend([list(reversed(range(6))),list(range(len(verts)-6,len(verts)))])
    solid(mat,verts,faces)


for i in range(5):
    x, y = 43+i*5, 283+i*6
    node("PCIe")
    cable([(x,176,-73),(x,183,-80),(x,180,-93),(x,168,-99),
           (x,130,-99),(x,115,-90),(x,106,-75)], A if i==1 else C)
    node("ATX")
    cable([(65,y,36),(65,y,-10),(76,y,-22),(125,y,-22),(139,y,-8),
           (139,y,78)], A if i==1 else C)
    node("EPS")
    cable([(-148,389+i*3,36),(-148,389+i*3,2),(-135,404+i*3,-5),
           (-112,407+i*3,10),(-112,407+i*3,78)], A if i==1 else C)
export('cables')

round_part(A,(0,0,-2),5,4,n=10)
round_part(C,(0,0,4),2,8,n=6)
box(C,0,0,-4.3,7,1.4,.6)
box(C,0,0,-4.3,1.4,7,.6)
export('screw')
round_part(A,(0,0,0),3,14,axis='x',n=10)
box(A,0,-34,0,4,68,4,1)
box(C,6,-68,0,16,6,6)
export('socket_latch')
assert counts['screw']<=80 and counts['socket_latch']<=120
total = sum(counts.values())+14*counts['screw']-sum(min(counts[k+'_base'],counts[k+'_pro'])
    for k in ('ram','mb','gpu','psu','cooler'))+max(counts['ram_base'],counts['ram_pro'])
print('MAX BUILD', total)
assert total <= 20000
