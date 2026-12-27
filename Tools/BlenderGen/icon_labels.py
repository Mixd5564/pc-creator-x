"""Source for the short model badges composited by PartIcons.Render."""
import json,re
from pathlib import Path
from PIL import Image,ImageDraw,ImageFont
root=Path(__file__).resolve().parents[2]
src=root/'Assets/PCX/Resources'
rows=json.loads((src/'Data/parts_catalog.json').read_text(encoding='utf8'))['parts']
sheet=Image.new('RGBA',(1024,512))
draw=ImageDraw.Draw(sheet)
for i,p in enumerate(rows):
    x,y=i%8*128,i//8*32
    brand=p['brand']
    color={'Intel':'#0669cc','AMD':'#c92a29','NVIDIA':'#487600','ASUS':'#413ea1','MSI':'#ba2240',
           'Gigabyte':'#b85005','Samsung':'#134897','WD':'#076c88','Corsair':'#775795'}.get(brand,'#1b3853')
    title=p['name'].upper()
    if p['slot']=='RAM':title=f"DDR{p['ddr']} · {p['gb']}"
    elif p['slot']=='PSU':title=str(p['wattage'])+'W'
    elif p['slot']=='CPU':title=title.split()[-1].split('-')[-1]
    elif p['slot']=='GPU':title=re.sub(r'GEFORCE |RADEON | GTX\+| 6GB','',title)
    elif p['slot']=='Cooler' and p['modelKey'].startswith('aio'):title='AIO '+p['modelKey'][-3:]
    elif len(title)>10:title=brand.upper()
    size=23
    while True:
        face=ImageFont.truetype(str(src/'Exo700.ttf'),size)
        if face.getlength(title)<110:break
        size-=1
    draw.rounded_rectangle((x+3,y,x+124,y+31),7,fill=color)
    draw.text((x+64,y+15),title,font=face,anchor='mm',fill='white')
sheet.save(root/'Tools/BlenderGen/icon_labels.png')
