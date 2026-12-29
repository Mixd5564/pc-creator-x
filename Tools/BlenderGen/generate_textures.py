"""Deterministic, 512px artwork, 1K props and 2K hero maps. Run with Blender's bundled NumPy."""
import struct
import sys
import zlib
from pathlib import Path
import numpy as np

out = Path(__file__).resolve().parents[2]/'Assets/PCX/Resources/Textures'
out.mkdir(parents=True,exist_ok=True)
rng = np.random.default_rng(42)
n = 512
y,x = np.mgrid[:n,:n]


def save(name, pixels):
    def chunk(tag, data):
        return struct.pack('>I',len(data))+tag+data+struct.pack('>I',zlib.crc32(tag+data))
    data = np.clip(pixels,0,255).astype('uint8')
    raw = b''.join(bytes([0])+row.tobytes() for row in data)
    header = struct.pack('>IIBBBBB',data.shape[1],data.shape[0],8,6 if data.shape[2]==4 else 2,0,0,0)
    png=(bytes.fromhex('89504e470d0a1a0a')+chunk(b'IHDR',header)+
         chunk(b'IDAT',zlib.compress(raw))+chunk(b'IEND',b''))
    path=out/(name+'.png')
    if not path.exists() or path.read_bytes()!=png:
        path.write_bytes(png)


def noise(w,h):
    a = rng.standard_normal((h,w))
    def interp(axis, size):
        t = np.arange(n)*size/n
        i = t.astype(int)
        f = (t-i).reshape((n,1) if axis==0 else (1,n))
        f = f*f*(3-2*f)
        return a.take(i,axis)*(1-f)+a.take((i+1)%size,axis)*f
    a = interp(0,h)
    return interp(1,w)


def normal(name,height):
    du,dv = [np.roll(height,1,k)-np.roll(height,-1,k) for k in (1,0)]
    vec = np.stack((du,-dv,np.ones_like(du)),2)
    save(name,127.5+127.5*vec/np.linalg.norm(vec,axis=2,keepdims=True))


def tint(rgb,grain):
    return np.array(rgb)+grain[:,:,None]


