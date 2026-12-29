"""Workshop peripherals. Dimensions and atlas coordinates share one key layout."""
from math import sin, cos, pi


def keys():
    # Key pitch 19 mm, six rows including a separated function row.
    def row(left,z,items):
        for item in items:
            text,w,h = (item,1,1) if isinstance(item,str) else item
            if text:
                yield text,left+9.5*w,z+9.5*(h-1),19*w-1.6,19*h-1.6
            left+=19*w
    for j,items in enumerate([
        [('CTRL',1.25,1),('OS',1.25,1),('ALT',1.25,1),(' ',6.25,1),
         ('ALT',1.25,1),('FN',1.25,1),('MENU',1.25,1),('CTRL',1.25,1)],
        [('SHIFT',2.25,1),*'ZXCVBNM,./',('SHIFT',2.75,1)],
        [('CAPS',1.75,1),*"ASDFGHJKL;'",('ENTER',2.25,1)],
        [('TAB',1.5,1),*'QWERTYUIOP[]',('\\',1.5,1)],
        [*'`1234567890-=',('BACK',2,1)]]):
        yield from row(-220,-55+j*19,items)
    yield from row(-220,64,['ESC',('',1,1)]+[
        ('',.5,1) if i in (5,10) else 'F'+str(i-(i>5)-(i>10)) for i in range(1,15)])
    for j,items in enumerate([['←','↓','→'],['','↑'],[],['DEL','END','PD'],['INS','HM','PU'],['PRT','SL','PA']]):
        yield from row(73,64 if j==5 else -55+j*19,items)
    for j,items in enumerate([[('0',2,1),'.',('ENT',1,2)],'123',['4','5','6',('+',1,2)],'789',['NUM','/','*','-']]):
        yield from row(140,-55+j*19,items)


