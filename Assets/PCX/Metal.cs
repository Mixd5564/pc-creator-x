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
    public void Wire(V a,V b,V c,V d,float radius,int rgb,float shine=.14f)
    {
        V prev=a;
        for(int i=1;i<=16;i++){
            float t=i/16f,s=1-t;
            V next=s*s*s*a+3*s*s*t*b+3*s*t*t*c+t*t*t*d;
            V dir=(next-prev).normalized;
            var rot=Quaternion.FromToRotation(Z,dir);
            for(int j=0;j<8;j++){
                V r=rot*Rad(j*Mathf.PI/4)*radius, u=rot*Rad((j+1)*Mathf.PI/4)*radius;
                Face(prev+r,prev+u,next+u,next+r,Paint(rgb,shine));
            }
            prev=next;
        }
    }
    public void Blades(float size)
    {
        for(int i=0;i<9;i++){
            float a=i*6.283185f/9;
            for(int j=0;j<7;j++){
                V Point(int row,float shift) {
                    float t=row/7f;
                    return (Rad(a+t*t*.63f+shift)*(.2f+.77f*t)+Z*(shift*.14f+t*.05f))*size;
                }
                Face(Point(j,0),Point(j,.48f),Point(j+1,.48f),Point(j+1,0),Paint(0x385069,.28f));
            }
        }
        Ring(new V(0,0,-.013f),size*.26f,0,.048f,0x151d27);
        Ring(new V(0,0,-.04f),size*.21f,size*.19f,.006f,0x798ca6);
        for(int j=-1;j<2;j++) Box(j*size*.071f,0,-.05f,size*.033f,size*(.21f-.06f*Mathf.Abs(j)),.008f,0xb7d8f6);
    }
    public Transform Bake(string name,Transform parent,Material mat)
    {
        var go=new GameObject(name,typeof(MeshFilter),typeof(MeshRenderer));
        go.transform.SetParent(parent,false);
        var mesh=new Mesh{name=name,indexFormat=vertices.Count>65535?IndexFormat.UInt32:IndexFormat.UInt16};
        mesh.SetVertices(vertices); mesh.SetNormals(normals); mesh.SetColors(colors);
        mesh.SetTriangles(indices,0); mesh.UploadMeshData(true);
        go.GetComponent<MeshFilter>().sharedMesh=mesh;
        go.GetComponent<MeshRenderer>().sharedMaterial=mat;
        return go.transform;
    }
}