def workshop_surfaces():
    # Keep the existing UVs, PBR maps, plank boundaries and six-by-five tile layout.
    global n, rng
    n = 2048
    rng = np.random.default_rng(802)
    y,x = np.ogrid[:n,:n]
    grain = rng.standard_normal((n,n),dtype=np.float32)
    def edge(t,count):
        return abs((t*count+n//2)%n-n//2)/count
    joint = np.minimum(edge(x,6),edge(y,5))
    bevel = 11*np.exp(-((joint-5)/2.8)**2) - 48*np.clip((4-joint)/2,0,1)
    tile = rng.normal(0,3,(5,6))[y*5//n,x*6//n]
    stone = 4*noise(7,7)+4*noise(34,34)+3*noise(139,139)+grain*3
    flecks = np.clip(noise(354,354)*1.3+grain*.28-1.3,0,2)
    save('concrete_floor',tint([106,116,124],stone+tile+bevel-13*flecks))
    stucco = noise(178,178)+noise(345,345)*.65
    save('painted_wall',tint([162,173,181],noise(6,6)*3.5+noise(36,36)*2.8+
                              4*stucco-6*np.maximum(0,stucco-1.3)+grain*2))
    for name,rgb in [('wood_top',[181,119,76]),('ash',[198,148,101])]:
        # Vary ring width and bend the grain around small knots without hard UV edges.
        bend = noise(4,8)*13+noise(9,24)*4
        shade = 0
        for i in range(4):
            u,v = rng.integers(210,n-210),i*512+rng.integers(100,412)
            radius = np.hypot((x-u)*.3,y-v)
            bend += (y-v)*2.7*np.exp(-(radius/56)**2)
            shade -= 24*np.exp(-(radius/15)**2)
        phase = (y+bend)*(np.pi*2*49/n)
        rings = np.sin(phase+.54*np.sin(phase)+noise(4,62)*.7)
        plank = rng.uniform(-5,5,(4,1))[y//512,0]
        fiber = noise(13,470)*5+noise(7,104)*4+noise(4,23)*6
        save(name,tint(rgb,plank+fiber+shade+rings*6+grain*2-27*(y%512<4)))


if '--surfaces-only' in sys.argv:
    workshop_surfaces()
    raise SystemExit(0)


grain = noise(n,n)


font=dict(zip('GPUMBSCAER0123456789',[
 '744557','755744','555557','577555','655656','744117','744447','257555','744747','655654',
 '755557','262227','711747','711317','555711','744117','744757','711122','757557','757117']))
def label(img,text,u,v,k,color):
    for j,c in enumerate(text):
        for row,bits in enumerate(font[c]):
            for col in range(3):
                if int(bits)&(4>>col):
                    a,b=u+(4*j+col)*k,v+row*k
                    img[b:b+k,a:a+k]=color

# Preserve the random stream for the legacy 512px artwork.
rng.integers(n,size=48)
rng.integers(8,72,size=32)
def skip_noise(*sizes):
    for w,h in sizes:rng.standard_normal((h,w))
skip_noise((6,n),(24,152),(18,19),(24,24),(5,5),(128,128),(34,34),(5,5),(6,250),(5,7),(3,25))
# Retain the legacy terminal wallpaper asset for existing references.
desktop=tint([9,29,76],76*np.exp(-((x-311)**2+(y-202)**2)/56000))
desktop[(x+y>595)&(x+y<617)]=[36,165,204]
desktop[(x+y>630)&(x+y<639)]=[237,166,63]
label(desktop,'PC',221,209,11,[236,248,255])
save('orion_desktop',desktop)
for business in (False,True):
    screen = tint([12,32,49],y*.028)
    accent = [56,229,169] if business else [66,179,255]
    screen[:,0:100] = [9,20,33]
    screen[32:64,18:78] = accent
    screen[38:60,132:344] = [213,235,255]
    for i in range(5):
        row = 56+38*i
        screen[2*(row):2*(row+6),20:76] = [92,139,172]
        if business:
            col = 68+i*36
            screen[2*(180-22*i-(i%2)*35):440,2*(col):2*(col+22)] = accent
        else:
            screen[2*(row):2*(row+28),124:488] = [26,57,79]
            screen[2*(row+9):2*(row+15),142:2*(153-i*7)] = [192,208,220]
            screen[2*(row+6):2*(row+21),382:466] = accent if i else [255,134,48]
    save('business' if business else 'orders',screen)

# Soft edged, speckled dust deposits. Alpha is scaled per zone during cleaning.
r = ((x-256)/252)**2+((y-256)/246)**2
cloud = noise(10,10)*.2+noise(38,38)*.17+grain*.22
edge = noise(6,6)*.16+noise(24,24)*.08
alpha = np.clip((1-r+edge)*1.5,0,1)*np.clip(.50+cloud*1.35,0,.92)
save('dust_mote',np.dstack((tint([196,192,185],grain*17),alpha*255)))
# Tileable deposits with broad streaks, small clumps and mineral grains.
clumps = noise(10,12)*.17+noise(37,34)*.15+noise(12,86)*.07
density = np.clip(.49+clumps*.49+grain*.12+noise(145,145)*.055,.13,.86)
flecks = np.maximum(0,grain-1.05)*52
save('dust_albedo',np.dstack((tint([158,155,150],clumps*24+grain*7+flecks),density*255)))

for kind,accent in zip(('GPU','MB','PSU','CASE'),((52,204,165),(93,148,250),(252,156,54),(205,92,155))):
    pack = tint([24,32,49],grain*2)
    pack[x+y>716]=accent
    pack[(x+y>680)&(x+y<696)]=accent
    pack[:24]=accent
    label(pack,kind,40,72,26,[229,243,250])
    label(pack,'850' if kind=='PSU' else '2026',312,274,9,accent)
    for i in range(40):
        pack[435:475,42+i*5:43+i*5+i%4]=[201,214,220]
    pack[270:290,40:216]=accent
    for i in range(3):
        pack[2*(174+i*12):2*(179+i*12),40:2*(128-i*12)]=[143,161,182]
    save('pack_'+kind.lower(),pack)

psu=tint([23,31,43],grain*2)
psu[:18]=psu[-18:]=[251,164,50]
label(psu,'PC',24,52,21,[244,249,250])
label(psu,'PSU',300,76,15,[255,175,65])
for i in range(4):
    row=224+i*65
    psu[row:row+4,26:486]=[135,155,175]
    label(psu,['12','5','33','5'][i],38,row+12,6,[246,250,255])
    psu[row+17:row+42,145:452-i*52]=[81,183,198]


poster = tint([17,55,76],grain*2+((x%16==0)|(y%16==0))*10)
poster[26:44,32:290]=[255,164,58]
for i in range(5):
    poster[26:44,2*(173+i*14):2*(181+i*14)]=[113,211,214]
for a,b,w,h in [(16,39,140,188),(30,62,60,61),(30,144,110,9),(30,170,110,9),
                 (30,195,66,15)]+[(104+i*10,53,6,81) for i in range(4)]:
    poster[2*(b):2*(b+h),2*(a):2*(a+w)]=[139,229,234]
    poster[2*(b+3):2*(b+h-3),2*(a+3):2*(a+w-3)]=[16,61,83]
for i in range(12):
    poster[2*(43+i*15):2*(52+i*15),342:360]=[255,166,60]
    poster[2*(43+i*15):2*(52+i*15),368:386]=[99,214,220]
    poster[2*(46+i*15):2*(49+i*15),398:2*(243-i%3*8)]=[189,222,230]
label(poster,'CPU',83,168,6,[212,240,234])
poster[112:254:9,49:60]=[255,170,70]
poster[112:254:9,180:190]=[255,170,70]
for i in range(16):
    poster[292:303,68+i*13:72+i*13]=[255,177,73]
label(poster,'PC01',350,464,6,[138,228,237])
save('assembly_chart',poster)

# Desktop wallpapers use a separate 16:9 canvas.
import runpy
runpy.run_path(str(Path(__file__).with_name("generate_winos.py")))

# Full-size retail labels, printed with the same fonts as the game.
# Install Pillow for Blender's Python in Logs/UiPython (see README).
root=Path(__file__).resolve().parents[2]
sys.path.insert(0,str(root/'Logs/UiPython'))
from PIL import Image, ImageDraw, ImageFont

def package(slot, title, code, accent):
    sheet=Image.new("RGB",(1024,1024),(17,26,43))
    ink=ImageDraw.Draw(sheet)
    def line(x,y,text,size,weight=700,color="#f7fcff"):
        face=ImageFont.truetype(str(root/f"Assets/PCX/Resources/Exo{weight}.ttf"),size)
        ink.text((x,y),text,font=face,fill=color,anchor="lt")
    ink.rectangle((0,0,1024,44),accent)
    for i in range(3):
        a=73+i*38
        ink.polygon([(a,205),(a+42,111),(a+70,111),(a+28,205)],accent)
    line(244,114,"PCX",110,900)
    line(680,136,"SERIES  0"+str(slot+1),42,700,accent)
    ink.rectangle((76,265,940,269),"#405166")
    line(65,322,code,218,900)
    line(75,568,title,62,700,accent)
    ink.rectangle((0,728,1024,1024),accent)
    ink.polygon([(631,1024),(768,728),(788,728),(651,1024)],"#111a2b")
    ink.polygon([(683,1024),(820,728),(1024,728),(1024,1024)],"#111a2b")
    ink.rounded_rectangle((76,770,568,949),10,"#f7fafc")
    for j in range(52):
        x=101+int(8.5*j)
        ink.rectangle((x,789,x+1+(j*7+slot*3+j//4)%6,882),"#0d1628")
    line(115,896,f"5  02431  8100{slot}  9",35,700,"#0d1628")
    line(832,812,"QC",62,900)
    line(829,890,"PASS",35,700,accent)
    save('delivery'+(str(slot) if slot else ''),np.asarray(sheet.resize((512,512),Image.Resampling.LANCZOS)))

for slot,values in enumerate([
    ("Материнская плата","MB","#50b2ff"),("Процессор","CPU","#ff9c46"),
    ("Термопаста","TIM","#c9d4e7"),("Оперативная память","RAM","#59e3ba"),
    ("Накопитель","SSD","#ffc059"),("Охлаждение","FAN","#32cdf4"),
    ("Видеокарта","GPU","#bf9aff"),("Блок питания","PSU","#ff7678"),
    ("Кабели питания","KIT","#f39bc7")]):
    package(slot,*values)

# The caps and legends use the same physical layout, mapped into a square atlas.
sys.path.insert(0,str(Path(__file__).parent))
from generate_parts import keys
atlas=Image.new('RGBA',(2048,2048),(24,33,45,200))
draw=ImageDraw.Draw(atlas)
for text,cx,cz,w,d in keys():
    u,v=(1024+cx*2048/464,1024-cz*2048/464)
    color='#ea682c' if text in ('ESC','ENTER','ENT',' ') else '#384b60' if len(text)>1 or cz>50 else '#243445'
    draw.rectangle((u-w*2.2,v-d*2.2,u+w*2.2,v+d*2.2),color)
    face=ImageFont.truetype('C:/Windows/Fonts/arialbd.ttf',min(36,int((w-3)*6/len(text))))
    draw.text((u,v),text,font=face,fill='#eff6fa',anchor='mm')
skip_noise((37,34),(4,512))
# A dusk landscape for the TV.
sky=np.stack([52+.47*y,43+.19*y,107+.08*y],2)
sky[(x-346)**2+((y-214)*.56)**2<43**2]=[255,226,147]
for i,rgb in enumerate([[144,72,109],[87,58,98],[42,46,80],[19,31,53]]):
    ridge=251+i*56+noise(9+i*3,1)*32+noise(64,1)*6
    sky[y>ridge]=rgb
save('sunset',sky)

# The print uses a warm evening palette and its own UV island above the sofa.
poster=Image.new("RGB",(512,512),"#f3d9b2")
art=ImageDraw.Draw(poster)
art.ellipse((227,60,393,294),fill="#ed8149")
for j,color in enumerate(("#c68566","#7c6668","#38626b","#204455")):
    ridge=[(a,int(221+j*58+48*np.sin(a*.013+j*3)+23*np.cos(a*.023+j))) for a in range(513)]
    art.polygon([(0,512),*ridge,(512,512)],color)
for a in (41,68,124,443,471):
    base=432+int(21*np.sin(a))
    for j in range(3):
        b=base-140+j*34
        art.polygon([(a,b),(a-22-j*4,b+84),(a+22+j*4,b+84)],'#142f3b')
art.rectangle((8,8,503,503),outline='#ead4aa',width=9)
save('landscape',np.asarray(poster))
skin=grain*.9+noise(24,22)*1.6+noise(6,7)*2.1
# Soft circulation at thumb and knuckles. The UV coordinates are mirrored across the grip.
def flush(u,v,w,h):
    return np.exp(-((x/n-u)/w)**2-((1-y/n-v)/h)**2)
warm=flush(.36,.66,.119,.052)+flush(.59,.68,.094,.116)+flush(.59,.767,.09,.08)
crease=flush(.476,.598,.045,.02)+flush(.64,.41,.13,.009)
tone=tint([208,146,111],skin+noise(4,4)*2)+warm[:,:,None]*[12,-4,-1]-crease[:,:,None]*[7,10,9]
for k in range(3):
    q=(.66+.16*(x/n-.37)+k*.006)
    line=np.exp(-((y/n-1+q)*470)**2)*flush(.376,.66,.023,.04)
    tone-=line[:,:,None]*[19,23,21]
save('skin',np.dstack((tone,137+grain*4)))
normal('skin_normal',grain*.013+noise(170,170)*.019)

# Etched nickel lid and printed flash label. Keep glyphs in the albedo; scuff normals stay subtle.
skip_noise((6,512))
lid=Image.new('RGB',(1024,1024),'#c5cdd1')
def etch(sheet,x,y,text,size,color='#35404a',weight=700):
    face=ImageFont.truetype(str(root/f"Assets/PCX/Resources/Exo{weight}.ttf"),size)
    ImageDraw.Draw(sheet).text((x,y),text,font=face,fill=color,anchor="lt")
etch(lid,120,156,"ORION",148)
etch(lid,128,356,"X6   5600",96)
etch(lid,130,508,"3.60 GHz   /   6 CORE",58)
etch(lid,130,600,"PCX-06   •   0552",50,weight=500)
ink=ImageDraw.Draw(lid)
for i in range(63):
    if (i*37%11)<7:ink.rectangle(tuple(2*v for v in (66+i*4,373,67+i*4,414)),'#536172')
for i in range(15):
    for j in range(15):
        if (i*i+j*7+i*j)%17<8:ink.rectangle(tuple(2*v for v in (361+6*i,333+6*j,366+6*i,338+6*j)),'#35404a')

tag=Image.new('RGB',(512,146),'#e1e9e9')
ImageDraw.Draw(tag).rectangle((0,0,124,145),'#e36422')
etch(tag,10,26,'M.2',50,'#ffffff')
etch(tag,12,88,'NVMe',31,'#ffffff')
etch(tag,147,15,'VECTOR   /   1 TB',37)
etch(tag,149,67,'PCIe   GEN4    ×4',21)
for i in range(77):
    if i*3%11<8:ImageDraw.Draw(tag).rectangle((148+i*4,102,149+i*4,130),'#182639')


# Three self-lit television channels, authored at the display aspect ratio.
tv=out/'TV'
tv.mkdir(exist_ok=True)
def lettering(art,pos,text,size,color):
    art.text(pos,text,font=ImageFont.truetype(str(root/'Assets/PCX/Resources/Exo700.ttf'),size),fill=color,anchor="lt")
Image.fromarray(np.uint8(np.clip(sky,0,255))).resize((512,256),Image.Resampling.LANCZOS).save(tv/'dusk.png')
chip=Image.new('RGB',(512,256),'#091b32')
art=ImageDraw.Draw(chip)
for i in range(30):
    a=9*i
    art.line([(512,a),(455,a),(408,a-47),(310,a-47)],fill='#135263',width=2)
    art.ellipse((432,a-26,436,a-22),fill='#54a5c9')
for r,color in [(81,'#143956'),(70,'#299794'),(63,'#071728'),(52,'#1c344d'),(46,'#ff9944'),(41,'#152438')]:
    art.rounded_rectangle((380-r,122-r,380+r,122+r),radius=10,fill=color)
for i in range(-5,6):
    for s in [-1,1]:
        art.line((380+i*10,122+s*65,380+i*10,122+s*92),fill='#71dbc2',width=4)
        art.line((380+s*65,122+i*10,380+s*92,122+i*10),fill='#71dbc2',width=4)
lettering(art,(351,111),'PCX',26,'#edfaff')
lettering(art,(24,37),'02   /   ТЕХНО',20,'#5de3cc')
lettering(art,(21,76),'ЖЕЛЕЗО',54,'#eff8ff')
lettering(art,(25,151),'ЧТО ВНУТРИ ПРОЦЕССОРА',16,'#bed2ea')
art.rectangle((23,203,280,208),fill='#265475')
art.rectangle((23,203,168,208),fill='#f88539')
chip.save(tv/'hardware.png')
city=Image.new('RGB',(512,256))
art=ImageDraw.Draw(city)
for i in range(256):
    t=min(1,i/175)
    art.line((0,i,512,i),fill=(int(13+101*t*t),int(18+47*t),int(56+83*t)))
for i in range(110):
    u,v=rng.integers(512),rng.integers(125)
    art.point((int(u),int(v)),fill='#e9feff')
art.ellipse((327,26,393,92),fill='#d5efff')
for layer in range(3):
    u=-10
    while u<512:
        width=int(rng.integers(17,48))
        v=int(rng.integers(34+38*layer,130+35*layer))
        art.rectangle((u,v,u+width,222),fill=['#333365','#1a2050','#0c1530'][layer])
        art.line((u,v,u+width,v),fill=['#9c7bc8','#358da0','#444074'][layer])
        if rng.random()<.25:
            art.line((u+8,v-16,u+8,v),fill='#263358',width=2)
            art.point((u+8,v-16),fill='#ff536e')
        for a in range(u+4,u+width-4,6):
            for b in range(v+4,219,8):
                if rng.random()<.43:
                    art.rectangle((a,b,a+2,b+3),fill=['#52bdca','#ffb367','#9869b4'][int(rng.integers(3))])
        u+=width+2
for i in range(222,256):
    for j in range(512):
        rgb=city.getpixel(((j+int(rng.integers(-5,6)))%512,221-(i-222)*2))
        city.putpixel((j,i),tuple(int(k*.74) for k in rgb))
city.save(tv/'night.png')

# Irregular carbon residue, blistered copper and a soft halo.
yy,xx=np.mgrid[-1:1:512j,-1:1:512j]
soot=noise(63,63)*.06+noise(17,21)*.07+noise(7,7)*.09
dist=np.sqrt(xx**2+yy**2)+soot+grain*.022
edge=np.exp(-((dist-.46)/.15)**2)
alpha=np.clip((.87-dist)*2.1,0,1)*np.clip((1-xx*xx-yy*yy)*5,0,1)
ash=np.clip(19+grain*6+noise(32,32)*7,4,50)
Image.fromarray(np.uint8(np.dstack((ash+edge*116,ash+edge*42,ash+edge*8,alpha*255)))).save(out/'scorch.png')


# Physical surfaces. Height is in texels, image rows run down (+Y normals run up).
def resolution(size):
    global n,y,x,grain,wear
    n=size
    y,x=np.mgrid[:n,:n].astype(np.int32)
    grain=rng.standard_normal((n,n),dtype=np.float32)
    wear=np.maximum(0,noise(18,19)+grain*.19-1)

rng=np.random.default_rng(805)
resolution(2048)
def pbr(name,color,h,metal,smooth,base=None):
    save(base or name,color)
    normal(name+'_normal',h)
    # Estimate cavity shading from neighbouring ridges at two spatial scales.
    cavity=sum(np.maximum(0,np.roll(h,d,axis)-h) for axis in (0,1) for d in (-5,-2,2,5))
    ao=np.clip(255-cavity*23,76,255)
    save(name+'_AO',np.repeat(ao[:,:,None],3,axis=2))
    zero=np.zeros_like(h)
    save(name+'_Metallic',np.dstack((zero+metal,zero,zero,smooth+grain*3+wear*9)))

# Route fine bundles on a 45 degree grid. Vias, solder fillets and silk have
# different heights so copper catches the task light independently of the mask.
silk=Image.new('RGB',(n,n),'#123838')
relief=Image.new('L',(n,n))
ink,emboss=ImageDraw.Draw(silk),ImageDraw.Draw(relief)
for group in range(32):
    for bank in range(3):
        start=int(rng.integers(16,202))+bank*642
        dy=int(rng.integers(5,14))*8*(-1 if group%2 else 1)
        for k in range(7):
            a=start+7*k
            b=group*64+8*k
            bend=a+102+int(group%4)*19
            u,v=a+410+k*6,b+dy
            path=[(a,b),(bend,b),(bend+abs(dy),v),(u,v)]
            ink.line(path,('#46877a','#276864','#327168','#b37944')[group%4],3)
            emboss.line(path,32,3)
            for cx,cy in ((a,b),(u,v)):
                ink.ellipse((cx-4,cy-4,cx+4,cy+4),'#e6b565')
                ink.ellipse((cx-2,cy-2,cx+2,cy+2),'#101e24')
                emboss.ellipse((cx-4,cy-4,cx+4,cy+4),86)
                emboss.ellipse((cx-2,cy-2,cx+2,cy+2),0)
for i in range(192):
    a,b=i%12*168+int(rng.integers(8,96)),i//12*128+int(rng.integers(8,56))
    ink.rectangle((a,b,a+47,b+25),'#143232','#d7ded4',2)
    ink.rounded_rectangle((a+4,b+5,a+43,b+20),4,'#c4c0af')
    emboss.rounded_rectangle((a+4,b+5,a+43,b+20),4,121)
    ink.rectangle((a+13,b+4,a+34,b+21),'#1c1c22')
    emboss.rectangle((a+13,b+4,a+34,b+21),186)
    etch(silk,a,b+31,('R' if i%2 else 'C')+str(100+i),15,'#e1ece1')
for i,name in enumerate(('DIMM_A1','SYS_FAN','PCIEX16','M.2  PCIe')):
    etch(silk,48+i*490,965,name,26,'#e1ece1')
height=np.asarray(relief).astype(np.float32)/100
pbr('pcb',np.asarray(silk)+grain[:,:,None]*1.6,height+grain*.009,
    np.where((height>.5)&(height<1.6),199,12),np.where(height>1.6,48,128+height*47),'pcb_albedo')
del height
scratches=np.zeros_like(grain)
for i in range(520):
    a,b=rng.integers(n,size=2)
    scratches[b,a:a+int(rng.integers(7,178))]=rng.uniform(.06,.27)
brush=noise(8,n)*.092+noise(22,317)*.042+grain*.012-scratches
pbr('brushed_metal',tint([224,230,238],brush*85),brush,204,154+brush*146-wear*24)
powder=noise(830,830)*.065+grain*.044
pbr('powder',tint([224,230,237],powder*74),powder,69,87+powder*116)
# Hexagonal cells, solid frame paint is a separate material.
dx=np.abs((x+16*(y//28%2))%32-16)
dy=np.abs(y%28-14)
rim=np.clip((np.maximum(dy,.866*dx+.5*dy)-10.2)/2.8,0,1)
pbr('vent',tint([15,17,20],rim*202+grain*3),rim*1.7+powder,133*rim,37+rim*82)
del rim,dx,dy,scratches,brush
fracture=Image.new('L',(n,n))
draw=ImageDraw.Draw(fracture)
for i in range(6):
    a,b=round(i*n/6),int(rng.integers(150,n-150))
    for j in range(34):
        u,v=a+int(rng.integers(5,24)),b+int(rng.integers(-14,15))
        draw.line((a,b,u,v),192-j*4,2 if j<12 else 1)
        if j%9==4:draw.line((a,b,a+16,b+22,a+39,b+31),67,1)
        a,b=u,v
# The AO receivers span the entire 7.66 x 6.46 m floor and 1330 x 612 mm mat.
joint=np.minimum(np.abs((x*6+n//2)%n-n//2)/6,np.abs((y*5+n//2)%n-n//2)/5)
seam=np.clip(2.1-joint,0,1.4)/1.4+np.asarray(fracture)/255
pore=np.maximum(0,noise(684,684)+grain*.31-1.6)
stone=noise(34,34)*4+noise(138,138)*2+grain*4+noise(7,7)*5-pore*26
pbr('concrete_floor',tint([106,116,124],stone-seam*46+wear*6),stone*.008-seam*1.1,4,
    131+stone*1.3+wear*26+noise(11,12)*13-seam*68)
pbr('painted_wall',tint([162,173,181],grain*4+noise(24,24)*2+noise(5,5)*4),
    noise(498,498)*.11+grain*.056,0,36+wear*9)
del seam,stone,pore
warp=noise(4,8)*5
wood=noise(6,1060)*6+8*np.sin(y*np.pi/17+warp)+noise(3,25)*6+4*np.sin(y*np.pi/4+warp*2)
for name,rgb in [('wood_top',[181,119,76]),('ash',[198,148,101])]:
    joint=(y%512<4)
    pbr(name,tint(rgb,grain*2+wood-joint*29),wood*.013-joint*.38,0,112+wood*1.45-wear*19)
mmx=np.round(x*1330/n).astype(np.int32)
mmy=np.round(y*612/n).astype(np.int32)
grid=(mmx%50<1.6)|(mmy%50==0)
ticks=((mmx%5==0)&(mmy%50<np.where(mmx%10==0,6,3)))|((mmy%5==0)&(mmx%50<np.where(mmy%10==0,6,3)))
# Individual millimetre divisions on the ruler along the lower edge.
ticks|=((np.floor(x*1330/n)!=np.floor((x-1)*1330/n))&(mmy>599)&(mmy<605))
pbr('esd_mat',tint([30,51,60],grain*2+grid*38+ticks*66+wear*5),grid*.07+grain*.058,0,45+grid*20+wear*15)
del grid,ticks,wood,warp,powder
resolution(1024)
brush=noise(8,n)*.12+noise(22,217)*.045+grain*.013
powder=noise(394,394)*.06+grain*.032
rubber=noise(342,342)*.11+grain*.054
pbr('rubber',tint([32,36,41],rubber*53),rubber,0,48+rubber*81)
plait=np.sin((x+y)*np.pi/8)*np.cos((x-y)*np.pi/12)
pbr('braid',tint([218,223,227],plait*23+grain*4),plait*.41+grain*.035,4,61+plait*24)
drive=Image.new('RGB',(n,n),'#dee3db')
ImageDraw.Draw(drive).rectangle((0,35,n,207),'#1f374a')
etch(drive,58,77,'ORION    /    STORAGE',86,'#fcfcfc')
for i,line in enumerate(('SATA     3.0 Gb/s','DC 5V     •     12V','S/N  9448-03-AK','RoHS     •     QC  PASS')):
    etch(drive,56,255+i*118,line,78)
for i in range(133):
    if (i*37%11)<7:ImageDraw.Draw(drive).rectangle((62+i*7,780,65+i*7,935),'#20313c')
pbr('drive_label',np.asarray(drive),grain*.015,5,54+grain*5)
edge=np.clip(1-np.minimum.reduce([x,y,n-1-x,n-1-y])/46,0,1)**2
dust=edge*(np.maximum(0,grain-1.2)*64+noise(10,420)*11+28)
save('glass_edge',np.dstack((tint([183,212,226],dust*.51),np.clip(14+dust,13,130))))
etched=np.asarray(lid)[:,:,0]<130
pbr('ihs',np.asarray(lid)+brush[:,:,None]*37,brush*.6-etched*.26,183,152-etched*67)
for name,img in [('psu',Image.fromarray(psu.astype('uint8'))),('flash_label',tag)]:
    img=img.resize((n,n),Image.Resampling.LANCZOS)
    if name=='psu':
        etch(img,56,334,'ATX   /   650 W     •     DC OUTPUT',43,'#e1ece1')
    else:
        etch(img,307,565,'S/N   09-3728-AC     •     3.3 V',29)
    label_hd=np.asarray(img)
    ink=label_hd[:,:,0]/255
    pbr(name,label_hd,grain*.016+ink*.08,6,54+ink*38)
strand=np.where((x//16+y//16)%4<2,x,y)
weave=np.sin((strand%16+.5)*np.pi/16)
pbr('carbon',tint([219,226,234],weave*17+grain*3),weave*.43+.04*np.cos(strand*np.pi/2),38,67+weave*30)
hole=np.hypot(x%128-64,y%128-64)
pbr('pegboard',tint([53,72,86],grain*2-(hole<20)*44+((hole>=20)&(hole<24))*24),np.clip((hole-23)/3,-1,0)*2+powder,64,78+powder*32)
weave=np.sin(x*np.pi/4)*np.cos(y*np.pi/4)
pbr('linen',tint([46,115,126],grain*5+weave*14+noise(37,34)*3),weave*.18+grain*.035,0,35+weave*12)
pbr('enamel',tint([200,211,202],grain+brush*11),brush*.19,94,152+brush*36)
pbr('keycaps',np.asarray(atlas.resize((n,n),Image.Resampling.LANCZOS))[:,:,:3],grain*.044+powder*.45,2,51+grain*6)

# Neutral dielectrics shared by mouse shells, key frames and display bezels.
plastic=grain*.023+noise(320,320)*.032
pbr('plastic',tint([241,244,246],plastic*85),plastic,0,62+plastic*91)
save('throw',tint([233,147,81],grain*6+weave*15+noise(37,34)*3))

# 120 model plates, 256 x 32 per label. Stable row order matches the catalog.
import json
plate=Image.new('RGB',(1024,1024),'#111b29')
art=ImageDraw.Draw(plate)
for i,row in enumerate(json.loads((root/'Assets/PCX/Resources/Data/parts_catalog.json').read_text(encoding='utf8'))['parts']):
    u,v=i%4*256,i//4*32
    title=(row['brand']+' '+row['name']).upper()
    size=23
    while True:
        face=ImageFont.truetype(str(root/'Assets/PCX/Resources/Exo700.ttf'),size)
        if face.getlength(title)<231:break
        size-=1
    art.rectangle((u+3,v+4,u+7,v+27),['#ff8947','#32daf0','#af98ff','#ff4959'][i%4])
    art.text((u+14,v+16),title,font=face,anchor='lm',fill='#f0f7ff')
plate.save(root/'Assets/PCX/Resources/Data/plates.png')
workshop_surfaces()
