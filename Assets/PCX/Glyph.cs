using UnityEngine;
using UnityEngine.UI;

public enum Symbol { Case,Cube,Tools,Book,Next,Back,House,Close,Plus,Check,Turn,Zoom,Minus,Undo,
    Wallet,Day,Target,Screen,Board,Dust,Shield,Gpu,User,Bank,Sound,Mute,Pause,Play,Arrows,Sun,Download,Chip,Power,Previous,Usb,Wifi,Document,Bin,Tune,Gamepad,Vibrate,Fan,Down,Up,Camera,Star }

[RequireComponent(typeof(CanvasRenderer))]
public sealed class Glyph : MaskableGraphic
{
    public Symbol symbol;
    VertexHelper mesh;
    float unit;
    Vector2 center;
    Vector2 Point(float x,float y)=>center+new Vector2(x-12,12-y)*unit;
    void Dot(float x,float y,float radius){
        int n=mesh.currentVertCount;
        var p=Point(x,y);
        mesh.AddVert(p,color,Vector2.zero);
        for(int i=0;i<12;i++){
            float a=i*Mathf.PI/6;
            mesh.AddVert(p+unit*radius*new Vector2(Mathf.Cos(a),Mathf.Sin(a)),color,Vector2.zero);
            mesh.AddTriangle(n,n+i+1,n+1+(i+1)%12);
        }
    }
    void Path(params float[] coords){
        for(int i=0;i<coords.Length;i+=2){
            Dot(coords[i],coords[i+1],.97f);
            if(i==0)continue;
            var a=Point(coords[i-2],coords[i-1]);var b=Point(coords[i],coords[i+1]);
            Vector2 s=Vector2.Perpendicular((b-a).normalized)*(.96f*unit);
            int n=mesh.currentVertCount;
            mesh.AddVert(a+s,color,Vector2.zero);mesh.AddVert(b+s,color,Vector2.zero);
            mesh.AddVert(b-s,color,Vector2.zero);mesh.AddVert(a-s,color,Vector2.zero);
            mesh.AddTriangle(n,n+1,n+2);mesh.AddTriangle(n,n+2,n+3);
        }
    }
    void Rect(float x,float y,float w,float h)=>Path(x,y,x+w,y,x+w,y+h,x,y+h,x,y);
    void Arc(float x,float y,float r,float a=0,float end=360){
        int n=mesh.currentVertCount;
        for(int i=0;i<=28;i++){
            float t=Mathf.Lerp(a,end,i/28f)*Mathf.Deg2Rad;
            Vector2 d=new Vector2(Mathf.Cos(t),Mathf.Sin(t))*unit;
            mesh.AddVert(Point(x,y)+d*(r-.94f),color,Vector2.zero);
            mesh.AddVert(Point(x,y)+d*(r+.94f),color,Vector2.zero);
            if(i>0){int k=n+i*2;mesh.AddTriangle(k-2,k-1,k);mesh.AddTriangle(k,k-1,k+1);}
        }
    }
    protected override void OnPopulateMesh(VertexHelper vh){
        mesh=vh;mesh.Clear();
        var r=rectTransform.rect;center=r.center;unit=Mathf.Min(r.width,r.height)/24;
        switch(symbol){
            case Symbol.Star:{
                int origin=mesh.currentVertCount;
                mesh.AddVert(center,color,Vector2.zero);
                for(int i=0;i<10;i++){
                    float a=i*Mathf.PI/5,radius=i%2==0?11.8f:5.7f;
                    mesh.AddVert(Point(12+radius*Mathf.Sin(a),12-radius*Mathf.Cos(a)),color,Vector2.zero);
                }
                for(int i=0;i<10;i++)mesh.AddTriangle(origin,origin+1+i,origin+1+(i+1)%10);
                break;
            }
            case Symbol.Down:Path(5,9,12,16,19,9);break;
            case Symbol.Up:Path(5,15,12,8,19,15);break;
            case Symbol.Fan:
                Arc(12,12,10);Dot(12,12,1.8f);
                for(int blade=0;blade<4;blade++){
                    float a=blade*Mathf.PI*.5f;
                    for(int i=0;i<5;i++){
                        float b=a+i*.18f,d=3.1f+i*.88f;
                        Dot(12+Mathf.Cos(b)*d,12+Mathf.Sin(b)*d,.85f+.31f*i);
                    }
                }
                break;
            case Symbol.Usb: Path(12,21,12,3,9,6);Path(12,3,15,6);Path(12,17,6,12,6,9);Path(12,14,18,10,18,7);Dot(6,9,1.7f);Dot(12,20,2);Rect(17,6,2,2);break;
            case Symbol.Wifi: Arc(12,20,16,46,134);Arc(12,20,11,46,134);Arc(12,20,6,46,134);Dot(12,19,1.8f);break;
            case Symbol.Document: Path(5,2,14,2,19,7,19,22,5,22,5,2);Path(14,2,14,7,19,7);Path(8,12,16,12);Path(8,16,15,16);break;
            case Symbol.Bin: Path(5,6,7,21,17,21,19,6);Path(3,6,21,6);Path(9,6,9,3,15,3,15,6);Path(10,10,10,17);Path(14,10,14,17);break;
            case Symbol.Case: Rect(2,7,20,14);Path(8,7,8,3,16,3,16,7);Path(2,12,12,15,22,12);Path(12,13,12,16);break;
            case Symbol.Cube: Path(12,2,21,7,21,17,12,22,3,17,3,7,12,2);Path(3,7,12,12,21,7);Path(12,12,12,22);break;
            case Symbol.Tools:
                for(int i=0;i<3;i++){float y=5+7*i,x=i==1?16:8;Path(2,y,x-3,y);Arc(x,y,2.7f);Path(x+3,y,22,y);}break;
            case Symbol.Book: Arc(12,12,10);Path(9,9,10,7,14,7,15,9,15,11,12,13,12,14);Dot(12,17.5f,1.15f);break;
            case Symbol.Previous: Path(15,5,8,12,15,19);break;
            case Symbol.Next: Path(9,5,16,12,9,19);break;
            case Symbol.Back: Path(11,5,4,12,11,19);Path(4,12,21,12);break;
            case Symbol.House: Path(2,10,12,2,22,10,22,21,2,21,2,10);Rect(6,11,12,10);Path(6,16,18,16);break;
            case Symbol.Plus: Path(12,4,12,20);Path(4,12,20,12);break;
            case Symbol.Close: Path(5,5,19,19);Path(5,19,19,5);break;
            case Symbol.Check: Path(3,12,9,18,21,6);break;
            case Symbol.Turn: Arc(12,12,9,35,327);Path(20,4,20,9,15,9);break;
            case Symbol.Minus:
            case Symbol.Zoom: Arc(10,10,7);Path(15,15,21,21);Path(7,10,13,10);if(symbol==Symbol.Zoom)Path(10,7,10,13);break;
            case Symbol.Undo: Path(8,4,2,10,8,16);Path(2,10,13,10,18,12,21,16,21,20);break;
            case Symbol.Wallet: Rect(2,6,20,14);Path(2,6,17,2,17,6);Path(22,11,15,11,15,15,22,15);break;
            case Symbol.Day: Rect(3,5,18,16);Path(3,10,21,10);Path(8,2,8,7);Path(16,2,16,7);break;
            case Symbol.Target: Arc(12,12,8);Dot(12,12,2);break;
            case Symbol.Screen: Rect(2,4,20,13);Path(12,17,12,21);Path(7,21,17,21);break;
            case Symbol.Board: Rect(5,4,14,17);Rect(9,2,6,4);Path(9,11,15,11);Path(9,16,13,16);break;
            case Symbol.Dust: Path(9,4,11,11,17,13,11,15,9,21,7,15,2,13,7,11,9,4);Path(18,2,18,9);Path(15,6,21,6);Dot(19,18,1.6f);break;
            case Symbol.Shield: Path(12,2,21,6,20,14,17,19,12,22,7,19,4,14,3,6,12,2);Path(8,12,11,15,16,9);break;
            case Symbol.Gamepad:
                Path(7,6,17,6,20,8,22,17,21,19,19,19,15,15,9,15,5,19,3,19,2,17,4,8,7,6);
                Path(6,10.5f,10,10.5f);Path(8,8.5f,8,12.5f);Dot(15,11.5f,1.15f);Dot(17.5f,9,1.15f);break;
            case Symbol.Vibrate:
                Path(8,3,16,3,17,4,17,20,16,21,8,21,7,20,7,4,8,3);Path(11,18,13,18);
                Path(4,7,2,10,4,14,2,17);Path(20,7,22,10,20,14,22,17);break;
            case Symbol.Camera: Path(2,7,7,7,9,4,15,4,17,7,22,7,22,20,2,20,2,7);Arc(12,13,4);Dot(19,10,1);break;
            case Symbol.Tune: Arc(12,13,9,180,360);Path(12,13,17,7);Dot(12,13,2);Path(4,17,20,17);break;
            case Symbol.Gpu: Rect(3,6,19,12);Arc(9,12,3);Arc(17,12,3);Path(3,3,3,21);Path(8,20,17,20);break;
            case Symbol.User: Arc(12,7,4);Arc(12,22,8,0,180);break;
            case Symbol.Bank: Path(2,9,12,3,22,9,2,9);Path(2,21,22,21);for(int i=5;i<=19;i+=7)Path(i,12,i,18);break;
            case Symbol.Mute:
            case Symbol.Sound: Path(2,10,6,10,11,5,11,19,6,15,2,15,2,10);if(symbol==Symbol.Mute){Path(16,9,22,15);Path(16,15,22,9);}else{Arc(11,12,6,-45,45);Arc(11,12,10,-45,45);}break;
            case Symbol.Pause: Rect(6,4,3,16);Rect(15,4,3,16);break;
            case Symbol.Play: Path(6,3,21,12,6,21,6,3);break;
            case Symbol.Arrows: Path(2,12,22,12);Path(6,8,2,12,6,16);Path(18,8,22,12,18,16);break;
            case Symbol.Sun: Arc(12,12,5);for(int i=0;i<8;i++){var d=Metal.Rad(i*Mathf.PI/4);Path(12+8*d.x,12+8*d.y,12+10*d.x,12+10*d.y);}break;
            case Symbol.Download: Path(12,2,12,16);Path(6,10,12,16,18,10);Path(3,17,3,21,21,21,21,17);break;
            case Symbol.Power: Arc(12,13,9,130,410);Path(12,2,12,12);break;
            case Symbol.Chip: Rect(5,5,14,14);Rect(9,9,6,6);for(int i=8;i<=16;i+=4){Path(i,2,i,5);Path(i,19,i,22);Path(2,i,5,i);Path(19,i,22,i);}break;
        }
    }
}
