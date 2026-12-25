"""Deterministic, periodic 256px maps. Run with Blender's bundled NumPy."""
import struct
import zlib
from pathlib import Path
import numpy as np

out = Path(__file__).resolve().parents[2]/'Assets/PCX/Resources/Textures'
out.mkdir(parents=True,exist_ok=True)
rng = np.random.default_rng(42)
n = 256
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


grain = noise(256,256)
pcb = tint([23,65,66],grain*2)
height = np.zeros_like(grain)
for i in range(24):
    start = int(rng.integers(n))
    line = (x-start)%n
    row = (i*11+np.clip(line-42,0,29)*(1 if i%2 else -1))%n
    d = (y-row+n/2)%n-n/2
    trace = (abs(d)<1.4)&(line<142)
    pcb[trace] = [43,98,93]
    height[trace] = .18
    pads = (line-140)**2+d*d<14
    pcb[pads] = [199,164,92]
    height[pads] = .35
    pcb[(line-140)**2+d*d<3] = [15,25,30]
save('pcb_albedo',pcb)
normal('pcb_normal',height)
normal('brushed_metal_normal',noise(7,256)*.12+grain*.025)
normal('carbon_normal',np.sin(x*np.pi/4)*np.sin(y*np.pi/4)*.16+grain*.025)
save('esd_mat',tint([30,51,60],grain*2+((x%32==0)|(y%32==0))*17))
save('painted_wall',tint([154,171,182],grain*4+noise(24,24)*2+noise(5,5)*4))
save('concrete_floor',tint([108,119,128],noise(5,5)*7+noise(34,34)*5+grain*7-
                            ((x<2)|(y<2))*36))
save('wood_top',tint([184,121,73],grain*3+noise(6,140)*7+
                     6*np.sin(y*np.pi/4+noise(5,7)*3)+noise(3,25)*6))
save('pegboard',tint([53,72,86],grain*2-(((x%32-16)**2+(y%32-16)**2)<26)*42))
for business in (False,True):
    screen = tint([12,32,49],y*.055)
    accent = [56,229,169] if business else [66,179,255]
    screen[:,0:50] = [9,20,33]
    screen[16:32,9:39] = accent
    screen[19:30,66:172] = [213,235,255]
    for i in range(5):
        row = 56+38*i
        screen[row:row+6,10:38] = [92,139,172]
        if business:
            col = 68+i*36
            screen[180-22*i-(i%2)*35:220,col:col+22] = accent
        else:
            screen[row:row+28,62:244] = [26,57,79]
            screen[row+9:row+15,71:153-i*7] = [192,208,220]
            screen[row+6:row+21,191:233] = accent if i else [255,134,48]
    save('business' if business else 'orders',screen)

# Soft edged, speckled dust deposits. Alpha is scaled per zone during cleaning.
r = ((x-128)/126)**2+((y-128)/123)**2
cloud = noise(10,10)*.2+noise(38,38)*.17+grain*.22
edge = noise(6,6)*.16+noise(24,24)*.08
alpha = np.clip((1-r+edge)*1.5,0,1)*np.clip(.50+cloud*1.35,0,.92)
save('dust_mote',np.dstack((tint([196,192,185],grain*17),alpha*255)))
# Tileable deposits with broad streaks, small clumps and mineral grains.
clumps = noise(10,12)*.17+noise(37,34)*.15+noise(12,86)*.07
density = np.clip(.49+clumps*.49+grain*.09,.13,.86)
flecks = np.maximum(0,grain-1.05)*52
save('dust_albedo',np.dstack((tint([158,155,150],clumps*24+grain*7+flecks),density*255)))

letters = dict(zip('GPUMBSCAE',[
    '744557','755744','555557','577555','655656','744117','744447','257555','744747']))
for kind,accent in zip(('GPU','MB','PSU','CASE'),((52,204,165),(93,148,250),(252,156,54),(205,92,155))):
    pack = tint([24,32,49],grain*2)
    pack[x+y>358]=accent
    pack[(x+y>340)&(x+y<348)]=accent
    pack[:12]=accent
    for j,c in enumerate(kind):
        for row,bits in enumerate(letters[c]):
            for col in range(3):
                if int(bits)&(4>>col):
                    i,k=20+j*55+col*13,36+row*13
                    pack[k:k+13,i:i+13]=[229,243,250]
    pack[135:145,20:108]=accent
    for i in range(3):
        pack[174+i*12:179+i*12,20:128-i*12]=[143,161,182]
    save('pack_'+kind.lower(),pack)

poster = tint([17,55,76],grain*2+((x%16==0)|(y%16==0))*10)
poster[13:22,16:145]=[255,164,58]
for i in range(5):
    poster[13:22,173+i*14:181+i*14]=[113,211,214]
for a,b,w,h in [(16,39,140,188),(30,62,60,61),(30,144,110,9),(30,170,110,9),
                 (30,195,66,15)]+[(104+i*10,53,6,81) for i in range(4)]:
    poster[b:b+h,a:a+w]=[139,229,234]
    poster[b+3:b+h-3,a+3:a+w-3]=[16,61,83]
for i in range(12):
    poster[43+i*15:52+i*15,171:180]=[255,166,60]
    poster[43+i*15:52+i*15,184:193]=[99,214,220]
    poster[46+i*15:49+i*15,199:243-i%3*8]=[189,222,230]
save('assembly_chart',poster)

# Desktop wallpapers use a separate 16:9 canvas.
import runpy
runpy.run_path(str(Path(__file__).with_name("generate_winos.py")))
