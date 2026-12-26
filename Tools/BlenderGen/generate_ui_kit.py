"""Run with Blender -b -P after python -m pip install -t Logs/UiPython qrcode==8.2."""
from pathlib import Path
import math
import struct
import sys
import zlib
import numpy as np

root = Path(__file__).resolve().parents[2]
sys.path.insert(0, str(root/'Logs/UiPython'))
import qrcode

out = root/'Assets/PCX/Resources/UI'
out.mkdir(parents=True, exist_ok=True)


def save(name, pixels):
    def chunk(tag, data):
        return struct.pack('>I',len(data))+tag+data+struct.pack('>I',zlib.crc32(tag+data))
    h,w,_ = pixels.shape
    rows = b''.join(b'\0'+row.tobytes() for row in np.clip(pixels,0,255).astype('uint8'))
    (out/(name+'.png')).write_bytes(bytes.fromhex('89504e470d0a1a0a')+
        chunk(b'IHDR',struct.pack('>IIBBBBB',w,h,8,6,0,0,0))+
        chunk(b'IDAT',zlib.compress(rows,9))+chunk(b'IEND',b''))


def rgb(color):
    return np.array([color>>16,(color>>8)&255,color&255],float)


def box(l,t,r,b,radius=0):
    dx=np.maximum(l-x,x-r)+radius
    dy=np.maximum(t-y,y-b)+radius
    return np.hypot(np.maximum(dx,0),np.maximum(dy,0))+np.minimum(np.maximum(dx,dy),0)-radius


def gradient(a,b,t):
    return rgb(a)+(rgb(b)-rgb(a))*np.clip(t,0,1)[...,None]


y,x=np.mgrid[:80,:80]+.5


def skin(name,top,bottom,edge,radius=12,alpha=255,inset=3):
    d=box(inset,inset,80-inset,80-inset-2,radius)
    face=gradient(top,bottom,(y-inset)/(78-inset*2))
    if name.startswith('Aero'):
        face+=np.maximum(0,1-y/30)[...,None]*32
        face[y<18]+=21
    if name not in ('Metro','Ten'):
        face[y<inset+2]+=31
        face[y>=76-inset]*=.82
    a=np.clip(.5-d,0,1)
    if inset:
        shade=np.exp(-np.maximum(box(inset,inset+2,80-inset,80-inset,radius),0)*.63)*88
    else:
        shade=np.zeros_like(d)
    f=np.clip(-d-.5,0,1)[...,None]
    col=(rgb(edge)*(1-f)+face*f)
    opacity=alpha*a+shade*(1-a)
    col*=((alpha*a)/np.maximum(opacity,1))[...,None]
    save(name,np.dstack((col,opacity)))


skin('Primary',0xffab57,0xff792d,0xffbd80)
skin('Secondary',0x354459,0x1e2939,0x51637a)
skin('Success',0x50eac1,0x17ba98,0x8ff7db)
skin('Danger',0xe64a56,0xb42337,0xff7c80)
skin('Card',0x233145,0x141d2a,0x3e5167,15)
skin('Panel',0x172335,0x0e1520,0x35445b,14)
skin('Neutral',0xffffff,0xdfebff,0xdbe8ff)
skin('Aero',0xb7d9f9,0x73acd8,0xe5f8ff,9,204,0)
skin('AeroBar',0x2a739c,0x092e58,0x91cbe2,0,225,0)
skin('AeroClose',0xd94631,0x922014,0x8c3328,4,255,0)
skin('AeroMin',0x83aacc,0x4275a2,0x355f87,4,255,0)
skin('Metro',0x00a0ad,0x00a0ad,0x006877,0,255,0)
skin('Ten',0xffffff,0xffffff,0x62758c,0,255,0)
skin('Mica',0xf3f7fd,0xe4e9f2,0xb0bccb,12,249,0)
d=box(15,13,65,66,12)
save('Shadow',np.dstack((np.zeros((80,80,3)),108*np.exp(-np.maximum(0,d)**2/93))))

# Supersampled vector silhouettes, downsampled with premultiplied alpha.
y,x=(np.mgrid[:256,:256]+.5)/4
img=np.zeros((256,256,4))


def paint(mask,a,b=None,opacity=1):
    if b is None:
        col=rgb(a)
    else:
        lo,hi=y[mask].min(),y[mask].max()
        col=gradient(a,b,(y[mask]-lo)/max(.01,hi-lo))
    img[mask,:3]=img[mask,:3]*(1-opacity)+col*opacity
    img[mask,3]=img[mask,3]*(1-opacity)+255*opacity


