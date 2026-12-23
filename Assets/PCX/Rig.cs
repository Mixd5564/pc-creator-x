using System.Collections.Generic;
using UnityEngine;
using V = UnityEngine.Vector3;

internal sealed class Rig
{
    const int black=0x0d1118, iron=0x252e3a, edge=0x546173, bolt=0x929eab, cyan=0x50eaff;
    readonly Transform root=new GameObject("PC • Orion").transform;
    readonly Transform[] parts=new Transform[9],dust=new Transform[3];
    readonly List<Transform> fans=new List<Transform>();
    readonly Material material=new Material(Resources.Load<Shader>("Workshop"));
    readonly Material roomMaterial=new Material(Resources.Load<Shader>("Workshop"));
    readonly Transform backdrop;
    readonly Garage garage;
    float power=1;
    public static readonly V[] Slots={
        new V(-.92f,2.4f,.55f),new V(-.64f,2.88f,.28f),new V(-.64f,2.88f,.19f),
        new V(.22f,2.9f,.2f),new V(-.62f,2.05f,.24f),new V(-.64f,2.88f,-.23f),
        new V(-.2f,1.63f,-.46f),new V(-1,.58f,-.65f),new V(.83f,1.6f,-.73f)
    };
    public static readonly V[] Dirt={new V(-1.5f,3.54f,-.35f),new V(.35f,1.67f,-.78f),new V(1.48f,3.1f,-.43f)};
    public V Target(int index,bool clean) => root.TransformPoint(clean?Dirt[index]:Slots[index]);
    readonly Camera cam;
    public float angle=33, zoom=1;
    public bool running;
    public Rig(Camera camera){
        cam=camera;
        cam.fieldOfView=29;
        cam.nearClipPlane=.1f;
        cam.farClipPlane=90;
        backdrop=BuildRoom();
        var interior=new Material(roomMaterial);
        interior.SetFloat("_Interior",1);
        garage=new Garage(interior);
        var g=new Metal();
        g.Box(0,2.32f,.92f,4.14f,4.24f,.16f,iron,.32f,.04f);
        g.Box(0,2.32f,.76f,3.86f,4,.2f,black);
        for(int i=-1;i<=1;i+=2){
            g.Box(0,2.32f+2.10f*i,0,4.24f,.16f,2.12f,iron,.34f,.038f);
            g.Box(i*2.03f,2.32f,0,.14f,4.26f,2.02f,black,.23f,.025f);
            for(int j=-1;j<=1;j+=2){
                g.Box(i*1.7f,.092f,j*.77f,.53f,.184f,.39f,black,.16f,.044f);
                g.Box(i*2.025f,2.32f,j*.99f,.17f,4.25f,.155f,iron,.29f,.025f);
                g.Box(0,2.32f+2.09f*j,-1.06f,4.21f,.17f,.065f,iron,.36f,.023f);
                Screw(g,new V(i*2.02f,2.32f+2.09f*j,-1.11f),.044f);
            }
        }
        for(int j=0;j<35;j++)g.Box(-1.86f+.092f*j,4.505f,.08f,.049f,.014f,1.54f,black,.08f);
        g.Box(1.68f,4.52f,-.62f,.22f,.01f,.22f,cyan,.85f);
        for(int j=0;j<3;j++)g.Box(1.68f,4.51f,.35f*j-.2f,.09f,.016f,.19f,black);
        g.Box(0,.71f,.64f,3.95f,.77f,.11f,iron);
        g.Box(0,1.03f,0,3.96f,.07f,1.96f,iron,.25f,.03f);
        for(int j=0;j<8;j++)g.Box(-1.935f,1.28f+.153f*j,0,.05f,.074f,1.68f,edge);
        g.Box(1.56f,.685f,-.85f,.81f,.71f,.19f,iron,.27f,.04f);
        for(int i=0;i<8;i++)g.Box(1.27f+.078f*i,.7f,-.949f,.036f,.38f,.017f,black);
        var body=g.Bake("Chassis",root,material);
        for(int j=0;j<3;j++)Fan(body,new V(2.125f,1.03f+1.29f*j,0),.591f,true);
        Fan(body,new V(-1.46f,3.55f,-.025f),.461f);
        var rand=new System.Random(743);
        g=new Metal();
        g.Box(-.57f,2.61f,.54f,2.69f,2.93f,.1f,0x1b2530,.11f);
        for(int i=0;i<75;i++){
            float x=(float)rand.NextDouble()*2.49f-1.82f,y=(float)rand.NextDouble()*2.62f+1.26f;
            g.Box(x,y,.481f,.01f,.26f,.012f,0x435063,.1f);
            g.Box(x,y+.13f,.479f,.11f,.012f,.012f,0x435063,.1f);
            g.Box(x,y,.45f,.06f,.028f,.04f,i%4==0?bolt:black);
        }
        for(int i=0;i<4;i++){
            g.Box(.02f+i*.155f,2.96f,.411f,.112f,1.54f,.128f,black);
            g.Box(.02f+i*.155f,2.96f,.337f,.026f,1.39f,.045f,edge);
            g.Box(-.95f,1.28f+i*.15f,.407f,1.55f,.084f,.12f,i==3?bolt:black);
        }
        for(int i=0;i<14;i++)g.Box(-1.71f+i*.079f,3.86f,.278f,.044f,.273f,.3f,edge,.31f);
        g.Box(-.64f,2.88f,.398f,.81f,.81f,.18f,bolt,.3f,.03f);
        g.Box(-.64f,2.88f,.302f,.705f,.705f,.025f,0x95784f);
        for(int j=0;j<9;j++)g.Ring(new V(-1.28f,2.35f+j*.124f,.31f),.05f,0,.25f,bolt,.27f,12);
        for(int i=0;i<6;i++)Screw(g,new V(i%2==0?-1.812f:.68f,1.27f+.66f*(i-i%2),.465f),.039f);
        Part(0,g);
        g=new Metal();
        g.Box(-.64f,2.88f,.261f,.656f,.656f,.067f,0x1b7369);
        g.Box(-.64f,2.88f,.2f,.563f,.56f,.061f,0xc0c7ce,.43f,.023f);
        Part(1,g);
        g=new Metal();
        g.Ring(Slots[2]-V.forward*.043f,.104f,0,.046f,0xadb4c1);
        Part(2,g);
        g=new Metal();
        for(int i=0;i<2;i++){
            float x=.172f+.31f*i;
            g.Box(x,2.96f,.095f,.133f,1.48f,.55f,iron,.33f,.033f);
            g.Box(x,2.96f,-.192f,.094f,1.41f,.045f,cyan,.89f,.019f);
            for(int j=0;j<7;j++)g.Box(x,2.39f+.19f*j,-.22f,.119f,.024f,.02f,iron);
        }
        Part(3,g);
        g=new Metal();
        g.Box(-.62f,2.05f,.35f,1.23f,.235f,.14f,iron,.28f,.022f);
        for(int j=0;j<16;j++)g.Box(-1.14f+j*.06f,2.05f,.267f,.029f,.19f,.04f,edge);
        Screw(g,new V(-.073f,2.05f,.26f),.046f);
        Part(4,g);
        g=new Metal();
        for(int j=0;j<24;j++)g.Box(-1.13f+.042f*j,2.88f,-.024f,.021f,1,.43f,bolt,.4f);
        Part(5,g);
        Fan(parts[5],Slots[5]-V.forward*.17f,.51f);
        g=new Metal();
        g.Box(-.24f,1.64f,-.114f,3.26f,.48f,1.27f,black,.3f,.06f);
        g.Box(-.24f,1.89f,-.112f,3.19f,.042f,1.26f,edge,.37f,.018f);
        for(int i=0;i<15;i++)g.Box(.49f+i*.052f,1.914f,-.14f,.029f,.008f,.72f,black);
        for(int i=0;i<2;i++)g.Box(-.51f,1.914f,-.16f+.15f*i,1.44f,.008f,.054f,iron);
        for(int i=0;i<48;i++)g.Box(-1.76f+.062f*i,1.675f,-.751f,.026f,.228f,.056f,bolt,.41f);
        g.Box(-.215f,1.611f,-.785f,3.29f,.242f,.08f,iron,.35f,.036f);
        g.Box(-.49f,1.748f,-.824f,2.55f,.029f,.023f,cyan,.88f);
        for(int j=0;j<5;j++)g.Box(.94f+.072f*j,1.6f,-.829f,.032f,.13f,.014f,cyan,.75f);
        Part(6,g);
        Label(parts[6],"GEFORCE   RTX",new V(-1.67f,1.622f,-.836f),.102f);
        g=new Metal();
        g.Box(-.37f,.659f,-.03f,3.01f,.696f,1.794f,iron,.19f,.033f);
        g.Box(-1.022f,.65f,-.935f,1.497f,.493f,.037f,black);
        for(int j=0;j<17;j++)g.Box(-.12f+.068f*j,.64f,-.94f,.027f,.456f,.013f,black);
        Part(7,g);
        Label(parts[7],"PX   /   POWER",new V(-1.618f,.66f,-.961f),.132f);
        g=new Metal();
        for(int i=0;i<7;i++){
            float k=i*.042f;
            g.Wire(new V(.67f+k,1.76f,-.77f),new V(.58f+k,1.27f,-1.18f),new V(.99f+k,1.2f,-1.18f),new V(.95f+k,1,-.38f),.021f,i%3==0?edge:black);
            g.Wire(new V(.675f,2.83f+k,.4f),new V(.675f,2.83f+k,-.36f),new V(1.39f,2.83f+k,-.47f),new V(1.39f,2.83f+k,.68f),.021f,i%3==0?edge:black);
        }
        Part(8,g);
        for(int i=0;i<3;i++){
            g=new Metal();
            for(int j=0;j<130;j++){
                var d=Metal.Rad((float)rand.NextDouble()*6.28f)*(float)rand.NextDouble()*.38f;
                g.Ring(Dirt[i]+d-V.forward*(float)rand.NextDouble()*.09f,.012f+.051f*(float)rand.NextDouble(),0,.01f,j%2==0?0xaf9571:0x857359,.08f,6);
            }
            dust[i]=g.Bake("Dust",root,material);
        }
    }
    void Label(Transform parent,string text,V p,float size){
        var t=new GameObject("Badge",typeof(TextMesh)).GetComponent<TextMesh>();
        t.transform.SetParent(parent,false);t.transform.localPosition=p;
        t.font=Resources.Load<Font>("Exo900");t.GetComponent<MeshRenderer>().sharedMaterial=t.font.material;
        t.anchor=TextAnchor.MiddleLeft;t.fontSize=64;t.characterSize=size*.15f;t.text=text;
    }
    void Part(int i,Metal g) => parts[i]=g.Bake("Module "+i,root,material);
    void Screw(Metal g,V p,float r){
        g.Ring(p,r,0,.022f,bolt,.42f,12);g.Box(p.x,p.y,p.z-.012f,r*1.3f,.012f,.01f,black);
        g.Box(p.x,p.y,p.z-.012f,.012f,r*1.3f,.01f,black);
    }
    void Fan(Transform parent,V at,float r,bool front=false){
        var g=new Metal();
        g.Box(0,0,.11f,r*2.14f,r*2.14f,.127f,0x101822,.26f,.05f);
        g.Ring(V.zero,r,r*.79f,.132f,black);
        g.Ring(new V(0,0,-.074f),r*.959f,r*.851f,.019f,cyan,.96f,80,true);
        g.Ring(new V(0,0,-.085f),r*.817f,r*.8f,.01f,cyan,.73f,72,true);
        for(int i=0;i<4;i++)Screw(g,new V(i%2==0?r*.91f:-r*.91f,i<2?r*.91f:-r*.91f,.036f),.028f);
        var frame=g.Bake("RGB",parent,material);
        frame.localPosition=at;
        if(front)frame.localRotation=Quaternion.Euler(0,-90,0);
        g=new Metal();g.Blades(.806f*r);
        fans.Add(g.Bake("Rotor",frame,material));
    }
    Transform BuildRoom(){
        var g=new Metal();
        g.Box(0,-.13f,0,55,.26f,28,0x353b43,0);
        g.Box(0,-.067f,0,6.65f,.15f,3.87f,0x1c242c,0);
        for(int i=-1;i<=1;i+=2){
            g.Box(0,.011f,i*1.866f,6.566f,.007f,.014f,edge);
            g.Box(i*3.264f,.011f,0,.014f,.007f,3.74f,edge);
        }
        for(int i=0;i<66;i++)g.Box(-3.23f+.098f*i,.011f,-1.803f,.008f,.009f,i%5==0?.097f:.045f,edge);
        g.Box(0,3.5f,4.6f,55,14,.2f,0x192331,.03f);
        for(int i=-8;i<9;i++){
            g.Box(i*2.41f,3.8f,4.4f,.043f,8,.117f,black);
            g.Box(i*2.41f,5.64f,4.076f,2.39f,2.41f,.81f,0x242c38,.11f,.046f);
            g.Box(i*2.41f,4.68f,3.644f,.91f,.072f,.12f,edge);
        }
        g.Box(2.6f,4.32f,3.904f,5.1f,.047f,.084f,0xa7e3ff,.76f);
        g.Box(0,.13f,4.25f,55,.058f,.06f,0x417cb2,.7f);
        for(int i=-48;i<39;i++) for(int j=0;j<14;j++)
            g.Box(i*.22f,1+j*.21f,4.49f,.048f,.048f,.044f,black,.08f);
        for(int i=-4;i<=4;i+=8){
            for(int j=0;j<4;j++){
                g.Box(i,.23f+j*.411f,2.2f,2.48f,.407f,1.8f,iron,.25f,.035f);
                g.Box(i,.269f+j*.411f,1.267f,2.21f,.06f,.092f,edge);
                g.Box(i-.83f,.128f+j*.411f,1.292f,.42f,.093f,.053f,j==2?0xd1763e:black);
            }
            for(int j=0;j<5;j++){
                float x=i-.77f+j*.3f;
                g.Box(x,3.48f,4.25f,.055f,.84f,.07f,bolt);
                g.Box(x,2.83f,4.25f,.161f,.59f,.16f,j%3==0?0xb54b23:black,.18f,.04f);
            }
        }
        return g.Bake("Workshop",null,roomMaterial);
    }
    public void EnterGarage(bool walk){
        garage.space.gameObject.SetActive(walk);
        backdrop.gameObject.SetActive(!walk);
        root.position=walk?V.up*.056f:V.zero;
        cam.fieldOfView=walk?61:29;
    }
    public void Show(int count,int dirty=0,bool gpuRemoved=false){
        for(int i=0;i<9;i++)parts[i].gameObject.SetActive(i<count);
        if(gpuRemoved){parts[6].gameObject.SetActive(false);parts[8].gameObject.SetActive(false);}
        for(int i=0;i<3;i++)dust[i].gameObject.SetActive(i>=3-dirty);
    }
    public void Tick(float center,bool menu,bool walk=false){
        power=Mathf.MoveTowards(power,running?1:0,Time.deltaTime*3);
        material.SetFloat("_Power",power);
        foreach(var f in fans)if(power>0) f.Rotate(0,0,Time.deltaTime*power*320);
        root.localRotation=Quaternion.Euler(0,walk?26:angle+(menu?Mathf.Sin(Time.time*.31f)*4:0),0);
        if(walk)return;
        float h=(menu?6.48f:6.89f)*Mathf.Max(1,1.76f/cam.aspect)/zoom;
        cam.transform.rotation=Quaternion.Euler(menu?10:7,0,0);
        cam.transform.position=V.up*2.25f-cam.transform.forward*(h*.5f/Mathf.Tan(cam.fieldOfView*Mathf.Deg2Rad*.5f))+V.right*(.5f-center)*h*cam.aspect;
    }
}
