"""Shared mesh construction and metre-scale FBX export for Blender background jobs."""
from math import cos, sin, tau
from pathlib import Path
import bpy
import bmesh
from mathutils import Vector

OUT = Path(__file__).resolve().parents[2] / "Assets/PCX/Resources/Models/PC"
OUT.mkdir(parents=True, exist_ok=True)
bpy.ops.wm.read_factory_settings(use_empty=True)
MATS = {n: bpy.data.materials.new(n) for n in "Carbon Alloy PCB Copper RGB Glass Amber Steel Oak Mat Wall Floor LED Ink Paper ScreenBlue Peg Teal Compound Warm PrintGPU PrintMB PrintPSU PrintCASE Schematic Keys Linen Throw Ash Enamel Neon Ceiling Shade Sunset Sage Skin Nail Sleeve Landscape TaskBulb Cuff IHS Gold FlashLabel Powder Vent Rubber Braid DriveLabel PSULabel".split()}
counts = {}
nodes = {}


# Dimensions in mm, in the game's coordinate system. FBX importer reflects X.
def point(p):
    x, y, z = p
    return Vector((-x, -z, y)) * .001


def node(name, pivot=(0, 0, 0)):
    global bm, origin
    if name not in nodes:
        nodes[name] = bmesh.new(), point(pivot)
    bm, origin = nodes[name]


def solid(mat, verts, faces, bevel=0):
    vs = [bm.verts.new(point(p)-origin) for p in verts]
    for f in faces:
        bm.faces.new([vs[i] for i in f]).material_index = list(MATS).index(mat)
    if bevel:
        edges = {e for v in vs for e in v.link_edges}
        result = bmesh.ops.bevel(bm, geom=vs+list(edges), offset=bevel*.001,
                                  segments=3 if mat=='Linen' else 2 if bevel>=2 and mat in ('Powder','Alloy','Oak','Enamel','Steel','Carbon','Ink') else 1, affect='EDGES')
        for f in result['faces']:
            f.material_index = list(MATS).index(mat)


def prism(mat, a, b, bevel=0):
    n = len(a)
    faces = [list(reversed(range(n))), list(range(n, 2*n))]
    for i in range(n):
        j = (i+1) % n
        faces.append((i, j, j+n, i+n))
    solid(mat, a+b, faces, bevel)


def box(mat, x, y, z, w, h, d, bevel=0):
    def layer(t):
        return [(x+i*w/2, y+j*h/2, t) for i, j in [(-1,-1),(1,-1),(1,1),(-1,1)]]
    prism(mat, layer(z-d/2), layer(z+d/2), bevel)


def radial(center, axis, u, v, t):
    return Vector(center) + Vector({'z': (u,v,t), 'x': (t,u,v), 'y': (v,t,u)}[axis])


def round_part(mat, center, r, depth, hole=0, axis='z', n=12):
    def loop(radius, t):
        return [radial(center, axis, radius*cos(i*tau/n), radius*sin(i*tau/n), t)
                for i in range(n)]
    a, b = loop(r,-depth/2), loop(r,depth/2)
    if not hole:
        prism(mat, a, b)
        return
    faces = []
    for k in range(4):
        for i in range(n):
            j, m = (i+1)%n, (k+1)%4
            faces.append((k*n+i,k*n+j,m*n+j,m*n+i))
    solid(mat, a+b+loop(hole,depth/2)+loop(hole,-depth/2), faces)


