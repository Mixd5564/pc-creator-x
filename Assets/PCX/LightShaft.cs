using UnityEngine;
using UnityEngine.Rendering;

public sealed class LightShaft : MonoBehaviour
{
    Material haze,motes;
    Mesh particles;
    bool quality,on;

    public static LightShaft Create(Transform parent,Vector3 start,Vector3 end,Vector2 size,float aperture,Color tint){
        var shaft=new GameObject("Light shaft").AddComponent<LightShaft>();
        var t=shaft.transform;
        t.SetParent(parent,false);
        t.localPosition=(start+end)*.5f;
        t.localRotation=Quaternion.LookRotation(end-start);
        t.localScale=new Vector3(size.x,size.y,(end-start).magnitude);
        shaft.Build(aperture,tint);
        shaft.gameObject.SetActive(false);
        return shaft;
    }

    public void Daylight(float brightness,float sunset){
        var tint=Color.Lerp(new Color(.73f,.85f,1),new Color(1,.48f,.21f),sunset);
        tint.a=.38f*brightness;
        haze.SetColor("_Tint",tint);
    }
    void Build(float aperture,Color tint){
        void Draw(Transform target,Mesh mesh,Material mat){
            target.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
            var renderer=target.gameObject.AddComponent<MeshRenderer>();
            renderer.shadowCastingMode=ShadowCastingMode.Off;
            renderer.receiveShadows=false;
            renderer.sharedMaterial=mat;
        }
        haze=new Material(Resources.Load<Shader>("LightShaft"));
        haze.SetColor("_Tint",tint);
        haze.SetFloat("_Aperture",aperture);
        Draw(transform,Resources.GetBuiltinResource<Mesh>("Quad.fbx"),haze);
        GetComponent<MeshRenderer>().localBounds=new Bounds(Vector3.zero,Vector3.one);
        // All motes share one draw call. Camera-facing offsets and drift are evaluated on the GPU.
        const int count=12;
        var centers=new Vector3[count*4];
        var corners=new Vector2[count*4];
        var indices=new int[count*6];
        var random=new System.Random(87);
        for(int i=0;i<count;i++){
            float z=.05f+.79f*(float)random.NextDouble();
            float radius=.39f*Mathf.Lerp(aperture,1,z)*Mathf.Sqrt((float)random.NextDouble());
            float angle=(float)random.NextDouble()*2*Mathf.PI;
            int k=i*4;
            for(int j=0;j<4;j++){
                centers[k+j]=new Vector3(Mathf.Cos(angle)*radius,Mathf.Sin(angle)*radius,z-.5f);
                corners[k+j]=new Vector2((j&1)==0?-1:1,j<2?-1:1);
            }
            indices[6*i]=k;indices[6*i+1]=indices[6*i+4]=k+1;
            indices[6*i+2]=indices[6*i+3]=k+2;indices[6*i+5]=k+3;
        }
        particles=new Mesh{name="Dust motes",vertices=centers,uv=corners,triangles=indices,bounds=new Bounds(Vector3.zero,Vector3.one)};
        motes=new Material(haze);
        motes.SetFloat("_Dust",1);
        var dust=new GameObject("Dust motes").transform;
        dust.SetParent(transform,false);
        Draw(dust,particles,motes);
    }

    public void Quality(bool enabled,bool ultra=true){
        quality=enabled;
        transform.GetChild(0).gameObject.SetActive(ultra);
        gameObject.SetActive(quality&&on);
    }
    public void Switch(bool enabled){on=enabled;gameObject.SetActive(quality&&on);}

    void OnDestroy(){
        if(Application.isPlaying){Destroy(haze);Destroy(motes);Destroy(particles);}
        else{DestroyImmediate(haze);DestroyImmediate(motes);DestroyImmediate(particles);}
    }
}
