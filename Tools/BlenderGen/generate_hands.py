"""Build the FP mesh from WebXR or local GLB/FBX hands. Run in Blender background mode.
A local rig may use WebXR joint names. An unrigged hand should point along -Z
in Blender with its thumb on the +Y side. Length is normalized to millimetres.
"""
import sys
from pathlib import Path
from math import tau, cos, sin, sqrt
from mathutils import Vector as V, Matrix
from mathutils.bvhtree import BVHTree
import bpy, bmesh

HERE=Path(__file__).resolve().parent
sys.path.insert(0,str(HERE))
import geometry as g
g.OUT=g.OUT.parent/'Workshop'
folder=HERE/'External'
local=next((p for p in (folder/'hands_source.glb',folder/'hands_source.fbx') if p.exists()),None)
modes=['Wrap','Edge','Pinch','Mouse','Thin','Tool','Driver']
deformations={}


def import_mesh(path,side):
    if path.suffix=='.fbx':
        bpy.ops.import_scene.fbx(filepath=str(path),use_anim=False)
    else:
        bpy.ops.import_scene.gltf(filepath=str(path),import_shading='NORMALS')
    meshes=[o for o in bpy.context.scene.objects if o.type=='MESH' and len(o.data.polygons)>100]
    if not meshes: raise ValueError(f"No hand mesh in {path}")
    match=('left','l_hand') if side<0 else ('right','r_hand')
    obj=max(meshes,key=lambda m:(any(s in m.name.lower() for s in match),len(m.data.polygons)))
    arm=obj.find_armature()
    bones={b.name:arm.matrix_world@b.head_local for b in arm.data.bones} if arm else {}
    source=obj.matrix_world.copy()
    # Resolve orientation from the actual metacarpals rather than file axis conventions.
    if 'wrist' in bones and 'middle-finger-tip' in bones:
        w=bones['wrist']
        f=bones['middle-finger-tip']-w
        up=bones['index-finger-phalanx-proximal']-bones['pinky-finger-phalanx-proximal']
        dx=f.cross(up).normalized()
        dy=dx.cross(f).normalized()
        basis=Matrix((dx,dy,f.normalized()))*(178/f.length)
        if (basis@(bones['thumb-tip']-w)).x>0:basis[0]=-basis[0]
    else:
        bounds=[source@V(p) for p in obj.bound_box]
        w=sum(bounds,V())/8
        w.z=max(p.z for p in bounds)
        basis=Matrix.Diagonal(V((side,1,-1)))*(195/(w.z-min(p.z for p in bounds)))
    def coords(p):
        q=basis@(p-w)
        q+=V((25,2,-56))
        # Taper from the base of the palm into the wrist.
        q.y-=max(0,min(1,(-q.z+20)/76))*19
        return q
    joints={name:coords(p) for name,p in bones.items()}
    for v in obj.data.vertices:v.co=coords(source@v.co)
    obj.modifiers.clear()
    obj.parent=None
    obj.matrix_world=Matrix.Identity(4)
    for o in list(bpy.context.selected_objects):o.select_set(False)
    obj.select_set(True)
    bpy.context.view_layer.objects.active=obj
    # Weld UV seams, cut the capped wrist, then extend the actual boundary rings.
    bm=bmesh.new()
    bm.from_mesh(obj.data)
    bmesh.ops.remove_doubles(bm,verts=list(bm.verts),dist=.01)
    bmesh.ops.bisect_plane(bm,geom=list(bm.verts)+list(bm.edges)+list(bm.faces),
        dist=.001,plane_co=(0,0,-49),plane_no=(0,0,1),clear_inner=True)
    rim=[e for e in bm.edges if e.is_boundary and all(abs(v.co.z+49)<.05 for v in e.verts)]
    if not rim:raise ValueError("No wrist cross-section in "+str(path))
    center=sum((v.co for e in rim for v in e.verts),V())/(2*len(rim))
    # Keep one welded contour. Ease the scanned cross-section into the
    # slimmer elliptical forearm instead of jumping to a new radius.
    for k,(x,y,z,rx,ry) in enumerate([(24,-19,-57,24,31),(25,-23,-66,25,32),
                  (26,-30,-76,26,33),(27,-39,-89,28,34),(28,-50,-104,30,35),
                  (29,-66,-122,33,37),(30,-87,-149,36,39),(31,-112,-181,40,44),(33,-135,-207,42,45)]):
        geom=bmesh.ops.extrude_edge_only(bm,edges=rim)['geom']
        verts={v for v in geom if isinstance(v,bmesh.types.BMVert)}
        rim=[e for e in geom if isinstance(e,bmesh.types.BMEdge) and all(v in verts for v in e.verts)]
        u=min(1,(k+1)/5)
        u=u*u*(3-2*u)
        for v in verts:
            if bm.verts.layers.deform.active:v[bm.verts.layers.deform.active].clear()
            a,b,_=v.co-center
            r=max(.001,sqrt((a/rx)**2+(b/ry)**2))
            scale=1+u*(.85/r-1)
            v.co=V((x+a*scale,y+b*scale,z-b*.45*u))
        center=V((x,y,z))
    bridge=[v for v in bm.verts if -101<v.co.z< -30]
    for _ in range(5):
        bmesh.ops.smooth_vert(bm,verts=bridge,factor=.46,use_axis_x=True,use_axis_y=True,use_axis_z=True)
    bmesh.ops.recalc_face_normals(bm,faces=list(bm.faces))
    bm.to_mesh(obj.data)
    bm.free()
    # One smoothing pass before error-based simplification preserves the fingertips.
    if len(obj.data.polygons)<8000:
        mod=obj.modifiers.new('Round silhouette','SUBSURF')
        mod.levels=1
        bpy.ops.object.modifier_apply(modifier=mod.name)
    mod=obj.modifiers.new('Mobile silhouette','DECIMATE')
    obj.data.calc_loop_triangles()
    mod.ratio=min(1,4450/len(obj.data.loop_triangles))
    mod.use_collapse_triangulate=True
    bpy.ops.object.modifier_apply(modifier=mod.name)
    groups=[a.name for a in obj.vertex_groups]
    weights=[[(groups[a.group],a.weight) for a in v.groups if a.group<len(groups)] for v in obj.data.vertices]
    verts=[v.co.copy() for v in obj.data.vertices]
    faces=[tuple(f.vertices) for f in obj.data.polygons]
    print('SOURCE',path.name,len(verts),len(faces),len(joints),'joints')
    for o in list(bpy.context.scene.objects):bpy.data.objects.remove(o,do_unlink=True)
    return verts,faces,weights,joints


