using UnityEngine;
using V=UnityEngine.Vector3;

// Coordinates are in decimetres. The top of the workbench is the origin of the rig.
internal sealed class Garage
{
    const int black=0x141b25,steel=0x384556,edge=0x67788b,orange=0xf66c26,
              pale=0xd5e1e6,wood=0xb17b55,blue=0x73ddfc;
    readonly Metal m=new Metal();
    public readonly Transform space;
    public static readonly V[] Stations={new V(-14,2,-.8f),new V(0,2,-.7f),new V(14,2,-.8f)};
    public static readonly string[] Names={"Заказы","Верстак","Управление"};
    public Garage(Material material){
        Shell();
        Worktop();
        Terminal(-14,false);Terminal(14,true);
        Rack(1);Rack(-1);
        BackWall();
        space=m.Bake("Garage / interior",null,material);
        space.gameObject.SetActive(false);
    }
    void Box(float x,float y,float z,float w,float h,float d,int c,float k=.16f,float b=0)
        =>m.Box(x,y,z,w,h,d,c,k,b);
    void Shell(){
        Box(0,-8.84f,-17,50,.48f,44,0x535f70,.012f);
        Box(0,18.3f,-17,50,.6f,44,0x232e39);
        Box(0,4.7f,4.85f,50,27,.56f,0x536473,.038f);
        Box(0,4.7f,-38.9f,50,27,.6f,0x4c5968,.038f);
        for(int i=-1;i<=1;i+=2){
            Box(24.55f*i,4.7f,-17,.5f,27,44,0x536473,.038f);
            Box(24.22f*i,-4,-17,.22f,9,44,steel);
            Box(24.05f*i,.7f,-17,.18f,.33f,44,orange);
            Box(24*i,-7.95f,-17,.28f,1.3f,44,black);
            for(int j=0;j<5;j++){
                Box(23.95f*i,4.6f,3.8f-j*10.4f,.72f,26.8f,1.05f,steel,.24f,.08f);
                Box(23.55f*i,4.6f,3.8f-j*10.4f,.1f,26.8f,.41f,edge);
            }
            Box(14.1f*i,17.4f,-17,.7f,.9f,43,steel);
            Box(23.28f*i,10.8f,-7,.45f,9.52f,15.2f,black);
            for(int j=0;j<5;j++){
                for(int y=0;y<2;y++)
                    Box(23*i,8.48f+4.64f*y,-12.95f+j*2.99f,.18f,4.37f,2.77f,y==0?0x5987a6:0x9ad4f5,y==0?.58f:.64f);
            }
            Box(i*22.87f,6,-7,.89f,.43f,15.7f,steel);
            for(int j=0;j<4;j++)Box(i*14,16.9f,-1-j*9.5f,.14f,1.58f,.14f,edge);
            for(int j=0;j<3;j++){
                Box(i*11,16.46f,-4-j*13,12.3f,.6f,1.36f,black,.19f,.1f);
                Box(i*11,16.09f,-4-j*13,11.8f,.18f,.85f,0xd1edff,.93f);
            }
            Box(i*19,-8.57f,-18,.16f,.026f,23,0xe5903a);
            Box(i*11,-8.57f,-6.5f,16.11f,.026f,.16f,0xe5903a);
            Box(i*11,-8.57f,-29.5f,16.11f,.026f,.16f,0xe5903a);
        }
        for(int j=0;j<5;j++)Box(0,17.57f,3.8f-j*10.4f,48,.84f,.83f,steel);
        for(int j=0;j<3;j++)Box(0,14.4f+.47f*j,4.14f,49,.28f,.42f,j==0?orange:steel);
        for(int j=-2;j<=2;j++){
            float x=j*7;
            Box(x,12.72f,4.12f,.29f,5.08f,.28f,steel);
            Box(x,9.88f,3.97f,.65f,.65f,.55f,black);
        }
        for(int j=-1;j<=1;j++){
            float x=14*j;
            Box(x,9,3.59f,12.5f,3.15f,1.2f,black,.23f,.14f);
            Box(x,9,2.91f,12.18f,2.86f,.26f,steel);
            Box(x,7.29f,2.99f,11.9f,.15f,.64f,j==0?0xffbe76:0xc2ecff,.85f);
            for(int i=0;i<3;i++)Box(x-5.22f+i*.53f,9,2.73f,.23f,1.64f,.12f,j==0?orange:blue,.64f);
            Box(x+.28f,9,2.73f,6.99f,.11f,.15f,edge);
            Box(x+5.23f,9,2.71f,.64f,.64f,.12f,j==0?orange:blue,.77f);
        }
    }
    void Worktop(){
        Box(0,-.31f,.41f,41.6f,.63f,7.92f,wood,.21f,.1f);
        Box(0,-.66f,.42f,41.53f,.21f,7.9f,black);
        Box(0,-.38f,-3.56f,41.34f,.18f,.07f,0xe29550);
        Box(0,.026f,-.2f,11.7f,.048f,5.8f,0x202c38);
        for(int i=-1;i<=1;i+=2){
            Box(5.58f*i,.062f,-.2f,.052f,.015f,5.32f,edge);
            Box(0,.062f,2.65f*i-.2f,11.18f,.015f,.052f,edge);
        }
        for(int j=-1;j<=1;j++){
            float x=j*14;
            Box(x,-4.46f,3.5f,13.4f,7.65f,.51f,black);
            Box(x,3.8f,4.31f,12.6f,6.55f,.34f,0x24313f,.13f,.09f);
            for(int a=-13;a<=13;a++)for(int b=0;b<11;b++)
                Box(x+a*.45f,1.32f+b*.49f,4.116f,.091f,.091f,.058f,black);
            for(int k=-1;k<=1;k+=2){
                float xx=x+4.8f*k;
                Box(xx,-4.61f,0,3.56f,7.76f,6.2f,black,.23f,.08f);
                for(int i=0;i<5;i++){
                    float y=-1.52f-i*1.41f;
                    Box(xx,y,-3.1f,3.42f,1.35f,.2f,i==0&&j==0?0xb1431c:steel,.18f,.06f);
                    Box(xx,y+.32f,-3.27f,2.83f,.19f,.24f,edge,.24f,.04f);
                    Box(xx-.98f,y-.27f,-3.222f,.68f,.24f,.06f,0x9ba6b3);
                }
                for(int i=0;i<4;i++){
                    float tx=x+(3.61f+.55f*i)*k,ty=3.65f+i*.25f;
                    Box(tx,ty,3.91f,.103f,2.09f,.18f,0xbcbdbe);
                    Box(tx,ty-.99f,3.91f,.29f,1.24f,.38f,i%2==0?orange:black,.18f,.102f);
                }
            }
        }
        for(int i=0;i<2;i++){
            Box(-4.2f,.35f+i*.64f,1.8f,2.64f,.6f,1.69f,steel,.2f,.08f);
            Box(-4.2f,.36f+i*.64f,.936f,1.08f,.26f,.11f,orange);
            Box(4.32f+.51f*i,.86f,1.97f,.43f,1.63f,.44f,i==0?blue:orange,.22f,.13f);
            Box(4.32f+.51f*i,1.77f,1.97f,.34f,.21f,.31f,black);
        }
    }
    void Terminal(float x,bool finance){
        int accent=finance?0x64e9b5:0x67c5ff;
        Box(x,.18f,1,3.1f,.32f,2.1f,black,.24f,.09f);
        Box(x,1.34f,1.37f,.54f,2.44f,.56f,edge);
        Box(x,3.19f,1,7.06f,4.19f,.51f,black,.17f,.12f);
        Box(x,3.19f,.729f,6.73f,3.77f,.04f,0x203a52,.565f);
        Box(x-2.59f,3.19f,.695f,1.35f,3.7f,.054f,0x142232);
        Box(x-2.56f,4.56f,.66f,.81f,.19f,.049f,accent,.71f);
        Box(x-.05f,4.56f,.66f,2.82f,.24f,.051f,accent,.68f);
        for(int i=0;i<5;i++){
            float y=3.83f-i*.51f;
            Box(x-2.58f,y,.64f,.64f,.093f,.08f,edge);
            if(finance){
                float h=.49f+(i%2)*.49f+.36f*i;
                Box(x-1+i*.89f,1.61f+h*.5f,.64f,.52f,h,.07f,accent,.59f+i*.019f);
            }else{
                Box(x-.19f,y,.63f,2.46f,.155f,.06f,pale,.61f);
                Box(x+2.32f,y,.64f,1.02f,.23f,.07f,i==0?orange:accent,.67f);
            }
        }
        Box(x,.17f,-1.47f,4.78f,.21f,1.58f,black,.2f,.05f);
        for(int i=0;i<13;i++)for(int j=0;j<4;j++)
            Box(x-2.08f+.34f*i,.31f,-1.98f+.34f*j,.294f,.12f,.293f,j==3&&i==0?orange:edge,.2f,.03f);
        Box(x+3.33f,.21f,-1.48f,.73f,.36f,1.19f,steel,.28f,.16f);
    }
    void Rack(int sign){
        float x=sign*21.83f;
        for(int a=-1;a<=1;a+=2)for(int b=-1;b<=1;b+=2)
            Box(x+1.79f*a,-.35f,-22+6.6f*b,.37f,16.43f,.43f,steel);
        for(int i=0;i<5;i++){
            float y=-8.05f+i*3.79f;
            Box(x,y,-22,4.04f,.4f,13.72f,0xb75423,.18f,.064f);
            for(int j=0;j<4;j++){
                float z=-26.9f+j*3.29f,h=2.14f+((i+j)%3)*.51f;
                bool carton=(i+j)%3!=0;
                Box(x,y+.21f+h/2,z,3.67f,h,3.064f,carton?0xb48c63:steel,.15f,.06f);
                Box(x-sign*1.85f,y+.21f+h/2,z,.05f,h,.47f,carton?0xcfaf83:orange);
                Box(x-sign*1.884f,y+1.4f,z+.74f,.06f,.56f,.79f,pale);
                for(int k=0;k<4;k++)Box(x-sign*1.93f,y+1.41f,z+.51f+.13f*k,.035f,.38f,.06f,black);
            }
        }
    }
    void BackWall(){
        Box(0,1.21f,-38.1f,23,19.65f,.97f,black);
        for(int i=0;i<16;i++){
            Box(0,-7.86f+1.11f*i,-37.4f,21.2f,1.035f,.64f,0x47535f,.24f,.085f);
            if(i==10)for(int k=-2;k<=2;k++)
                Box(4*k,3.25f,-37,3.32f,.71f,.19f,0xffbc75,.66f);
        }
        for(int i=-1;i<=1;i+=2){
            Box(11.25f*i,1,-37.31f,.64f,19,.78f,edge);
            Box(11.25f*i,-5,-36.8f,.62f,6,.35f,orange);
            Box(17*i,2.7f,-38.24f,7.82f,11.18f,.47f,black);
            Box(17*i,2.7f,-37.89f,7.39f,10.7f,.27f,i>0?0x26485b:0x92401d);
            for(int j=-2;j<=2;j++){
                Box(i*17+j*.48f,3.6f+j*.97f,-37.7f,1.48f,.94f,.13f,pale);
                Box(i*17-j*.48f,3.6f+j*.97f,-37.61f,1.48f,.94f,.14f,orange);
            }
            Box(i*17,-.23f,-37.62f,4.39f,.21f,.15f,pale);
        }
    }
}
