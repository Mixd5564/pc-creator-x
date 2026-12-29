using UnityEngine;
using UnityEngine.UI;

// One texture, one UI material. The outer eight cells also carry the soft edge and shadow.
// Geometry is emitted on a canvas rebuild, never from Update.
public sealed class SurfaceImage : Image
{
    const int Size=128;
    float rounding,shadowDepth,weight;
    Color outline,highlight;
    Sprite mask;
    public bool Selected {get;private set;}
    public float Radius=>rounding;

    public static Sprite CreateMask(){
        var atlas=new Texture2D(Size*3,Size,TextureFormat.RGBA32,false){
            name="PCX • Surface atlas",wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Bilinear
        };
        var pixels=new Color32[Size*Size*3];
        for(int y=0;y<Size;y++)for(int x=0;x<Size;x++){
            float u=Mathf.Abs(x+.5f-64),v=Mathf.Abs(y+.5f-64);
            float Distance(float corner,float radius){
                float a=Mathf.Max(0,u-corner),b=Mathf.Max(0,v-corner);
                return radius-Mathf.Sqrt(a*a+b*b);
            }
            float d=Distance(18,44);
            float cover=Mathf.Clamp01(.5f+d*.42f);
            float stroke=cover*Mathf.Clamp01(.5f+(3.8f-d)*.48f);
            float falloff=Mathf.Max(0,-Distance(12,22))*.09f;
            int k=y*3*Size+x;
            pixels[k]=new Color(1,1,1,cover);
            pixels[k+Size]=new Color(1,1,1,stroke);
            pixels[k+2*Size]=new Color(1,1,1,Mathf.Exp(-.5f*falloff*falloff));
        }
        atlas.SetPixels32(pixels);atlas.Apply(false,true);
        var sprite=Sprite.Create(atlas,new Rect(2,2,124,124),Vector2.one*.5f,100,0,SpriteMeshType.FullRect,Vector4.one*44);
        sprite.name="PCX • Nine slice";
        return sprite;
    }
    public void Style(Sprite source,Color fill,float radius,float gradient,float shadow,Color edge,bool selected){
        highlight=Color.clear;
        sprite=mask=source;type=Type.Sliced;
        color=fill;rounding=radius;weight=gradient;shadowDepth=shadow;outline=edge;Selected=selected;
        SetVerticesDirty();
    }
    public void Tone(Sprite source,Color bottom,Color top,float radius,float shadow,bool active){
        Style(source,bottom,radius,0,shadow,Color.clear,active);
        highlight=top;
    }
    static float Cut(int i,float size,float cap)=>i switch {0=>0,1=>cap,2=>size-cap,_=>size};
    static float Coord(int i,bool shadow)=>i switch {0=>2,1=>shadow?52:46,2=>shadow?76:82,_=>126};

    static void SliceMesh(VertexHelper mesh,Rect rect,float cap,int region,Color bottom,Color top,bool center=false){
        bool shadow=region==2;
        int offset=mesh.currentVertCount;
        for(int j=0;j<4;j++){
            float y=Cut(j,rect.height,cap);
            Color32 tint=Color.Lerp(bottom,top,y/rect.height);
            for(int i=0;i<4;i++){
                var p=new Vector3(rect.x+Cut(i,rect.width,cap),rect.y+y);
                mesh.AddVert(p,tint,new Vector2((region+Coord(i,shadow)/Size)/3f,Coord(j,shadow)/Size));
                if(i==0||j==0||region!=0&&!center&&i==2&&j==2)continue;
                int n=offset+j*4+i;
                mesh.AddTriangle(n-5,n-1,n);
                mesh.AddTriangle(n,n-4,n-5);
            }
        }
    }
    protected override void OnPopulateMesh(VertexHelper vh){
        if(!mask||sprite!=mask){base.OnPopulateMesh(vh);return;}
        vh.Clear();
        Rect r=rectTransform.rect;
        if(color.a<=0||r.width<=0||r.height<=0)return;
        float radius=Mathf.Min(rounding,.5f*Mathf.Min(r.width,r.height));
        if(shadowDepth>0){
            float spread=shadowDepth;
            var bounds=new Rect(r.x-spread,r.y-spread*(Selected?1:1.32f),r.width+2*spread,r.height+2*spread);
            Color shade=Selected?(outline.a>0?outline:color):new Color(.007f,.019f,.05f);
            shade.a=color.a*(Selected?.32f:shadowDepth>=12?.55f:.28f);
            SliceMesh(vh,bounds,spread+radius,2,shade,shade,color.a<.975f);
        }
        var high=color;
        high.r+=weight*(1-high.r);high.g+=weight*(1-high.g);high.b+=weight*(1-high.b);
        var low=color*(1-weight*.72f);low.a=color.a;
        SliceMesh(vh,r,radius,0,low,highlight.a>0?highlight:high);
        if(outline.a<=0)return;
        var rim=outline;
        rim.a*=color.a;
        var light=Color.Lerp(rim,Color.white,Selected?.17f:.32f);
        light.a=Mathf.Min(1,rim.a+weight*1.65f*color.a);
        SliceMesh(vh,r,radius,1,rim,light);
    }
}