def pose(mode,verts,weights,joints):
    matrices={}
    def chain(names,targets):
        if not all(name in joints for name in names):return
        for i,name in enumerate(names):
            if i+1<len(names):
                rotation=(joints[names[i+1]]-joints[name]).rotation_difference(V(targets[i+1])-V(targets[i]))
            matrices[name]=(rotation,V(targets[i]))
    # Grip-space origin is the edge, with the palm on +X and the thumb facing the camera.
    thumb={'Driver':[(-10,22,-16),(-34,29,0),(-48,31,20)],
           'Tool':[(-8,25,-25),(-32,24,-19),(-42,14,-5)],
           'Wrap':[(-10,26,-21),(-33,38,-16),(-49,41,-12)],
           'Pinch':[(-11,27,-22),(-35,39,-17),(-50,41,-12)],
           'Edge':[(4,27,-19),(-2,46,-14),(-6,59,-10)],
           'Mouse':[(-10,22,-18),(-33,28,-10),(-46,29,1)],
           'Thin':[(-7,26,-19),(-28,37,-13),(-44,36,-10)]}[mode]
    chain(['thumb-metacarpal','thumb-phalanx-proximal','thumb-phalanx-distal','thumb-tip'],
          [(10,4,-32),*thumb])
    for i,finger in enumerate(('index','middle','ring','pinky')):
        names=[finger+'-finger-'+part for part in ('metacarpal','phalanx-proximal','phalanx-intermediate','phalanx-distal','tip')]
        if names[0] not in joints:continue
        y=[31,10,-10,-29][i]
        start=(17,y,[32,37,32,23][i])
        z=[75,81,73,55][i]
        if mode=='Driver':
            # Spread the fingers along the driver from the neck to the heel of the palm.
            shaft=V((-.205,.675,.71)).normalized()
            radial=V((1,0,0))
            across=radial.cross(shaft).normalized()
            radial=shaft.cross(across)
            center=V((-1,-24,-20))+shaft*[94,71,49,29][i]
            def grip(x,z):return center+radial*x+across*z
            start=grip(28,16)
            points=[grip(0,29),grip(-24,17),grip(-27,-5)]
        elif mode=='Tool':points=[(-11,y,46),(-38,y,34),(-43,y,14)]
        elif mode=='Wrap': points=[(12,y,z),(11,y,z+22),(10,y,z+36)]
        elif mode=='Pinch' and i==0:points=[(-20,41,44),(-41,43,25),(-49,41,11)]
        elif mode=='Edge':points=[(8,y,63),(-14,y,71),(-30,y,66)]
        elif mode=='Thin':points=[(-10,y,49),(-35,y,43),(-48,y,33)]
        elif mode=='Mouse':points=[(-4,y,z),(-25,y,z+9),(-38,y,z+5)]
        else:
            # Fold the free digits progressively toward the palm.
            points=[(-18+i*2,y,z-21),(-34+i*4,y+1,z-41),(-27+i*5,y+3,z-55)]
        chain(names,[joints[names[0]],start,*points])
    out=[]
    for p,ws in zip(verts,weights):
        q=p.copy()
        for name,weight in ws:
            if name in matrices:
                rot,center=matrices[name]
                q+=weight*(center+rot@(p-joints[name])-p)
        out.append(q)
    return out