def export(name,finish=None):
    total, slots = 0, set()
    for label, (mesh, pivot) in nodes.items():
        if not mesh.faces:
            mesh.free()
            continue
        bmesh.ops.recalc_face_normals(mesh, faces=list(mesh.faces))
        bmesh.ops.triangulate(mesh, faces=list(mesh.faces))
        total += len(mesh.faces)
        data = bpy.data.meshes.new(label)
        used = sorted({f.material_index for f in mesh.faces})
        for i in used:
            mat = list(MATS.values())[i]
            data.materials.append(mat)
            slots.add(mat.name)
        for f in mesh.faces:
            f.material_index = used.index(f.material_index)
        mesh.to_mesh(data)
        mesh.free()
        # Planar mapping on the dominant face plane, in physical units.
        data.update()
        uv = data.uv_layers.new(name='UVMap')
        for face in data.polygons:
            mat = data.materials[face.material_index].name
            if mat=='Linen' or name=='hands_fp' or name=='mouse' and mat=='Steel':
                face.use_smooth=True
            tile = {'Braid':.039,'Rubber':.04,'Vent':.16,'Powder':.21,'PCB':.12,'Carbon':.13,'Alloy':.10,'Peg':.16,'Mat':.256,
                    'Skin':.18,'Sleeve':.26,'Linen':.42,'Throw':.42,'Ash':.74,'Enamel':.45,'Oak':.8,'Floor':1.2}.get(mat,1)
            axis = max(range(3), key=lambda i: abs(face.normal[i]))
            print_face = mat.startswith('Print') and axis == 0 or mat in ('Schematic','Landscape') and axis == 1
            if print_face:
                pts = [data.vertices[j].co for j in face.vertices]
                k = 1-axis
                left, right = min(-p[k] for p in pts), max(-p[k] for p in pts)
                low, high = min(p.z for p in pts), max(p.z for p in pts)
            for i in face.loop_indices:
                x,y,z = data.vertices[data.loops[i].vertex_index].co + pivot
                u,v = ((y,z),(x,z),(x,y))[axis]
                if mat=='Glass' and label=='GlassPanel' and axis==1:
                    uv.data[i].uv=(.5-x/.394,.5+(z-.232)/.393)
                elif mat=='PSULabel' and axis==1:
                    uv.data[i].uv=(.5-(x+.053)/.084,.5+(z-.034)/.047)
                elif mat=='DriveLabel' and axis==1:
                    uv.data[i].uv=(.5-(x+.235)/(.038 if name=='drive_hdd' else .0342),.5+(z-.015)/(.05016 if name=='drive_hdd' else .04026))
                elif mat=='Skin':
                    uv.data[i].uv=(.5+(-x if label.startswith("Right") else x)/.24,.58+(z-.6*y)/.36)
                elif mat=='IHS' and axis==1:
                    uv.data[i].uv=(.5-x/.052,.5+z/.052)
                elif mat=='FlashLabel' and axis==1:
                    uv.data[i].uv=(.5-(x+.057)/.066,.5+z/.019)
                elif mat=='Keys':
                    uv.data[i].uv = (.5-x/.464,.5-y/.464)
                elif mat=='Sunset' and axis==1:
                    uv.data[i].uv = (.5-x/1.16,.5+(z-.41)/.65)
                elif print_face:
                    horizontal=((u+right) if axis==0 else (-u-left))/(right-left)
                    if name=='living' and axis==1:
                        horizontal=1-horizontal
                    uv.data[i].uv = (.01+.98*horizontal,.01+.98*(v-low)/(high-low))
                elif name=='part_box' and axis in (1,2):
                    uv.data[i].uv = (.5-x/.173, .5+(z-.061)/.13 if axis==1 else .5-y/.128)
                elif label == 'TestScreen' and axis == 1:
                    uv.data[i].uv = (.5+-x/.296,.5+(z-.2)/.17)
                elif label == 'Screen' and axis == 1:
                    uv.data[i].uv = (.5+-x/.678,.5+(z-.334)/.385)
                else:
                    uv.data[i].uv = (u/tile,v/tile)
        obj = bpy.data.objects.new(label, data)
        bpy.context.collection.objects.link(obj)
        obj.location = pivot
        if finish: finish(obj,label)
    from occlusion import bake
    bake(name)
    bpy.ops.export_scene.fbx(filepath=str(OUT/(name+'.fbx')), object_types={'MESH'},
        axis_forward='-Z', axis_up='Y', global_scale=1, apply_unit_scale=True,
        apply_scale_options='FBX_SCALE_ALL', bake_space_transform=True, bake_anim=False,
        use_mesh_modifiers=False, add_leaf_bones=False)
    counts[name] = total
    print('MODEL', name, total, ', '.join(sorted(slots)))
    for obj in list(bpy.context.scene.objects):
        bpy.data.objects.remove(obj, do_unlink=True)
    nodes.clear()
    node('Body')


