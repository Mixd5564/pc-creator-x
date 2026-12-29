"""Original vector artwork for the garage. Run from any directory with Pillow."""
from pathlib import Path
from math import cos, sin, tau
from PIL import Image, ImageDraw, ImageFont, ImageFilter

root = Path(__file__).resolve().parents[2] / "Assets/PCX/Resources"
atlas = Image.new("RGB", (1024, 1024), "#07152b")
gold, white, ice = "#ffca62", "#fff3cd", "#45f8eb"
def text(draw, xy, words, size, ink=white, font=700, anchor="mm"):
    draw.text(xy, words, fill=ink, anchor=anchor, font=ImageFont.truetype(str(root / f"Exo{font}.ttf"), size))

titles = ["ПЕРВАЯ СБОРКА", "10 ЗАКАЗОВ", "ДИАГНОСТ", "МАСТЕР РАЗГОНА",
          "ТИХИЙ ИНЖЕНЕР", "ПОКОРИТЕЛЬ ЭПОХ", "РЕКОРД BENCH3D"]
for i, title in enumerate(titles):
    tile = Image.new("RGB", (512, 192), ["#102942", "#162934", "#1a2954", "#281f43"][i % 4])
    d = ImageDraw.Draw(tile)
    for n in range(18):
        d.arc((72-6*n, -20-6*n, 300+6*n, 209+6*n), 96, 235, "#244057", 2)
    for margin, weight in [(9, 6), (19, 2)]:
        d.rectangle((margin, margin, 511-margin, 191-margin), outline=gold, width=weight)
    for x in (20, 491):
        for y in (20, 171):
            d.regular_polygon((x, y, 10), 4, rotation=45, fill=gold)
    for r, color in [(55, gold), (49, "#07152b"), (44, gold), (41, "#102942")]:
        d.regular_polygon((88, 96, r), 8, rotation=22.5, fill=color)
    text(d, (88, 96), ["I", "10", "+", "OC", "dB", "26", "★"][i] if i!=6 else "3D", 39, gold, 900)
    text(d, (311, 54), "P C X    /    A W A R D    0"+str(i+1), 18, ice)
    text(d, (311, 98), title, 30 if len(title)>14 else 35, white, 900)
    d.line((167,142,255,142),gold,2)
    d.line((367,142,455,142),gold,2)
    for x in (283,311,339):
        d.regular_polygon((x,142,8),4,rotation=45,fill=gold)
    atlas.paste(tile, (512*(i%2), 192*(i//2)))

sign = Image.new("RGB",(512,192),"#060d1b")
d = ImageDraw.Draw(sign)
d.rounded_rectangle((14,18,498,174),32,outline="#16bde9",width=5)
text(d,(142,94),"PCX",105,"#54f8ff",900)
text(d,(366,94),"LAB",105,"#ff605e",900)
halo = sign.filter(ImageFilter.GaussianBlur(10))
from PIL import ImageChops
atlas.paste(ImageChops.add(sign,halo), (512,576))
for i in range(2):
    tile = Image.new("RGB",(512,256),["#0c3150","#162440"][i])
    d = ImageDraw.Draw(tile)
    for u in range(0,512,16):
        d.line((u,0,u,256),"#214563")
        d.line((0,u,512,u),"#214563")
    d.rectangle((12,12,499,243),outline=ice,width=2)
    text(d,(29,40),["01   /   GRAPHICS","02   /   LOGIC"][i],24,white,900,"lm")
    text(d,(473,40),"PCX    LAB",18,gold,700,"rm")
    if i==0:
        d.rectangle((61,69,447,203),outline=ice,width=4)
        d.rectangle((50,64,61,216),outline=gold,width=4)
        d.rectangle((140,205,272,216),fill=gold)
        for cx in (132,254,376):
            for r in (12,48,54):
                d.ellipse((cx-r,136-r,cx+r,136+r),outline=white,width=3)
            for k in range(12):
                a=tau*k/12
                d.line((cx+15*cos(a),136+15*sin(a),cx+44*cos(a+.4),136+44*sin(a+.4)),ice,5)
    else:
        for r in (36,49,58,68):
            d.rectangle((256-r,144-r,256+r,144+r),outline=ice,width=2)
        text(d,(256,144),"X",44,gold,900)
        for flip in (-1,1):
            for j in range(-5,6):
                x,y=256+flip*69,144+j*11
                d.line((x,y,x+flip*29,y,x+flip*41,y+j*3,256+flip*185,y+j*3),white,2)
                x,y=256+flip*185,y+j*3
                d.ellipse((x-4,y-4,x+4,y+4),fill=gold)
    atlas.paste(tile,(512*i,768))
atlas.save(root / "Textures/WorkshopAwards.png")
