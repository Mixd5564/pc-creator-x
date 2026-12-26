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
    static void ReturnToIntake(Workshop w){
        if(!w.Manual)return;
        Check(!w.CanHandOver&&w.Layout.Take(Item.ClientPC,w)&&w.Layout.Place(w,14,0)&&w.CanHandOver,"manual handover");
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
        ReturnToIntake(w);
    }
    static void VirtualRules(){
        var w=new Workshop{day=2,balance=5000,difficulty=AssemblyDifficulty.Arcade};
        StartAtBench(w,0);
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
        Check(os.Crashed&&os.Advance(w,2.6f),"thermal reboot");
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
        StartAtBench(w,4);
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
                StartAtBench(w,job);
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
                StartAtBench(w,2);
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
            StartAtBench(w,1);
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
            ReturnToIntake(w);
            Check(w.CanDeliver&&w.Complete()==125,"dust payout "+mode);
        }
        Debug.Log("PASS dust, glass, 95% threshold, save and delivery in all modes");
    }
    static void SoundRules(){
        Check(SoundFX.Names.Length==12&&Array.IndexOf(SoundFX.Names,"box_open")>=0&&
            Array.IndexOf(SoundFX.Names,"cable_plug")>=0,"effect list");
        foreach(string name in SoundFX.Names){
            var clip=Resources.Load<AudioClip>("Audio/"+name);
            Check(clip&&clip.frequency==22050&&clip.channels==1&&clip.samples>1000,name);
            if(name=="box_open"||name=="cable_plug")
                Check(Mathf.Abs(clip.length-(name=="box_open"?.25f:.12f))<.01f,name+" duration");
        }
        var host=new GameObject("Audio test");
        try{
            var fx=new SoundFX(host);
            var w=new Workshop();StartAtBench(w,2);Boot(w);
            var fan=Array.Find(host.GetComponents<AudioSource>(),s=>s.clip&&s.clip.name=="fan_hum");
            var radio=Array.Find(host.GetComponents<AudioSource>(),s=>s.clip&&s.clip.name=="garage_radio");
            Check(radio.loop&&radio.clip.length>=12&&radio.clip.length<=16,"radio loop");
            float pitch=fan.pitch,volume=fan.volume;
            w.os.Open(OSPage.Bench);w.os.Start(OSOperation.Benchmark);w.os.Advance(w,2.7f);
            fx.UpdateFan(w,.1f);
            Check(fan.pitch>pitch&&fan.volume>volume&&fan.pitch<1.5f,"fan ramp");
            pitch=fan.pitch;w.os.Advance(w,1);fx.UpdateFan(w,.1f);
            Check(fan.pitch<pitch,"fan cooling");
            foreach(bool muted in new[]{true,false}){
                fx.Mute(muted);
                if(muted){fx.Play("box_open");fx.Play("cable_plug");fx.Loops(true,true,true);}
                foreach(var source in host.GetComponents<AudioSource>())
                    Check(source.mute==muted&&!source.isPlaying,"mute and stop loops");
            }
        }finally{UnityEngine.Object.DestroyImmediate(host);}
        Debug.Log("PASS 12 mono WAV clips and mute");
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
            StartAtBench(w,2);Boot(w);
            foreach(var app in new[]{OSPage.Properties,OSPage.Setup,OSPage.Shield,OSPage.Bench,OSPage.Trash}){
                Check(w.os.Open(app)&&w.os.page==app,"open "+app);
                Check(w.os.Open(OSPage.Desktop)&&w.os.page==OSPage.Desktop,"close "+app);
            }
        }
        Debug.Log("PASS WinOS boundaries, Android wallpapers and desktop windows");
    }
    static void StartAtBench(Workshop w,int job){
        w.StartJob(job);
        var h=w.Layout;
        Check(w.job==job&&h.Take(Item.ClientPC,w)&&h.Place(w,0,0),"place client PC");
        if(w.Manual)for(int i=0;i<4;i++)w.os.TogglePort(i);
        if(job==0){
            if(w.Manual){
                for(int i=0;i<h.boxes.Length;i++)if(h.boxes[i].issued)UnpackOne(w,i);
            }else Check(h.UnpackAll(w),"arcade unboxing");
        }
    }
    static void UnpackOne(Workshop w,int i){
        var h=w.Layout;
        var id=(Item)(8+i);
        Check(h.Take(id,w)&&!h.Unpack(w,id,false)&&h.Unpack(w,id,true)&&!h.Unpack(w,id,true),"single unpack");
    }
    static void DeliveryRules(){
        foreach(AssemblyDifficulty mode in Enum.GetValues(typeof(AssemblyDifficulty))){
            var w=new Workshop{difficulty=mode};
            var h=w.Layout;
            Check(Array.TrueForAll(h.boxes,b=>!b.packed)&&w.Personal.Installed(3).specLine=="2 × 2 ГБ · DDR2","clean intake, DDR2");
            w.StartJob(0);
            Check(Array.FindAll(h.boxes,b=>b.packed).Length==7&&h.Waiting(0)&&!w.Fit(),"issued parts");
            for(int i=0;i<h.boxes.Length;i++)if(h.boxes[i].packed)
                Check(h.Valid((Item)(i+8),h.boxes[i].position,w),"box collision");
            Check(h.Take(Item.ClientPC,w)&&h.Place(w,0,0),"case transfer");
            if(w.Manual){
                Check(!h.UnpackAll(w)&&!w.os.Power(w)&&!w.os.Powered&&w.os.fault=="AC DISCONNECTED","manual AC");
                w.os.TogglePort(0);w.os.Power(w);
                Check(w.os.Powered&&!w.os.Signal&&!w.os.InputReady,"no signal");
                w.os.TogglePort(1);w.os.TogglePort(2);w.os.TogglePort(3);
                UnpackOne(w,0);
            }else Check(h.UnpackAll(w),"quick unpack");
            Check(w.os.Signal&&w.os.InputReady&&w.os.AllConnected&&!h.Waiting(0),"all plugs");
            Check(h.Take(Item.ClientPC,w)&&w.os.unplugged==15&&!w.os.Powered,"disconnect on pickup");
            h.Return();w.Cancel();
            Check(!h.Waiting(-1),"cancel clears issued packages");
        }
        Debug.Log("PASS deliveries, clean intake, DDR2, AC, video and USB for all difficulties");
    }
    static void IndicatorRules(){
        var pc=new Workshop().PersonalComputer();
        var disk=pc.os;
        disk.Disconnect();
        Check(disk.Indicator(false)==PowerLed.Off&&disk.Indicator(true)==PowerLed.Off,"LED no AC");
        disk.TogglePort(0);
        Check(disk.Indicator(false)==PowerLed.Standby&&disk.Indicator(true)==PowerLed.Standby,"LED standby");
        Check(disk.Power(pc)&&disk.Indicator(false)==PowerLed.Green&&disk.Indicator(true)==PowerLed.Standby,"LED no HDMI");
        disk.TogglePort(1);
        Check(disk.Indicator(true)==PowerLed.Green,"LED signal");
        disk.TogglePort(0);
        Check(disk.Indicator(false)==PowerLed.Off&&disk.Indicator(true)==PowerLed.Off,"LED unplug");
        for(int cell=0;cell<9;cell++){
            int bottom=PCGame.OfficeRowY(cell)+PCGame.OfficeStep;
            Check(PCGame.TaskbarTop-bottom>=30,"desktop taskbar gap");
            if(cell%4<3&&cell!=8)Check(bottom<=PCGame.OfficeRowY(cell+1),"shortcut overlap");
        }
        Debug.Log("PASS power and display LEDs, desktop grid");
    }
    static void ReleaseRules(){
        IndicatorRules();
        var points=new Vector3[15];
        var layout=new Hands();
        for(int desk=0;desk<2;desk++){
            var monitor=layout.At((Item)(2+desk));
            var bezel=CableRoute.Screen(monitor,(Item)(2+desk));
            var pc=desk==0?layout.At(Item.PersonalPC).Position:new Vector3(0,.06f,0);
            foreach(float angle in new[]{0,13,-67,44}){
                var rot=Quaternion.Euler(0,angle,0);
                for(int port=0;port<4;port++){
                    var id=(Item)(port*2+desk);
                    var end=port==0?new Placement(Garage.Stations[desk].x,0):layout.At(id);
                    CableRoute.Trace(points,port,pc+rot*CableRoute.Ports[port],rot*Vector3.right,end,id);
                    CableRoute.ClearScreen(points,bezel);
                    for(int i=1;i<points.Length;i++){
                        var d=points[i]-points[i-1];
                        Check(!bezel.IntersectRay(new Ray(points[i-1],d),out float hit)||hit>d.magnitude,
                            $"cable across display {desk} {angle} {port} {i}");
                        if(port==0&&points[i].y<0)Check(points[i].z>CableRoute.Edge,"AC through desk");
                        if(port>=2&&i>=5)Check(points[i].y<.3f,"USB too high");
                    }
                    if(port==0)Check(points[14].y<0&&points[14].z>CableRoute.Edge,"AC socket");
                    if(port==1)Check(points[14].z>monitor.z,"video behind monitor");
                }
            }
        }
        foreach(int turn in new[]{0,1,2,3}){
            var display=new Placement(turn%2==0?-3.96f:-2.98f,.48f,turn);
            var screen=CableRoute.Screen(display,Item.TestDisplay);
            CableRoute.Trace(points,3,CableRoute.Ports[3],Vector3.right,layout.At(Item.TestMouse),Item.TestMouse);
            CableRoute.ClearScreen(points,screen);
            for(int j=1;j<points.Length;j++){
                var d=points[j]-points[j-1];
                Check(!screen.IntersectRay(new Ray(points[j-1],d),out float hit)||hit>d.magnitude,"relocated monitor");
            }
        }
        foreach(AssemblyDifficulty mode in Enum.GetValues(typeof(AssemblyDifficulty))){
            var w=new Workshop{difficulty=mode};
            StartAtBench(w,6);
            Boot(w);
            var os=w.os;
            Check(w.Fee(6)>=145&&w.Fee(6)<=190&&os.JunkMB>0&&os.Open(OSPage.Trash)&&!os.VerifyCleanup(),"cleanup before");
            Check(os.EmptyTrash()&&!w.CanDeliver&&os.VerifyCleanup()&&w.CanDeliver,"cleanup verified");
            Check(w.NeedsIntake==w.Manual,"intake highlight");
            ReturnToIntake(w);
            Check(!w.NeedsIntake,"clear intake highlight");
            w=JsonUtility.FromJson<Workshop>(JsonUtility.ToJson(w));
            Check(w.CanHandOver&&w.Complete()==155,"cleanup handover");
            int initial=w.balance;
            Check(w.BuyCase()&&!w.BuyCase()&&!w.CanList&&w.OnIntake,"empty retail case");
            for(int i=0;i<9;i++){
                Check(w.Personal.Buy(w,i,false),"retail purchase "+i);
                UnpackOne(w,0);
            }
            Check(w.Layout.Take(Item.ClientPC,w)&&w.Layout.Place(w,0,0),"retail on bench");
            if(w.Manual)for(int i=0;i<4;i++)w.os.TogglePort(i);
            int after=w.balance;
            for(int guard=0;!w.Ready&&guard<80;guard++){
                int index=0;
                if(w.Screwing)while((w.screwMask&(1<<index))!=0)index++;
                if(w.Wiring)index=w.wire*2+(w.portSelected?1:0);
                Check(w.action==AssemblyAction.Select?w.Fit():w.action==AssemblyAction.Paste?w.FinishPaste(.76f):w.Interact(index),"retail assembly "+w.action);
            }
            Check(w.Ready&&!w.CanList&&w.balance==after&&w.spent==initial-after&&Array.TrueForAll(w.Personal.stock,n=>n==0),"no double charge");
            Boot(w);
            Check(!w.CanList&&w.os.Open(OSPage.Bench)&&w.os.Start(OSOperation.Benchmark)&&w.os.Advance(w,3.1f)&&!w.CanDeliver,"retail benchmark");
            if(w.Manual)Check(!w.CanList&&w.Layout.Take(Item.ClientPC,w)&&w.Layout.Place(w,14,0),"retail intake");
            w=JsonUtility.FromJson<Workshop>(JsonUtility.ToJson(w));
            int quote=w.Offer(2);
            Check(w.CanList&&w.Offer(0)>w.spent&&w.Offer(0)<w.Offer(1)&&w.Offer(1)<quote,"three offers");
            Check(w.Sell(2)&&!w.Sell(2)&&w.job<0&&!w.OnIntake&&w.balance==after+quote&&w.balance>initial,"sale once");
        }
        var cancel=new Workshop();
        Check(cancel.BuyCase()&&cancel.Layout.Take(Item.ClientPC,cancel)&&cancel.Layout.Place(cancel,0,0)&&!cancel.Fit()&&cancel.Personal.Buy(cancel,0,false),"stock required");
        UnpackOne(cancel,0);
        Check(cancel.Fit(),"consume stock");
        cancel.Undo();
        Check(cancel.Personal.Available(0,false)==1&&cancel.Fit(),"undo restores stock");
        cancel.Cancel();
        Check(cancel.Personal.Available(0,false)==1&&cancel.balance==1300-PartCatalog.Get(0).price,"cancel refund");
        Debug.Log("PASS cable routes, cleanup and resale with stock, installation, testing, transport and receipt");
    }
    static void HandsRules(){
        var w=new Workshop();
        var h=w.Layout;
        Check(h.Bench(w)==-1&&!h.Present(Item.ClientPC,w)&&h.Office(w),"empty workbench");
        for(int i=0;i<8;i++)if(i!=1)Check(h.Valid((Item)i,h.items[i],w),"initial placement "+i);
        var pc=w.PersonalComputer();
        var os=pc.os;
        Check(pc.Selected(1).year==2008&&os.Power(pc)&&os.Boot(),"personal PC");
        foreach(var app in new[]{OSPage.Mail,OSPage.Business,OSPage.Store,OSPage.Properties})
            Check(os.Open(app)&&os.page==app,"office app "+app);
        int score=os.Points(pc),balance=w.balance;
        Check(w.Personal.Buy(w,3,true)&&w.balance==balance-PartCatalog.Get(3,true).price&&
            !w.Personal.Swap(w,3,true),"store and bench guard");
        Check(w.Personal.Available(3,true)==0&&h.Take((Item)8,w)&&h.Place(w,0,0),"move purchase");
        var savedBox=JsonUtility.FromJson<Workshop>(JsonUtility.ToJson(w));
        Check(savedBox.Layout.On((Item)8,1,savedBox)&&savedBox.Layout.boxes[0].high&&h.Unpack(w,(Item)8,true),"package save");
        var start=h.At(Item.PersonalPC);
        Check(h.Take(Item.PersonalPC,w)&&!h.Office(w)&&!h.Take(Item.Mouse,w)&&
            !h.Place(w,6,0)&&!h.Place(w,-4.34f,-.58f)&&h.Carrying,"invalid placement");
        Check(h.Valid(h.Held,new Placement(0,0),w)&&h.Place(w,0,0)&&h.Bench(w)==0,"personal placement");
        Check(w.Personal.Swap(w,3,true)&&w.Personal.Available(3,true)==0,"install RAM");
        Check(h.Take(Item.PersonalPC,w)&&h.Place(w,start.x,start.z)&&h.Office(w),"return PC");
        foreach(var item in new[]{Item.Display,Item.Keyboard,Item.Mouse}){
            var old=h.At(item);
            Check(h.Take(item,w)&&h.Place(w,14,0)&&h.Take(item,w)&&h.Place(w,old.x,old.z),"move "+item);
        }
        Check(h.Take(Item.TestMouse,w),"pick test mouse");
        h.Rotate();Check(h.Place(w,14,0),"rotated mouse");
        w.StartJob(2);
        Check(w.job==2&&h.On(Item.ClientPC,2,w)&&h.Valid(Item.ClientPC,h.At(Item.ClientPC),w),"intake");
        Check(h.Take(Item.ClientPC,w)&&h.Place(w,0,0)&&h.Bench(w)==1,"client placement");
        Check(w.os.Power(w)&&w.os.Boot()&&!w.os.Open(OSPage.Mail),"client isolation");
        var load=JsonUtility.FromJson<Workshop>(JsonUtility.ToJson(w));
        var upgraded=load.PersonalComputer();
        Check(load.Layout.Bench(load)==1&&load.Layout.At(Item.TestMouse).turn==1&&upgraded.os.Power(upgraded)&&
            upgraded.os.Boot()&&upgraded.os.Open(OSPage.Properties)&&upgraded.Selected(3)==PartCatalog.Get(3,true)&&
            upgraded.os.Points(upgraded)>score&&load.balance==w.balance,"upgrade and layout round trip");
        var all=new Workshop{balance=8000};
        var kit=all.Personal;
        Check(all.Layout.Take(Item.PersonalPC,all)&&all.Layout.Place(all,0,0),"upgrade bench");
        bool Buy(int slot,bool high){
            if(!kit.Buy(all,slot,high))return false;
            UnpackOne(all,0);return true;
        }
        Check(Buy(6,true)&&!kit.Swap(all,6,true),"power guard");
        Check(Buy(1,true)&&!kit.Swap(all,1,true)&&Buy(0,true)&&kit.Swap(all,1,true),"socket pair");
        foreach(int slot in new[]{2,3,4,5,7,8}){
            bool pro=PartCatalog.HasPro(slot);
            Check(Buy(slot,pro)&&kit.Swap(all,slot,pro),"personal slot "+slot);
        }
        Check(kit.Swap(all,6,true)&&all.PersonalComputer().PostFault()==""&&kit.original==0,"upgraded POST");
        var legacy=JsonUtility.FromJson<Workshop>(@"{""job"":0,""step"":3,""balance"":637,""startYear"":2014}");
        var desk=legacy.PersonalComputer();
        Check(legacy.Layout.Bench(legacy)==1&&legacy.step==3&&legacy.balance==637,"v0.4.0 workshop migration");
        Check(desk.CurrentYear==legacy.CurrentYear&&desk.os.Power(desk)&&desk.os.Boot(),"v0.4.0 personal PC");
        Debug.Log("PASS hands, intake, office apps, personal upgrade, storage and v0.4.0 migration");
    }
    static void FinalPolish(){
        var w=new Workshop();
        Check(Garage.Goal(w)==0,"orders goal");
        w.StartJob(1);
        Check(Garage.Goal(w)==2,"intake goal");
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
    static void SprintRules(){
        var old=JsonUtility.FromJson<Workshop>(@"{""job"":0,""step"":9,""balance"":487,""spent"":813,
            ""choice"":[false,false,false,false,false,false,false,false,false],
            ""os"":{""initialized"":true,""installed"":true,""postPassed"":true,""score"":6320}}");
        old.RestoreOS();
        Check(old.CanDeliver&&old.RamCount==2&&old.cableColor==0&&old.os.wallpaper==0&&
            old.balance==487&&old.os.score==6320,"v0.4.0 legacy JSON");
        Boot(old);
        Check(old.os.Open(OSPage.Trash)&&old.os.JunkMB>0&&old.os.EmptyTrash()&&old.os.JunkMB==0&&!old.os.EmptyTrash(),"empty bin");
        Check(old.os.Open(OSPage.Personalize),"personalize");
        for(int i=0;i<4;i++){
            Check(old.os.SetWallpaper(i)&&old.cableColor==i,"color "+i);
            var saved=JsonUtility.FromJson<Workshop>(JsonUtility.ToJson(old));
            Check(saved.os.wallpaper==i&&saved.os.emptied&&saved.cableColor==i,"preferences "+i);
            old.CycleCable();
        }
        Check(old.cableColor==0,"cable wrap");
        var w=new Workshop();StartAtBench(w,0);
        Check(w.Fit()&&w.Fit()&&w.Fit(),"RAM fixture");
        int cash=w.balance,single=0;
        w.CycleRam();w.CycleRam();
        foreach(int count in new[]{1,2,4}){
            Check(w.RamCount==count&&w.Fit()&&w.Dual==(count>=2),"fit "+count);
            var saved=JsonUtility.FromJson<Workshop>(JsonUtility.ToJson(w));
            Check(saved.RamCount==count,"saved sticks");
            if(count==1)single=w.os.Points(w);
            else Check(w.os.Points(w)==Mathf.RoundToInt(single*1.12f),"Dual Channel bonus");
            w.Undo();Check(w.balance==cash,"kit refund");w.CycleRam();
        }
        long bytes=0;
        int maps=0;long packaging=0;
        foreach(string guid in AssetDatabase.FindAssets("t:Texture2D",new[]{"Assets/PCX/Resources/Textures"})){
            string path=AssetDatabase.GUIDToAssetPath(guid);
            if(path.Contains("/OS/"))continue;
            var t=(TextureImporter)AssetImporter.GetAtPath(path);
            t.GetSourceTextureWidthAndHeight(out int width,out int height);
            var android=t.GetPlatformTextureSettings("Android");
            bool rgb=android.format==TextureImporterFormat.ETC2_RGB4;
            Check(width==512&&height==512&&t.mipmapEnabled&&!t.isReadable&&android.overridden&&android.maxTextureSize==512&&
                (rgb||android.format==TextureImporterFormat.ETC2_RGBA8),path);
            long cost=0;
            for(int size=512;size>0;size/=2)cost+=Math.Max(4,size)*Math.Max(4,size)/(rgb?2:1);
            if(path.Contains("/delivery"))packaging+=cost;
            else bytes+=cost;
            maps++;
        }
        foreach(string id in new[]{"PCB","Alloy","Carbon"}){
            var surface=Resources.Load<Material>("Models/PC/"+id);
            Check(surface&&surface.IsKeywordEnabled("_NORMALMAP")&&surface.GetTexture("_BumpMap")&&
                (id!="PCB"||surface.GetTexture("_BaseMap")),id);
        }
        Check(maps==34&&bytes<8*1024*1024&&packaging>0&&packaging<1600*1024,"ETC2 budget");
        foreach(string id in new[]{"Oak","Mat","Floor","Wall","Peg","PSULabel"}){
            var mat=Resources.Load<Material>("Models/Workshop/"+id);
            Check(mat&&mat.GetTexture("_BaseMap")&&(id=="PSULabel"||
                mat.GetTexture("_BumpMap")&&mat.IsKeywordEnabled("_NORMALMAP")&&
                mat.IsKeywordEnabled("_SMOOTHNESS_TEXTURE_ALBEDO_CHANNEL_A")),id);
        }
        Debug.Log($"PASS {maps} ETC2 maps including mipmaps {bytes+packaging} bytes, packaging {packaging} bytes");
    }
    static void DiagnosticRules(){
        foreach(AssemblyDifficulty mode in Enum.GetValues(typeof(AssemblyDifficulty))){
            foreach(Breakdown fault in Enum.GetValues(typeof(Breakdown))){
                var w=new Workshop{done=(int)fault,difficulty=mode};
                StartAtBench(w,5);
                var os=w.os;
                Check(w.Broken&&!w.CanDeliver&&w.breakdown==fault&&w.Fee(5)>=380&&w.Fee(5)<=560,"repair order");
                if(fault==Breakdown.DeadPSU)Check(!os.Power(w)&&!os.Powered,"dead PSU");
                else if(fault==Breakdown.FaultyRAM)Check(!os.Power(w)&&os.fault=="MEM_ERR"&&w.PostReason.Contains("B2"),"bad DIMM");
                else{
                    if(fault==Breakdown.OverheatCPU){
                        Check(os.Power(w)&&os.Bios()&&os.CpuTemp(w)>95&&os.Advance(w,1.3f)&&os.Crashed,"hot BIOS");
                        Check(os.Reboot(w),"tap restart");
                    }
                    Check(os.Power(w)&&os.Boot()&&os.Open(OSPage.Bench)&&os.Start(OSOperation.Benchmark),"broken boot");
                    if(fault==Breakdown.FaultyGPU)Check(!os.Advance(w,1.8f)&&os.Glitch(w),"video glitch");
                    Check(os.Advance(w,3)&&os.Crashed&&os.stopCode==(fault==Breakdown.FaultyGPU?
                        "VIDEO_TDR_FAILURE":"THERMAL_SHUTDOWN"),"diagnostic stop");
                    Check(os.Advance(w,2.6f)&&!os.Crashed,"reboot");
                }
                Check(w.diagnosed&&w.Hint==(mode==AssemblyDifficulty.Arcade),"hint mode");
                void Replace(int index){
                    Check(w.BeginRepair(index)&&!w.os.Powered,"disconnect");
                    for(int i=0;w.Working&&i<50;i++){
                        if(w.action==AssemblyAction.Paste)Check(w.FinishPaste(.76f),"repaste");
                        else Check(w.Interact(w.Screwing?w.ScrewProgress:w.Wiring?w.wire*2+(w.portSelected?1:0):0),"repair "+w.action);
                        if(w.removed)w=JsonUtility.FromJson<Workshop>(JsonUtility.ToJson(w));
                    }
                    Check(!w.Working&&!w.removed&&!w.CanDeliver,"test required");
                }
                if(fault==Breakdown.FaultyRAM){Replace(1);Check(w.Broken,"wrong stick");}
                Replace(w.Suspect);
                Check(!w.Broken&&w.Ready,"fixed "+fault);
                Boot(w);os=w.os;
                Check(!w.CanDeliver&&os.Open(OSPage.Bench)&&os.Start(OSOperation.Benchmark)&&os.Advance(w,3)&&w.CanDeliver,"repair delivery");
                ReturnToIntake(w);w.Complete();
            }
        }
        var rig=new Workshop();StartAtBench(rig,2);
        var boot=rig.os;
        Check(boot.Power(rig)&&!boot.Advance(rig,2)&&boot.Starting&&boot.Bios(),"enter firmware during startup");
        boot.Tune(10,5,1);
        Check(!boot.Advance(rig,5)&&boot.Boot()&&boot.cpuBoost==10&&boot.gpuBoost==5,"firmware tuning");
        Check(boot.Power(rig)&&boot.Advance(rig,4.1f)&&boot.page==OSPage.Desktop,"automatic startup");
        boot.Open(OSPage.Tune);boot.Tune(0,0,0);
        Boot(rig);
        var disk=rig.os;
        int stock=disk.Points(rig);
        disk.Open(OSPage.Tune);disk.Tune(25,25,2);
        Check(!disk.Unstable&&disk.Points(rig)==Mathf.RoundToInt(stock*1.22f)&&disk.CpuTemp(rig,1)>70,"OC gain");
        disk.Tune(25,0,0);
        Check(disk.Unstable&&disk.Open(OSPage.Bench)&&disk.Start(OSOperation.Benchmark)&&
            !disk.Advance(rig,1.8f)&&disk.Glitch(rig)&&disk.Advance(rig,.5f)&&disk.Crashed&&
            disk.stopCode=="CLOCK_WATCHDOG_TIMEOUT","unstable OC");
        Check(!disk.Advance(rig,2)&&disk.Advance(rig,.6f)&&disk.page==OSPage.Post&&disk.Points(rig)==stock,"safe restart");
        Debug.Log("PASS TuneX, crash recovery and 12 repair scenarios");
    }
    public static void Rules(){
        var orbit=Resources.Load<Shader>("Orbit");
        Check(orbit&&!ShaderUtil.ShaderHasError(orbit),"Orbit shader");
        var sprites=Resources.LoadAll<Sprite>("UI");
        Check(sprites.Length==30,"UI kit sprite count");
        foreach(var sprite in sprites){
            var t=sprite.texture;
            Check(sprite.border==PCModels.KitBorder(sprite.name)&&t.mipmapCount==1&&!t.isReadable,"UI import "+sprite.name);
            if(sprite.name.StartsWith("Icon"))Check(t.width==64&&t.height==64,"silhouette "+sprite.name);
        }
        Debug.Log("PASS UI kit borders, silhouettes and benchmark shader");
        DiagnosticRules();
        SprintRules();
        FinalPolish();
        HandsRules();
        DeliveryRules();
        ReleaseRules();
        Check(PlayerSettings.bundleVersion=="0.5.0"&&PlayerSettings.Android.bundleVersionCode==5,"version");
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
            StartAtBench(w,i);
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
        StartAtBench(w,0);w.Fit(true);w.Cancel();
        Check(w.balance==cash,"cancellation");
        Check(w.Invest()&&w.Hire()&&!w.Hire(),"business");
        Check(w.Credit()&&w.debt==1000&&w.Credit()&&w.debt==0,"bank");
        var s=new Workshop{sandbox=true,balance=0};
        s.StartJob(0);
        for(int i=0;i<7;i++)Check(s.Fit(true),"free");
        Check(!s.Fit(false)&&s.Fit(true)&&s.Fit()&&s.Ready&&s.balance==0,"power");
        Debug.Log("PASS rules: 7 jobs, save roundtrip, refund, service costs, hiring, credit, socket, power, sandbox");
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
        // Let editor startup callbacks finish before the play-mode domain reload.
        EditorApplication.delayCall+=()=>EditorApplication.EnterPlaymode();
    }
    [InitializeOnLoadMethod]
    static void OnLoad(){
        if(!SessionState.GetBool("PCX.capture",false))return;
        EditorApplication.update+=Capture;
    }
    static void CheckScreen(string screen,RectTransform host){
        if(screen=="NoSignalV2"){
            var labels=host.GetComponentsInChildren<UnityEngine.UI.Text>();
            Check(Array.Exists(labels,l=>l.text=="Монитор")&&Array.Exists(labels,l=>l.text=="Нет сигнала")&&
                !Array.Exists(labels,l=>l.text.Contains("WinOS")||l.text=="Рабочий стол"),"monitor OSD without desktop");
        }
        if(screen=="Overclock"||screen=="UEFI_OC_2024")
            Check(host.GetComponentsInChildren<UnityEngine.UI.Slider>().Length==3,"tuning sliders "+screen);
        if(screen=="OrdersV4"||screen=="WinOS_2024")
            foreach(var button in host.GetComponentsInChildren<UnityEngine.UI.Button>())
                Check(button.GetComponent<ButtonFeel>(),"press feedback "+button.name);
        if(screen=="BenchLive3D"||screen=="BenchmarkBase"||screen=="BSOD_2024"){
            var scene=UnityEngine.Object.FindAnyObjectByType<PCGame>().PreviewScene;
            bool live=screen=="BenchLive3D";
            Check(scene!=null&&scene.Active==live&&scene.Texture.IsCreated()==live&&scene.Texture.width==480&&
                scene.Texture.height==270&&scene.Triangles<=900,"benchmark lifecycle "+screen);
            Debug.Log($"PASS BenchScene {scene.Triangles} triangles, active {live}");
        }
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
