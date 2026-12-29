using UnityEngine;
using UnityEngine.Rendering;
using V=UnityEngine.Vector3;

// Built once, outside the static batches. Each certificate has one shared atlas face.
internal sealed class GarageDecor
{
    readonly Transform[] frames=new Transform[7];
    readonly Transform wall,prints,sign,tools,accent;
    readonly Renderer pad;
    readonly WorkshopMaterials pool;
    readonly Material[] basicPad,proPad;
    readonly Texture2D atlas=Resources.Load<Texture2D>("Textures/WorkshopAwards");
    readonly Material lit=Resources.Load<Material>("Models/Workshop/LED");
    bool premium;
    public int Triangles{get;private set;}
    void Plate(Transform parent,int cell,float x,float y,float z,float w,float h,float intensity){
        var go=new GameObject("PCX print "+cell,typeof(MeshFilter),typeof(MeshRenderer));
        go.transform.SetParent(parent,false);
        go.transform.localPosition=new V(x,y,z);
        var mesh=new Mesh{name="PCX print "+cell};
        float u=(cell%2)*.5f,v=1-(cell/2)*.1875f,bottom=cell>=8?0:v-.1875f;
        const float gap=.0039f;
        mesh.vertices=new V[]{new(-w/2,-h/2,0),new(-w/2,h/2,0),new(w/2,h/2,0),new(w/2,-h/2,0)};
        mesh.uv=new Vector2[]{new(u+gap,bottom+gap),new(u+gap,v-gap),new(u+.5f-gap,v-gap),new(u+.5f-gap,bottom+gap)};
        mesh.triangles=new[]{0,1,2,0,2,3};
        mesh.RecalculateNormals();mesh.RecalculateTangents();mesh.UploadMeshData(true);
        go.GetComponent<MeshFilter>().sharedMesh=mesh;
        var panel=go.GetComponent<MeshRenderer>();
        panel.shadowCastingMode=ShadowCastingMode.Off;
        var block=pool.Get(lit,cell<7?"diploma":cell==7?"sign":"poster");
        panel.sharedMaterial=block;
        block.SetTexture("_BaseMap",atlas);block.SetTexture("_EmissionMap",atlas);
        block.SetVector("_BaseColor",Vector4.one*.66f);
        block.SetVector("_EmissionColor",Vector4.one*intensity);
        block.SetFloat("_Smoothness",.19f);
    }
    public GarageDecor(Transform room,Material finish){
        pool=room.GetComponent<WorkshopMaterials>();
        Transform Bake(Metal m,string name,Transform parent){
            var obj=m.Bake(name,parent,finish);
            Triangles+=(int)obj.GetComponent<MeshFilter>().sharedMesh.GetIndexCount(0)/3;
            return obj;
        }
        const int oak=0xa85c2c,black=0x142034,brass=0xffb743,steel=0x637084;
        var rack=new Metal();
        rack.Box(0,0,0,22,7.4f,.23f,black,.15f,.08f);
        for(int i=-10;i<=10;i++)rack.Box(i,0,-.14f,.87f,7.25f,.12f,0x293449);
        rack.Box(0,-3.65f,-.89f,22.4f,.38f,2,oak,.2f,.07f);
        rack.Box(0,-3.64f,-1.91f,22.2f,.08f,.06f,brass);
        rack.Box(0,3.54f,-.31f,22.1f,.29f,.48f,brass);
        wall=Bake(rack,"Зал славы",room);
        wall.localPosition=new V(18.68f,6.75f,-59.25f);
        wall.localRotation=Quaternion.Euler(0,180,0);
        for(int i=0;i<7;i++){
            int col=i<4?i:i-4;
            var m=new Metal();
            m.Box(0,0,0,5.1f,2.4f,.23f,oak,.18f,.06f);
            m.Box(0,0,-.12f,5,2.27f,.08f,brass);
            m.Box(0,0,-.18f,4.89f,2.18f,.07f,black);
            if(i==6){
                // Small trophy on the shelf, on the right of the record plaque.
                const float tx=5.39f;
                m.Box(tx,-1.76f,-.55f,1.88f,.32f,1.3f,black,.27f,.06f);
                m.Box(tx,-1.56f,-.55f,1.55f,.13f,1.02f,brass);
                m.Box(tx,-1.16f,-.55f,.44f,.67f,.42f,brass);
                for(int s=-1;s<=1;s+=2)m.Ring(new V(tx+s*.86f,.36f,-.56f),.61f,.48f,.18f,brass,.4f,14);
                for(int j=0;j<6;j++)m.Box(tx,-.79f+j*.29f,-.55f,1.05f+j*.26f,.31f,1.06f,brass,.38f);
                m.Box(tx,.85f,-.55f,2.58f,.18f,1.14f,0xffdb72,.43f);
                m.Ring(new V(tx,.06f,-1.11f),.44f,0,0,black,.18f,16);
                m.Ring(new V(tx,.06f,-1.13f),.31f,.22f,0,brass,.28f,16);
            }
            var frame=frames[i]=Bake(m,Workshop.Diplomas[i],wall);
            frame.localPosition=new V((col-1.5f)*5.39f,i<4?1.58f:-1.55f,-.34f);
            Plate(frame,i,0,0,-.226f,4.78f,2.06f,.7f);
        }
        var posters=new Metal();
        for(int s=-1;s<=1;s+=2)posters.Box(0,2.06f*s,0,7.3f,3.88f,.16f,steel,.23f,.06f);
        prints=Bake(posters,"Схемы ПК",room);
        prints.localPosition=new V(33.91f,6.75f,-59.25f);prints.localRotation=wall.localRotation;
        for(int i=0;i<2;i++)Plate(prints,8+i,0,2.06f-4.12f*i,-.09f,7.15f,3.75f,.5f);
        var neon=new Metal();
        neon.Box(0,0,0,6.15f,2.32f,.17f,black,.2f,.07f);
        sign=Bake(neon,"PCX LAB",room);
        sign.localPosition=new V(0,9.3f,1.55f);
        Plate(sign,7,0,0,-.095f,6,2.19f,2.45f);
        Triangles+=20;
        var holder=new Metal();
        holder.Box(0,0,0,1.88f,.4f,.64f,black,.22f,.055f);
        holder.Box(0,0,-.34f,1.74f,.12f,.05f,brass);
        for(int i=0;i<5;i++){
            float x=i*.34f-.68f,h=.98f-.11f*i;
            holder.Box(x,h,0,.085f,1.17f,.08f,0xc0d5ed,.43f);
            holder.Box(x,.42f,0,.235f,.65f,.235f,i%2==0?0x17bfd0:0xf98428,.22f,.05f);
            holder.Box(x,.72f,0,.247f,.07f,.247f,black);
        }
        tools=Bake(holder,"Органайзер",room);tools.localPosition=new V(1.69f,.28f,3.53f);
        var rails=new Metal();
        for(int i=0;i<3;i++)rails.Box(0,i*.22f,0,21-i*1.6f,.12f,.13f,0xff8953);
        accent=Bake(rails,"Контур полки",room);
        accent.localPosition=new V(-8.5f,5.64f,-57.45f);
        var strip=pool.Get(lit,"lounge");
        accent.GetComponent<Renderer>().sharedMaterial=strip;
        strip.SetVector("_EmissionColor",new Vector4(3.1f,.61f,.12f,1));
        pad=room.Find("workbench/ESDMat").GetComponent<Renderer>();
        basicPad=pad.sharedMaterials;
        proPad=new Material[basicPad.Length];
        for(int i=0;i<basicPad.Length;i++){
            var m=proPad[i]=pool.Get(basicPad[i],"proPad");
            m.SetVector("_BaseColor",basicPad[i].name=="Mat"?new Vector4(.019f,.23f,.33f,1):new Vector4(1,.52f,.09f,1));
            m.SetFloat("_Smoothness",.37f);
        }
        Show(null,false);
    }
    public void Show(Workshop w,bool walking){
        bool museum=walking&&w!=null;
        wall.gameObject.SetActive(museum);
        if(museum)for(int i=0;i<7;i++)frames[i].gameObject.SetActive(w.Awarded(i));
        prints.gameObject.SetActive(museum&&w.Visible(2));
        accent.gameObject.SetActive(museum&&w.Visible(4));
        sign.gameObject.SetActive(w!=null&&w.Visible(1));
        tools.gameObject.SetActive(w!=null&&w.Visible(3));
        bool blue=w!=null&&w.Visible(0);
        if(premium==blue)return;
        premium=blue;
        pad.sharedMaterials=blue?proPad:basicPad;
    }
}