def sleeve(side):
    # Inner lip, doubled seam, ribbed fold, then a soft cotton sleeve.
    rings=[(30,-89,-148,34),(30,-84,-141,42),(30,-83,-140,47),(30,-85,-143,50),
           (30,-92,-151,52),(30,-96,-158,51),(30,-99,-162,48),(30,-103,-168,49),
           (30,-106,-172,53),(30,-111,-179,56),(30,-118,-188,54),(30,-120,-191,50),
           (30,-124,-197,52),(30,-131,-208,57),(30,-134,-213,55),(30,-142,-225,53),
           (30,-156,-245,60),(30,-170,-263,62),(32,-187,-286,60),(40,-228,-334,66),
           (55,-290,-401,71),(76,-464,-604,78)]
    n=21
    for start,end,mat in [(0,7,'Cuff'),(7,11,'Sleeve'),(11,14,'Cuff'),(14,len(rings)-1,'Sleeve')]:
        pts=[]
        for j in range(start,end+1):
            x,y,z,r=rings[j]
            r*=.91
            for k in range(n):
                t=tau*k/n
                a=r*(1+.035*sin(t*5+j*.35)+.022*cos(3*t-.7*j))
                pts.append((side*(x+a*cos(t)),y+.86*a*sin(t),z-.5*a*sin(t)))
        faces=[]
        for j in range(end-start):
            for i in range(n):
                a=j*n+i;b=j*n+(i+1)%n
                faces.append((a,b,b+n,a+n))
        g.solid(mat,pts,faces)


