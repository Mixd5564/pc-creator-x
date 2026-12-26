"""Original 16:9 desktop backgrounds, generated with Blender NumPy."""
import struct
import zlib
from pathlib import Path
import numpy as np

out = Path(__file__).resolve().parents[2]/"Assets/PCX/Resources/Textures/OS"
out.mkdir(parents=True, exist_ok=True)
h,w = 288,512
v,u = np.mgrid[0:h,0:w]/np.array([h,w])[:,None,None]
rng = np.random.default_rng(2026)


def mix(a,b,t):
    t = np.clip(t,0,1)[...,None]
    return a*(1-t)+b*t


def save(version,img):
    def chunk(tag,data):
        return struct.pack(">I",len(data))+tag+data+struct.pack(">I",zlib.crc32(tag+data))
    # Small dither prevents bands on low bit-depth displays.
    pixels = np.clip(img+rng.uniform(-.7,.7,(h,w,1)),0,255).astype("uint8")
    raw = b"".join(bytes([0])+row.tobytes() for row in pixels)
    (out/f"win{version}.png").write_bytes(bytes.fromhex("89504e470d0a1a0a")+
        chunk(b"IHDR",struct.pack(">IIBBBBB",w,h,8,2,0,0,0))+
        chunk(b"IDAT",zlib.compress(raw,9))+chunk(b"IEND",b""))


def glow(x,y,rx,ry):
    return np.exp(-((u-x)/rx)**2-((v-y)/ry)**2)


aero = mix([11,104,197],[100,208,251],glow(.62,.27,.54,.52))
aero = mix(aero,[0,56,152],v**2)
for i,col in enumerate(([11,87,193],[25,188,234],[21,109,224],[25,228,198])):
    d = v-(.6+.1*i+.13*np.sin(5.3*u+i*.59)-.31*u**3)
    aero = mix(aero,col,.55*np.exp(-abs(d)*6)*(d>0))
    aero += np.exp(-abs(d)*145)[...,None]*[69,55,33]
for j in range(18):
    d = v-(.92-.34*u+.12*np.sin(6*u+.048*j)+.006*j)
    aero += np.exp(-abs(d)*430)[...,None]*[24,30,18]
for j in range(42):
    x,y=rng.uniform(.25,.97),rng.uniform(.43,.94)
    r=rng.uniform(.001,.006)
    aero+=glow(x,y,r,r*1.78)[...,None]*75
save(7,aero+glow(.82,.59,.16,.12)[...,None]*[125,93,33])

metro=mix([8,49,139],[0,185,203],.7*u+.37*(1-v))
for i,col in enumerate(([0,152,214],[0,85,172],[4,53,145],[0,122,189],[13,212,214])):
    metro=mix(metro,col,.6*((v+(.66 if i%2 else -.49)*u)>(.13+.14*i if i%2 else .06+.09*i)))
save(8,metro)

beam=mix([3,18,53],[1,130,236],glow(.68,.46,.43,.65))
for j in range(36):
    d=(v-.45)-(.72-u)*rng.uniform(-1.6,1.6)
    beam+=np.exp(-abs(d)*rng.uniform(25,190))[...,None]*[1,6,8]
for i in range(4):
    x=.625+(i%2)*.098
    y=.45+(i//2-.5)*.181
    q=v-y-(u-.62)*(i//2-.5)*.32
    inside=(u>x)&(u<x+.088)&(abs(q)<.08+(u-.62)*.15)
    beam=mix(beam,[99,224,255],inside*(1-(u-x)*5))
save(10,beam)

silk=mix([18,44,124],[151,213,255],glow(.66,.32,.49,.59))
for i in range(11):
    phase=i*.34
    ridge=.84-.065*i+.23*np.sin(5*u+phase)+.17*np.sin(10*u-phase*.8)
    d=(v-ridge)/(.14+.08*np.cos(u*7+phase))
    fold=mix([6,20,105],[33,105,250],np.exp(-abs(d)*1.5))
    fold=mix(fold,[160,229,255],np.exp(-abs(d-.11)*12)*(.48+.42*np.cos(8*u+phase)))
    fold+=np.exp(-abs(d)*82)[...,None]*[61,67,48]
    silk=mix(silk,fold,np.clip(d*100,0,1)*np.exp(-abs(d)*.53))
save(11,silk)

# Three shared, era-independent landscape palettes.
for i,(sky,light,ridge) in enumerate([([21,37,77],[83,212,190],[7,48,68]),
        ([109,40,92],[255,179,93],[72,27,73]),([34,29,79],[158,141,255],[26,18,59])]):
    scene=mix(sky,light,v+.22*glow(.68,.4,.32,.54))
    scene=mix(scene,[255,237,204],np.clip(110*(glow(.68,.43,.105,.187)-.38),0,1)*.86)
    for j in range(4):
        horizon=.53+.11*j+.09*np.sin(7*u+j*2+i)+.022*np.cos(18*u+j)
        scene=mix(scene,ridge,np.clip((v-horizon)*300,0,1)*(.35+j*.15))
    save('Alt'+str(i+1),scene)
