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


def ribbon(img,d,shade,light,width,glint):
    # Signed distance in screen heights. Feather even the narrow specular crest.
    t=np.maximum(0,d)/width
    layer=mix(shade,light,np.exp(-t*1.35))
    layer+=np.exp(-abs(d)*175)[...,None]*glint
    return mix(img,layer,(.5+d*h)*np.exp(-t*.29))


vignette=np.clip(1-.55*(u-.56)**2-.31*(v-.5)**2,0,1)[...,None]
aero=mix([4,38,124],[72,200,249],glow(.67,.26,.56,.58))
for i in range(5):
    curve=.51+.105*i+.18*np.sin(u*4.7+.51*i)-.24*u**4
    aero=ribbon(aero,v-curve,[2,42,128],[19,132+15*i,247],.20,[88,58,18])
for j in range(7):
    d=v-(.95-.52*u+.13*np.sin(6*u+.07*j)+.007*j)
    aero+=np.exp(-abs(d)*285)[...,None]*[52,48,28]
aero+=glow(.76,.38,.16,.17)[...,None]*[95,87,32]
for j in range(42):
    x,y=rng.uniform(.25,.97),rng.uniform(.43,.94)
    r=rng.uniform(.001,.006)
    aero+=glow(x,y,r,r*1.78)[...,None]*77
save(7,aero*vignette)

metro=mix([8,49,139],[0,185,203],.7*u+.37*(1-v))
for i,col in enumerate(([0,152,214],[0,85,172],[4,53,145],[0,122,189],[13,212,214])):
    metro=mix(metro,col,.6*((v+(.66 if i%2 else -.49)*u)>(.13+.14*i if i%2 else .06+.09*i)))
save(8,metro)

beam=mix([2,12,39],[8,109,212],glow(.71,.45,.52,.73))
for j in range(36):
    d=(v-.45)-(.72-u)*rng.uniform(-1.6,1.6)
    beam+=np.exp(-abs(d)*rng.uniform(25,190))[...,None]*[.5,2,4]
for j in range(5):
    d=v-.82+.98*(u-.17)-.18*j+.14*np.sin(4*u-.57*j)
    beam=ribbon(beam,d,[4,18,57],[4,83+20*j,219],.18,[33,59,46])
save(10,beam*vignette)

silk=mix([14,18,80],[88,154,255],glow(.64,.22,.46,.54))
for j in range(10):
    t=j*.43
    edge=.22+.094*j+.29*np.cos(5.3*u+t*.62)+.092*np.sin(11*u-1.1*t)
    width=.135+.073*np.sin(8*u-t)
    highlight=mix([54,69,238],[94,199,255],.5+.5*np.cos(8*u+t))
    shade=mix([7,15,68],[58,27,165],glow(.83,.64,.34,.58))
    silk=ribbon(silk,v-edge,shade,highlight,width,[78,72,48])
silk+=glow(.79,.48,.33,.41)[...,None]*[22,6,36]
save(11,silk*vignette)

# Three shared, era-independent landscape palettes.
for i,(sky,light,ridge) in enumerate([([21,37,77],[83,212,190],[7,48,68]),
        ([109,40,92],[255,179,93],[72,27,73]),([34,29,79],[158,141,255],[26,18,59])]):
    scene=mix(sky,light,v+.22*glow(.68,.4,.32,.54))
    scene=mix(scene,[255,237,204],np.clip(110*(glow(.68,.43,.105,.187)-.38),0,1)*.86)
    for j in range(4):
        horizon=.53+.11*j+.09*np.sin(7*u+j*2+i)+.022*np.cos(18*u+j)
        scene=mix(scene,ridge,np.clip((v-horizon)*300,0,1)*(.35+j*.15))
    save('Alt'+str(i+1),scene)