def peripherals(g):
    box,disc,node=g.box,g.round_part,g.node
    # Tapered keycaps, open underneath. The top bevel catches the task light.
    def layer(x,y,z,w,d):
        return [(x+i*w/2,y+(z+j*d/2)*.052,z+j*d/2) for i,j in [(-1,-1),(-1,1),(1,1),(1,-1)]]
    g.prism('Ink',layer(0,6,0,456,149),layer(0,18,0,462,158),2.3)
    box('Teal',0,7,0,451,6,145,2)
    for side in (-1,1):
        for z in (-62,62):
            box('Ink',side*194,4+z*.04,z,32,8+z*.08,14,1)
    for text,x,z,w,d in keys():
        lift=abs(z)*.042
        vs=layer(x,18,z,w,d)+layer(x,28+lift,z,w-2,d-2)+layer(x,30+lift,z,w-4,d-4)
        g.solid('Keys',vs,[(i,i//4*4+(i+1)%4,i//4*4+(i+1)%4+4,i+4) for i in range(8)]+[(8,9,10,11)])
    for i in range(3):
        box('RGB' if i==0 else 'Steel',152+i*24,21.6,62,11,1.3,3)
    box('RGB',0,9,-77,436,2,2)
    g.export('keyboard')

    # Cross sections from palm to nose. Smooth the arched shell and split click plates.
    def loft(mat,sections,points):
        n=len(points)
        vs=[(cx+x*w,y+h*v,z) for z,cx,w,y,h in sections for x,v in points]
        faces=[list(reversed(range(n))),list(range(len(vs)-n,len(vs)))]
        for row in range(len(sections)-1):
            for i in range(n):
                a=row*n+i
                b=row*n+(i+1)%n
                faces.append((a,b,b+n,a+n))
        g.solid(mat,vs,faces)
    profile=[(-.82,0),(.82,0),(1,.23),(.96,.55),(.78,.78),(.48,.95),(0,1),(-.48,.95),(-.78,.78),(-.96,.55),(-1,.23)]
    body=[(-59,0,9,4,10),(-55,0,21,2,21),(-44,1,32,1,31),(-26,2,37,1,39),(-9,2,36,1,41),(1,2,34,1,39)]
    front=[(8,1,33,1,31),(28,0,34,1,26),(48,0,32,1,19),(56,0,26,2,13),(59,0,14,3,7)]
    loft('Ink',[(z,c,w,y,h*.74) for z,c,w,y,h in body]+front,profile)
    loft('Steel',[(z,c,w+.35,9,h-7) for z,c,w,y,h in body],profile)
    loft('RGB',[(z,c,w*1.014,7.6,1.55) for z,c,w,y,h in body+front],profile)
    for side in (-1,1):
        loft('Steel',[(z,side*(w+gap)/2,(w-gap)/2,y,h) for z,w,gap,y,h in [
            (2,33,1,29,10),(11,34,1,26,12),(16,34,6,24,12),(36,34,6,17,13),
            (41,34,1,15,12),(53,30,1,12,10),(58,23,1,12,6)]],profile)
        box('Alloy',-32,19,6+side*9,6,6,16,1.9)
    disc('Ink',(0,30,26),10,9,axis='x',n=20)
    for i in range(24):
        a=i*pi/12
        box('Rubber',0,30+10*sin(a),26+10*cos(a),7,1.7,1.7)
    g.export('mouse')

    for side in (-1,1):
        def foot(x,z,width,height):
            return [(side*x+i*width/2,y,z) for i,y in [(-1,0),(1,0),(1,height),(-1,height)]]
        g.prism('Alloy',foot(154,-109,25,11),foot(1,53,39,26),3)
    box('Steel',0,10,80,107,19,61,5)
    box('Alloy',0,139,65,57,245,40,6)
    box('Ink',0,141,44,23,79,6,2)
    box('Ink',0,334,0,710,420,48,7)
    box('Steel',0,133,-24,696,15,7,2)
    box('Alloy',0,133,-28,48,4,2)
    box('Ink',298,133,-27.5,31,8,2)  # dynamic power LED inset
    box('Steel',0,339,40,486,259,40,17)
    box('Ink',0,307,64,115,126,17,7)
    for i in range(32):
        box('Ink',-186+i*12,427,60,5,37,3)
    for x in (-140,144):
        box('Ink',x,269,60,115,47,3)
        for i in range(3):
            u=x+32*(i-1)
            box('Alloy',u,266,62,22,12,3)
            box('Ink',u,266,64,17,7,2)
    node('Screen')
    box('ScreenBlue',0,334,-27,678,385,6)
    g.export('monitor')


def hd(g,part,pro=False):
    """Detail passes use the assembly datums, so loose and installed pieces share one mesh."""
    b,d=g.box,g.round_part
    A,C,G,K='Alloy','Carbon','Gold','Copper'
    g.node('Body')
    if part=='mb':
        # VRM chokes, MOSFETs, positive latches, plated mounting holes.
        for i in range(7):
            x=-55+i*15
            b('Powder',x,78,-13,12,12,14,1.3)
            b(A,x,78,-20,8,8,1)
            b('Ink',x,90,-9,10,7,6,.6)
            for s in (-1,1):
                for j in range(3):b(A,x+3*(j-1),90+s*4,-8,1,2,1)
        for x in (56,72,88,104):
            for y in (-44,114):
                b('Ink',x,y,-23,10,5,13,1)
                b('Paper',x,y,-30,8,6,3,.8)
        for y in (-96,-116,-136):
            b('Ink',44,y,-14,12,10,16,1)
            b('Paper',44,y,-23,9,7,3)
        for x in (-124,0,124):
            for y in (-136,134):
                d(G,(x,y,-6.5),5,1,2.4,n=12)
                d(A,(x,y,-8.5),3.7,3,n=12)
                for w,h in ((4,1),(1,4)):b('Ink',x,y,-10,w,h,.4)
        for i in range(22):
            x=-118+i*7
            b('Ink',x,-69,-7.3,4,3,2.6)
            for y in (-71,-67):b(A,x,y,-7,3,1,2)
        for y in (-7,9,25,41,57,73,89):
            b(C,-84,y,-14,9,11,13,1)
            b(A,-84,y,-21,6,8,2)
            d(C,(-55,y,-13),4.3,13,n=12)
            d(A,(-55,y,-20),4,1.4,n=12)
            b('Ink',-55,y,-21,5,1,1)
        for side in (-1,1):
            b(A,-7+side*35,27,-16,5,70,4,1)
            b(A,-7,27+side*35,-16,65,5,4,1)
            for x in (-40,26):
                d(C,(x,27+side*33,-18),2.3,2,n=10)
        for i in range(9):
            b('Ink',-108,25+i*11,-44,27,3,2)
        for i in range(14):
            b(G,-104+i*9,-96,-22,4,2,1.4)
        d('Ink',(28,-99,-16),13,10,n=20)
        d(A,(28,-99,-22),11,3,n=24)
        for k in (-1,1):
            b(C,28,-99,-24,7 if k<0 else 1,1 if k<0 else 7,1)
    if part=='cpu':
        b('PCB',0,0,-1.7,61,61,3,1)
        b(K,0,0,-3.3,58,58,.5)
        b('PCB',0,0,-4,60,60,1)
        b(A,0,0,-5.7,56,56,2.4,1)
        b(A,0,0,-8,52,52,3.8,1.1)
        b('IHS',0,0,-10,49,49,.26)
        g.prism(G,[(-29,29,z) for z in (-4.65,-4.95)]+[(-24,29,-4.95),(-24,29,-4.65)],
                   [(-29,24,z) for z in (-4.65,-4.95)]+[(-28.9,24,-4.95),(-28.9,24,-4.65)])
        for i in range(14):
            for j in range(14):
                if 4<i<9 and 4<j<9:continue
                b(G,(i-6.5)*4,(j-6.5)*4,.05,2.6,2.6,.5)
        for i in range(4):
            for j in range(3):b(C,-6+i*4,-5+j*5,.45,2,3,1.4)
    if part=='ram':
        for i in range(31):
            if i!=14:b(G,0,-64+i*4.25,-3,4.6,3,5.6)
        for side in (-1,1):
            for j in range(6):
                b(A,side*6,-52+j*21,-20,2,14,9)
            b('Amber' if pro else 'Ink',side*6,0,-38,2,124,3)
        if pro:
            for j in range(7):b(A,0,-60+j*20,-45,10,2,6)
    if part=='ssd':
        for i in range(10):
            if i!=3:b(G,4,-9+i*2,-2,8,1.3,4.4)
        for i in range(11):
            b('Copper',12+i*7,10,-5,3,1.5,2)
            b(A,12+i*7,-10,-5,2,1.5,2)
        b('FlashLabel',57,0,-9,65,18,1)
        b(A,94,0,-8,10,11,1)
        for j in range(3):b(C,94,3-j*3,-9,6,1,1)
    if part=='cooler':
        for i in range(6 if pro else 4):
            for y in (-32,32):
                x=(i-(2.5 if pro else 1.5))*8
                d(K,(x,y,-104),3.7,5,n=12)
                d(A,(x,y,-107),2.8,2,n=10)
        for u in (-37,37):
            for v in (-37,37):
                b(C,43,u,-60+v,11,14,14,2)
                d(A,(49,u,-60+v),3,2,axis='x',n=10)
        d('Amber',(49,0,-60),8,1,axis='x',n=20)
    if part=='gpu':
        length=326 if pro else 260
        mid=length/2-92
        for i in range(36):
            if i!=6:b(G,-64+i*3.6,0,-4,2.7,4.5,8)
        for j in range(3):
            y=-7-j*7
            d(K,(mid,y,-126),2.5,length-26,axis='x',n=12)
            for side in (-1,1):
                d(K,(mid+side*(length/2-13),y,-112),2.45,28,n=10)
        for i in range(8):
            b('Ink',145+(i%4)*4.8,2+(i//4)*5,-123,3.8,3.7,3)
            b(G,145+(i%4)*4.8,2+(i//4)*5,-125,1.1,1.1,2)
        for i in range(3 if pro else 2):
            x=-36+i*(107 if pro else 134)
            d(A,(x,-42,-65),51,3,48,'y',36)
            d('Amber' if pro else A,(x,-43,-65),9,2,axis='y',n=20)
            d(C,(x,-44.3,-65),4.5,1,axis='y',n=16)
            for s in (-1,1):
                b(A,x,-38,-65+s*54,78,11,5,2)
                for k in (-1,1):
                    d(A,(x+k*45,-39,-65+s*46),3,9,axis='y',n=10)
        # Chamfered corner rails and slotted backplate.
        for s in (-1,1):
            b(C,mid+s*(length*.5-5),-31,-65,11,22,106,4)
        for i in range(12):
            b('Ink',mid+length/2-10-i*5,5,-58,3,2,65)
        b('Amber',mid,5,-112,82,2,4)
    if part=='psu':
        # Recessed grille on the top face, with crossed supports and a metal boss.
        d('Ink',(90,68,0),67,1,axis='y',n=36)
        for i in range(7):
            r=17+i*8
            d(A,(90,69,0),r,1.7,r-1.6,'y',28)
        for s in (-1,1):
            b(C,90+s*32,70,0,3,2,116)
            for z in (-61,61):d(A,(90+s*62,69,z),4,2,axis='y',n=10)
        d(A,(90,69,0),13,2,axis='y',n=24)
        d(C,(90,70,0),10,2,axis='y',n=20)
        g.node('RearIO')
        b(C,-20,34,-11,2,20,13,1)
        b('Amber',-21.4,39,-11,1,5,2)
        d(A,(-21,29,-11),3,1,2,'x',12)

def epochs(g, fan):
    """Alternate assemblies in millimetres using the same screw and connector datums."""
    from mathutils import Vector
    b,d,export=g.box,g.round_part,g.export
    a,c,k,p='Alloy','Carbon','Copper','PCB'
    for style in ('office','acrylic','panorama'):
        g.chassis(fan,style=style)
        export('case_'+style)

    for style in ('classic','sport','armor'):
        b(p,0,0,-3,266,292,6,2)
        b(a,-7,27,-10,76,76,8,2)
        for x in (56,72,88,104):
            b(c,x,35,-12,11,152,12)
            b('Gold',x,35,-19,2,140,2)
            for s in (-1,1):b('Paper',x,35+s*74,-21,10,6,6)
        for i in range(3):
            y=-96-20*i
            b('Paper' if style=='classic' else a,-37,y,-13,149,11,14,1)
            b(c,-37,y,-21,138,5,2)
        for j in range(6):
            b('Amber' if style=='classic' else c,121,-76+j*14,-12,18,11,12)
            b('Ink',121,-76+j*14,-19,13,6,2)
        for i in range(9):
            for x,y in ((-72,12*i-14),(-114+15*i,117)):
                d(a,(x,y,-15),5,18,n=12)
                d('Ink',(x,y,-24),4,1,n=10)
        for x,y in [(-105,52),(78,-87),(-15,93)]:
            w,h=(43,109) if x==-105 else (56,52) if x>0 else (108,26)
            b(a if style=='armor' else k if style=='classic' else 'Amber',x,y,-21,w,h,30,3)
            for j in range(9):b(c if style!='classic' else a,x+w*(j-4)/10,y,-38,3,h-6,5)
        if style=='classic':
            b(k,-12,-29,-14,48,30,14)
            for i in range(10):b(a,-34+i*5,-29,-26,2,30,10)
        else:
            b(c,-66,-56,-11,11,25,11)
            if style=='armor':
                b(a,-106,57,-43,46,87,9,3)
                for i in range(3):b('RGB',-117+i*10,54,-48,3,68,2)
                b(a,-30,-78,-16,164,10,17,1)
        hd(g,'mb',style=='armor')
        export('mb_'+style)

    for i in range(8):
        for side in (-1,1):b('Ink',side*3,-56+i*16,-24,3,13,17,1)
    b(p,0,0,-18,3,138,36)
    for i in range(40):b('Gold',0,-63+i*3.2,-2,4,2,5)
    export('ram_bare')
    for kind,w,h,t in [('hdd',100,76,26),('sata',90,61,9)]:
        # Right drive cage, relative to the NVMe anchor.
        x,y,z=259,15,-77
        for sign in (-1,1):
            b('Powder',x,y+sign*(h/2+3),z+44,110,5,121,1)
            b('Alloy',x,y+sign*(h/2+3),z-17,108,3,3)
        b('Ink',x,y,z+22,108,h,8,2)
        b(c,x,y,z,w,h,t,3)
        b(a if kind=='hdd' else 'Steel',x,y,z-t/2,w-5,h-5,3,1)
        if kind=='hdd':
            d(a,(x+18,y,z-15),26,3,21,n=32)
            d(c,(x+22,y,z-17),7,3,n=16)
        b('DriveLabel',x-24,y,z-t/2-2,w*.38,h*.66,1)
        for side in (-1,1):
            for j in (-1,1):d(a,(x+side*(w/2-6),y+j*(h/2-6),z-t/2-2),3,3,n=10)
        export('drive_'+kind)
    b(p,54,0,-2,108,23,4)
    for j in range(15):b(a,5+j*7,0,-9,4,21,11,1)
    b(c,54,0,-15,94,12,3,1)
    export('ssd_sink')
    for kind,length,count,height in [('blower',212,1,29),('dual',254,2,34),('wide',287,2,44),('flagship',334,3,47)]:
        mid=length/2-92
        b(p,0,0,-5,134,4,10)
        b(a,mid,2,-66,length,5,116,2)
        b(c,mid,-height/2,-65,length,height,110,4)
        for j in range(86):b(a,-87+j*(length-10)/85,-height/2,-121,1.5,height-10,6)
        for s in (-1,1):
            b('Powder',mid,-height+1,-65+s*55,length,12,7,2)
            for j in range(count+1):
                d(a,(-88+j*(length-8)/count,-height-5,-65+s*53),3,2,axis='y',n=10)
        b('Powder',mid,-height+2,-65,length,6,116,2)
        for j in range(count):
            fan((-92+length*(j+.5)/count,-height-5,-65),49,'y','_GPU'+str(j),False)
        b(c,148 if count>1 else 103,5,-112,26,12,21,2)
        if height>40:
            b('RGB',mid,-height+1,-126,length-12,3,3)
            for j in range(3):d(k,(mid,-11-j*6,-126),2.6,length-23,axis='x',n=10)
        if count==3:
            for j in range(6):
                for i in range(2):b('Gold',138+j*4,2+i*6,-123,2,3,3)
            for j in range(16):b('Ink',-80+j*6,5,-63,3,1,90)
        export('gpu_'+kind)
    d(a,(0,0,-16),41,30,n=32)
    for i in range(30):
        u=i*pi/15
        d(a,(44*cos(u),44*sin(u),-19),3,31,n=8)
    fan((0,0,-41),44,'z','_Box',False)
    export('air_box')
    b(a,0,0,-6,51,51,12,2)
    for j in range(6):
        for side in (-1,1):d(k,(-41+j*13,side*27,-61),3,109,n=10)
    for x in (-34,13):
        for i in range(41):b(a,x,0,-21-i*2.25,32,93,1.45)
        b('Powder',x,0,-113,36,95,4,1)
        fan((x+22,0,-66),46,'x','_Tower'+str(x),False)
    export('air_twin')
    for count in (2,3):
        d(k,(0,0,-4),31,8,n=32)
        d('Powder',(0,0,-24),35,38,n=40)
        d('RGB',(0,0,-44),33,3,29,n=40)
        d('Ink',(0,0,-45),29,2,n=36)
        g.node('Radiator')
        b(c,64,133,-70,120*count+12,23,116,3)
        for j in range(96):b(a,64+(j-47.5)*count*1.24,133,-128,1.5,19,3)
        for j in range(count):
            x=64+(j-(count-1)/2)*120
            g.node('Radiator')
            b('Powder',x,114,-70,117,15,115,3)
            b('RGB',x,115,-129,107,3,2)
            g.node('Body')  # Fan housing is separate from the radiator for clearance checks.
            fan((x,101,-70),55,'y','_Rad'+str(j))
        for hose in range(2):
            g.node('Hose'+str(hose))
            end=64+60*count+5
            path=[Vector(v) for v in [(27,8-hose*15,-28),(76,-10-hose*21,-148+6*hose),
                                       (end+14,-21-hose*12,-134+7*hose),(end,123,-93-hose*20)]]
            def curve(t):
                return sum((path[i]*w for i,w in enumerate(((1-t)**3,3*t*(1-t)**2,3*t*t*(1-t),t**3))),Vector())
            rings=[]
            for j in range(49):
                t=j/48
                axis=(curve(t+.001)-curve(t-.001)).normalized()
                u=axis.cross(Vector((0,0,1))).normalized()
                v=axis.cross(u)
                rings.extend(curve(t)+6*(u*cos(i*pi/6)+v*sin(i*pi/6)) for i in range(12))
            g.solid('Braid',rings,[(r+i,r+(i+1)%12,r+12+(i+1)%12,r+12+i) for r in range(0,576,12) for i in range(12)])
            for y,r in ((113,8),(118,9),(123,8)):
                d(a if y!=118 else 'Rubber',(end,y,-93-hose*20),r,5,axis='y',n=16)
            d(a,(32,8-hose*15,-28),7,11,axis='x',n=16)
        export('aio_'+str(120*count))
