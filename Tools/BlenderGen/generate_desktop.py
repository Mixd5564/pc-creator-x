"""Original WinOS icon atlas. Analytic gradients and antialiased vector silhouettes."""
from pathlib import Path
import numpy as np
from PIL import Image, ImageDraw

scale = 4
size = 128*scale
y,x = np.mgrid[:size,:size]/scale
atlas = Image.new("RGBA", (512,512))
palette = [
    ("5bdcff","1745cd"), ("ffcb64","ed5522"), ("85ddff","134aba"),
    ("ffb050","db3b30"), ("a2cef1","3d63a0"), ("c783ff","5031cd"),
    ("36bafa","2136af"), ("414383","080f32"), ("55d2ff","1654df"),
    ("7fa3ff","4233ab"), ("ffa863","e13c6a"), ("78d5ed","164c96"),
    ("a2cef1","3d63a0")
]
white,ice,navy = "#fcfeff","#b0ecff","#113779"


def box(rect,r,c):
    draw.rounded_rectangle(tuple(n*scale for n in rect),r*scale,fill=c)


def poly(pts,c):
    draw.polygon([n*scale for n in pts],fill=c)


def line(pts,w,c):
    draw.line([n*scale for n in pts],fill=c,width=w*scale,joint="curve")


def dot(u,v,r,c):
    draw.ellipse(((u-r)*scale,(v-r)*scale,(u+r)*scale,(v+r)*scale),c)


def tile(top,base):
    dx = np.maximum(abs(x-64)-27,0)
    dy = np.maximum(abs(y-61)-27,0)
    d = np.hypot(dx,dy)-26
    shadow = np.hypot(dx,np.maximum(abs(y-67)-26,0))-25
    rgb = lambda color: np.array(list(bytes.fromhex(color)))
    t = np.clip((y+.32*x-10)/125,0,1)[...,None]
    col = rgb(top)*(1-t)+rgb(base)*t
    glint = np.exp(-((x-34)**2+(y-18)**2)/1500)
    col += (25*glint+63*(d>-2)*(1-y/135))[...,None]
    alpha = np.where(d<0,255,140*np.exp(-np.maximum(shadow,0)**2/43))
    return Image.fromarray(np.dstack((np.where((d<0)[...,None],col,[3,10,48]),alpha)).clip(0,255).astype("uint8"))


for i,colors in enumerate(palette):
    icon = tile(*colors)
    draw = ImageDraw.Draw(icon)
    if i == 0:
        box((58,74,70,95),2,ice)
        box((42,89,86,96),3,white)
        box((23,31,105,82),8,white)
        box((29,37,99,75),4,navy)
        poly([30,74,68,43,99,59,99,74], "#3669e5")
        poly([42,74,85,47,99,51,99,74], "#60d6ff")
    elif i == 1:
        poly([26,44,64,28,102,44,102,83,64,101,26,83],white)
        poly([64,58,102,44,102,83,64,101], "#ffd596")
        line([26,44,64,60,102,44],5,"#fc812a")
        box((53,21,75,59),5,"#94330d")
        poly([40,53,88,53,64,77],"#94330d")
    elif i == 2:
        poly([64,20,99,33,96,68,87,85,64,103,41,85,32,68,29,33],white)
        poly([64,20,99,33,96,68,87,85,64,103],ice)
        line([44,58,59,72,84,44],9,"#1849b5")
    elif i == 3:
        poly([64,21,100,40,64,59,28,40],white)
        poly([28,47,61,65,61,101,28,82],"#ffdfa2")
        poly([67,65,100,47,100,82,67,101],"#ffb35a")
    elif i in (4,12):
        if i == 4:
            poly([34,39,41,21,70,38,86,23,95,46],"#ffe274")
        poly([34,48,94,48,85,96,43,96],white)
        box((27,36,101,44),4,navy)
        for u in (53,64,75):
            box((u-3,56,u+3,88),3,"#6997ca")
    elif i == 5:
        box((25,29,103,94),9,white)
        box((31,35,97,88),5,"#4422aa")
        dot(79,48,9,"#ffdd72")
        poly([31,80,54,51,88,88,31,88],"#8ca5fc")
        poly([40,88,83,63,97,78,97,88],ice)
    elif i == 6:
        draw.arc((25*scale,27*scale,103*scale,105*scale),143,397,white,9*scale)
        for a in np.linspace(-2.95,-.2,5):
            dot(round(64+25*np.cos(a)),round(66+25*np.sin(a)),3,ice)
        poly([57,60,93,36,71,72],"#ffcc54")
        dot(64,66,10,white)
        box((48,88,80,93),2,ice)
    elif i == 7:
        angle = np.arctan2(y-61,x-64)
        radius = np.hypot(x-64,y-61)
        ring = 151+103*np.cos(angle[...,None]+[0,2.1,4.2])
        pixels = np.array(icon)
        pixels[...,0:3] = np.where(((radius>23)&(radius<41))[...,None],ring,pixels[...,:3])
        icon = Image.fromarray(pixels)
    elif i == 8:
        box((23,34,105,90),9,white)
        poly([25,39,64,69,103,39],ice)
        line([25,40,64,68,103,40],7,"#2060c7")
    elif i == 9:
        box((34,47,94,94),4,white)
        line([23,54,64,24,105,54],9,white)
        box((45,59,83,95),3,navy)
        for j in (65,75,85):
            box((51,j,77,j+4),2,ice)
    elif i == 10:
        draw.arc((47*scale,23*scale,81*scale,65*scale),180,360,white,8*scale)
        poly([34,42,94,42,101,96,27,96],white)
        line([48,62,64,78,81,62],7,"#dc3770")
    elif i == 11:
        poly([22,64,61,25,94,25,94,58,55,97],ice)
        poly([30,68,69,29,102,29,102,62,63,101],white)
        dot(85,46,8,navy)
        line([51,64,67,80],6,navy)
    atlas.paste(icon.resize((128,128),Image.Resampling.LANCZOS),(i%4*128,i//4*128))

atlas.save(Path(__file__).resolve().parents[2]/"Assets/PCX/Resources/Textures/DesktopAtlas.png")
