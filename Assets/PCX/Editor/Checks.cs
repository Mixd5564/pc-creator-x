using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class Checks
{
    static void Check(bool condition,string message){
        if(!condition)throw new Exception("TEST FAILED: "+message);
    }
    static void Boot(Workshop w){
        var os=w.os;
        Check(os.Power(w)&&os.page==OSPage.Post,"POST "+w.PostFault());
        Check(os.Bios()&&os.page==OSPage.Bios,"BIOS");
        Check(os.Boot(),"boot");
        if(!os.installed){
            Check(os.page==OSPage.NoBoot&&!os.Start(OSOperation.Install),"no boot without USB");
            os.usb=true;
            Check(os.Start(OSOperation.Install)&&!os.Advance(w,1)&&!w.CanDeliver,"OS install pending");
            Check(os.Advance(w,2.1f)&&os.installed&&!os.usbFirst,"OS install");
        }
        Check(os.page==OSPage.Desktop,"desktop");
    }
    static void WorkInOS(Workshop w){
        Boot(w);
        var os=w.os;
        if(w.job==2){
            Check(os.Open(OSPage.Setup)&&!w.Fit(),"setup only");
            for(int i=0;i<3;i++){
                Check(!w.CanDeliver&&os.Start(OSOperation.Program,i),"program "+i);
                Check(os.Advance(w,1.3f)&&os.Has(i)&&!os.Start(OSOperation.Program,i),"installed "+i);
            }
        }
        if(w.job==3){
            Check(os.Open(OSPage.Shield)&&!os.CleanThreats()&&!w.Fit(),"scan required");
            Check(os.Start(OSOperation.Scan)&&os.Advance(w,2)&&os.infected&&!w.CanDeliver,"infected");
            Check(os.CleanThreats()&&os.Clean,"antivirus");
        }
        if(w.targetScore>0){
            Check(!w.CanDeliver&&os.Open(OSPage.Bench),"gaming requires score");
            Check(os.Start(OSOperation.Benchmark)&&os.Advance(w,3)&&w.PassedBench,"benchmark");
        }
        Check(w.CanDeliver,"order requirements "+w.job);
    }
    static void VirtualRules(){
        var w=new Workshop{day=2,balance=5000,difficulty=AssemblyDifficulty.Arcade};
        w.StartJob(0);
        string[] faults={"NO MB","NO CPU","NO RAM","NO RAM","NO SSD","CPU FAN","NO VIDEO","NO PSU","POWER CABLE"};
        for(int i=0;i<9;i++){
            Check(!w.os.Power(w)&&w.os.fault==faults[i],"POST stage "+i);
            Check(w.Fit(i==3||i==6||i==7),"gaming build "+i);
        }
        w.choice[7]=false;
        Check(!w.os.Power(w)&&w.os.fault=="PSU OVERLOAD","PSU overload");
        w.choice[7]=true;
        bool rejected=false;
        try{w.Complete();}catch(InvalidOperationException){rejected=true;}
        Check(rejected&&!w.CanDeliver,"no delivery before boot");
        w.SetDifficulty(AssemblyDifficulty.Realistic);w.paste=.15f;
        Boot(w);
        var os=w.os;
        Check(os.Open(OSPage.Bench)&&os.Start(OSOperation.Benchmark)&&os.Advance(w,3),"hot run");
        Check(os.overheated&&os.score==0&&!w.CanDeliver,"overheating blocks gaming");
        w.paste=.8f;
        Check(os.Bios(),"enter BIOS again");
        int stock=os.Points(w);
        os.SetXmp(true);
        Check(os.Points(w)>stock,"XMP");
        WorkInOS(w);
        w=JsonUtility.FromJson<Workshop>(JsonUtility.ToJson(w));
        w.RestoreOS();
        Check(w.CanDeliver&&w.os.xmp&&!w.os.Powered,"persistent disk");
        var copy=JsonUtility.FromJson<Workshop>(JsonUtility.ToJson(w));
        copy.Undo();
        Check(!copy.CanDeliver&&!copy.os.postPassed&&copy.os.score==0,"invalidate hardware test");
        w.Complete();
        w.StartJob(4);
        w.SetDifficulty(AssemblyDifficulty.Arcade);
        Check(w.Fit(true)&&w.os.installed&&w.targetScore>0,"gaming replacement");
        WorkInOS(w);w.Complete();
        var legacy=JsonUtility.FromJson<Workshop>("{\"job\":2,\"step\":2}");
        legacy.RestoreOS();
        Check(legacy.os.installed&&legacy.os.RequiredCount==2&&!legacy.CanDeliver,"legacy software");
        Debug.Log("PASS POST errors, BIOS, USB, reboot, XMP, thermal shutdown, gaming and legacy disk");
    }
    static void AssemblyRules(){
        void Gesture(Workshop w){
            int index=0;
            if(w.Screwing){
                while((w.screwMask&(1<<index))!=0)index++;
                if(index>0)Check(!w.Interact(index-1),"duplicate screw");
            }
            if(w.Wiring){
                index=w.wire*2+(w.portSelected?1:0);
                Check(!w.Interact(index^1),"wrong port");
            }
            Check(w.Interact(index),"gesture "+w.action);
        }
        void Assemble(Workshop w,float paste){
            int guard=75;
            while(!w.Ready){
                Check(--guard>0,"assembly loop");
                if(w.action==AssemblyAction.Select){
                    if(w.job==0&&w.Part==1)Check(!w.Fit(true),"incompatible installation");
                    Check(w.Fit(),"fit "+w.Part);
                }else if(w.action==AssemblyAction.Paste)Check(w.FinishPaste(paste),"paste");
                else Gesture(w);
            }
        }
        foreach(AssemblyDifficulty mode in Enum.GetValues(typeof(AssemblyDifficulty))){
            foreach(int job in new[]{0,4}){
                var w=new Workshop{difficulty=mode};
                w.StartJob(job);
                if(w.Real){
                    Check(!w.Fit()&&w.Interact(2),"locked glass");
                    w=JsonUtility.FromJson<Workshop>(JsonUtility.ToJson(w));
                    Check(w.screwMask==4&&!w.Interact(2),"saved screw");
                }
                Assemble(w,.32f);
                Check(w.Hot==(w.Real&&job==0),"underpaste");
                int guard=75;
                while(w.step>0){
                    Check(--guard>0,"disassembly loop");
                    if(w.CanUndo)w.Undo();else Gesture(w);
                }
                Check(w.spent==0&&w.balance==1300,"complete refund");
                Assemble(w,.99f);
                Check(w.Hot==(w.Real&&job==0),"overpaste");
                WorkInOS(w);
                Check(w.Complete()==(job==0?337:215),"unchanged fee "+mode);
            }
        }
        Debug.Log("PASS assembly and GPU replacement, reverse steps, refunds, paste and equal pay");
    }
    static void YearRules(){
        string key="PCX.year.test."+Guid.NewGuid();
        try{
            var progress=new CareerProgress(key);
            var w=progress.Start(2008,AssemblyDifficulty.Standard);
            Check(!progress.Unlocked(2009)&&progress.MaxUnlockedYear==2008,"initial lock");
            bool blocked=false;
            try{progress.Start(2009,AssemblyDifficulty.Standard);}catch(ArgumentOutOfRangeException){blocked=true;}
            Check(blocked,"locked start");
            for(int i=1;i<=36;i++){
                w.StartJob(2);
                WorkInOS(w);
                w.Complete();progress.Record(w);
                Check(w.CurrentYear==(i<36?2008:2009),"month "+i);
                if(i==35)Check(w.Calendar=="Дек 2008","December");
            }
            progress.Save();
            progress=new CareerProgress(key);
            Check(w.Calendar=="Янв 2009"&&progress.Start(2009,AssemblyDifficulty.Arcade).day==1,"saved unlock");
            progress.Record(progress.Start(2008,AssemblyDifficulty.Arcade));
            Check(progress.MaxUnlockedYear==2009,"persistent progress");
            w.day=85;progress.Record(w);
            for(int year=2008;year<=2015;year++)Check(progress.Start(year,AssemblyDifficulty.Realistic).CurrentYear==year,"unlocked start");
            Check(!progress.Unlocked(2016)&&!progress.Unlocked(2007),"range");
        }finally{PlayerPrefs.DeleteKey(key);}
        Debug.Log("PASS calendar, unlock persistence and year range");
    }
    static void Catalog(){
        var ids=new System.Collections.Generic.HashSet<string>();
        var icons=new System.Collections.Generic.HashSet<string>();
        for(int slot=0;slot<9;slot++){
            foreach(bool pro in new[]{false,true}){
                if(pro&&!PartCatalog.HasPro(slot))continue;
                var part=PartCatalog.Get(slot,pro);
                Check(ids.Add(part.id)&&part.tier==(pro?"Pro":"Base"),"catalog "+part.id);
                Check(Resources.Load<GameObject>("Models/PC/"+part.modelKey),"model "+part.id);
                Check(part.Icon&&part.Icon.width==128&&part.Icon.height==128,"icon "+part.id);
            }
        }
        foreach(var model in Resources.LoadAll<GameObject>("Models/PC")){
            var path="Assets/PCX/Resources/Icons/"+model.name+".png";
            var png=new Texture2D(2,2);
            Check(png.LoadImage(System.IO.File.ReadAllBytes(path))&&png.width==128&&png.height==128,path);
            int visible=0,clear=0;
            foreach(var pixel in png.GetPixels32()){
                if(pixel.a>200)visible++;
                if(pixel.a==0)clear++;
            }
            UnityEngine.Object.DestroyImmediate(png);
            Check(visible>60&&clear>100,"alpha "+model.name);
            icons.Add(model.name);
        }
        Debug.Log($"PASS parts.json, {ids.Count} components and {icons.Count} transparent icons");
    }
    static void DustRules(){
        foreach(AssemblyDifficulty mode in Enum.GetValues(typeof(AssemblyDifficulty))){
            var w=new Workshop{difficulty=mode};
            w.StartJob(1);
            Check(!w.Fit()&&!w.CanDeliver&&w.dust.Length==10,"dust initial");
            if(w.Manual){
                Check(!w.Blow(0,1)&&w.GlassOn,"glass blocks air");
                if(w.Real)for(int i=0;i<4;i++)Check(w.Interact(i)&&!w.Blow(0,1),"remove fasteners");
                Check(w.Interact()&&!w.GlassOn,"open panel");
            }
            for(int i=0;i<9;i++)Check(w.Blow(i,1),"dust zone "+i);
            Check(w.Blow(9,.35f)&&!w.CanDeliver,"below 95%");
            w=JsonUtility.FromJson<Workshop>(JsonUtility.ToJson(w));
            Check(w.Blow(9,.01f)&&Mathf.Abs(w.DustProgress-.95f)<.0001f,"saved threshold");
            if(w.Real){
                Check(!w.CanDeliver&&w.Interact()&&!w.CanDeliver&&w.GlassOn,"close glass");
                for(int i=0;i<4;i++)Check(!w.CanDeliver&&w.Interact(i),"secure panel");
            }
            Check(w.CanDeliver&&w.Complete()==125,"dust payout "+mode);
        }
        Debug.Log("PASS dust, glass, 95% threshold, save and delivery in all modes");
    }
    static void SoundRules(){
        Check(SoundFX.Names.Length==9,"effect count");
        foreach(string name in SoundFX.Names){
            var clip=Resources.Load<AudioClip>("Audio/"+name);
            Check(clip&&clip.frequency==22050&&clip.channels==1&&clip.samples>1000,name);
        }
        var host=new GameObject("Audio test");
        try{
            var fx=new SoundFX(host);
            foreach(bool muted in new[]{true,false}){
                fx.Mute(muted);
                if(muted){fx.Play("screw");fx.Loops(true,true);}
                foreach(var source in host.GetComponents<AudioSource>())
                    Check(source.mute==muted&&!source.isPlaying,"mute and stop loops");
            }
        }finally{UnityEngine.Object.DestroyImmediate(host);}
        Debug.Log("PASS 9 mono WAV clips and mute");
    }
    static void WinOSRules(){
        foreach(var (year,version) in new[]{(2008,7),(2011,7),(2012,8),(2013,8),(2014,8),(2015,10),(2018,10),(2020,10),(2021,11),(2024,11),(2026,11)}){
            var w=new Workshop{day=(year-2008)*Workshop.DaysPerYear+1};
            Check(PCGame.WinVersion(w.CurrentYear)==version,"WinOS era "+year);
            string key="Textures/OS/win"+version;
            var map=Resources.Load<Texture2D>(key);
            Check(map&&map.width==512&&map.height==288,key);
            var importer=(TextureImporter)AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(map));
            var android=importer.GetPlatformTextureSettings("Android");
            Check(android.overridden&&android.format==TextureImporterFormat.ETC2_RGB4,"ETC2 "+key);
            w.StartJob(2);Boot(w);
            foreach(var app in new[]{OSPage.Properties,OSPage.Setup,OSPage.Shield,OSPage.Bench,OSPage.Trash}){
                Check(w.os.Open(app)&&w.os.page==app,"open "+app);
                Check(w.os.Open(OSPage.Desktop)&&w.os.page==OSPage.Desktop,"close "+app);
            }
        }
        Debug.Log("PASS WinOS boundaries, Android wallpapers and desktop windows");
    }
    static void FinalPolish(){
        var w=new Workshop();
        Check(Garage.Goal(w)==0,"orders goal");
        w.StartJob(1);
        Check(Garage.Goal(w)==1,"bench goal");
        w.Cancel();
        Check(Garage.Goal(w)==0,"cancel goal");
        w.StartJob(2);
        foreach(RGBMode mode in Enum.GetValues(typeof(RGBMode))){
            Check(w.os.rgbMode==mode,"RGB cycle "+mode);
            var saved=JsonUtility.FromJson<Workshop>(JsonUtility.ToJson(w));
            saved.RestoreOS();
            Check(saved.os.rgbMode==mode,"RGB save "+mode);
            Color c=VirtualOS.LightColor(mode,0);
            Check((c==Color.black)==(mode==RGBMode.Off),"RGB off");
            Check((VirtualOS.LightColor(mode,1)!=c)==(mode==RGBMode.Rainbow),"RGB animation");
            w.os.CycleRGB();
        }
        Check(w.os.rgbMode==RGBMode.Cyan,"cycle wrap");
        string key="pcx.haptic.test."+Guid.NewGuid();
        try{
            var device=new Haptics();device.Load(key);
            Check(device.Enabled,"vibration default");
            foreach(bool state in new[]{false,true}){
                device.Enabled=state;device.Save(key);
                var loaded=new Haptics();loaded.Load(key);
                Check(loaded.Enabled==state,"vibration saved");
                loaded.Pulse(15);loaded.Pulse(25,true);
            }
        }finally{PlayerPrefs.DeleteKey(key);}
        Debug.Log("PASS RGB cycle, persistence, vibration and garage goals");
    }
    public static void Rules(){
        FinalPolish();
        Check(PlayerSettings.bundleVersion=="0.4.0"&&PlayerSettings.Android.bundleVersionCode==4,"version");
        var shift=new Workshop();
        Check(shift.WorkTime=="09:00","shift start");
        shift.done=2;
        Check(shift.WorkTime=="15:00","shift afternoon");
        WinOSRules();
        var dustShader=Resources.Load<Shader>("DustSurface");
        Check(dustShader&&!ShaderUtil.ShaderHasError(dustShader),"dust shader");
        DustRules();
        SoundRules();
        PCModels.ValidateRoom();
        Catalog();
        VirtualRules();
        AssemblyRules();
        YearRules();
        var w=new Workshop();
        for(int i=0;i<5;i++){
            int old=w.balance;
            w.StartJob(i);
            if(i==0){
                Check(w.Fit(),"board");
                Check(!w.Fit(true),"socket");
                w.Undo();Check(w.balance==old,"refund");
            }
            if(i==1)for(int d=0;d<Workshop.Zones;d++)Check(w.Blow(d,1),"clean");
            while(!w.Service&&!w.Ready)Check(w.Fit(w.Premium&&w.Hardware),"stage "+i);
            if(i!=1)WorkInOS(w);
            Check(!w.Fit(),"overfill");
            w=JsonUtility.FromJson<Workshop>(JsonUtility.ToJson(w));
            int expected=w.Fee(i)-w.spent-w.Upkeep;
            Check(w.Complete()==expected&&w.balance==old+expected,"payment "+i);
        }
        Check(w.done==5&&w.day==2,"day");
        int cash=w.balance;
        w.StartJob(0);w.Fit(true);w.Cancel();
        Check(w.balance==cash,"cancellation");
        Check(w.Invest()&&w.Hire()&&!w.Hire(),"business");
        Check(w.Credit()&&w.debt==1000&&w.Credit()&&w.debt==0,"bank");
        var s=new Workshop{sandbox=true,balance=0};
        s.StartJob(0);
        for(int i=0;i<7;i++)Check(s.Fit(true),"free");
        Check(!s.Fit(false)&&s.Fit(true)&&s.Fit()&&s.Ready&&s.balance==0,"power");
        Debug.Log("PASS rules: 5 jobs, save roundtrip, refund, service costs, hiring, credit, socket, power, sandbox");
    }
    public static void Preview(){
        Rules();
        PCModels.Validate();
        EditorSceneManager.OpenScene("Assets/Scenes/Workshop.unity");
        QualitySettings.SetQualityLevel(0,true);
        var profile=(UnityEngine.Rendering.Universal.UniversalRenderPipelineAsset)QualitySettings.renderPipeline;
        Check(profile.useSRPBatcher&&profile.supportsSoftShadows&&!profile.supportsAdditionalLightShadows,"mobile URP");
        var probes=UnityEngine.Object.FindObjectsByType<ReflectionProbe>();
        Check(probes.Length==1&&probes[0].customBakedTexture&&probes[0].customBakedTexture.width==128,"reflection");
        Check(RenderSettings.sun&&RenderSettings.sun.shadows==LightShadows.Soft,"main shadows");
        SessionState.SetBool("PCX.capture",true);
        EditorApplication.update+=Capture;
        EditorApplication.EnterPlaymode();
    }
    [InitializeOnLoadMethod]
    static void OnLoad(){
        if(!SessionState.GetBool("PCX.capture",false))return;
        EditorApplication.update+=Capture;
    }
    static void CheckScreen(string screen,RectTransform host){
        if(screen.StartsWith("Preset")){
            var profile=(UnityEngine.Rendering.Universal.UniversalRenderPipelineAsset)QualitySettings.renderPipeline;
            int id=screen[6]-'0';
            Check(profile.useSRPBatcher&&Mathf.Approximately(profile.renderScale,new[]{.75f,.9f,1f}[id]),screen);
        }
        if(screen=="ReceiptV4"){
            var labels=new System.Collections.Generic.HashSet<string>();
            foreach(var t in host.GetComponentsInChildren<UnityEngine.UI.Text>())labels.Add(t.text);
            foreach(string label in new[]{"Продолжить","Чистая прибыль","Итоговый баланс","+$337","$1637"})
                Check(labels.Contains(label),"receipt "+label);
        }
        if(screen!="WorkbenchV4"&&screen!="CardsWide")return;
        var shelf=host.GetComponentInChildren<UnityEngine.UI.ScrollRect>();
        Check(shelf&&shelf.content.childCount==2,"two options "+screen);
        var a=(RectTransform)shelf.content.GetChild(0);
        var b=(RectTransform)shelf.content.GetChild(1);
        Check(a.anchoredPosition.y==b.anchoredPosition.y&&a.anchoredPosition.x+a.rect.width<=b.anchoredPosition.x&&
            b.anchoredPosition.x+b.rect.width<=shelf.viewport.rect.width,"horizontal cards "+screen);
        foreach(string preset in new[]{"Спереди","Сзади","Крупно"})Check(host.Find(preset),"camera button "+preset);
    }
    static void Capture(){
        if(!EditorApplication.isPlaying||Time.frameCount<14||!UnityEngine.Object.FindAnyObjectByType<PCGame>())return;
        EditorApplication.update-=Capture;
        SessionState.SetBool("PCX.capture",false);
        try{
            UnityEngine.Object.FindAnyObjectByType<PCGame>().Preview(CheckScreen);
            Debug.Log("PASS UI and rendering, graphics presets, camera views, receipt and responsive shelf");
            EditorApplication.Exit(0);
        }catch(Exception e){Debug.LogException(e);EditorApplication.Exit(1);}
    }
}
