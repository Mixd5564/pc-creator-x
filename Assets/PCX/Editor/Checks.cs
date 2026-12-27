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
    static void LaborRules(){
        foreach(var mode in new[]{AssemblyDifficulty.Arcade,AssemblyDifficulty.Standard,AssemblyDifficulty.Realistic}){
            foreach(int day in new[]{1,2})foreach(int staff in new[]{0,3}){
                int previous=0;
                foreach(int year in PartCatalog.Years){
                    var w=new Workshop{startYear=year,day=day,difficulty=mode,workers=staff,room=staff}.EnableCatalog();
                    int build=w.Labor(0),upgrade=w.Labor(4);
                    int service=Math.Max(Math.Max(w.Labor(1),w.Labor(2)),Math.Max(w.Labor(3),w.Labor(6)));
                    string label=$"{year} {mode} day {day} staff {staff}";
                    Check(build>previous&&build>upgrade&&upgrade>service,"upgrade pay "+label);
                    previous=build;
                    if(year==2008&&day==1&&staff==0){
                        Check(build==new[]{132,115,98}[(int)mode],"assembly multiplier "+label);
                        if(mode==AssemblyDifficulty.Standard)Check(w.Labor(5)==77&&upgrade==79&&w.Labor(1)==42&&
                            w.Labor(2)==45&&w.Labor(6)==38&&w.Budget(0)==408,"standard starter quote");
                    }
                    foreach(Breakdown fault in Enum.GetValues(typeof(Breakdown))){
                        w.done=(int)fault;
                        int repair=w.Labor(5);
                        Check(build>repair&&repair>service,"repair pay "+label+" "+fault);
                    }
                }
            }
        }
        Debug.Log("PASS labor hierarchy: 6 eras x 3 modes, regular and premium, 4 faults, solo and staffed");
    }
    static void EconomyRules(){
        LaborRules();
        string themeKey="PCX.theme."+Guid.NewGuid();
        try{
            Check(PCGame.ReadTheme(themeKey)==0,"default slate");
            for(int i=0;i<3;i++){PlayerPrefs.SetInt(themeKey,i);Check(PCGame.ReadTheme(themeKey)==i,"theme migration "+i);}
        }finally{PlayerPrefs.DeleteKey(themeKey);}
        var rows=PartCatalog.All;
        int previousLow=0,previousHigh=0;
        int[] previous=new int[10],peak=new int[10];
        foreach(int year in PartCatalog.Years){
            var w=new Workshop{startYear=year}.EnableCatalog();
            int low=12+w.Consumable(8),high=low;
            foreach(int s in new[]{0,1,3,4,5,6,7,9}){
                var parts=Array.FindAll(rows,p=>p.year==year&&p.Index==s);
                Array.Sort(parts,(a,b)=>a.price.CompareTo(b.price));
                Check(parts[0].price>previous[s]&&parts[^1].price>peak[s],year+" price ladder "+s);
                for(int i=0;i<parts.Length;i++)Check(parts[i].Pro==(i>0)&&(i==0||parts[i].price>parts[i-1].price),parts[i].id+" tier");
                low+=previous[s]=parts[0].price;high+=peak[s]=parts[^1].price;
            }
            Check(low>previousLow&&high>previousHigh&&w.PartsEstimate(0)==low,year+" full build "+low+" / "+high);
            previousLow=low;previousHigh=high;
            Debug.Log($"PASS prices {year} {low}–{high}, budget {w.Budget(0)}");
        }
        foreach(AssemblyDifficulty mode in Enum.GetValues(typeof(AssemblyDifficulty))){
            var w=new CareerProgress("PCX.start.test").Start(2008,mode);
            int i=(int)mode,start=w.balance;
            Check(start==new[]{750,550,400}[i]&&w.RentToday==new[]{30,35,42}[i],"starting funds "+mode);
            Check(w.Interest==new[]{18,22,28}[i]&&w.Budget(0)==408&&w.Budget(4)==90&&w.Budget(1)==0,"budget "+mode);
            foreach(var p in rows){
                int bid=w.UsedPrice(p.price),ask=w.MarketPrice(p);
                Check(bid*10<p.price*7&&bid<=ask&&ask*100>=p.price*65&&ask*100<=p.price*80,"market "+p.id);
            }
            w.balance=8400;Check(w.Budget(0)==408,"budget independent of cash");w.balance=start;
            StartAtBench(w,0);
            for(int guard=0;!w.Ready;guard++){
                Check(guard<100,"first build stalled");
                if(w.action==AssemblyAction.Select)Check(w.Fit(),"first build "+w.Part);
                else if(w.action==AssemblyAction.Paste)Check(w.FinishPaste(.78f),"paste");
                else{
                    int index=w.Wiring?w.wire*2+(w.portSelected?1:0):0;
                    if(w.Screwing)while((w.screwMask&(1<<index))!=0)index++;
                    Check(w.Interact(index),"first gesture "+w.action);
                }
            }
            Check(w.Expenses==385&&w.balance>=0&&w.Bonus>0,"starter invoice");
            WorkInOS(w);
            int profit=w.Complete();
            Check(profit==new[]{139,121,103}[i]&&w.balance==start+profit,"first margin "+profit);
            for(int n=0;n<2;n++){StartAtBench(w,2);WorkInOS(w);w.Complete();}
            Check(w.day==2&&w.balance>start&&w.balance<start+260,"first shift");
            int cash=w.balance;w.Rest();Check(w.balance==cash-w.RentToday,"daily rent");
            w.balance=-25;Check(w.Credit()&&w.Repay(250)&&w.debt==750&&!w.Credit(),"partial payment");
            StartAtBench(w,3);WorkInOS(w);w.Complete();Check(w.Credit()&&w.debt==0,"loan recovery");
            var risk=new Workshop{balance=1000,difficulty=mode}.EnableCatalog();
            Check(risk.BuyUsed(PartCatalog.Find("8800gt"))&&risk.Layout.boxes[0].used,"market purchase");
            var h=risk.Layout;
            h.boxes[0].faulty=true;
            Check(h.Unbox((Item)8)&&h.OfferUsed(risk)==0&&!h.Stow(risk)&&!h.Discard(),"inspection required");
            h.loose[0].uncheckedPart=false;
            Check(!h.SellHeld(risk)&&h.Discard(),"burnt part");
        }
        var upgrade=new Workshop{balance=550}.EnableCatalog();
        StartAtBench(upgrade,4);
        Check(upgrade.Fit(true)&&upgrade.spent==179&&upgrade.Budget(4)==90,"upgrade overspend");
        WorkInOS(upgrade);
        Check(upgrade.Complete()==91+90-179&&upgrade.balance==552,"overrun paid by workshop");
        var poor=new Workshop{balance=-250,debt=1000,difficulty=AssemblyDifficulty.Realistic}.EnableCatalog();
        StartAtBench(poor,2);WorkInOS(poor);
        Check(poor.Complete()>0&&poor.balance>-250,"service without capital");
        Debug.Log("PASS economy, three starter shifts, resale limits, credit and used defects");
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
            Check(!progress.Unlocked(2012)&&!w.AdvanceEra(),"initial lock");
            w.day=85;Check(w.CurrentYear==2008,"no automatic transition");
            w.day=1;
            foreach(int year in PartCatalog.Years){
                Check(w.CurrentYear==year,"manual year "+year);
                Check(Array.FindAll(PartCatalog.All,w.Unlocks).Length==20*(w.EraIndex+1),"shop progression");
                var order=new Workshop{startYear=year}.EnableCatalog();
                order.StartJob(4);
                Check(order.job==4&&order.Selected(0).year==year&&order.Selected(6).year==year&&order.Selected(7).year==year,"order hardware "+year);
                foreach(int day in new[]{1,2}){
                    var kit=new Workshop{startYear=year,day=day,balance=5000}.EnableCatalog();
                    kit.StartJob(0);
                    var parcels=(PartBox[])kit.Layout.boxes.Clone();
                    Check(kit.Layout.UnpackAll(kit),"parts delivery "+year);
                    for(int i=0;i<9;i++){
                        kit.pick=PartCatalog.Find(Array.Find(parcels,b=>b.packed&&b.slot==i).partId);
                        Check(kit.Fit(kit.pick?.Pro==true),$"issued kit {year} day {day} slot {i}");
                    }
                    Check(kit.PostFault()==""&&kit.os.Points(kit)>=kit.targetScore&&kit.os.CpuTemp(kit,1)<95,
                        $"stock POST and benchmark {year} day {day}");
                }
                if(year==2026)break;
                int fee=w.Fee(0);
                for(int i=0;i<6;i++){
                    Check(!w.AdvanceEra(),"early advance");
                    StartAtBench(w,2);WorkInOS(w);w.Complete();
                }
                if(year==2008){
                    Check(!w.AdvanceEra()&&!w.Invest(),"workshop requires savings");
                    for(int i=0;i<60&&w.balance<Workshop.Investment[0];i++){StartAtBench(w,2);WorkInOS(w);w.Complete();}
                    Check(w.Invest(),"workshop milestone");
                }
                Check(w.AdvanceEra()&&w.Fee(0)>fee,"advance "+year);
                progress.Record(w);
            }
            progress.Save();
            Check(!w.AdvanceEra()&&new CareerProgress(key).Unlocked(2026),"final year");
        }finally{PlayerPrefs.DeleteKey(key);}
        Debug.Log("PASS six manual eras, prices, unlocks and milestones");
    }
    static void HardwareRules(){
        var rows=PartCatalog.All;
        Check(rows.Length==120&&Resources.Load<Texture2D>("Data/plates")?.width==1024,"120 model plates");
        int[] counts={18,20,0,16,14,10,22,12,0,8};
        for(int i=0;i<counts.Length;i++)Check(Array.FindAll(rows,p=>p.Index==i).Length==counts[i],"category "+i);
        var ids=new System.Collections.Generic.HashSet<string>();
        foreach(var p in rows){
            Check(ids.Add(p.id)&&p.Title.Length>5&&p.specLine.Length>4&&p.Icon&&p.Icon.width==128&&
                Resources.Load<GameObject>("Models/PC/"+p.modelKey),p.id);
            Check(p.Index switch {
                0=>p.ddr>=2&&p.socket.Length>2&&p.pcie>0,
                1=>p.socket.Length>2&&p.cores>0&&p.tdp>0&&p.mhz>0&&p.score>0,
                3=>p.ddr>=2&&p.gb>0&&p.mhz>0&&p.score>0,
                4=>p.gb>0&&(!p.m2||p.pcie>=3),
                5=>p.capacity>0,6=>p.vram>0&&p.score>0&&p.tdp>0&&p.mhz>0,
                7=>p.wattage>=400,_=>p.Index==9
            },p.id+" specs");
        }
        var stock=new Workshop{sandbox=true}.EnableCatalog();
        Check(Array.TrueForAll(stock.ShopRows(1,0,true),p=>p.socket=="LGA775")&&stock.ShopRows(1,0,true).Length==2&&
            stock.ShopRows(3,0,true).Length==3&&Array.TrueForAll(stock.ShopRows(3,0,true),p=>p.ddr==2)&&
            stock.ShopRows(4,0,true).Length==8&&Array.TrueForAll(stock.ShopRows(4,0,true),p=>!p.m2),"shop compatibility");
        int totalRows=0;
        var icons=new System.Collections.Generic.HashSet<Hash128>();
        foreach(int slot in new[]{0,1,3,4,5,6,7,9}){
            foreach(var item in stock.ShopRows(slot,0,false)){
                Check(icons.Add(item.Icon.imageContentsHash),"duplicate icon "+item.id);
                totalRows++;
            }
        }
        Check(totalRows==120,"all shop categories");
        var w=new Workshop{sandbox=true}.EnableCatalog();
        w.StartJob(0);
        Check(w.Incompatible(PartCatalog.Find("980_1tb"))!="","no NVMe on 2008 board");
        w.SetSandboxYear(2016);
        Check(w.Incompatible(PartCatalog.Find("ddr5_32"))!="","DDR mismatch");
        w.SetSandboxYear(2023);
        Check(w.Incompatible(PartCatalog.Find("9800x3d"))!="","AM5 vs LGA1700");
        w.SetSandboxYear(2026);
        for(int i=0;i<9;i++){
            w.pick=i==0?PartCatalog.Find("x870e20262"):LoosePart.Supported(i)?w.Default(i,true):null;
            Check(w.Fit(w.pick?.Pro==true),"flagship slot "+i);
        }
        Check(w.Selected(5).modelKey=="aio_360"&&w.PostFault()=="","AIO POST");
        int watts=65+w.Selected(1).tdp+w.Selected(3).tdp+w.Selected(4).tdp+w.Selected(5).tdp+w.Selected(6).tdp;
        Check(w.Consumption()==watts&&w.SupplyWatts==1200,"installed wattage");
        w.missing=1<<6;
        Check(w.Consumption()==watts-w.Selected(6).tdp,"removed GPU");
        w.missing=0;
        w.installed[7]="psu2008_0";Check(w.PostFault()=="PSU OVERLOAD","PSU overload");
        w.installed[7]="psu2026_1";w.installed[5]="cool2008_0";
        Check(w.os.CpuTemp(w,1)>95,"weak cooling");
        Boot(w);
        Check(w.os.Open(OSPage.Bench)&&w.os.Start(OSOperation.Benchmark)&&w.os.Advance(w,3)&&
            w.os.Crashed&&w.os.overheated,"undersized cooler in Bench3D");
        var owner=new Workshop().EnableCatalog();
        var h=owner.Layout;
        var ram=PartCatalog.Find("ram2008_1");
        Check(!owner.Buy(PartCatalog.Find("rtx5090"))&&owner.Buy(ram)&&owner.balance==1300-ram.price,"era purchase");
        Check(h.Take((Item)8,owner)&&h.Unpack(owner,(Item)8,true)&&owner.Personal.Count(ram)==1,"catalog delivery");
        Check(h.Take(Item.PersonalPC,owner)&&h.Place(owner,3.55f,0),"personal bench");
        owner.Personal.open=true;
        Check(owner.Personal.Replace(owner,ram)&&owner.Personal.Installed(3)==ram&&owner.Personal.Count(ram)==0&&
            owner.Personal.Count(owner.Personal.Starter(3))==1,"catalog RAM swap");
        Check(Resources.Load<Material>("Models/Workshop/Neon").GetColor("_EmissionColor").maxColorComponent<=2,"neon ceiling");
        Debug.Log("PASS 120 unique parts, compatibility and liquid cooling");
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
        Check(SoundFX.Names.Length==26,"effect list");
        foreach(string name in SoundFX.Names){
            var clip=Resources.Load<AudioClip>("Audio/"+name);
            Check(clip&&clip.length>.02f&&clip.loadState!=AudioDataLoadState.Failed,name);
            var importer=(AudioImporter)AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(clip));
            var settings=importer.GetOverrideSampleSettings("Android");
            bool stream=SoundFX.Stream(name);
            Check((name.StartsWith("radio_")||clip.channels==1)&&settings.compressionFormat==AudioCompressionFormat.Vorbis&&
                settings.loadType==(stream?AudioClipLoadType.Streaming:AudioClipLoadType.DecompressOnLoad)&&
                Mathf.Abs(settings.quality-(stream?.56f:.7f))<.02f&&settings.preloadAudioData!=stream,name+" Android import");
        }
        var host=new GameObject("Audio test");
        string prefix="PCX.test."+Guid.NewGuid()+".";
        try{
            var mix=new AudioLevels();mix.Load(prefix);
            Check(mix[0]==85&&mix[1]==90&&mix[2]==55&&mix[3]==45&&!mix.muted,"mix defaults");
            Check(AudioLevels.Gain(0)==0&&Mathf.Abs(AudioLevels.Gain(50)-.31623f)<.001f&&AudioLevels.Gain(100)==1,"gain curve");
            PlayerPrefs.SetInt(prefix+"sound",0);mix.Load(prefix);
            Check(mix.muted&&mix.Output(1)==0,"legacy mute");
            for(int i=0;i<4;i++)mix[i]=63+i;
            mix.muted=false;mix.station=2;mix.radio=false;mix.Store(prefix);
            mix=new AudioLevels();mix.Load(prefix);
            Check(!mix.muted&&!mix.radio&&mix.station==2,"radio preferences");
            for(int i=0;i<4;i++)Check(mix[i]==63+i,"level "+i);
            for(int i=1;i<4;i++)Check(Mathf.Approximately(mix.Output(i),AudioLevels.Gain(63)*AudioLevels.Gain(63+i)),"channel "+i);
            var fx=new SoundFX(host);fx.Apply(mix);
            var sources=host.GetComponentsInChildren<AudioSource>();
            AudioSource Find(string key)=>Array.Find(sources,s=>s.clip&&s.clip.name==key);
            var fan=Find("pc_fan_loop");var radio=Find("radio_synthwave");var room=Find("garage_ambient");
            Check(radio&&radio.loop&&radio.clip.length>30&&radio.volume==mix.Output(2),"radio loop");
            Check(Find("air_spray").volume==mix.Output(1)&&room.volume>0,"ambient and effects");
            mix[1]=0;fx.Apply(mix);
            Check(Find("courier_bell").volume==0&&room.volume>0&&radio.volume>0,"independent effects");
            var w=new Workshop();StartAtBench(w,2);Boot(w);
            float pitch=fan.pitch,volume=fan.volume;
            w.os.Open(OSPage.Bench);w.os.Start(OSOperation.Benchmark);w.os.Advance(w,2.7f);
            fx.UpdateFan(w,.1f);
            Check(fan.pitch>pitch&&fan.volume>volume&&fan.pitch<1.5f,"fan ramp");
            pitch=fan.pitch;w.os.Advance(w,1);fx.UpdateFan(w,.1f);
            Check(fan.pitch<pitch,"fan cooling");
            mix[1]=90;mix[0]=0;fx.Apply(mix);
            foreach(var source in sources)Check(source.volume==0,"master zero");
            mix[0]=85;mix.muted=true;fx.Apply(mix);fx.UpdateFan(w,.1f);fx.Loops(true,true,true,true);
            foreach(var source in sources)Check(source.mute&&source.volume==0&&!source.isPlaying,"mute and stop loops");
        }finally{
            foreach(string key in new[]{"mix.0","mix.1","mix.2","mix.3","radio","sound","station"})PlayerPrefs.DeleteKey(prefix+key);
            UnityEngine.Object.DestroyImmediate(host);
        }
        Debug.Log("PASS 26 audio clips, Android imports, channel levels, preferences and mute");
    }
    static void WinOSRules(){
        foreach(var (year,version) in new[]{(2008,7),(2011,7),(2012,8),(2013,8),(2014,8),(2015,10),(2018,10),(2020,10),(2021,11),(2024,11),(2026,11)}){
            var w=new Workshop{startYear=year};
            Check(PCGame.WinVersion(year)==version&&w.CurrentYear==PartCatalog.Era(year),"WinOS era "+year);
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
    static void TransferKit(Workshop w,Item monitor=Item.Display,Item keyboard=Item.Keyboard,Item mouse=Item.Mouse){
        var h=w.Layout;
        void Move(Item id,float x,float z){
            if(!h.On(id,1,w))Check(h.Take(id,w)&&h.Place(w,x,z),"transfer "+id);
        }
        Move(monitor,-2.95f,.95f);Move(keyboard,-3.1f,-2.14f);Move(mouse,.3f,-2.14f);
    }
    static void StartAtBench(Workshop w,int job){
        w.StartJob(job);
        var h=w.Layout;
        Check(w.job==job&&h.Take(Item.ClientPC,w)&&h.Place(w,3.55f,0),"place client PC");
        TransferKit(w);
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
            Check(h.Take(Item.ClientPC,w)&&h.Place(w,3.55f,0),"case transfer");
            TransferKit(w);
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
        layout.items[(int)Item.TestDisplay]=new Placement(-2.95f,.95f);
        layout.items[(int)Item.TestKeyboard]=new Placement(-3.1f,-2.14f);
        layout.items[(int)Item.TestMouse]=new Placement(.3f,-2.14f);
        for(int desk=0;desk<2;desk++){
            var monitor=layout.At((Item)(2+desk));
            var bezel=CableRoute.Screen(monitor,(Item)(2+desk));
            var pc=desk==0?layout.At(Item.PersonalPC).Position:new Vector3(3.55f,.06f,0);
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
            var size=Carryable.Size(Item.TestDisplay);
            var display=new Placement(-2.31f-(turn%2==0?size.x:size.z)*.5f,.48f,turn);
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
            Check(w.Layout.Take(Item.ClientPC,w)&&w.Layout.Place(w,3.55f,0),"retail on bench");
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
        for(int i=0;i<8;i++)if(h.Present((Item)i,w))Check(h.Valid((Item)i,h.items[i],w),"initial placement "+i);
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
        Check(h.Buy(w,2)&&h.Take(Item.TestMouse,w),"pick purchased mouse");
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
        long bytes=0,hdBytes=0;
        int maps=0;long packaging=0,interior=0,character=0;
        foreach(string guid in AssetDatabase.FindAssets("t:Texture2D",new[]{"Assets/PCX/Resources/Textures"})){
            string path=AssetDatabase.GUIDToAssetPath(guid);
            if(path.Contains("/OS/"))continue;
            var t=(TextureImporter)AssetImporter.GetAtPath(path);
            t.GetSourceTextureWidthAndHeight(out int width,out int height);
            var android=t.GetPlatformTextureSettings("Android");
            bool rgb=android.format==TextureImporterFormat.ETC2_RGB4;
            Check((width==512||width==1024)&&height==(path.Contains("/TV/")?256:width)&&t.mipmapEnabled&&!t.isReadable&&android.overridden&&android.maxTextureSize==width&&
                (rgb||android.format==TextureImporterFormat.ETC2_RGBA8),path);
            long cost=0;
            for(int size=width;size>0;size/=2)cost+=Math.Max(4,size)*Math.Max(4,size*height/width)/(rgb?2:1);
            if(width==1024)hdBytes+=cost;
            else if(path.Contains("/delivery"))packaging+=cost;
            else if(path.Contains("/skin")||path.EndsWith("/landscape.png"))character+=cost;
            else if(path.Contains("/linen")||path.Contains("/enamel")||path.Contains("/ash")||
                path.Contains("/keycaps")||path.EndsWith("/sunset.png"))interior+=cost;
            else bytes+=cost;
            maps++;
        }
        void Pbr(string folder,string names){
            foreach(string id in names.Split(' ')){
                var m=Resources.Load<Material>("Models/"+folder+"/"+id);
                Check(m&&m.IsKeywordEnabled("_NORMALMAP")&&m.IsKeywordEnabled("_METALLICSPECGLOSSMAP")&&
                    m.IsKeywordEnabled("_OCCLUSIONMAP")&&!m.IsKeywordEnabled("_SMOOTHNESS_TEXTURE_ALBEDO_CHANNEL_A"),id+" Lit");
                foreach(string slot in new[]{"_BaseMap","_BumpMap","_MetallicGlossMap","_OcclusionMap"}){
                    var map=m.GetTexture(slot);
                    Check(map&&map.width==1024&&map.height==1024,id+slot);
                    var t=(TextureImporter)AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(map));
                    Check(t.anisoLevel>=4&&t.sRGBTexture==(slot=="_BaseMap")&&
                        (t.textureType==TextureImporterType.NormalMap)==(slot=="_BumpMap"),id+slot+" import");
                    if(slot=="_BumpMap")Check(t.GetPlatformTextureSettings("Android").compressionQuality==100,id+" normal quality");
                    if(slot=="_MetallicGlossMap")Check(map.name.EndsWith("_Metallic")&&t.DoesSourceTextureHaveAlpha(),id+" smoothness");
                    if(slot=="_OcclusionMap")Check(map.name.EndsWith("_AO"),id+" AO");
                }
            }
        }
        Pbr("PC","PCB Alloy Carbon Powder Vent Copper Gold IHS FlashLabel");
        Pbr("Workshop","Oak Mat Floor Wall Peg Keys Linen Throw Ash Enamel PSULabel Steel Ink");
        var skin=Resources.Load<Material>("Models/Workshop/Skin");
        Check(skin&&skin.GetTexture("_BaseMap")&&skin.GetTexture("_BumpMap")&&skin.IsKeywordEnabled("_SMOOTHNESS_TEXTURE_ALBEDO_CHANNEL_A"),"skin");
        Check(character>0&&character<1024*1024&&bytes<8*1024*1024&&interior>0&&interior<3*1024*1024&&packaging>0&&packaging<1600*1024,"ETC2 budget");
        Debug.Log($"PASS {maps} ETC2 maps including mipmaps {bytes+packaging+interior+character+hdBytes} bytes, HD {hdBytes} bytes");
    }
    static void LegacySaves(){
        string key="PCX.legacy."+Guid.NewGuid();
        try{
            foreach(bool v6 in new[]{false,true}){
                string json=@"{""balance"":2891,""day"":12,""done"":5,""job"":0,""step"":4,""paste"":0.83,""spent"":415,""choice"":[true,true,false,true,false,false,false,false,false],""os"":{""initialized"":true,""wallpaper"":2}"+
                    (v6?@", ""energySeconds"":127,""shiftStart"":2,""orderDay"":11":"")+"}";
                PlayerPrefs.SetString(key,json);
                var w=PCGame.Load(key);
                Check(w.Catalog&&w.Selected(0).id=="b760"&&w.Selected(3).id=="ddr5_32"&&w.balance==2891&&w.day==12&&w.job==0&&w.step==4&&w.paste==.83f&&w.choice[0]&&w.choice[3]&&
                    w.os.wallpaper==2&&w.Hour==(v6?9:15)&&w.energySeconds==(v6?127:0)&&PlayerPrefs.GetString(key)==json,v6?"v0.6.0":"v0.5.0");
                w.Undo();
                Check(w.balance==2956&&w.spent==350&&w.Fit(true)&&w.balance==2891&&w.spent==415,"legacy invoice and refund");
                var old=new Workshop{balance=3431,day=25,startYear=2019,job=-1};
                old.Personal.stock[13]=3;
                old.Personal.stock[7]=2;
                old.Personal.original=0;old.Personal.parts[1]=true;old.Personal.parts[0]=true;
                old.Layout.boxes[2]=new PartBox{slot=4,packed=true,high=true,position=new Placement(14,2)};
                if(v6)old.Layout.loose[1]=new LoosePart{exists=true,slot=1,high=true,position=new Placement(-2,1)};
                PlayerPrefs.SetString(key,JsonUtility.ToJson(old));
                for(int pass=0;pass<2;pass++){
                    var loaded=PCGame.Load(key);
                    Check(loaded.CurrentYear==2020&&loaded.balance==3431&&loaded.Personal.Count(PartCatalog.Find("rtx4080"))==3&&
                        loaded.Personal.Count(PartCatalog.Find("ddr5_32"))==2&&loaded.Personal.Installed(1).id=="13600k"&&
                        loaded.Layout.boxes[2].partId=="990_2tb"&&(!v6||loaded.Layout.loose[1].partId=="13600k"),"legacy stock "+pass);
                    PlayerPrefs.SetString(key,JsonUtility.ToJson(loaded));
                }
            }
        }finally{PlayerPrefs.DeleteKey(key);}
        Debug.Log("PASS v0.5.0 / v0.6.0 legacy orders, installed parts, shelf, parcels, loose items and balance");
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
                if(fault!=Breakdown.OverheatCPU){
                    Check(w.Layout.Take(Item.Loose,w)&&w.Layout.CanDiscard&&!w.Layout.SellHeld(w)&&
                        w.Layout.Discard(),"released scrap "+fault);
                }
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
    static void PeripheralRules(){
        var w=new Workshop();
        var h=w.Layout;
        Check(Array.TrueForAll(Hands.Catalog,id=>!h.Present(id,w))&&h.Office(w),"no free kit");
        for(int i=0;i<h.Count;i++)Check(!h.On((Item)i,1,w),"empty bench "+i);
        Workshop Reload(string json){
            string key="PCX.peripherals."+Guid.NewGuid();
            try{
                PlayerPrefs.SetString(key,json);
                return PCGame.Load(key);
            }finally{PlayerPrefs.DeleteKey(key);}
        }
        var old=Reload(@"{""placed"":true,""job"":-1,""layout"":{""items"":[
            {""x"":-9.85,""z"":0.54},{""x"":14},{""x"":-16.13,""z"":1.13},{""x"":-4.06,""z"":-0.58},
            {""x"":-16.5,""z"":-1.62},{""x"":-4.87,""z"":-2.36},{""x"":14,""z"":1.5,""turn"":1},{""x"":-2.66,""z"":-2.36}]}}");
        Check(old.Layout.At(Item.Display).x==Hands.DeskGuide(1).x&&old.Layout.Office(old)&&!old.Layout.Present(Item.TestDisplay,old)&&
            old.Layout.On(Item.Mouse,2,old)&&old.Layout.At(Item.Mouse).turn==1&&
            !old.Personal.disk.Connected(3),"legacy placements and missing input");
        w.StartJob(2);
        Check(h.Take(Item.ClientPC,w)&&h.Place(w,3.55f,0)&&w.os.unplugged==14,"AC only");
        TransferKit(w);
        Check(!h.Office(w)&&h.Nearest(w,1,1)==Item.Display&&w.os.AllConnected,"match original kit");
        Boot(w);
        Check(w.os.Signal&&h.Take(Item.Display,w)&&!w.os.Signal&&!w.os.Connected(1)&&w.os.InputReady,"display unplug");
        Check(h.Place(w,29.7f,2.25f,3)&&h.At(Item.Display).Table==3,"shelf monitor");
        Check(h.Take(Item.Keyboard,w)&&!w.os.InputReady&&!h.Place(w,29.7f,2.25f,3)&&h.Place(w,29.7f,2.25f,2),"shelf keyboard");
        Check(h.Take(Item.Mouse,w)&&h.Place(w,29.7f,2.25f,4),"shelf mouse");
        Check(h.Take(Item.ClientPC,w)&&h.Place(w,29.7f,2.25f,1)&&w.os.unplugged==15,"shelf PC");
        Check(h.Deliver(w,0,false)&&h.Take((Item)8,w)&&h.Place(w,24.6f,2.25f,1),"shelf box");
        Check(h.Take(Item.ClientPC,w)&&h.Place(w,3.55f,0),"retrieve PC");
        int cash=w.balance;
        for(int i=0;i<3;i++){
            Check(h.Buy(w,i)&&h.On(Hands.Catalog[i],2,w),"purchase "+i);
            cash-=Hands.Prices[i];
        }
        Check(w.balance==cash,"charged once");
        TransferKit(w,Item.TestDisplay,Item.TestKeyboard,Item.TestMouse);
        Check(h.Nearest(w,1,1)==Item.TestDisplay&&w.os.AllConnected,"office kit");
        Boot(w);
        for(int i=3;i<6;i++)Check(h.Buy(w,i)&&h.Valid(Hands.Catalog[i],h.At(Hands.Catalog[i]),w),"pro delivery");
        var saved=Reload(JsonUtility.ToJson(w));
        Check(saved.Layout.On(Item.TestDisplay,1,saved)&&saved.Layout.On(Item.ProMouse,2,saved)&&
            saved.Layout.At(Item.Display).shelf==3&&saved.Layout.At((Item)8).shelf==1,"peripheral save");
        Check(h.Take(Item.ProMouse,w)&&h.Place(w,2.25f,-2.2f)&&h.Nearest(w,1,3)==Item.ProMouse,"nearest USB device");
        Check(h.Take(Item.TestMouse,w)&&w.os.Connected(3),"unrelated pickup");
        var full=new Workshop();
        for(int i=0;i<16;i++)Check(full.Layout.Deliver(full,0,false),"fill intake");
        Check(!full.Layout.Buy(full,3)&&full.balance==1300,"no room no charge");
        Debug.Log("PASS shelf, original kit, office and Pro delivery, unplug, WinOS, migration");
    }
    static void LooseRules(){
        var w=new Workshop{balance=8000};
        var h=w.Layout;
        for(int sku=0;sku<6;sku++){
            var model=Carryable.Models[Carryable.Base(Hands.Catalog[sku])];
            Check(Resources.Load<Texture2D>("Icons/"+model)?.width==128,"3D preview "+model);
            var shop=new Workshop{balance=8000};
            var layout=shop.Layout;
            var extra=(Item)((int)Item.Copies+sku);
            Check(layout.Buy(shop,sku)&&layout.Buy(shop,sku)&&layout.On(extra,2,shop)&&
                layout.Valid(extra,layout.At(extra),shop)&&shop.balance==8000-2*Hands.Prices[sku],"duplicate delivery "+sku);
            var copy=JsonUtility.FromJson<Workshop>(JsonUtility.ToJson(shop));
            Check(copy.Layout.Take(extra,copy)&&copy.Layout.Place(copy,0,0)&&copy.Layout.On(Hands.Catalog[sku],2,copy),"independent copies");
        }
        Check(h.Take(Item.PersonalPC,w)&&h.Place(w,3.55f,0),"personal bench");
        w.Personal.open=true;
        Check(h.Extract(w,0,6)&&h.Place(w,30,2.25f,2)&&!h.Extract(w,0,6),"empty GPU slot");
        Check(h.Deliver(w,6,false)&&h.Take((Item)8,w)&&h.Unbox(h.Held)&&!h.boxes[0].packed,"physical parcel");
        var gpu=h.Held;
        h.Rotate();
        Check(h.Place(w,26,2.25f,3)&&h.Take(gpu,w)&&h.Place(w,-3,0),"shelf to table");
        string key="PCX.loose."+Guid.NewGuid();
        try{
            PlayerPrefs.SetString(key,JsonUtility.ToJson(w));w=PCGame.Load(key);h=w.Layout;
            Check(h.At(gpu).turn==1&&h.Take(gpu,w)&&h.Install(w,0)&&!h.Install(w,0)&&!h.Present(gpu,w),"install after reload");
            Check(h.Take(Item.PersonalPC,w)&&h.Place(w,-9.72f,.28f),"clear bench");
            w.StartJob(2);w.openClient=true;
            Check(h.Take(Item.ClientPC,w)&&h.Place(w,3.55f,0),"client bench");
            foreach(int slot in LoosePart.Slots){
                Check(h.Extract(w,1,slot)&&!h.Install(w,0)&&!w.CheckedPC&&!w.CanUndo,"client isolation "+slot);
                PlayerPrefs.SetString(key,JsonUtility.ToJson(w));w=PCGame.Load(key);h=w.Layout;
                Check(h.Carrying&&h.Part(h.Held).client&&!h.Stow(w),"owner after reload");
                var id=h.Held;
                Check(h.Place(w,-2,0)&&!h.Extract(w,1,slot)&&h.Take(id,w)&&h.Install(w,1)&&!h.Install(w,1),"no duplicate "+slot);
            }
            Check(h.Extract(w,1,1)&&h.Place(w,25,2.25f,4),"loose client CPU");
            w.Cancel();
            Check(!Array.Exists(h.loose,p=>p.exists&&p.client)&&h.Present(Item.Loose,w),"cancel cleanup");
        }finally{PlayerPrefs.DeleteKey(key);}
        var build=new Workshop();
        build.StartJob(0);
        h=build.Layout;
        Check(h.Take(Item.ClientPC,build)&&h.Place(build,3.55f,0)&&h.Unbox((Item)8)&&!build.Fit()&&
              h.Install(build,1)&&build.step==1,"issued board installation");
        var repair=new Workshop{done=2};
        repair.StartJob(5);repair.openClient=repair.Personal.open=true;
        h=repair.Layout;
        Check(h.Take(Item.ClientPC,repair)&&h.Place(repair,3.55f,0)&&h.Extract(repair,1,6)&&
            h.Part(h.Held).faulty&&h.Place(repair,26,2.25f,2),"faulty client GPU");
        Check(h.Take(Item.ClientPC,repair)&&h.Place(repair,14,0)&&h.Take(Item.PersonalPC,repair)&&
            h.Place(repair,3.55f,0)&&h.Take(Item.Loose,repair)&&!h.Install(repair,0)&&
            h.InstallProblem(repair,0).Contains("Неисправная")&&h.Carrying,"faulty ownership warning");
        var own=new Workshop{balance=8000};
        var ownLayout=own.Layout;
        own.Personal.open=true;
        Check(ownLayout.Take(Item.PersonalPC,own)&&ownLayout.Place(own,3.55f,0)&&
            ownLayout.Extract(own,0,1)&&ownLayout.Place(own,26,2.25f,1),"personal CPU extraction");
        Check(ownLayout.Deliver(own,1,true)&&ownLayout.Unbox((Item)8)&&!ownLayout.Install(own,0)&&
            ownLayout.InstallProblem(own,0).Contains("сокет")&&ownLayout.Stow(own)&&
            ownLayout.Take(Item.Loose,own)&&ownLayout.Install(own,0)&&own.Personal.Original(1),"socket and original CPU");
        Debug.Log("PASS physical unpack, extraction, owner, installation, save, repeated purchases");
    }
    static void KitchenRules(Kitchen k,Transform room){
        var w=new Workshop();
        Check(k.Use(Kitchen.Target.Kettle,w,null)&&!k.Use(Kitchen.Target.Mug,w,null),"boiling");
        k.Tick(2.4f,null);
        Check(k.Boiling&&!k.Ready,"coffee early");
        k.Tick(.12f,null);
        Check(k.Ready&&k.Use(Kitchen.Target.Mug,w,null)&&!k.Ready&&w.energySeconds==300,"coffee");
        w.SpendEnergy(34);w.Drink();
        Check(w.energySeconds==300&&w.ScrewSpeed==1.3f&&w.InstallSpeed==1.25f,"refresh without stacking");
        foreach(var op in new[]{OSOperation.Program,OSOperation.Install,OSOperation.Scan}){
            var os=new VirtualOS{operation=op};
            os.Advance(w,.6f);
            float fraction=op==OSOperation.Install?.25f:op==OSOperation.Program?.6f:.3f;
            Check(Mathf.Approximately(os.progress,fraction),"buff "+op);
        }
        w=JsonUtility.FromJson<Workshop>(JsonUtility.ToJson(w));
        Check(w.energySeconds==300,"coffee save");
        w.SpendEnergy(301);
        Check(w.InstallSpeed==1&&w.ScrewSpeed==1,"coffee expiry");
        var plate=room.Find("living/Plate");
        Quaternion rest=plate.localRotation;
        Check(k.Use(Kitchen.Target.Oven,w,null),"oven on");
        k.Tick(1.5f,null);
        Check(k.Heating&&Quaternion.Angle(plate.localRotation,rest)>90,"turntable");
        k.Tick(1.51f,null);
        Check(!k.Heating,"oven off");
        var clockBounds=room.Find("wall_clock/Body").GetComponent<Renderer>().bounds;
        Check(clockBounds.size.x>2.36f&&clockBounds.size.x<2.86f&&clockBounds.min.y>13.08f&&
            Mathf.Abs(clockBounds.center.x+31.7f)<.1f,"compact clock above entrance");
        for(w.done=0;w.done<3;w.done++){
            k.SetHour(w.Hour);
            Check(room.Find("wall_clock/Hour"+w.Hour).gameObject.activeSelf&&w.WorkTime==w.Hour.ToString("00")+":00","clock");
        }
        var h=w.Layout;
        h.loose[0]=new LoosePart{exists=true,faulty=true,slot=6,position=new Placement(25.2f,2.25f,0,1)};
        Check(h.Take(Item.Loose,w)&&!h.SellHeld(w)&&!h.Stow(w)&&h.Discard()&&!h.Discard(),"discard only once");
        Check(h.Deliver(w,6,true)&&h.Unbox((Item)8)&&!h.Discard(),"own GPU");
        int cash=w.balance;
        Check(h.SellHeld(w)&&!h.SellHeld(w)&&w.balance==cash+PartCatalog.Get(6,true).price*65/100,"used sale");
        StartAtBench(w,2);w.openClient=true;
        Check(h.Extract(w,1,6)&&!h.SellHeld(w)&&!h.Discard()&&h.Install(w,1),"protect good client GPU");
        Debug.Log("PASS kitchen, energy timers, 5 real-time lamps, clock, discard, resale and client protection");
    }
    static void GarageRules(){
        Vector3 Pos(float x,float z)=>new Vector3(x,7.3f,z);
        Vector3 Move(Vector3 p,float x,float z)=>PCGame.WalkStep(p,new Vector3(x,0,z));
        var start=Pos(-1.4f,-24.6f);
        var aisle=Move(start,-21,0);
        Check(Move(aisle,-20,0)==Pos(-28.3f,-24.6f),"sink stop");
        Check(Move(aisle,0,-28)==Pos(-22.4f,-46),"path to sofa");
        Check(Move(Pos(2,-38),-20,0)==Pos(-1.7f,-38),"coffee table");
        Check(Move(Pos(-12,-22),0,-30)==Pos(-12,-25.1f),"TV stand");
        Check(Move(Pos(30,-22),0,29)==Pos(30,-2.5f),"storage rack");
        Check(Move(Pos(-33,-10),0,20)==Pos(-33,-6.1f),"bin");
        Check(Move(Pos(30,-22),20,-60)==Pos(33.4f,-56.3f),"far wall");
        Check(Move(Pos(-28.3f,-26),-1,1)==Pos(-28.3f,-25),"slide at kitchen");

        string[] ids={"main","bench","cozy"};
        int[] old=Array.ConvertAll(ids,id=>PlayerPrefs.GetInt("garage.light."+id,-1));
        int power=PlayerPrefs.GetInt(LivingProps.PowerKey,-1),channel=PlayerPrefs.GetInt(LivingProps.ChannelKey,-1);
        var room=Garage.Build(false);
        try{
            var switches=room.GetComponentsInChildren<LightSwitch>();
            var lamps=room.GetComponentsInChildren<Light>();
            Check(switches.Length==3&&lamps.Length==5,"garage light count");
            foreach(var lamp in lamps)Check((lamp.type==LightType.Point||lamp.type==LightType.Spot)&&
                lamp.lightmapBakeType==LightmapBakeType.Realtime,"realtime lamp");
            var main=switches[0];
            float day=RenderSettings.ambientIntensity,gloss=RenderSettings.reflectionIntensity;
            var probe=UnityEngine.Object.FindAnyObjectByType<ReflectionProbe>();
            main.Set(false);main.Animate(.16f);
            float mid=RenderSettings.ambientIntensity;
            main.Animate(.2f);
            Check(day>mid&&mid>RenderSettings.ambientIntensity&&RenderSettings.reflectionIntensity<gloss*.2f&&
                (!probe||probe.intensity<.1f),"evening transition");
            main.Set(true);main.Animate(.36f);
            Check(Mathf.Approximately(RenderSettings.ambientIntensity,day)&&(!probe||probe.intensity==1),"restore light");
            KitchenRules(room.GetComponentInChildren<LivingProps>().kitchen,room.transform);
            void State(int off){
                foreach(var lamp in lamps){
                    if(lamp.name=="Moonlight"){Check(lamp.enabled,"moonlight");continue;}
                    int group=lamp.name=="Overhead"?0:lamp.name=="Task"?1:2;
                    Check(lamp.enabled==(group!=off)&&lamp.shadows==LightShadows.None,lamp.name);
                }
                var block=new MaterialPropertyBlock();
                int seen=0;bool taskBulb=false;
                foreach(var r in room.GetComponentsInChildren<Renderer>()){
                    var mats=r.sharedMaterials;
                    for(int i=0;i<mats.Length;i++){
                        string name=mats[i].name;
                        int group=name=="Ceiling"?0:name=="Warm"||name=="TaskBulb"?1:name=="Neon"||name=="Shade"?2:-1;
                        if(group<0)continue;
                        seen|=1<<group;
                        taskBulb|=name=="TaskBulb";
                        r.GetPropertyBlock(block,i);
                        Check((block.GetColor("_EmissionColor").maxColorComponent>0)==(group!=off),name+" emission");
                    }
                }
                Check(seen==7&&taskBulb,"missing light covers");
            }
            State(-1);
            for(int i=0;i<3;i++){
                var button=switches[i];
                var rocker=button.transform.Find("Rocker");
                var before=rocker.localRotation;
                button.Set(false,true);State(i);
                button.Animate(.05f);
                Check(Quaternion.Angle(before,rocker.localRotation)>2,"rocker motion");
                Check(PlayerPrefs.GetInt("garage.light."+ids[i])==0,"switch save");
                button.Set(true,true);button.Animate(.2f);State(-1);
                Check(PlayerPrefs.GetInt("garage.light."+ids[i])==1,"switch restore");
            }
            var tv=room.GetComponentInChildren<LivingProps>();
            Check(!tv.On&&tv.Caption=="Выкл","TV standby");
            tv.Power(true);
            for(int i=0;i<5;i++){
                Check(tv.On&&tv.Channel==i%3,"TV channel "+i);
                tv.Next(true);
            }
            tv.Power(true);tv.Next(true);
            Check(!tv.On&&tv.Channel==2&&PlayerPrefs.GetInt(LivingProps.PowerKey)==0,"TV standby save");
            tv.Power(true);
            switches[1].Set(false,true);
            var reload=Garage.Build();
            try{
                var savedTV=reload.GetComponentInChildren<LivingProps>();
                Check(savedTV.On&&savedTV.Caption=="Ночной город","TV restore");
                var restored=reload.GetComponentsInChildren<LightSwitch>();
                Check(restored[0].On&&!restored[1].On&&restored[2].On,"light reload");
            }finally{UnityEngine.Object.DestroyImmediate(reload);}
        }finally{
            UnityEngine.Object.DestroyImmediate(room);
            if(power<0)PlayerPrefs.DeleteKey(LivingProps.PowerKey);else PlayerPrefs.SetInt(LivingProps.PowerKey,power);
            if(channel<0)PlayerPrefs.DeleteKey(LivingProps.ChannelKey);else PlayerPrefs.SetInt(LivingProps.ChannelKey,channel);
            for(int i=0;i<3;i++){
                string key="garage.light."+ids[i];
                if(old[i]<0)PlayerPrefs.DeleteKey(key);else PlayerPrefs.SetInt(key,old[i]);
            }
            PlayerPrefs.Save();
        }
        var w=JsonUtility.FromJson<Workshop>(@"{""day"":2,""done"":5,""job"":0,""step"":3,""balance"":900,""spent"":400,""room"":1,""workers"":1,""debt"":10}");
        w.RestoreOS();
        Check(w.WorkTime=="15:00"&&w.Upkeep==115&&w.Premium&&w.ScrewSpeed==1&&w.mailReadDay==0,"v0.5.0 shift");
        int first=w.MailJob(0),fee=w.Fee(0);
        string layout=JsonUtility.ToJson(w.Layout);
        w.Rest();
        w=JsonUtility.FromJson<Workshop>(JsonUtility.ToJson(w));
        Check(w.day==3&&w.done==5&&w.balance==785&&w.WorkTime=="09:00"&&w.Upkeep==0&&w.MailJob(0)!=first,"rest / daily fees");
        Check(w.job==0&&w.step==3&&w.spent==400&&w.Fee(0)==fee&&w.Premium&&JsonUtility.ToJson(w.Layout)==layout,"rest / order");
        w.Cancel();
        Check(!w.Premium&&w.balance==1185,"rest / refund");
        w.done+=2;
        Check(w.Upkeep==115&&w.WorkTime=="15:00","rest / next shift");
        Debug.Log("PASS garage collision paths, switches, TV, PlayerPrefs, v0.5.0 rest and order");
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
        LegacySaves();
        DiagnosticRules();
        SprintRules();
        FinalPolish();
        HandsRules();
        DeliveryRules();
        ReleaseRules();
        Check(PlayerSettings.bundleVersion=="0.7.0"&&PlayerSettings.Android.bundleVersionCode==7,"version");
        var shift=new Workshop();
        Check(shift.WorkTime=="09:00","shift start");
        shift.done=2;
        Check(shift.WorkTime=="15:00","shift afternoon");
        WinOSRules();
        var dustShader=Resources.Load<Shader>("DustSurface");
        Check(dustShader&&!ShaderUtil.ShaderHasError(dustShader),"dust shader");
        DustRules();
        SoundRules();
        var pipeline=UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline as UnityEngine.Rendering.Universal.UniversalRenderPipelineAsset;
        Check(PlayerSettings.colorSpace==ColorSpace.Linear&&pipeline&&pipeline.useSRPBatcher,"SRP Batcher");
        var hands=Resources.Load<GameObject>("Models/Workshop/hands_fp");
        int triangles=0;
        var palms=hands.GetComponentsInChildren<SkinnedMeshRenderer>();
        foreach(var f in palms){
            var mesh=f.sharedMesh;
            for(int i=0;i<mesh.subMeshCount;i++)triangles+=(int)mesh.GetIndexCount(i)/3;
            Check(mesh.blendShapeCount==6,"WebXR hand poses "+f.name);
        }
        Check(palms.Length==2&&triangles>0&&triangles<=12000,"hand geometry");
        var inventory=new Hands();
        void Russian(Item item){
            Check(!System.Text.RegularExpressions.Regex.IsMatch(inventory.Label(item),"[a-zA-Z]"),"Russian HUD "+item);
        }
        foreach(var slot in LoosePart.Slots){
            inventory.loose[0]=new LoosePart{slot=slot,high=true};
            inventory.boxes[0]=new PartBox{slot=slot,high=true};
            Russian(Item.Loose);Russian((Item)8);
        }
        Russian(Item.ProDisplay);Russian(Item.ProKeyboard);Russian(Item.ProMouse);
        PCModels.ValidateRoom();
        GarageRules();
        PeripheralRules();
        LooseRules();
        Catalog();
        HardwareRules();
        EconomyRules();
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
        w.balance=2599;Check(!w.Invest(),"investment threshold");
        w.balance++;Check(w.Invest()&&w.balance==0&&w.Hire()&&!w.Hire(),"business");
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
        Check(probes.Length==1&&probes[0].customBakedTexture&&probes[0].customBakedTexture.width==256,"reflection");
        Check(RenderSettings.sun&&RenderSettings.sun.shadows==LightShadows.Soft,"main shadows");
        var volume=UnityEngine.Object.FindAnyObjectByType<UnityEngine.Rendering.Volume>();
        Check(volume&&volume.isGlobal&&volume.sharedProfile.TryGet(out UnityEngine.Rendering.Universal.Tonemapping tone)&&
            tone.mode.value==UnityEngine.Rendering.Universal.TonemappingMode.ACES&&
            volume.sharedProfile.TryGet(out UnityEngine.Rendering.Universal.Bloom bloom)&&bloom.intensity.value<=.33f&&bloom.threshold.value>=1.25f&&
            volume.sharedProfile.TryGet(out UnityEngine.Rendering.Universal.ColorAdjustments color)&&color.contrast.value>=8&&
            volume.sharedProfile.TryGet(out UnityEngine.Rendering.Universal.Vignette vignette)&&vignette.intensity.value<=.18f,"garage grade");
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
    static void CheckLayout(string screen,RectTransform host){
        var corners=new Vector3[4];
        Rect Frame(RectTransform item){
            item.GetWorldCorners(corners);
            var min=host.InverseTransformPoint(corners[0])-new Vector3(host.rect.xMin,host.rect.yMin);
            var max=host.InverseTransformPoint(corners[2])-new Vector3(host.rect.xMin,host.rect.yMin);
            return Rect.MinMaxRect(min.x,min.y,max.x,max.y);
        }
        var safe=UnityEngine.Object.FindAnyObjectByType<PCGame>().PreviewSafe;
        var seen=new System.Collections.Generic.List<(Rect bounds,string name)>();
        bool settings=screen.StartsWith("Layout Settings ")||screen.StartsWith("V7_Settings_");
        if(settings){
            int sliders=host.GetComponentsInChildren<UnityEngine.UI.Slider>().Length;
            Check(sliders==(host.Find("Без звука")?4:host.Find("Вибрация")?1:0),screen+" slider count");
        }
        foreach(var button in host.GetComponentsInChildren<UnityEngine.UI.Selectable>()){
            if(button is not UnityEngine.UI.Button&&!(settings&&button is UnityEngine.UI.Slider))continue;
            var rect=Frame((RectTransform)button.transform);
            if(button.GetComponentInParent<UnityEngine.UI.ScrollRect>() is {} list){
                var mask=Frame(list.viewport);
                rect=Rect.MinMaxRect(Mathf.Max(rect.xMin,mask.xMin),Mathf.Max(rect.yMin,mask.yMin),
                    Mathf.Min(rect.xMax,mask.xMax),Mathf.Min(rect.yMax,mask.yMax));
                if(rect.width<=0||rect.height<=0)continue;
            }
            Check(rect.xMin>=safe.xMin-1&&rect.yMin>=safe.yMin-1&&rect.xMax<=safe.xMax+1&&rect.yMax<=safe.yMax+1,
                screen+" outside safe area "+button.name+" "+rect+" safe "+safe);
            foreach(var other in seen){
                float x=Mathf.Min(rect.xMax,other.bounds.xMax)-Mathf.Max(rect.xMin,other.bounds.xMin);
                float y=Mathf.Min(rect.yMax,other.bounds.yMax)-Mathf.Max(rect.yMin,other.bounds.yMin);
                Check(x<1||y<1,screen+" overlapping "+button.name+" / "+other.name+" "+x+" x "+y);
            }
            seen.Add((rect,button.name));
        }
        foreach(var text in host.GetComponentsInChildren<UnityEngine.UI.Text>()){
            if(text.canvasRenderer.cull||string.IsNullOrEmpty(text.text))continue;
            Check(text.cachedTextGenerator.characterCountVisible>=text.text.TrimEnd().Length,screen+" clipped "+text.text);
        }
        Check(seen.Count>=3,"empty layout "+screen);
        Debug.Log("PASS layout "+screen+" "+seen.Count);
    }
    static void CheckChassis(string screen){
        var pc=GameObject.Find("PC • Orion").transform;
        Bounds Envelope(Transform group){
            Check(group&&group.gameObject.activeInHierarchy,"missing mesh "+screen);
            bool first=true;
            var bounds=new Bounds();
            foreach(var filter in group.GetComponentsInChildren<MeshFilter>()){
                if(filter.name=="Nameplate")continue;
                var m=pc.worldToLocalMatrix*filter.transform.localToWorldMatrix;
                foreach(var v in filter.sharedMesh.vertices){
                    var point=m.MultiplyPoint3x4(v);
                    if(first){bounds=new Bounds(point,Vector3.zero);first=false;}
                    else bounds.Encapsulate(point);
                }
            }
            Check(!first,group.name);
            return bounds;
        }
        if(screen=="V7_PC_Era2008_Fixed"){
            var hdd=Envelope(pc.Find("HD drive_hdd"));
            var mb=Envelope(pc.Find("HD mb_classic"));
            Check(hdd.min.x>mb.max.x&&hdd.max.x<1.95f&&hdd.min.y>1.06f,"drive cage "+hdd+" vs "+mb);
            var atx=Array.Find(pc.GetComponentsInChildren<MeshFilter>(),f=>f.name=="ATX");
            Check(atx&&hdd.max.y<Envelope(atx.transform).min.y,"HDD clear of power loom");
            void CheckMatte(Renderer renderer){
                var block=new MaterialPropertyBlock();
                var materials=renderer.sharedMaterials;
                for(int i=0;i<materials.Length;i++){
                    if(materials[i].name is "Ink" or "Paper")continue;
                    renderer.GetPropertyBlock(block,i);
                    float gloss=block.GetFloat("_Smoothness");
                    Check(gloss>0&&gloss<=.1f&&block.GetColor("_EmissionColor").maxColorComponent==0,"matte "+renderer.name+" "+materials[i].name);
                }
            }
            CheckMatte(atx.GetComponent<Renderer>());
            foreach(var renderer in pc.Find("HD drive_hdd").GetComponentsInChildren<MeshRenderer>())
                if(renderer.name!="Nameplate")CheckMatte(renderer);
            Check(!pc.Find("Intake RGB").GetComponent<Light>().enabled,"office intake glare");
            Debug.Log($"PASS geometry HDD clearance {(hdd.min.x-mb.max.x)*100:F1} mm");
        }else{
            var side=Array.FindAll(pc.GetComponentsInChildren<MeshFilter>(),f=>f.name.StartsWith("FanBlade_Side"));
            Check(side.Length==2,"two side fans");
            float a=pc.InverseTransformPoint(side[0].transform.position).y,b=pc.InverseTransformPoint(side[1].transform.position).y;
            var cable=Array.Find(pc.GetComponentsInChildren<MeshFilter>(),f=>f.name=="ATX");
            Check(cable&&cable.GetComponent<Renderer>().enabled&&Envelope(cable.transform).min.z<-.5f,"visible ATX 24-pin");
            var rad=Array.Find(pc.GetComponentsInChildren<MeshFilter>(),f=>f.name=="Radiator");
            Check(rad&&Mathf.Min(a,b)-.5f>1.06f&&Mathf.Max(a,b)+.5f<Envelope(rad.transform).min.y&&Mathf.Abs(a-b)>1,
                "side fan clearance "+a+" "+b);
            Debug.Log("PASS geometry two side fans and ATX harness");
        }
    }
    static int peakScene;
    static void CheckScreen(string screen,RectTransform host){
        if(screen.StartsWith("Layout ")||screen.StartsWith("HandsV6_")||screen.StartsWith("V7_Settings_")||screen.StartsWith("V7_HUD_")||screen.StartsWith("V7_WinOS_")||screen=="BazaarV5")CheckLayout(screen,host);
        if(screen=="V7_Final_MailEconomy"){
            var labels=host.GetComponentsInChildren<UnityEngine.UI.Text>();
            foreach(string text in new[]{"Бюджет на детали   $408","Чистая оплата работы","+$115","+$42","+$45"})
                Check(Array.Exists(labels,t=>t.text==text),"mail "+text);
        }
        if(screen=="V7_HUD_Garage_Clean")
            Check(UnityEngine.Object.FindAnyObjectByType<PCGame>().PreviewDeskClear,"garage labels and wiring hidden at monitor");
        if(screen=="V7_PC_Era2008_Fixed"||screen=="V7_PC_Era2026_Fixed")CheckChassis(screen);
        if(screen=="Layout Debt 20x9"||screen=="Layout Debt 16x9")
            Check(Array.Exists(host.GetComponentsInChildren<UnityEngine.UI.Text>(),t=>t.text=="Списание по займу   $18 / день"),"active debt");
        if(screen=="V7_EraProgressUI")
            Check(Array.Exists(host.GetComponentsInChildren<UnityEngine.UI.Text>(),t=>t.text=="Нет активного долга · при займе $22 / день"),"zero debt");
        if(screen=="V7_WinOS_ShopScroll"||screen=="V7_WinOS_MailOrders"||screen=="BazaarV5"){
            var scroller=host.GetComponentInChildren<UnityEngine.UI.ScrollRect>();
            Check(scroller&&scroller.vertical&&!scroller.horizontal&&scroller.verticalScrollbar&&
                scroller.content.rect.height>scroller.viewport.rect.height,"vertical scroll "+screen);
        }
        if(screen.StartsWith("HandsV6_")){
            foreach(var palm in UnityEngine.Object.FindObjectsByType<SkinnedMeshRenderer>()){
                if(palm.gameObject.layer!=28)continue;
                int active=0;
                for(int i=0;i<palm.sharedMesh.blendShapeCount;i++)if(palm.GetBlendShapeWeight(i)>0)active++;
                Check(active<=1&&palm.GetBlendShapeWeight(4)==0,"overlapping grip "+screen);
            }
        }
        if(screen=="InspectBurnedPart"){
            var part=Array.Find(UnityEngine.Object.FindObjectsByType<Carryable>(),p=>p.damaged);
            Check(part&&part.transform.Find("Прогар")&&part.gameObject.layer==28&&
                !GameObject.Find("Placement preview"),"360 inspection and damage");
        }
        if(screen=="HandToolAction"||screen.StartsWith("HandDriver")){
            Check(UnityEngine.Object.FindObjectsByType<SkinnedMeshRenderer>().Length==0,"bench tools without hands");
            if(screen=="HandToolAction"){
                Check(GameObject.Find("Garage/workbench/AirCan")&&GameObject.Find("Air jet"),"air can and jet");
                var pc=GameObject.Find("PC • Orion").transform;
                var panel=Array.Find(pc.GetComponentsInChildren<Renderer>(),r=>r.name=="GlassPanel");
                Check(panel&&panel.gameObject.activeInHierarchy&&Mathf.Abs(panel.bounds.center.x-pc.position.x)>3.5f&&
                    Mathf.Abs(panel.bounds.min.y)<.22f,"panel on workbench");
            }
        }
        if(screen=="GarageDarkMoodV2")
            Check(GameObject.Find("Новое письмо")&&GameObject.Find("Hour9")&&RenderSettings.ambientIntensity<.2f,"clock and mail");

        if(screen=="HandsV6_Final_CPU"||screen=="LoosePartsTable"){
            var cpu=GameObject.Find("Loose cpu");
            Check(cpu&&Mathf.Abs(cpu.transform.lossyScale.x-10)<.001f&&
                Mathf.Abs(cpu.transform.GetChild(0).lossyScale.x-10*39f/61f)<.001f,"CPU 1:1 "+screen);
        }
        int total=0;
        foreach(var f in UnityEngine.Object.FindObjectsByType<MeshFilter>()){
            var mesh=f.sharedMesh;
            if(!mesh||!f.TryGetComponent<Renderer>(out var r)||!r.enabled)continue;
            for(int i=0;i<mesh.subMeshCount;i++)total+=(int)mesh.GetIndexCount(i)/3;
        }
        foreach(var skin in UnityEngine.Object.FindObjectsByType<SkinnedMeshRenderer>()){
            if(!skin.enabled||!skin.sharedMesh)continue;
            for(int i=0;i<skin.sharedMesh.subMeshCount;i++)total+=(int)skin.sharedMesh.GetIndexCount(i)/3;
        }
        foreach(var line in UnityEngine.Object.FindObjectsByType<LineRenderer>())
            if(line.enabled)total+=2*(line.positionCount-1);
        if(screen=="V7_PC_Era2026_AIO"||screen=="FullBench"){
            var root=GameObject.Find("PC • Orion").transform;
            foreach(string name in new[]{"Radiator","Hose0","Hose1","FanBlade_Rad2","FanBlade_GPU2"}){
                Check(Array.Exists(root.GetComponentsInChildren<MeshFilter>(),f=>f.name==name),"HD component "+name);
            }
        }
        if(screen=="V7_PC_Era2026_AIO"||screen=="FullGarage"||screen=="FullBench"||screen=="FullInventory")Debug.Log($"Measured {screen} {total}/150000 triangles");
        Check(total<=150000,screen+" active scene triangles "+total);
        peakScene=Math.Max(peakScene,total);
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
            var data=profile.rendererDataList[2-id];
            var ao=data.rendererFeatures.Find(f=>f is UnityEngine.Rendering.Universal.ScreenSpaceAmbientOcclusion);
            var camera=Camera.main.GetComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>();
            Check(camera.scriptableRenderer==profile.GetRenderer(2-id),screen+" renderer");
            Check((ao&&ao.isActive)==(id>0)&&profile.msaaSampleCount==(1<<id)&&
                profile.mainLightShadowmapResolution==(512<<id)&&PlayerPrefs.GetInt("graphics",-1)==id,screen+" quality");
            if(ao)Check(new SerializedObject(ao).FindProperty("m_Settings.Downsample").boolValue==(id==1),screen+" SSAO");
            Check(profile.useSRPBatcher&&Mathf.Approximately(profile.renderScale,new[]{.75f,.9f,1f}[id]),screen);
        }
        if(screen=="ReceiptV4"){
            var labels=new System.Collections.Generic.HashSet<string>();
            foreach(var t in host.GetComponentsInChildren<UnityEngine.UI.Text>())labels.Add(t.text);
            foreach(string label in new[]{"Продолжить","Чистая прибыль","Итоговый баланс","+$143","$893"})
                Check(labels.Contains(label),"receipt "+label);
        }
        if(screen!="WorkbenchV4"&&screen!="CardsWide")return;
        var shelf=host.GetComponentInChildren<UnityEngine.UI.ScrollRect>();
        Check(shelf&&shelf.content.childCount>=2,"shelf options "+screen);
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
        int graphics=PlayerPrefs.GetInt("graphics",-1);
        try{
            try{UnityEngine.Object.FindAnyObjectByType<PCGame>().Preview(CheckScreen);}
            finally{
                if(graphics<0)PlayerPrefs.DeleteKey("graphics");
                else PlayerPrefs.SetInt("graphics",graphics);
                PlayerPrefs.Save();
            }
            Debug.Log($"PASS active scene peak {peakScene}/150000 triangles");
            Debug.Log("PASS UI and rendering, graphics presets, camera views, receipt and responsive shelf");
            EditorApplication.Exit(0);
        }catch(Exception e){Debug.LogException(e);EditorApplication.Exit(1);}
    }
}
