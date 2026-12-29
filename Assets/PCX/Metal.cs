using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using V = UnityEngine.Vector3;

internal sealed class Metal
{
    readonly List<V> vertices = new List<V>(), normals = new List<V>();
    readonly List<Color> colors = new List<Color>();
    readonly List<int> indices = new List<int>();
    static readonly V X = V.right, Y = V.up, Z = V.forward;
    public Quaternion rotation = Quaternion.identity;
    public V origin;
    static Color Paint(int rgb, float finish)
    {
        Color c = new Color32((byte)(rgb>>16),(byte)(rgb>>8),(byte)rgb,255);
        c = c.linear;
        c.a = finish;
        return c;
    }
    void Face(V a,V b,V c,V d,Color col)
    {
        int i = vertices.Count;
        var normal = rotation * V.Cross(b-a,c-a).normalized;
        vertices.Add(origin+rotation*a); vertices.Add(origin+rotation*b);
        vertices.Add(origin+rotation*c); vertices.Add(origin+rotation*d);
        for(int j=0;j<4;j++){ normals.Add(normal); colors.Add(col); }
        indices.Add(i);indices.Add(i+1);indices.Add(i+2);
        indices.Add(i);indices.Add(i+2);indices.Add(i+3);
    }
    void Side(V center,V x,V y,Color c) => Face(center-x-y,center+x-y,center+x+y,center-x+y,c);
    public void Box(float x,float y,float z,float w,float h,float depth,int rgb,float finish=.19f,float bevel=0)
    {
        V p=new V(x,y,z), size=new V(w,h,depth)*.5f;
        Color col=Paint(rgb,finish);
        float b=Mathf.Min(bevel,Mathf.Min(size.x,Mathf.Min(size.y,size.z))*.9f);
        V inset=size-V.one*b;
        for(int j=0;j<3;j++)
        {
            V u=j==0?X:j==1?Y:Z, v=j==0?Y:j==1?Z:X, n=V.Cross(u,v);
            V a=u*inset[j], e=v*inset[(j+1)%3], f=n*size[(j+2)%3];
            Side(p+f,a,e,col); Side(p-f,-a,e,col);
            if(b<=0) continue;
            for(int s=-1;s<2;s+=2) for(int t=-1;t<2;t+=2)
            {
                V q=p+a*s+e*t, r=q+u*(s*b), m=q+v*(t*b), l=n*(s*t*inset[(j+2)%3]);
                Face(r-l,m-l,m+l,r+l,col);
                if(j!=0) continue;
                V tip=q+l;
                Face(r+l,m+l,tip+n*(s*t*b),tip+n*(s*t*b),col);
                Face(m-l,r-l,q-l-n*(s*t*b),q-l-n*(s*t*b),col);
            }
        }
    }
    public static V Rad(float a) => new V(Mathf.Cos(a),Mathf.Sin(a),0);
    public void Ring(V p,float outer,float inner,float depth,int rgb,float finish=.21f,int count=40,bool spectrum=false)
    {
        V h=Z*depth*.5f;
        for(int i=0;i<count;i++){
            float a=6.283185f*i/count;
            V r=Rad(a),s=Rad(6.283185f*(i+1)/count);
            var col=Paint(rgb,finish);
            if(spectrum){
                col=Color.HSVToRGB(.57f+.14f*Mathf.Cos(a+1.5f)+.065f*Mathf.Sin(p.y*2),.84f,1).linear;
                col.a=finish;
            }
            V A=p+r*outer,B=p+s*outer,C=p+s*inner,D=p+r*inner;
            Face(A-h,D-h,C-h,B-h,col);
            if(depth<=0) continue;
            Face(A-h,B-h,B+h,A+h,col);
            Face(A+h,B+h,C+h,D+h,col);
            if(inner>0) Face(D+h,C+h,C-h,D-h,col);
        }
    }
    public Transform Bake(string name,Transform parent,Material mat)
    {
        var go=new GameObject(name,typeof(MeshFilter),typeof(MeshRenderer));
        go.transform.SetParent(parent,false);
        var mesh=new Mesh{name=name,indexFormat=vertices.Count>65535?IndexFormat.UInt32:IndexFormat.UInt16};
        mesh.SetVertices(vertices); mesh.SetNormals(normals); mesh.SetColors(colors);
        mesh.SetTriangles(indices,0); mesh.UploadMeshData(true);
        go.GetComponent<MeshFilter>().sharedMesh=mesh;
        var renderer=go.GetComponent<MeshRenderer>();
        renderer.sharedMaterial=mat;
        renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
        return go.transform;
    }
}
