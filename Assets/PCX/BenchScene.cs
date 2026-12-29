using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

// The camera is driven manually. No Update or automatic render pass runs on this rig.
public sealed class BenchScene
{
    const int Layer=30;
    readonly Transform root,core,inner,outer;
    readonly Camera camera;
    readonly Material[] materials=new Material[5];
    readonly RenderTexture buffer=new RenderTexture(480,270,16,RenderTextureFormat.ARGB32);
    float next;
    public int Triangles {get;private set;}
    public bool Active=>root.gameObject.activeSelf&&buffer.IsCreated();
    public RenderTexture Texture=>buffer;
    public BenchScene(){
        root=new GameObject("Bench3D • Orbit").transform;
        root.position=new Vector3(0,800,0);
        camera=new GameObject("Bench3D capture").AddComponent<Camera>();
        camera.enabled=false;
        camera.transform.SetParent(root,false);
        camera.transform.localPosition=Vector3.back*6;
        camera.clearFlags=CameraClearFlags.SolidColor;
        camera.backgroundColor=new Color(.018f,.045f,.105f);
        camera.cullingMask=1<<Layer;
        camera.allowHDR=camera.allowMSAA=false;
        camera.nearClipPlane=2;camera.farClipPlane=28;camera.fieldOfView=37;
        var data=camera.GetUniversalAdditionalCameraData();
        data.renderShadows=false;
        data.SetRenderer(2);
        var shader=Resources.Load<Shader>("Orbit");
        for(int i=0;i<materials.Length;i++){
            materials[i]=new Material(shader);
            materials[i].SetFloat("_Mode",i);
        }
        Transform Register(Transform t){
            t.gameObject.layer=Layer;
            t.GetComponent<Renderer>().shadowCastingMode=ShadowCastingMode.Off;
            Triangles+=(int)t.GetComponent<MeshFilter>().sharedMesh.GetIndexCount(0)/3;
            return t;
        }
        Transform Ring(float r,float width,int mode){
            var mesh=new Metal();
            mesh.Ring(Vector3.zero,r,r-width,.074f,0xffffff,count:44);
            return Register(mesh.Bake("Orbit",root,materials[mode]));
        }
        outer=Ring(1.84f,.078f,1);
        inner=Ring(1.54f,.092f,2);
        var sky=new Metal();
        sky.Box(0,0,14,40,25,.1f,0xffffff);
        Register(sky.Bake("Horizon",root,materials[3]));
        var floor=new Metal();
        floor.Box(0,-1.98f,4,36,.12f,22,0xffffff);
        Register(floor.Bake("Grid",root,materials[4]));
        core=Register(Crystal());
        Stop();
    }
    Transform Crystal(){
        // Split every facet for hard normals and barycentric highlight coordinates.
        var verts=new List<Vector3>();
        var uv=new List<Vector2>();
        var faces=new List<int>();
        void Face(Vector3 a,Vector3 b,Vector3 c){
            int id=verts.Count;
            verts.Add(a);verts.Add(b);verts.Add(c);
            uv.Add(Vector2.zero);uv.Add(Vector2.right);uv.Add(Vector2.up);
            faces.Add(id);faces.Add(id+1);faces.Add(id+2);
        }
        float[] radii={.38f,.84f,1.03f,.91f,.42f};
        float[] heights={1.15f,.72f,.13f,-.45f,-1.01f};
        Vector3 Point(int row,int i){
            float a=(i+(row%2)*.5f)*Mathf.PI/6;
            return new Vector3(Mathf.Cos(a)*radii[row],heights[row],Mathf.Sin(a)*radii[row]);
        }
        for(int i=0;i<12;i++){
            Face(Vector3.up*1.35f,Point(0,i),Point(0,i+1));
            for(int j=0;j<4;j++){
                int k=i-j%2;
                Face(Point(j,i),Point(j+1,k),Point(j+1,k+1));
                Face(Point(j,i),Point(j+1,k+1),Point(j,i+1));
            }
            Face(Vector3.down*1.31f,Point(4,i+1),Point(4,i));
        }
        var mesh=new Mesh{name="Prism"};
        mesh.SetVertices(verts);mesh.SetUVs(0,uv);mesh.SetTriangles(faces,0);
        mesh.RecalculateNormals();mesh.UploadMeshData(true);
        var crystal=new GameObject("Crystal",typeof(MeshFilter),typeof(MeshRenderer));
        crystal.transform.SetParent(root,false);
        crystal.GetComponent<MeshFilter>().sharedMesh=mesh;
        crystal.GetComponent<Renderer>().shadowCastingMode=ShadowCastingMode.Off;
        crystal.GetComponent<Renderer>().sharedMaterial=materials[0];
        return crystal.transform;
    }
    public void Render(Workshop w,bool visible){
        if(!visible||w.os.operation!=OSOperation.Benchmark||w.os.page!=OSPage.Bench){Stop();return;}
        float t=w.os.progress*3;
        if(Active&&t+.0001f<next)return;
        if(!Active){
            root.gameObject.SetActive(true);
            buffer.Create();
            camera.targetTexture=buffer;
        }
        float interval=1f/(w.os.Points(w)<6500?18:60);
        next=Mathf.Max(t,next+interval);
        if(next<=t)next=t+interval;
        bool glitch=w.os.Glitch(w);
        camera.backgroundColor=glitch?new Color(.44f,.01f,.18f):new Color(.018f,.045f,.105f);
        camera.transform.localPosition=new Vector3(glitch?.46f*Mathf.Sin(124*t):0,.86f,-6.35f);
        camera.transform.localRotation=Quaternion.Euler(8,-4,0);
        outer.localRotation=Quaternion.Euler(68,35*t,18+61*t);
        inner.localRotation=Quaternion.Euler(-54,53*t,-39*t);
        for(int i=3;i<=4;i++){
            materials[i].SetVector("_OuterPlane",outer.forward);
            materials[i].SetVector("_InnerPlane",inner.forward);
        }
        core.localRotation=Quaternion.Euler(13,79*t,9*Mathf.Cos(2*t));
        core.localPosition=Vector3.up*(.08f*Mathf.Sin(t*3));
        camera.Render();
    }
    public void Stop(){
        if(camera)camera.targetTexture=null;
        if(root)root.gameObject.SetActive(false);
        if(buffer.IsCreated())buffer.Release();
        next=0;
    }
    public void Dispose(){
        Stop();
        if(root){
            foreach(var f in root.GetComponentsInChildren<MeshFilter>(true))Object.Destroy(f.sharedMesh);
            Object.Destroy(root.gameObject);
        }
        Object.Destroy(buffer);
        foreach(var material in materials)Object.Destroy(material);
    }
}