def build(side,label):
    vs,faces,weights,joints=import_mesh(local or folder/(label.lower()+'.glb'),side)
    shapes=[pose(mode,vs,weights,joints) for mode in modes]
    # The finger weights also tug on the palm heel. Relax that narrow band
    # after posing so the stationary forearm and moving palm share a tangent.
    neighbors={i:set() for i,p in enumerate(vs) if -85<p.z<-20}
    for face in faces:
        for i in face:
            if i in neighbors:neighbors[i].update(face)
    for shape in shapes:
        for _ in range(4):
            smooth={}
            for i,adj in neighbors.items():
                weight=max(0,1-abs(vs[i].z+49)/30)
                smooth[i]=shape[i].lerp(sum((shape[j] for j in adj),V())/len(adj),.48*weight)
            for i,p in smooth.items():shape[i]=p
    def mirror(p):return V((side*p.x,p.y,p.z))
    g.node(label)
    g.solid('Skin',[mirror(p) for p in shapes[0]],faces)
    # Nail plates conform to the imported distal phalanges in every pose.
    trees=[BVHTree.FromPolygons(points,faces) for points in shapes]
    for finger in ('thumb','index','middle','ring','pinky'):
        key='thumb-' if finger=='thumb' else finger+'-finger-'
        if key+'tip' not in joints:continue
        plates=[]
        for mode,tree in zip(modes,trees):
            a,b=pose(mode,[joints[key+'tip'],joints[key+'phalanx-distal']],
                     [[(key+'tip',1)],[(key+'phalanx-distal',1)]],joints)
            t=(a-b).normalized()
            axis=V((0,0,-1)) if finger=='thumb' else V((1,0,0))
            if abs(axis.dot(t))>.8:axis=V((0,0,1))
            v=t.cross(axis).normalized()
            normal=v.cross(t).normalized()
            ring=[]
            center=a-t*4
            for i in range(14):
                angle=tau*i/14
                p=center+t*cos(angle)*6+v*sin(angle)*(5.7 if finger=='thumb' else 4.1)
                hit=tree.ray_cast(p+normal*14,-normal,24)[0]
                if hit is None or (hit-p).length>13:break
                ring.append(hit+normal*.42)
            if len(ring)!=14:
                if mode in ('Tool','Driver') and plates:ring=[p+a-oldtip for p in plates[-1]]
                else:break
            oldtip=a
            plates.append(ring)
        if len(plates)!=len(modes):continue
        for shape,ring in zip(shapes,plates):
            shape.extend(ring)
            shape.extend([p*.95+sum(ring,V())*(.05/14)-V((0,0,-.7) if finger=='thumb' else (.7,0,0)) for p in ring])
        g.prism('Nail',[mirror(p) for p in shapes[0][-28:-14]],[mirror(p) for p in shapes[0][-14:]])
    sleeve(side)
    deformations[label]=[[g.point(mirror(p)) for p in shape] for shape in shapes]


def finish(obj,label):
    mesh=obj.data
    # Blend angle- and area-weighted normals to avoid hard highlights on the knuckles.
    normals=[V() for _ in mesh.vertices]
    for f in mesh.polygons:
        for i in f.vertices:normals[i]+=f.normal*sqrt(f.area)
    mesh.normals_split_custom_set_from_vertices([v.normalized() for v in normals])
    obj.shape_key_add(name='Basis')
    for mode,points in zip(modes[1:],deformations[label][1:]):
        key=obj.shape_key_add(name=mode,from_mix=False)
        key.value=0.0
        # The forearm drops away from the contact plane, easing through the wrist.
        pivot=g.point((0,-15,-46))
        flex={'Edge':-.31,'Pinch':-.28,'Mouse':-.14,'Thin':0,'Tool':-.04,'Driver':0}[mode]
        for i,v in enumerate(mesh.vertices):
            p=points[i] if i<len(points) else v.co
            # Integrate the bend through the wrist to keep its tangent continuous.
            u=max(0,min(1,(p.y-.005)/.084))
            if mode=='Driver':
                # Bring the wrist behind the end cap without moving the fingers.
                t=max(0,min(1,(p.y-.020)/.069))
                side=1 if label=='Right' else -1
                p=p+g.point((-11*side,-28,0))*(t*t*(3-2*t))
                # Continue the sleeve beyond the frame when reaching across the panel.
                p+=g.point((0,-90,-110))*max(0,min(1,(p.y-.42)/.14))
            angle=flex*u*u*(3-2*u)
            key.data[i].co=pivot+Matrix.Rotation(angle,3,'X')@(p-pivot)

for side,label in ((-1,'Left'),(1,'Right')):build(side,label)
g.export('hands_fp',finish)
assert 0<g.counts['hands_fp']<=12000