public partial class PCGame
{
    const int electric=0x2563eb,cyan=0x38bdf8,emerald=0x10b981,stopRed=0xef4444,amber=0xf59e0b;
    Sprite surfaceMask;
    int primary=>theme==2?0x7040cf:electric;
    int focusColor=>theme==2?0xb995ff:cyan;
    int toolPanel=>theme==2?0x211c38:0x15243a;
    int toolKey=>theme==2?0x3c3063:0x253b59;

    // Borderless surfaces share the existing atlas, including shadow and gradient.
    SurfaceImage Tone(Image image,int fill,int top=-1,float radius=14,float shadow=0,bool active=false,float alpha=1){
        var face=(SurfaceImage)image;
        face.Tone(surfaceMask,C(fill,alpha),C(top<0?fill:top,alpha),radius,shadow,active);
        return face;
    }
    SurfaceImage Slab(float x,float y,float w,float h,int fill,float radius=14,Transform parent=null)=>
        Tone(Panel(x,y,w,h,fill,1,parent),fill,-1,radius);
    void BlueFace(Button button,float radius=12)=>Tone(button.GetComponent<Image>(),0x2563eb,0x3b82f6,radius,6,true);

    SurfaceImage Surface(Image image,int fill,float opacity=1,float radius=12,float weight=.044f,float shadow=5,int selected=-1){
        bool light=fill>=0x999999&&(fill&255)>128;
        var edge=selected>=0?C(selected):light?C(0x6885a8,.32f):C(0x94a3b8,.22f);
        var surface=(SurfaceImage)image;
        surface.Style(surfaceMask,C(fill,opacity),radius,weight,shadow,edge,selected>=0);
        return surface;
    }
    SurfaceImage Card(float x,float y,float w,float h,int fill,float alpha=1,float radius=12,int selected=-1,Transform parent=null)=>
        Surface(Panel(x,y,w,h,fill,alpha,parent),fill,alpha,radius,.045f,selected>=0?7:5,selected);
    SurfaceImage Pill(float x,float y,float w,float h,int fill,float alpha=1,Transform parent=null)=>
        Surface(Panel(x,y,w,h,fill,alpha,parent),fill,alpha,h*.5f,.07f,0);
    SurfaceImage ActionFace(Button button,int fill,bool active=false,bool call=false,float radius=10,float opacity=1,int edge=-1)=>
        Surface(button.GetComponent<Image>(),fill,opacity,radius,call?.125f:.077f,call?8:active?6:3,active?(edge>=0?edge:focusColor):-1);
    void CardSkin(Image image,float opacity=1)=>Surface(image,dark,opacity);
    void SwitchFace(Transform root,float x,float y,float width,float height,bool on){
        Pill(x,y,width,height,on?primary:theme==1?0x687a92:0x40516a,1,root);
        float s=height-8;
        Surface(Panel(x+(on?width-height+4:4),y+4,s,s,snow,1,root),0xf8fbff,1,s/2,.12f,4);
    }
    SurfaceImage Thumb(Transform parent,float size,int fill){
        var knob=Surface(Panel(0,0,size,size,fill,1,parent),fill,1,size/2,.12f,5,0xdaf4ff);
        knob.rectTransform.pivot=Vector2.one*.5f;
        knob.rectTransform.sizeDelta=new Vector2(size,0);
        knob.rectTransform.anchoredPosition=Vector2.zero;
        Circle(size*.28f,size*.28f,size*.44f,0xffffff,1,knob.transform);
        return knob;
    }
}