def chassis(fan, mobile=False, style="mesh"):
    C, A, K = 'Powder', 'Alloy', 'Copper'
    def frame(mat,x,y,z,w,h,d,bevel=0):
        box(mat,x,y,z,w,h,d,0 if mobile else bevel)
    # Chassis. Feet touch the bench, tray face at z=78, glass inner face at -105.
    frame(C,0,232,86,410,414,16,3)
    for s in (-1,1):
        frame(C,0,232+s*210,0,424,16,208,3)
        frame(A,0,232+s*210,-105,414,4,2)
        if s>0:
            if style!='panorama':frame(C,202,232,0,14,410,196,2)
            if style=='mesh':
                frame('Vent',0,450.2,0,356,.4,152)
                frame('Vent',209.3,232,0,.4,385,166)
        else:
            frame(C,-202,268,0,14,338,196,2)
            for side in (-1,1):
                frame(C,-202,65,side*90,14,70,16,2)
        for j in (-1,1):
            frame(C,s*170,7,j*75,48,14,36,3)
    for i in range(0,32,4 if mobile else 1):
        frame(A,-175+i*10,450.6,0,3,1,145)
    round_part('RGB',(174,451,-60),9,2,6,'y',8 if mobile else 20)
    frame(C,0,103,0,390,6,194,1)
    frame(C,146,65,-89,93,70,12,2)
    for i in range(0,10,2 if mobile else 1):
        frame(A,110+i*8,65,-96,2,43,2)
    for x in (() if mobile else (-182,-54,68)):
        for y in (126,260,395):
            round_part(K,(x,y,69),4,18,n=8)
    if not mobile:
        # Rounded rubber lips on the ATX and EPS returns in the tray.
        for x,y,w,h in ((139,260,32,63),(-112,411,45,19)):
            frame('Rubber',x,y,75,w,h,6,2)
            frame('Ink',x,y,71,w-8,h-8,3,1)
            for i in range(-2,3):
                frame('Rubber',x+i*(w-10)/5,y,69,2,h-9,3,1)
    if style=='office':
        frame('Steel',218,232,0,26,410,174,3)
        for i in range(3):frame('Ink',232,378-32*i,0,4,26,157)
        for i in range(14):frame('Ink',232,65+i*10,0,2,4,136)
    if style=='panorama':
        frame('Glass',225,232,0,4,410,183)
        frame('RGB',221,232,-88,3,399,3)
    for i in range(0 if style=='office' else 2 if style in ('acrylic','panorama') else 3):
        y = 99+132*i
        for j in (() if mobile or style=='panorama' else (-1,1)):
            for k in (-1,1):
                round_part(A,(211,y+j*54,k*54),3,4,axis='x',n=8)
        if style=='panorama':
            fan((144,207+i*111,64),50,'z','_Side'+str(i))
        else:
            fan((216,y,0),60,'x','_Front'+str(i))
    for i in range(0,13 if style=="mesh" else 0,3 if mobile else 1):
        frame(C,224,232,-84+14*i,1,412,1)
    for i in range(0,19 if style=="mesh" else 0,3 if mobile else 1):
        frame(C,225,43+i*21,0,1,1,172)
    for s in (-1,1):
        frame(C,218,232,s*91,20,416,10,2)
    # Exhaust on rear wall
    fan((-188,326,-17),50,'x','_Rear',False)
    node('GlassPanel')
    frame('Steel' if style=='office' else 'Glass',0,232,-107,394,393,4,1)
    if style=='acrylic':
        for s in (-1,1):
            frame('Powder',155*s,232,-110,82,393,5)
            frame('Steel',0,232+163*s,-110,232,67,5)
    for side in (-1,1):
        frame('Ink',side*201,232,-107,9,421,5,1)
        frame('Ink',0,232+side*203,-107,394,13,5,1)
    frame(A,-196,232,-110,1.3,390,1)