def poly(points,*colors):
    inside=np.zeros_like(x,bool)
    for (a,b),(c,d) in zip(points,points[1:]+points[:1]):
        if b!=d:
            inside^=((y>b)!=(y>d))&(x<a+(y-b)*(c-a)/(d-b))
    paint(inside,*colors)


def oval(a,b,w,h,*colors):
    paint(((x-a)/w)**2+((y-b)/h)**2<=1,*colors)


def rect(l,t,r,b,radius,*colors):
    paint(box(l,t,r,b,radius)<=0,*colors)


def stroke(points,width,color):
    for (a,b),(c,d) in zip(points,points[1:]):
        u=np.clip(((x-a)*(c-a)+(y-b)*(d-b))/((c-a)**2+(d-b)**2),0,1)
        paint(np.hypot(x-a-u*(c-a),y-b-u*(d-b))<=width/2,color)


def icon(name):
    pixels=img.reshape(64,4,64,4,4).mean(axis=(1,3))
    pixels[:,:,:3]*=255/np.maximum(pixels[:,:,3:],1)
    save('Icon'+name,pixels)
    img.fill(0)


rect(25,41,39,55,2,0x44576e,0xe3f5ff)
rect(14,53,50,58,2,0xf2fbff,0x768ca3)
rect(2,7,62,47,4,0xe3f5ff,0x8293a8)
rect(3,8,61,44,3,0x2a3c51,0x091624)
rect(6,11,58,41,1,0x59dfff,0x054ec2)
poly([(6,11),(54,11),(6,34)],0x99efff,0x45b2ef)
for i in range(4):
    rect(32+8*(i%2),19+8*(i//2),39+8*(i%2),26+8*(i//2),0,0xf4ffff)
icon('Computer')

# Office shortcuts share the desktop's silhouette scale.
poly([(3,24),(32,4),(61,24),(61,55),(3,55)],0x068bf7,0x093594)
rect(11,10,53,47,3,0xffffff,0xc3ebff)
for i in range(3):
    rect(17,17+i*6,39 if i==0 else 47,20+i*6,1,0x3997d5)
poly([(3,24),(34,43),(3,56)],0x70e2ff,0x058ad9)
poly([(61,24),(30,43),(61,56)],0x2cabff,0x0562cf)
poly([(3,56),(32,36),(61,56)],0x81efff,0x0e9fed)
icon('Mail')

rect(19,5,45,24,5,0xe5f2fa,0x557191)
rect(24,10,40,22,2,0x284867)
rect(3,17,61,56,5,0x167d91,0x033d60)
rect(4,17,60,36,4,0x65efda,0x019f9a)
for cx in (15,49):
    rect(cx-4,31,cx+4,43,1,0x2d4559)
    rect(cx-3,32,cx+3,40,1,0xffffff,0x91afc8)
stroke([(23,48),(38,33)],6,0xcce7ff)
oval(39,32,7,7,0xffffff,0xafcce1)
poly([(39,24),(39,32),(47,32),(47,24)],0x089b99)
icon('Workshop')

rect(17,4,45,32,12,0xffd685,0x954225)
rect(21,8,41,31,9,0x703125)
poly([(10,18),(51,18),(57,55),(5,55)],0xffd45e,0xe66b12)
poly([(51,18),(57,21),(62,55),(54,55)],0xd76b13,0xa63307)
stroke([(19,24),(19,29),(22,34),(26,36),(35,36),(39,34),(42,29),(42,24)],3,0xfffcdd)
oval(49,47,13,13,0xffffff,0xdbf8f2)
oval(49,47,11,11,0x14c599,0x027d6f)
stroke([(44,47),(54,47)],3,0xffffff)
stroke([(49,42),(49,52)],3,0xffffff)
icon('Store')

# A striped awning and an open sales counter.
rect(8,19,56,57,3,0xfffcf2,0xd3dccf)
rect(13,28,51,50,1,0x34637d,0x112941)
rect(5,51,59,58,2,0xffb03f,0xcb5a17)
rect(12,7,52,15,3,0xffdb70,0xfb8432)
for i in range(5):
    l=3+11.6*i
    colors=(0xfffce6,0xc5deed) if i%2 else (0xff8a59,0xc93028)
    poly([(12+i*8,11),(20+i*8,11),(l+11.6,24),(l,24)],*colors)
    oval(l+5.8,24,5.8,5,*colors)
rect(19,39,30,49,1,0xffdb8b,0xd4944f)
rect(33,34,45,49,1,0xa0e8fa,0x3495c2)
icon('Market')

poly([(4,22),(31,10),(60,22),(32,34)],0xffeaae,0xe1a14a)
poly([(4,22),(32,34),(32,61),(4,48)],0xe49e42,0xa35814)
poly([(32,34),(60,22),(60,48),(32,61)],0xffda76,0xdc8b31)
poly([(4,22),(15,17),(42,28),(42,38),(33,42),(33,33)],0xfff0b5,0xffd78b)
poly([(13,12),(21,12),(21,2),(34,2),(34,12),(43,12),(28,29)],0xffffff)
poly([(17,14),(23,14),(23,3),(32,3),(32,14),(39,14),(28,26)],0x69edb3,0x009858)
stroke([(10,39),(23,45)],2,0xffe498)
icon('Installer')

for s,col in [(1,0xe4f8ff),(.9,0x084f89),(.82,0x0a9bea)]:
    poly([(32+(a-32)*s,31+(b-31)*s) for a,b in [(32,1),(59,12),(56,36),(48,49),(32,62),(16,49),(8,36),(5,12)]],col)
poly([(32,6),(54,15),(32,31),(10,15)],0x7dffed,0x28baff)
poly([(10,15),(32,31),(32,56),(19,46),(12,34)],0x0d94ec,0x17318f)
poly([(32,31),(54,15),(52,35),(46,45),(32,56)],0x0bcdcd,0x006d91)
stroke([(19,30),(28,39),(46,20)],5,0xffffff)
icon('Shield')

for k in range(2):
    a=1-k*.42
    def facet(points,bright,dark):
        poly([(32+(u-32)*a,32+(v-32)*a) for u,v in points],bright,dark)
    facet([(32,2),(59,17),(32,32),(5,17)],0xffe7ac if not k else 0xfffcdd,0xff9a32)
    facet([(5,19),(31,34),(31,62),(5,47)],0xff8726 if not k else 0xffad48,0xb02a2e)
    facet([(33,34),(59,19),(59,47),(33,62)],0xfe6844 if not k else 0xff784d,0x781361)
    if not k:
        poly([(32,10),(52,21),(52,43),(32,54),(12,43),(12,21)],0x692456,0x361733)
icon('Bench')

for full in (False,True):
    poly([(9,17),(55,17),(49,57),(32,61),(15,57)],0xf2ffff,0x8bbad1)
    oval(32,17,23,7,0x456880,0xacc5d3)
    if full:
        poly([(16,20),(11,6),(31,2),(38,21)],0xffffff,0xb2c6e1)
        poly([(28,19),(39,1),(55,10),(47,26)],0xfff3cf,0xffc15d)
        poly([(21,24),(24,10),(43,12),(40,24)],0xffffff,0xc0e1fc)
        stroke([(27,14),(38,15)],1.5,0x53749c)
    for i in range(5):
        a=14+i*9
        stroke([(a,25),(a+(32-a)*.22,54)],2,0x79a6c2)
    stroke([(10,18),(20,22),(42,22),(54,18)],3,0xe6fcff)
    oval(32,39,11,11,0x00989c,0x027b89)
    stroke([(26,39),(31,33),(38,39),(36,44),(29,44)],2,0xd7fff7)
    icon('BinFull' if full else 'BinEmpty')

oval(32,33,29,27,0xd7faff,0x728aa9)
oval(32,33,26,24,0x324674,0x101b32)
for i in range(23):
    a=math.radians(148+i*11)
    stroke([(32+r*math.cos(a),33+r*math.sin(a)) for r in (16,21)],2.8,
           0x3cf0db if i<11 else 0xffca50 if i<16 else 0xff5457)
poly([(27,33),(49,19),(34,38)],0xffe79d,0xff5132)
oval(32,34,4,4,0xffffff,0xb8c3d6)
rect(22,45,42,49,2,0x46dfeb)
icon('Tune')

rect(3,9,61,55,5,0xffffff,0xb8c6df)
rect(6,12,58,51,3,0x5351ab,0xff87a1)
oval(40,26,8,8,0xffeab3)
poly([(6,44),(24,26),(40,44),(51,33),(58,38),(58,51),(6,51)],0x3c5991,0x132745)
icon('Backdrop')

for code in ('CLOCK_WATCHDOG_TIMEOUT','THERMAL_SHUTDOWN','VIDEO_TDR_FAILURE'):
    qr=qrcode.QRCode(version=2,border=4,error_correction=qrcode.constants.ERROR_CORRECT_L)
    qr.add_data('WinOS: '+code)
    mask=np.array(qr.get_matrix())
    save('QR_'+code,np.where(mask[:,:,None],[0,98,176,255],[255]*4))
