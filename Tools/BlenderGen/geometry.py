"""Shared mesh construction and metre-scale FBX export for Blender background jobs."""
from math import cos, sin, tau
from pathlib import Path
import bpy
import bmesh
from mathutils import Vector

OUT = Path(__file__).resolve().parents[2] / "Assets/PCX/Resources/Models/PC"
OUT.mkdir(parents=True, exist_ok=True)
bpy.ops.wm.read_factory_settings(use_empty=True)
MATS = {n: bpy.data.materials.new(n) for n in "Carbon Alloy PCB Copper RGB Glass Amber Steel Oak Mat Wall Floor LED Ink Paper ScreenBlue Peg Teal Compound Warm PrintGPU PrintMB PrintPSU PrintCASE Schematic".split()}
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
                                  segments=1, affect='EDGES')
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


def export(name):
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
            tile = {'PCB':.12,'Carbon':.13,'Alloy':.10,'Peg':.16,'Mat':.24,
                    'Oak':.8,'Floor':1.2}.get(mat,1)
            axis = max(range(3), key=lambda i: abs(face.normal[i]))
            print_face = mat.startswith('Print') and axis == 0 or mat == 'Schematic' and axis == 1
            if print_face:
                pts = [data.vertices[j].co for j in face.vertices]
                k = 1-axis
                left, right = min(-p[k] for p in pts), max(-p[k] for p in pts)
                low, high = min(p.z for p in pts), max(p.z for p in pts)
            for i in face.loop_indices:
                x,y,z = data.vertices[data.loops[i].vertex_index].co + pivot
                u,v = ((y,z),(x,z),(x,y))[axis]
                if print_face:
                    uv.data[i].uv = (.01+.98*((u+right) if axis==0 else (-u-left))/(right-left),.01+.98*(v-low)/(high-low))
                elif label == 'TestScreen' and axis == 1:
                    uv.data[i].uv = (.5+(-x+.449)/.296,.5+(z-.2)/.17)
                elif label == 'Screen' and axis == 1:
                    uv.data[i].uv = (.5+(-x+.07)/.678,.5+(z-.334)/.385)
                else:
                    uv.data[i].uv = (u/tile,v/tile)
        obj = bpy.data.objects.new(label, data)
        bpy.context.collection.objects.link(obj)
        obj.location = pivot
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


