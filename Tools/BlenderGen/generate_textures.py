"""Deterministic, periodic 512px maps. Run with Blender's bundled NumPy."""
import struct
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
    header = struct.pack('>IIBBBBB',n,n,8,6 if data.shape[2]==4 else 2,0,0,0)
    (out/(name+'.png')).write_bytes(bytes.fromhex('89504e470d0a1a0a')+
        chunk(b'IHDR',header)+chunk(b'IDAT',zlib.compress(raw))+chunk(b'IEND',b''))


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


grain = noise(n,n)
pcb = tint([23,65,66],grain*2)
height = np.zeros_like(grain)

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

for i in range(48):
    line=(x-int(rng.integers(n)))%n
    row=(i*11+np.clip(line-70,0,58)*(1 if i//6%2 else -1))%n
    d=(y-row+n/2)%n-n/2
    trace=(abs(d)<=1)&(line<237)
    pcb[trace]=[171,107,54] if i%3==0 else [57,127,110]
    height[trace]=.23
    via=(line-237)**2+d*d
    pcb[via<30]=[236,183,92]
    height[via<30]=.48
    pcb[via<6]=[16,28,32]
for i in range(32):
    a,b=i%4*128+int(rng.integers(8,72)),i//4*64+8
    pcb[b:b+22,a:a+38]=[224,241,226]
    pcb[b+2:b+20,a+2:a+36]=[13,47,45]
    pcb[b+5:b+17,a+5:a+33]=[199,190,154]
    pcb[b+4:b+18,a+11:a+27]=[28,30,34]
    height[b+5:b+17,a+5:a+33]=.76
    height[b+4:b+18,a+11:a+27]=1.4
    label(pcb,('R' if i%2 else 'C')+str(10+i),a,b+25,2,[238,246,230])
save('pcb_albedo',pcb)
normal('pcb_normal',height)
normal('brushed_metal_normal',noise(6,n)*.23+noise(24,152)*.08+grain*.022)
warp=((x//12+y//12)%4<2)
strand=np.where(warp,x,y)
normal('carbon_normal',.83*np.sin((strand%12+.5)*np.pi/12)+.09*np.cos(strand*np.pi/2)+grain*.02)
wear=np.maximum(0,noise(18,19)+grain*.26-1)
def surface(name,rgb,value,relief):
    save(name,np.dstack((tint(rgb,value+wear*9),np.clip(210+value*1.6-wear*48,70,255))))
    normal(name+'_normal',relief+grain*.035-wear*.09)
grid=((x%64<2)|(y%64<2))
ticks=((x%16==0)&(y%64<9))|((y%16==0)&(x%64<9))
surface('esd_mat',[30,51,60],grain*2+grid*26+ticks*38,grid*.08)
seam=(x<3)|(y<3)
surface('painted_wall',[154,171,182],grain*4+noise(24,24)*2+noise(5,5)*4-seam*12,noise(128,128)*.06-seam*.16)
stone=noise(34,34)*5+grain*6
surface('concrete_floor',[108,119,128],noise(5,5)*7+stone-seam*36,stone*.008-seam*.44)
wood=noise(6,250)*7+7*np.sin(y*np.pi/6+noise(5,7)*3)+noise(3,25)*6
surface('wood_top',[184,121,73],grain*3+wood-(y%128<2)*29,wood*.012-(y%128<2)*.24)
hole=(x%64-32)**2+(y%64-32)**2
surface('pegboard',[53,72,86],grain*2-(hole<100)*44+((hole>=100)&(hole<144))*24,np.clip((hole-135)/68,-1,0))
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
save('psu',psu)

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
import sys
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
