using UnityEngine;
using A=UnityEngine.TextAnchor;

internal sealed partial class Rig
{
    Material postSurface;
    Texture2D postTexture;
    Transform postPanel;
    string displayedCode;
    // Seven-segment masks, with the top segment in bit zero.
    static int Segments(char c)=>c switch {
        '0'=>63,'5'=>109,'6'=>125,'2'=>91,'C'=>57,'A'=>119,'d'=>94,_=>64
    };
    public void PostIndicator(Workshop w){
        if(w==null||!w.Fitted(0)||!w.os.Powered){
            if(postPanel)postPanel.gameObject.SetActive(false);
            return;
        }
        if(!postPanel){
            postTexture=new Texture2D(96,48,TextureFormat.RGBA32,false){filterMode=FilterMode.Bilinear};
            postSurface=new Material(Resources.Load<Material>("Models/Workshop/TestDisplay"));
            postSurface.SetTexture("_BaseMap",postTexture);
            postSurface.SetTexture("_EmissionMap",postTexture);
            postSurface.SetColor("_EmissionColor",Color.white*2.2f);
            postPanel=Quad("POST",root,postSurface);
        }
        postPanel.gameObject.SetActive(true);
        bool card=w.CurrentYear<=2012;
        postPanel.localScale=card?new Vector3(.84f,.42f,1):new Vector3(.68f,.34f,1);
        postPanel.localPosition=card?new Vector3(-1.32f,2.14f,-.5f):new Vector3(.64f,3.53f,-.49f);
        string code=w.os.Code;
        if(code==displayedCode)return;
        displayedCode=code;
        void Rect(int x,int y,int width,int height,Color color){
            for(int j=0;j<height;j++)for(int i=0;i<width;i++)postTexture.SetPixel(x+i,y+j,color);
        }
        Rect(0,0,96,48,new Color(.024f,.046f,.075f));
        Color lit=code=="AA"?new Color(.1f,1,.6f):new Color(1,.17f,.035f);
        for(int i=0;i<2;i++){
            int x=8+i*31,mask=Segments(code[i]);
            void Bar(int bit,int dx,int y,bool tall=false){
                if((mask&(1<<bit))!=0)Rect(x+dx,y,tall?4:15,tall?13:4,lit);
            }
            Bar(0,4,38);Bar(1,19,25,true);Bar(2,19,10,true);Bar(3,4,6);
            Bar(4,0,10,true);Bar(5,0,25,true);Bar(6,4,22);
        }
        int led=code switch {"00"=>0,"C5"=>1,"d6"=>2,"A2"=>3,_=>-1};
        for(int i=0;i<4;i++)Rect(74,36-10*i,14,6,i==led?lit:new Color(.1f,.14f,.18f));
        postTexture.Apply();
    }
}

public partial class PCGame
{
    void DiagnosticTools(){
        if(game.localPC||game.Cleaning||game.Working||pending||summaryOpen||orderOpen||componentList||
            confirmCancel||!game.Fitted(0))return;
        var tool=Btn("",L,Y+374,110,62,ThermalSwitch);
        tool.name="Тепловизор";
        ActionFace(tool,dark,false,false,12,.96f);
        Icon(Symbol.Target,42,5,26,accentText,tool.transform);
        Txt("Тепловизор",2,31,106,27,16,white,1,A.MiddleCenter,tool.transform);
        if(!game.Detective)return;
        if(game.Broken&&game.RepairPart==5){
            Btn("Чистка кулера",L,Y+450,171,55,()=>{
                if(game.CleanCooler()){fx.Play("air_spray");Changed();}
            },false,!OS.Busy,18);
        }
        if(game.Real||!OS.Powered)return;
        float x=R-261,y=Y+231;
        Tile(x,y,261,123,ink,.96f);
        Txt(game.CurrentYear<=2012?"POST-КАРТА":"DEBUG LED",x+17,y+8,137,32,17,muted,1);
        Txt(OS.Code,x+165,y+4,75,56,36,OS.Code=="AA"?good:warning,2,A.MiddleRight);
        string[] names={"CPU","DRAM","VGA","BOOT"};
        for(int i=0;i<4;i++){
            bool active=OS.DebugLed==names[i];
            float dx=x+10+i*60;
            Tile(dx+13,y+66,34,6,active?warning:line,1,null,3);
            Txt(names[i],dx,y+76,60,37,16,active?warning:muted,1,A.MiddleCenter);
        }
    }
}
