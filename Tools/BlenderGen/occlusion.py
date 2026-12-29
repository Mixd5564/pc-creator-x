"""Blender BVH bake on unwrapped receiver faces. Never bake lights or moving parts."""
from math import cos, sin, sqrt
from pathlib import Path
import sys
import bpy
from mathutils import Vector
from mathutils.bvhtree import BVHTree

root = Path(__file__).resolve().parents[2]
sys.path.insert(0,str(root/'Logs/UiPython'))
from PIL import Image, ImageFilter

out = root/'Assets/PCX/Resources/Textures'
floor_meshes = []


def integrate(name, meshes, origin, u, v, normal, radius, size=2048, samples=256):
    verts,faces=[],[]
    for vertices,triangles,offset in meshes:
        start=len(verts)
        verts.extend(p+offset for p in vertices)
        faces.extend(tuple(start+i for i in tri) for tri in triangles)
    bvh=BVHTree.FromPolygons(verts,faces,all_triangles=True)
    # Cosine-weighted hemisphere, golden angle sequence. Work in millimetres.
    rays=[]
    for i in range(24):
        r=sqrt((i+.5)/24)
        rays.append(normal*sqrt(1-r*r)+r*(cos(i*2.399963)*u.normalized()+sin(i*2.399963)*v.normalized()))
    pixels=bytearray()
    for y in range(samples):
        p=origin+v*(1-(y+.5)/samples)+normal*.19
        for x in range(samples):
            q=p+u*((x+.5)/samples)
            blocked=0
            for ray in rays:
                d=bvh.ray_cast(q,ray,radius)[3]
                if d is not None:blocked+=1-d/radius
            pixels.append(round(255-212*blocked/len(rays)))
    image=Image.frombytes('L',(samples,samples),bytes(pixels))
    image=image.filter(ImageFilter.GaussianBlur(.82)).resize((size,size),Image.Resampling.BICUBIC)
    image.save(out/(name+'_Occlusion.png'))
    print('BVH AO',name,image.getextrema(),flush=True)


def bake(name):
    if not name.startswith(('case_','mb_','gpu_')) and name not in ('workbench','living','room_garage','desk_terminal'):
        return
    meshes=[]
    for ob in bpy.context.scene.objects:
        if ob.name.startswith(('GlassPanel','FanBlade','AirCan','Coffee','Plate')):continue
        def world(vertex,obj):
            x,y,z=vertex.co+obj.location
            return Vector((-1000*x,1000*z,-1000*y))
        vertices=[world(v,ob) for v in ob.data.vertices]
        triangles=[tuple(f.vertices) for f in ob.data.polygons]
        meshes.append((vertices,triangles,Vector()))
        if name in ('workbench','desk_terminal','living'):
            for offset in ((-1400,1400) if name=='desk_terminal' else (0,)):
                floor_meshes.append((vertices,triangles,Vector((offset,0,0))))

    def surface(node,material,plane,depth,radius,suffix='',size=2048):
        ob=bpy.context.scene.objects[node]
        mesh=ob.data
        vertical=plane=='front'
        axis=2 if vertical else 1
        normal=Vector((0,0,-1) if vertical else (0,1,0))
        positions=[world(v,ob) for v in mesh.vertices]
        faces=[f for f in mesh.polygons if mesh.materials[f.material_index].name==material
               and all(abs(positions[i][axis]-depth)<.05 for i in f.vertices)]
        assert faces,(name,node,material,depth)
        coords=[positions[i] for f in faces for i in f.vertices]
        origin=Vector([min(p[k] for p in coords) for k in range(3)])
        extent=Vector([max(p[k] for p in coords) for k in range(3)])-origin
        u=Vector((extent.x,0,0))
        v=Vector((0,extent.y,extent.z))
        key=material+'_'+name+suffix
        mesh.materials.append(bpy.data.materials.new(key))
        for f in faces:
            f.material_index=len(mesh.materials)-1
            for i in f.loop_indices:
                delta=positions[mesh.loops[i].vertex_index]-origin
                mesh.uv_layers.active.data[i].uv=(delta.dot(u)/u.length_squared,delta.dot(v)/v.length_squared)
        if name=='room_garage':
            global floor
            floor=(key,origin,u,v,normal)
        else:
            integrate(key,meshes,origin,u,v,normal,radius,size)

    if name.startswith('mb_'):surface('Body','PCB','front',-6,23)
    if name.startswith('case_'):surface('Body','Powder','front',78,58)
    if name.startswith('gpu_'):surface('Body','Alloy','top',4.5,26)
    if name=='workbench':
        surface('Body','Oak','top',0,80)
        surface('ESDMat','Mat','top',5.6,70)
    if name=='desk_terminal':surface('Body','Oak','top',0,90)
    if name=='living':
        surface('Body','Linen','top',-369.5,235,'_seat',1024)
        surface('Body','Linen','top',-840,180,'_rug',1024)
        surface('Body','Ash','top',-396.5,110)
    if name=='room_garage':surface('Body','Floor','top',-860,0)


def bake_floor():
    key,origin,u,v,normal=floor
    integrate(key,floor_meshes,origin,u,v,normal,420,samples=512)
