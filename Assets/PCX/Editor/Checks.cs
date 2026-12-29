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
                        foreach(int id in new[]{8,9})
                            Check(build>w.Labor(7)&&w.Labor(7)>=w.Labor(id)&&w.Labor(id)>repair&&repair>service,"tuning labor "+label+fault);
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
                Check(w.Awarded(0)==(job==0),"build diploma");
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
            Check(w.Awarded(5)&&w.Awarded(1),"year and order diplomas");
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
        Check(SoundFX.Names.Length==28,"effect list");
        string credits=System.IO.File.ReadAllText("Assets/Audio/MUSIC_CREDITS.txt");
        Check(credits.Contains("creativecommons.org/publicdomain/zero/1.0/")&&
            credits.Split("https://opengameart.org/sites/default/files/").Length==5,"music licenses and files");
        foreach(string name in SoundFX.Names){
            var clip=Resources.Load<AudioClip>("Audio/"+name);
            Check(clip&&clip.length>.02f&&clip.loadState!=AudioDataLoadState.Failed,name);
            var importer=(AudioImporter)AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(clip));
            var settings=importer.GetOverrideSampleSettings("Android");
            bool stream=SoundFX.Stream(name);
            bool music=name.StartsWith("radio_");
            if(music){
                Check(stream&&credits.Contains(name)&&importer.assetPath.EndsWith(".ogg")&&clip.channels==2&&
                    clip.frequency==44100&&clip.length>=90&&clip.length<=210&&settings.quality>=.60f&&settings.quality<=.65f,"CC0 recording "+name);
                Debug.Log($"PASS RC3 {name} {clip.length:F2}s stereo {clip.frequency} Hz Streaming q={settings.quality}");
            }
            Check((name.StartsWith("radio_")||clip.channels==1)&&settings.compressionFormat==AudioCompressionFormat.Vorbis&&
                settings.loadType==(stream?AudioClipLoadType.Streaming:AudioClipLoadType.DecompressOnLoad)&&
                Mathf.Abs(settings.quality-(music?.62f:stream?.5f:.55f))<.02f&&settings.preloadAudioData!=stream,name+" Android import");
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
            mix.radio=true;
            fx.Loops(false,false,false,false,true);fx.Tick(1.2f);
            var menu=Find("radio_menu");
            Check(menu.volume==mix.Output(2)&&radio.volume==0,"menu music");
            fx.Loops(false,false,true);fx.Tick(.6f);
            Check(menu.volume>0&&Mathf.Approximately(menu.volume,radio.volume),"1.2 s crossfade");
            fx.Tick(.6f);fx.Duck(.4f);fx.Tick(.2f);
            Check(fx.DuckGain==.5f&&Mathf.Approximately(radio.volume,mix.Output(2)*.5f),"duck");
            fx.Apply(mix,true);fx.Tick(1);
            Check(fx.Muted&&radio.volume==0&&fx.DuckGain==.5f,"background freezes fade");
            fx.Apply(mix);fx.Tick(.3f);fx.Tick(1);
            foreach(int station in new[]{3,1,2}){
                mix.station=station;fx.Loops(false,false,true);fx.Tick(1.2f);
                Check(fx.Track==station&&fx.DuckGain==1,"station and duck release");
            }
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
        Debug.Log("PASS 28 audio clips, Android imports, crossfade, duck, resume, channel levels, preferences and mute");
    }
    static void WinOSRules(){
        foreach(var (year,version) in new[]{(2008,7),(2011,7),(2012,7),(2013,8),(2014,8),(2015,10),(2018,10),(2020,10),(2021,11),(2024,11),(2026,11)}){
            var w=new Workshop{startYear=year};
            Check(PCGame.WinVersion(year)==version&&w.CurrentYear==PartCatalog.Era(year),"WinOS era "+year);
            string key="Textures/OS/win"+version;
            var map=Resources.Load<Texture2D>(key);
            Check(map&&map.width==512&&map.height==512,key);
            var importer=(TextureImporter)AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(map));
            var android=importer.GetPlatformTextureSettings("Android");
            importer.GetSourceTextureWidthAndHeight(out int originalWidth,out int originalHeight);
            Check(originalWidth==512&&originalHeight==288&&importer.npotScale==TextureImporterNPOTScale.ToLarger&&
                android.overridden&&android.format==TextureImporterFormat.ASTC_6x6,"ASTC "+key);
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
        long bytes=0,heroBytes=0,bakeBytes=0;
        int maps=0,hero=0,props=0,bakes=0;
        foreach(string guid in AssetDatabase.FindAssets("t:Texture2D",new[]{"Assets/PCX/Resources/Textures"})){
            string path=AssetDatabase.GUIDToAssetPath(guid);
            var t=(TextureImporter)AssetImporter.GetAtPath(path);
            t.GetSourceTextureWidthAndHeight(out int width,out int height);
            var android=t.GetPlatformTextureSettings("Android");
            bool normal=path.EndsWith("_normal.png",StringComparison.OrdinalIgnoreCase);
            bool bake=path.EndsWith("_Occlusion.png");
            bool mask=path.EndsWith("_AO.png")||path.EndsWith("_Metallic.png")||path.EndsWith("_MetallicSmoothness.png");
            string mapId=System.IO.Path.GetFileNameWithoutExtension(path).Replace("_normal","");
            bool small=mapId is
                "psu" or "keycaps" or "rubber" or "drive_label" or "flash_label" or "ihs" or "plastic" or "braid";
            int size=mask||bake||small?512:normal?Math.Min(1024,width):width;
            var expected=mask||bake||small?TextureImporterFormat.ASTC_8x8:
                normal?TextureImporterFormat.ASTC_5x5:TextureImporterFormat.ASTC_6x6;
            Check((width is 512 or 1024 or 2048)&&t.mipmapEnabled&&!t.isReadable&&android.overridden&&
                android.maxTextureSize==size&&android.format==expected&&
                (t.textureType==TextureImporterType.NormalMap)==normal&&t.sRGBTexture==!(normal||mask||bake)&&
                t.anisoLevel==PCModels.MapAniso(mapId)&&t.filterMode==FilterMode.Bilinear&&t.mipMapBias==(PCModels.MapAniso(mapId)==4&&!normal?-.35f:0)&&
                (!normal||android.compressionQuality==100),path);
            // ASTC uses 16 bytes per block, even for the last sub-block mip levels.
            int block=android.format==TextureImporterFormat.ASTC_8x8?8:normal?5:6;
            int wAndroid=android.maxTextureSize,hAndroid=height*wAndroid/width;
            if(t.npotScale==TextureImporterNPOTScale.ToLarger)hAndroid=Mathf.NextPowerOfTwo(hAndroid);
            Check(Mathf.IsPowerOfTwo(hAndroid),path+" NPOT mip chain may fall back to RGBA32");
            if(EditorUserBuildSettings.activeBuildTarget==BuildTarget.Android){
                var actual=AssetDatabase.LoadAssetAtPath<Texture2D>(path);
                // The Windows editor decompresses ASTC to RGBA32 on desktop GPUs without ASTC support.
                var format=block==8?TextureFormat.ASTC_8x8:block==5?TextureFormat.ASTC_5x5:TextureFormat.ASTC_6x6;
                Check(actual.width==wAndroid&&actual.height==hAndroid&&actual.mipmapCount>1&&
                    (actual.format==format||!SystemInfo.SupportsTextureFormat(format)&&actual.format==TextureFormat.RGBA32),
                    path+" Android import "+actual.width+"x"+actual.height+" "+actual.format);
            }
            long cost=0;
            for(int mw=wAndroid,mh=hAndroid;;mw=Math.Max(1,mw/2),mh=Math.Max(1,mh/2)){
                cost+=16L*((mw+block-1)/block)*((mh+block-1)/block);
                if(mw==1&&mh==1)break;
            }
            if(bake){bakes++;bakeBytes+=cost;}
            if(path.EndsWith("_Metallic.png")&&width==1024)props++;
            if(wAndroid==2048){
                Check(!normal&&!mask&&!bake&&t.anisoLevel==PCModels.MapAniso(mapId),"2K albedo "+path);
                hero++;heroBytes+=cost;
            }
            bytes+=cost;
            maps++;
        }
        void Pbr(string folder,string names,int size){
            foreach(string id in names.Split(' ')){
                var m=Resources.Load<Material>("Models/"+folder+"/"+id);
                Check(m&&m.IsKeywordEnabled("_NORMALMAP")&&m.IsKeywordEnabled("_METALLICSPECGLOSSMAP")&&
                    m.IsKeywordEnabled("_OCCLUSIONMAP")&&!m.IsKeywordEnabled("_SMOOTHNESS_TEXTURE_ALBEDO_CHANNEL_A"),id+" Lit");
                string set=null;
                foreach(string slot in new[]{"_BaseMap","_BumpMap","_MetallicGlossMap","_OcclusionMap"}){
                    var map=m.GetTexture(slot);
                    Check(map&&map.mipmapCount>1,id+slot);
                    var t=(TextureImporter)AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(map));
                    t.GetSourceTextureWidthAndHeight(out int sourceWidth,out int sourceHeight);
                    Check(sourceWidth==size&&sourceHeight==size&&t.sRGBTexture==(slot=="_BaseMap")&&
                        (t.textureType==TextureImporterType.NormalMap)==(slot=="_BumpMap"),id+slot+" import");
                    if(slot=="_BaseMap")set=map.name switch {"pcb_albedo"=>"pcb","throw"=>"linen",_=>map.name};
                    if(slot=="_BumpMap")Check(map.name==set+"_normal",id+" normal");
                    if(slot=="_MetallicGlossMap")Check(map.name==set+"_Metallic"&&t.DoesSourceTextureHaveAlpha(),id+" smoothness");
                    if(slot=="_OcclusionMap")Check(map.name==set+"_AO",id+" AO");
                }
            }
        }
        var plates=Resources.Load<Texture2D>("Data/plates");
        Check(plates.anisoLevel==4&&plates.mipMapBias==-.35f&&plates.mipmapCount>1,"model label sampling");
        var wall=Resources.Load<Material>("Models/Workshop/Wall");
        Check(wall.GetTexture("_BaseMap").anisoLevel==2&&wall.GetTexture("_BumpMap").anisoLevel==2&&
            wall.GetFloat("_BumpScale")>1&&wall.GetTextureScale("_BaseMap")==Vector2.one*.72f,"painted wall detail");
        Pbr("PC","PCB Alloy Powder Vent Copper Gold",2048);
        Pbr("PC","Carbon IHS FlashLabel Rubber Braid DriveLabel",1024);
        Pbr("Workshop","Oak Mat Floor Wall Ash",2048);
        Pbr("Workshop","Peg Keys Linen Throw Enamel PSULabel Steel Ink",1024);
        int attached=0;
        foreach(var folder in new[]{"PC","Workshop"})
            foreach(var model in Resources.LoadAll<GameObject>("Models/"+folder)){
                string prefix=model.name.StartsWith("mb_")?"PCB":model.name.StartsWith("case_")?"Powder":
                    model.name.StartsWith("gpu_")?"Alloy":null;
                bool found=false;
                foreach(var renderer in model.GetComponentsInChildren<MeshRenderer>())
                    foreach(var material in renderer.sharedMaterials){
                        if(!material.name.Contains("_"+model.name))continue;
                        var map=material.GetTexture("_OcclusionMap");
                        Check(map&&map.name==material.name+"_Occlusion"&&material.IsKeywordEnabled("_OCCLUSIONMAP")&&
                            map.height==map.width&&((TextureImporter)AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(map))).GetPlatformTextureSettings("Android").maxTextureSize==512,material.name+" bake");
                        if(material.name==prefix+"_"+model.name)found=true;
                        attached++;
                    }
                Check(prefix==null||found,model.name+" missing Blender AO");
            }
        var bg=Resources.Load<Sprite>("LoadingGrid");
        var ui=(TextureImporter)AssetImporter.GetAtPath("Assets/PCX/Resources/LoadingGrid.png");
        var formatUI=ui.GetPlatformTextureSettings("Android");
        Check(bg&&bg.texture.width==1536&&bg.texture.height==768&&!ui.mipmapEnabled&&formatUI.overridden&&
            formatUI.format==TextureImporterFormat.ASTC_6x6,"loading sprite");
        long total=bytes+((bg.texture.width+5)/6)*((bg.texture.height+5)/6)*16;
        Check(total<=55L*1024*1024,"ASTC with loading screen");
        Debug.Log($"PASS RC3 ASTC maps and background {total} bytes");
        Check(maps==144&&bytes<=65L*1024*1024&&bytes-50310256<=2L*1024*1024,"Android ASTC budget "+bytes);
        const long sprintFourBytes=50151824;
        Check(bytes-sprintFourBytes+384*128*4<=2L*1024*1024,"UI texture increase");
        Check(hero==9&&props==12&&bakes==22&&attached==bakes,"PBR sets and AO receivers "+attached+"/"+bakes);
        var skin=Resources.Load<Material>("Models/Workshop/Skin");
        Check(skin&&skin.GetTexture("_BaseMap")&&skin.GetTexture("_BumpMap")&&skin.IsKeywordEnabled("_SMOOTHNESS_TEXTURE_ALBEDO_CHANNEL_A"),"skin");
        Debug.Log($"PASS {maps} ASTC maps with mipmaps {bytes} bytes, 2K {heroBytes} bytes, {hero} hero / {props} prop sets, Blender AO {bakes} maps {bakeBytes} bytes");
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
                Check(SaveSlot.Export(w)!=null,"v5/v6 transfer");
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
            const string v7=@"{""catalogVersion"":1,""balance"":3274,""startYear"":2026,""done"":13,""debt"":250,""day"":8,""job"":0,""step"":1,""caseId"":""case2026_1"",""installed"":[""x870e20262"","""","""","""","""","""","""","""",""""],""os"":{""initialized"":true,""wallpaper"":2}}";
            PlayerPrefs.SetString(key,v7);
            for(int pass=0;pass<2;pass++){
                var w=PCGame.Load(key);
                Check(w.Catalog&&w.Case.id=="case2026_1"&&w.Selected(0).id=="x870e20262"&&w.CurrentYear==2026&&
                    w.balance==3274&&w.debt==250&&w.done==13&&w.day==8&&w.job==0&&w.step==1&&w.os.wallpaper==2&&
                    (pass!=0||PlayerPrefs.GetString(key)==v7),"v0.7.0 catalog round trip");
                Check(SaveSlot.Export(w)!=null,"v7 transfer");
                PlayerPrefs.SetString(key,JsonUtility.ToJson(w));
            }
        }finally{PlayerPrefs.DeleteKey(key);}
        Debug.Log("PASS v0.5.0 / v0.6.0 / v0.7.0 legacy orders, installed parts, shelf, parcels, loose items and balance");
    }
    static void DetectiveRules(){
        foreach(var year in PartCatalog.Years)foreach(AssemblyDifficulty mode in Enum.GetValues(typeof(AssemblyDifficulty))){
            for(int n=0;n<14;n++){
                var w=new Workshop{startYear=year,difficulty=mode,done=n}.EnableCatalog();
                w.FixtureCase((FaultType)((n+1)%7),n>=7);
                int pay=w.Labor(7);
                Check(w.Labor(0)>pay&&pay>w.Labor(5)&&w.Labor(5)>w.Labor(3),"diagnosis pay "+year+" "+mode);
                if(n==0)Debug.Log($"Diagnosis pay {year} {mode} {pay}");
                string complaint=w.Complaint;
                foreach(string word in new[]{"БП","ОЗУ","блок питания","видеокарт","накопител","термопаст","материнск","VRM","процессор"})
                    Check(!complaint.Contains(word),"spoiler "+word);
                var expected=w.NextCase;
                StartAtBench(w,7);
                w=JsonUtility.FromJson<Workshop>(JsonUtility.ToJson(w));
                Check(w.Fault==expected&&complaint==w.Complaint&&w.Broken&&w.Labor(7)==pay,"saved symptom "+expected);
                int slot=Workshop.FaultSlot(expected);
                Check(w.MailExpenses==0&&w.Budget(7)>w.PartsEstimate(7)&&w.PartsEstimate(7)==(slot==5?w.Consumable(2):w.Selected(slot).price),"hidden part quote "+expected);
                var os=w.os;
                bool ok=os.Power(w);
                Check(!w.CanDeliver,"untested contract");
                switch(expected){
                    case FaultType.DeadPSU:
                        Check(!ok&&!os.Powered&&os.Beeps==PostTone.Silent&&os.Sensor(w,1)==24&&os.Sensor(w,7)==24,"cold PSU");break;
                    case FaultType.BadRAM:
                        Check(!ok&&os.Powered&&os.NoVideo&&os.Beeps==PostTone.ThreeShort&&os.Code=="C5"&&os.DebugLed=="DRAM","C5");break;
                    case FaultType.BlownVRM:
                        Check(!ok&&os.NoVideo&&os.Code=="00"&&os.DebugLed=="CPU"&&os.Sensor(w,0)>=105&&os.Beeps==PostTone.Silent,"VRM");
                        w.openClient=true;
                        Check(w.Layout.Extract(w,1,0)&&w.Layout.Part(w.Layout.Held).faulty&&w.Layout.Install(w,1),"VRM burn inspection");
                        break;
                    case FaultType.FaultyGPU when w.VideoBlocked:
                        Check(!ok&&os.NoVideo&&os.Code=="d6"&&os.DebugLed=="VGA"&&os.Beeps==PostTone.LongTwoShort,"VGA");break;
                    case FaultType.DeadStorage:
                        Check(ok&&os.Beeps==PostTone.Short&&os.Boot()&&os.page==OSPage.NoBoot&&os.Code=="A2"&&os.DebugLed=="BOOT"&&!os.Open(OSPage.Desktop),"A2");break;
                    default:
                        Check(ok&&os.Boot()&&os.Open(OSPage.Bench)&&os.Start(OSOperation.Benchmark),"load "+year+expected);
                        if(expected==FaultType.ThermalOverheat)Check(os.Sensor(w,1)<75&&!os.Advance(w,.2f),"temperature rise");
                        if(expected==FaultType.WeakPSU)
                            Check(os.Advance(w,.21f)&&!os.Powered&&os.relayTrip&&os.Sensor(w,7)>=85,"relay trip");
                        else if(expected==FaultType.ThermalOverheat)
                            Check(os.Sensor(w,1)>=95&&os.Advance(w,1)&&os.Crashed&&os.stopCode=="CLOCK_WATCHDOG_TIMEOUT","hot CPU");
                        else Check(!os.Advance(w,1.8f)&&os.Glitch(w)&&os.Advance(w,1)&&os.Crashed&&os.stopCode=="VIDEO_TDR_FAILURE","GPU crash");
                        if(os.Crashed)os.Shutdown();
                        break;
                }
                Check(w.Hint==(mode==AssemblyDifficulty.Arcade),"diagnosis hint");
                void Replace(int index){
                    Check(w.BeginRepair(index),"start repair");
                    for(int i=0;w.Working&&i<50;i++)
                        Check(w.action==AssemblyAction.Paste?w.FinishPaste(.76f):
                            w.Interact(w.Screwing?w.ScrewProgress:w.Wiring?w.wire*2+(w.portSelected?1:0):0),"repair action "+w.action);
                    Check(!w.Working,"finish repair");
                }
                int balance=w.balance;
                bool mistake=n==0;
                if(mistake){
                    Replace(3);
                    Check(w.Broken&&w.balance==balance-w.Selected(6).price&&(w.clientTray&(1<<6))!=0&&
                        !w.Layout.Take(Item.Loose,w),"wrong swap retained in client tray");
                }
                if(n>=7&&expected==FaultType.ThermalOverheat){w.repairIndex=4;Check(w.CleanCooler(),"clean cooler");}
                else Replace(w.Suspect);
                Check(!w.Broken&&!w.CanDeliver&&os.Power(w)&&os.Beeps==PostTone.Short&&os.Boot()&&os.page==OSPage.Desktop&&
                    os.Open(OSPage.Bench)&&os.Start(OSOperation.Benchmark)&&os.Advance(w,3)&&w.CanDeliver,"restored "+year+" "+expected+" "+w.PostFault());
                Check((w.Bonus>0)!=mistake&&w.Net==pay+w.Bonus-w.Upkeep-(mistake?w.Selected(6).price:0),"accuracy bonus");
                ReturnToIntake(w);w.Complete();
                Check(w.Awarded(2)!=mistake&&w.Awarded(6),"diagnostic diploma");
                Check(w.lastReview.stars==(mistake?3:5)&&w.lastReview.bonus==(mistake?0:(pay*8+50)/100)&&
                    w.lastReview.parts>0&&w.lastReview.score>0,"diagnosis receipt");
            }
        }
        Debug.Log("PASS seven faults, both VGA paths, cooling, POST, repair, Bench3D, resale and bonus across 6 eras x 3 modes");
    }
    static void DiagnosticRules(){
        DetectiveRules();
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
        Check(boot.Power(rig)&&!boot.Advance(rig,1.2f)&&boot.Starting&&boot.Bios(),"enter firmware during startup");
        Check(!boot.Advance(rig,5)&&boot.Boot(),"firmware waits for exit");
        Check(boot.Power(rig)&&boot.Advance(rig,1.31f)&&boot.page==OSPage.Desktop,"automatic startup");
        int stock=boot.Points(rig);
        boot.Open(OSPage.Tune);boot.ApplyTune(rig,new TuneProfile{gpuMHz=250,gpuMV=-100});
        Check(boot.Open(OSPage.Bench)&&boot.Start(OSOperation.Benchmark)&&
            !boot.Advance(rig,1.8f)&&boot.Glitch(rig)&&boot.Advance(rig,.5f)&&boot.Crashed&&
            boot.stopCode=="VIDEO_TDR_FAILURE","unstable OC");
        Check(!boot.Advance(rig,2)&&boot.Advance(rig,.6f)&&boot.page==OSPage.Post&&boot.Points(rig)==stock&&boot.tuneReset,"safe restart");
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
            float distance=Garage.ShadowDistance(room.transform);
            Check(distance>=120&&distance<=160&&distance*.8f>=room.transform.Find("room_garage/Body").GetComponent<Renderer>().bounds.size.magnitude,
                "garage coverage "+distance);
            Check(switches.Length==3&&lamps.Length==5,"garage light count");
            foreach(var lamp in lamps)Check((lamp.type==LightType.Point||lamp.type==LightType.Spot)&&
                lamp.lightmapBakeType==LightmapBakeType.Realtime,"realtime lamp");
            foreach(var lamp in lamps){
                if(lamp.name=="Neon")continue;
                Check(lamp.useColorTemperature&&lamp.colorTemperature==(lamp.name=="Moonlight"?8000:lamp.name=="Overhead"?5400:3200),lamp.name+" temperature");
            }
            var main=switches[0];
            main.shaft.Quality(true);
            Check(main.shaft.gameObject.activeSelf,"window beam");
            float day=RenderSettings.ambientIntensity,gloss=RenderSettings.reflectionIntensity;
            var probe=UnityEngine.Object.FindAnyObjectByType<ReflectionProbe>();
            int lampCount=Resources.FindObjectsOfTypeAll<Light>().Length;
            main.SetHour(9);float morning=RenderSettings.ambientIntensity;
            main.SetHour(17);float dusk=RenderSettings.ambientIntensity;
            main.SetHour(21);
            Check(day>morning&&morning>dusk&&dusk>RenderSettings.ambientIntensity&&
                Resources.FindObjectsOfTypeAll<Light>().Length==lampCount,"four phases, same lights");
            main.SetHour(12);
            main.Set(false);main.Animate(.16f);
            float mid=RenderSettings.ambientIntensity;
            main.Animate(.2f);
            Check(!main.shaft.gameObject.activeSelf&&day>mid&&mid>RenderSettings.ambientIntensity&&RenderSettings.reflectionIntensity<gloss*.2f&&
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
                int seen=0;bool taskBulb=false;
                foreach(var r in room.GetComponentsInChildren<Renderer>()){
                    var mats=r.sharedMaterials;
                    for(int i=0;i<mats.Length;i++){
                        string name=mats[i].name;
                        int group=name=="Ceiling"?0:name=="Warm"||name=="TaskBulb"?1:name=="Neon"||name=="Shade"?2:-1;
                        if(group<0)continue;
                        seen|=1<<group;
                        taskBulb|=name=="TaskBulb";
                        Check((mats[i].GetColor("_EmissionColor").maxColorComponent>0)==(group!=off),name+" emission");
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
    static void CandidateRules(){
        var old=JsonUtility.FromJson<Workshop>(@"{""done"":1,""day"":1,""skyClock"":17,""skyDay"":1}");
        Check(old.WorkTime=="12:00"&&old.SkyHour==12&&old.Rating==4&&!old.VipOffer,"old clock and rating");
        old.AdvanceSky(180);
        var loaded=JsonUtility.FromJson<Workshop>(JsonUtility.ToJson(old));
        Check(loaded.WorkTime=="16:00"&&loaded.SkyHour==16&&loaded.Hour==12,"clock reload");
        Check(LightSwitch.Phase(9)==0&&LightSwitch.Phase(12)==1&&LightSwitch.Phase(15)==2&&LightSwitch.Phase(18)==2&&LightSwitch.Phase(20)==3,"clock phases");
        foreach(int bit in new[]{1,2,4})Check(loaded.FirstToolVisit(bit)&&!loaded.FirstToolVisit(bit),"tool tip once");
        Check(!JsonUtility.FromJson<Workshop>(JsonUtility.ToJson(loaded)).FirstToolVisit(4),"tool tip save");
        var repair=new Workshop().EnableCatalog();
        StartAtBench(repair,5);
        int pay=repair.Fee(5),initial=repair.balance;
        Check(repair.BeginRepair(1)&&repair.Interact()&&repair.Interact()&&repair.Broken,"unnecessary repair");
        Check(repair.balance==initial-10&&repair.Fee(5)==pay&&repair.Net==pay-repair.Expenses-repair.Upkeep-10,"unreimbursed repair costs");
        foreach(int id in new[]{5,7}){
            var low=new Workshop{balance=0}.EnableCatalog();
            StartAtBench(low,id);
            Check(low.NeedsRepairHelp&&low.Credit()&&low.balance==1000,"repair liquidity");
            low.Cancel();
            Check(low.job<0&&low.done==0&&low.Rating==4&&low.debt==1000,"cancel without career penalty");
        }
        foreach(int year in PartCatalog.Years)foreach(AssemblyDifficulty mode in Enum.GetValues(typeof(AssemblyDifficulty))){
            var w=PCGame.VipFixture(year,mode);
            int work=w.Labor(9);
            string label=year+" "+mode;
            Check(w.VipOffer&&w.StartVip()&&w.Vip&&w.Labor(9)*100>=120*work&&w.Labor(9)*100<=125*work,"VIP price "+label);
            var h=w.Layout;
            Check(h.Take(Item.ClientPC,w)&&h.Place(w,3.55f,0),"VIP setup "+label);
            TransferKit(w);
            if(w.Manual)for(int i=0;i<4;i++)w.os.TogglePort(i);
            Boot(w);
            var os=w.os;
            Check(os.Bios(),"VIP BIOS");
            os.Configure(false,new FanCurve{preset=FanPreset.Quiet},false);
            Check(os.Boot()&&os.Open(OSPage.Tune),"VIP tuning");
            os.ApplyTune(w,new TuneProfile{cpuMV=-80,gpuMV=-60});
            os.Zone=new RgbZone{color=RGBMode.Off};
            Check(os.Open(OSPage.Bench)&&os.Start(OSOperation.Benchmark)&&os.Advance(w,3)&&!w.CanDeliver,"VIP RGB gate "+label);
            w.SetRgb(os,new RgbZone{color=w.VipColor},false);
            var copy=JsonUtility.FromJson<Workshop>(JsonUtility.ToJson(w));
            copy.RestoreOS();
            Check(copy.CanDeliver&&copy.Vip&&copy.VipName==w.VipName&&copy.VipLabor==w.VipLabor&&copy.Rating==4.5f,"VIP saved "+label);
            ReturnToIntake(w);
            int cash=w.balance,net=w.Net;
            Check(w.Complete()==net&&w.balance==cash+net&&w.lastReview.stars==5&&w.Rating>4.5f,"VIP receipt "+label);
        }
        Debug.Log("PASS RC 18 VIP contracts, payout, actual handover, rating, cancellation, hints, clock migration and phases");
    }

    static void SprintFour(){
        void Run(Workshop w){
            Check(w.os.Open(OSPage.Bench)&&w.os.Start(OSOperation.Benchmark)&&w.os.Advance(w,3),"complete load cycle");
        }
        foreach(int year in PartCatalog.Years)foreach(AssemblyDifficulty mode in Enum.GetValues(typeof(AssemblyDifficulty))){
            string label=year+" "+mode;
            var office=new Workshop{startYear=year,difficulty=mode}.EnableCatalog();
            int limit=office.Budget(7);
            for(int n=0;n<7;n++){
                office.done=n;office.FixtureCase((FaultType)n);
                Check(office.Budget(7)==limit&&limit>office.PartsEstimate(7),"constant diagnostic limit "+label);
            }
            foreach(int id in new[]{4,5,7,8,9}){
                var w=new Workshop{startYear=year,difficulty=mode}.EnableCatalog();
                int goal=id>=8?w.MailTarget(id):0;
                StartAtBench(w,id);
                var os=w.os;
                int balance=w.balance;
                if(id!=4||!w.Manual){
                    w.openClient=true;
                    Check(w.Layout.Extract(w,1,1)&&w.balance==balance&&!w.Layout.SellHeld(w)&&!w.Layout.Stow(w)&&
                        w.Layout.Install(w,1)&&w.balance==balance&&!w.CanUndo,"no refund for client hardware "+label+id);
                    w.openClient=false;
                }
                if(id<8)continue;
                Boot(w);
                var stock=os.Measure(w,1);
                Check(!w.CanDeliver&&w.targetScore==goal&&stock.points>0,"tuning quote "+label);
                Run(w);
                Check(!w.CanDeliver,"stock must not pass "+label);
                int ram=os.Sensor(w,3);
                Check(os.Bios(),"enter BIOS");
                os.Configure(true,default,false);
                var xmp=os.Measure(w,1);
                Check(os.Sensor(w,3)==ram+4&&xmp.points>stock.points*1.06f&&xmp.points<stock.points*1.10f,"XMP "+label);
                var perf=new FanCurve{preset=FanPreset.Performance};
                var quiet=new FanCurve{preset=FanPreset.Quiet};
                var fast=os.Measure(w,1,default,perf,false);
                var slow=os.Measure(w,1,default,quiet,false);
                Check(fast.rpm>slow.rpm&&fast.noise>slow.noise&&fast.cpu<slow.cpu&&fast.gpu<slow.gpu&&fast.vrm<slow.vrm,"fan curve "+label);
                var oc=new TuneProfile{cpuMHz=100,gpuMHz=90,memoryMHz=400,powerOffset=10};
                var uv=new TuneProfile{cpuMV=-80,gpuMV=-60};
                var boosted=os.Measure(w,1,oc,default,true);
                var cool=os.Measure(w,1,uv,default,false);
                Check(boosted.watts>stock.watts&&boosted.noise>stock.noise&&boosted.points>=stock.points*1.12f&&
                    boosted.cpu>stock.cpu&&boosted.gpu>stock.gpu,"OC metrics "+label+" "+JsonUtility.ToJson(stock)+" -> "+JsonUtility.ToJson(boosted));
                Check(cool.points==stock.points&&cool.watts<stock.watts&&cool.noise<=stock.noise-3&&
                    cool.cpu<=stock.cpu-6&&cool.gpu<=stock.gpu-6,"UV metrics "+label+" "+stock.noise+" -> "+cool.noise);
                os.Configure(id==8,id==8?perf:quiet,false);
                Check(os.Boot()&&os.Open(OSPage.Tune),"boot tuning PC");
                os.ApplyTune(w,id==8?oc:uv);
                Run(w);
                Check(w.CanDeliver&&os.score>=goal,"attainable "+label+id+" "+os.score+" / "+goal+" noise "+os.Measure(w,1).noise);
                var saved=JsonUtility.FromJson<Workshop>(JsonUtility.ToJson(w));
                saved.RestoreOS();
                Check(saved.CanDeliver&&saved.targetScore==goal&&saved.os.Points(saved)==os.score&&saved.os.fans.preset==os.fans.preset,
                    "persisted tuning contract "+label);
                ReturnToIntake(w);w.Complete();
                Check(w.Awarded(id==8?3:4),"tuning diploma");
            }
        }
        var upgrade=new Workshop{startYear=2020}.EnableCatalog();
        StartAtBench(upgrade,9);
        int cash=upgrade.balance;
        Check(upgrade.ImproveCooling()&&upgrade.Selected(5).Pro&&upgrade.balance==cash-upgrade.spent&&
            upgrade.spent<=upgrade.Budget(9)&&!upgrade.ImproveCooling(),"optional quiet cooler billed once");
        upgrade.Cancel();
        Check(upgrade.balance==cash,"only purchased cooler refunded");
        var rig=new Workshop{startYear=2020}.EnableCatalog();
        StartAtBench(rig,8);Boot(rig);
        var disk=rig.os;
        var curve=new FanCurve{preset=FanPreset.Manual,low=28,mid=52,high=87};
        disk.Bios();disk.Configure(true,curve,true);disk.usb=true;
        Check(disk.Boot()&&disk.page==OSPage.NoBoot&&disk.Start(OSOperation.Install)&&disk.Advance(rig,4)&&!disk.usbFirst,"USB priority");
        Check(disk.fans.Duty(40)==28&&disk.fans.Duty(65)==52&&disk.fans.Duty(85)==87,"manual curve");
        var old=JsonUtility.FromJson<VirtualOS>("{\"initialized\":true,\"cpuBoost\":5,\"gpuBoost\":10,\"voltage\":1,\"xmp\":true,\"rgbMode\":2,\"score\":4412}");
        old.RestoreTune(rig);
        Check(old.tune.cpuMHz==100&&old.tune.gpuMHz==100&&old.tune.cpuMV==50&&old.tune.PowerLimit==100&&old.xmp&&
            old.rgbMode==RGBMode.Purple&&old.score==4412,"0.8.0 S3 migration");
        foreach(bool cpu in new[]{true,false})for(int retry=0;retry<2;retry++){
            Check(disk.Open(OSPage.Tune),"TuneX open");
            disk.ApplyTune(rig,cpu?new TuneProfile{cpuMV=-150}:new TuneProfile{gpuMHz=250,memoryMHz=800});
            Run(rig);
            Check(disk.Crashed&&disk.stopCode==(cpu?"WHEA_UNCORRECTABLE_ERROR":"VIDEO_TDR_FAILURE")&&disk.score==0&&!rig.CanDeliver,"silicon fault");
            Check(rig.tuningCrash&&JsonUtility.FromJson<Workshop>(JsonUtility.ToJson(rig)).tuningCrash,"BSOD history");
            Check(disk.Reboot(rig)&&disk.Boot()&&disk.tuneReset&&!disk.Measure(rig,1).Unstable&&disk.xmp&&disk.fans.high==87,"profile fallback");
        }
        disk.Open(OSPage.Tune);
        disk.ApplyTune(rig,new TuneProfile{cpuMHz=350,cpuMV=150});
        disk.Bios();disk.Configure(false,new FanCurve{preset=FanPreset.Quiet},false);disk.Boot();
        var hot=disk.Measure(rig,1);
        Check(hot.Throttled&&hot.points<disk.Measure(rig,1,disk.tune,new FanCurve{preset=FanPreset.Performance},false).points,"thermal throttle");
        rig.installed[6]="rtx3080";rig.installed[7]="cx650";
        disk.Open(OSPage.Tune);
        disk.ApplyTune(rig,new TuneProfile{cpuMHz=350,cpuMV=150,gpuMHz=250,gpuMV=100,powerOffset=20,memoryMHz=800});
        Run(rig);
        Check(!disk.Powered&&disk.relayTrip&&!rig.CanDeliver,"tuned PSU protection");
        var fault=new Workshop{startYear=2026,done=1}.EnableCatalog();
        fault.FixtureCase(FaultType.FaultyGPU);
        StartAtBench(fault,7);
        for(int i=0;i<2;i++){
            Boot(fault);Run(fault);
            Check(fault.os.Crashed&&fault.os.stopCode=="VIDEO_TDR_FAILURE"&&!fault.os.tuneReset&&fault.os.Reboot(fault)&&fault.Broken,"persistent GPU failure");
        }
        var rgb=new RgbZone{color=RGBMode.Purple,dimming=30,effect=RgbEffect.Temperature};
        rig.linkedPc=2;rig.SetRgb(disk,rgb,true);
        var restored=JsonUtility.FromJson<Workshop>(JsonUtility.ToJson(rig));
        Check(restored.os.Zone.Equals(rgb)&&restored.garageRgb.Equals(rgb)&&restored.linkedPc==2&&
            rgb.Tint(0,51).b>.5f&&rgb.Tint(0,86).r>.5f,"zone sync and persistence");
        Debug.Log("PASS Sprint 4 BIOS, TuneX, cooling, USB, PSU, BSOD, RGB and 36 tuning deliveries across 6 eras x 3 modes");
    }
    static void SprintSix(){
        string key="PCX.s6."+Guid.NewGuid();
        try{
            var slot=new SaveSlot(key);
            var w=slot.Read();
            w.balance=2371;slot.Store(w);
            string original=PlayerPrefs.GetString(key);
            w.balance=2488;slot.Store(w);
            Check(PlayerPrefs.GetString(key+"_backup")==original,"backup previous checkpoint");
            PlayerPrefs.SetString(key,"{");
            slot=new SaveSlot(key);
            Check(slot.Read().balance==2371&&slot.Recovered&&PlayerPrefs.GetString(key)==original,"automatic recovery");
            PlayerPrefs.SetString(key,"{bad");
            PlayerPrefs.SetString(key+"_backup","{}");
            slot=new SaveSlot(key);slot.Read();slot.Store(new Workshop());
            Check(slot.Blocked&&PlayerPrefs.GetString(key)=="{bad"&&PlayerPrefs.GetString(key+"_corrupted_dump")=="{bad"&&
                PlayerPrefs.GetString(key+"_backup_corrupted_dump")=="{}","quarantine and write protection");
            slot.ConfirmReplacement();slot.Store(w);
            Check(PCGame.Load(key).balance==2488&&PlayerPrefs.GetString(key+"_corrupted_dump")=="{bad","explicit replacement");
        }finally{
            foreach(string suffix in new[]{"","_backup","_corrupted_dump","_backup_corrupted_dump"})PlayerPrefs.DeleteKey(key+suffix);
        }
        var scheduler=new SaveSchedule();
        scheduler.Mark(0);scheduler.Mark(1);
        Check(!scheduler.Take(2.6f)&&scheduler.Take(3.5f)&&!scheduler.Take(4),"debounced checkpoint");
        scheduler.Mark(6);
        Check(scheduler.Take(6,true)&&!scheduler.Take(10),"critical flush");
        var office=new Workshop{balance=8000}.EnableCatalog();
        int last=-1,mask=0;
        for(int i=0;i<35;i++){
            int next=(int)office.NextCase;
            string description=office.Complaint;
            office=JsonUtility.FromJson<Workshop>(JsonUtility.ToJson(office));
            Check((mask&(1<<next))==0&&last!=next&&(int)office.NextCase==next&&office.Complaint==description,"shuffle bag");
            office.StartJob(7);
            Check(office.Detective&&(int)office.Fault==next&&description==office.Complaint,"accepted mail");
            office.Cancel();mask|=1<<next;last=next;
            if(i%7==6){Check(mask==127,"incomplete bag");mask=0;}
        }
        foreach(var part in new[]{(1,"плата"),(2,"процессор"),(8,"память"),(64,"видеокарта"),(128,"блок питания")}){
            string reason=PCGame.MissingPartHint(part.Item1);
            Check(reason.Contains(part.Item2)&&reason.Contains("корпусу")&&!reason.Contains("HDMI"),"signal "+part);
        }
        string delta=PCGame.DeltaText(new PcSample{points=12160,cpu=80,watts=529,noise=40},new PcSample{points=13400,cpu=72,watts=494,noise=35});
        Check(delta.Contains("+1240 / +10.2%")&&delta.Contains("−8 °C")&&delta.Contains("−35 Вт")&&delta.Contains("−5 дБА"),"delta "+delta);
        foreach(int year in PartCatalog.Years)foreach(AssemblyDifficulty mode in Enum.GetValues(typeof(AssemblyDifficulty))){
            var w=new Workshop{room=1,startYear=year,difficulty=mode}.EnableCatalog();
            int basePay=w.Labor(0);
            Check(w.Hire()&&w.Labor(0)-basePay==w.ExtraLabor&&(w.BreakEven-1)*w.ExtraLabor<w.Salary&&
                w.BreakEven*w.ExtraLabor>=w.Salary,"hiring "+year+mode);
        }
        int cash=office.balance;
        for(int i=0;i<5;i++){
            cash-=Workshop.Prices[i];
            Check(office.ChangeDecor(i)&&office.Visible(i)&&office.ChangeDecor(i)&&!office.Visible(i)&&
                office.ChangeDecor(i)&&office.balance==cash,"decor "+i);
        }
        office.RecordBench(9240);office.RecordBench(900);
        var saved=JsonUtility.FromJson<Workshop>(JsonUtility.ToJson(office));
        Check(saved.Awarded(6)&&saved.Record==9240&&saved.Visible(4)&&!new Workshop{balance=0}.ChangeDecor(0),"trophy persistence");
        int day=saved.day,shift=saved.Hour;
        saved.AdvanceSky(600);
        Check(saved.SkyHour>=20&&saved.day==day&&saved.Hour==shift&&saved.balance==cash,"visual time");
        Debug.Log("PASS Sprint 6 backup, quarantine, debounce, flush, five bags, parts, delta, staff, decor and time");
    }
    static void SprintFive(){
        var sprite=SurfaceImage.CreateMask();
        var mask=sprite.texture;
        Check(sprite.border==Vector4.one*44&&!mask.isReadable&&mask.width*mask.height*4==196608,"single UI mask atlas");
        UnityEngine.Object.DestroyImmediate(sprite);
        UnityEngine.Object.DestroyImmediate(mask);
        var icons=Resources.Load<Texture2D>("Textures/DesktopAtlas");
        Check(icons&&icons.width==512&&icons.height==512&&!icons.isReadable,"desktop icon atlas");
        foreach(string path in System.IO.Directory.GetFiles("Assets/PCX","*.shader",System.IO.SearchOption.AllDirectories)){
            var shader=System.IO.File.ReadAllText(path);
            Check(!System.Text.RegularExpressions.Regex.IsMatch(shader,@"(?i)GrabPass|\bBlur|_CameraOpaqueTexture"),"expensive UI shader "+path);
        }
        foreach(string path in System.IO.Directory.GetFiles("Assets/PCX","*.cs")){
            string source=System.IO.File.ReadAllText(path);
            Check(!System.Text.RegularExpressions.Regex.IsMatch(source,@"\.materials?\b"),"renderer material instancing "+path);
        }
        string key="PCX.s5.saves."+Guid.NewGuid();
        try{
            const string common=@"{""catalogVersion"":1,""balance"":1927,""startYear"":2026,""job"":7,""day"":12,""caseId"":""case2026_1"",""faultType"":3,";
            const string oldDisk=@"""os"":{""initialized"":true,""installed"":true,""wallpaper"":2,""score"":4412";
            var fixtures=new[]{
                common+oldDisk+"}}",
                common+oldDisk+@",""cpuBoost"":5,""gpuBoost"":10,""voltage"":1,""xmp"":true}}",
                common+oldDisk+@",""cpuBoost"":5,""gpuBoost"":10,""voltage"":1,""xmp"":true,""rgbMode"":2}}",
                common+@"""installed"":[""x870e20262"",""9950x3d"","""","""","""","""",""rtx5090"","""",""""],""linkedPc"":2,""garageRgb"":{""color"":2,""dimming"":12},"+oldDisk+
                    @",""xmp"":true,""rgbMode"":2,""dimming"":12,""tune"":{""cpuMHz"":100,""gpuMHz"":100,""cpuMV"":50},
                    ""fans"":{""preset"":3,""low"":31,""mid"":72,""high"":99}}}"
            };
            for(int i=0;i<fixtures.Length;i++){
                string json=fixtures[i];
                for(int pass=0;pass<2;pass++){
                    PlayerPrefs.SetString(key,json);
                    var w=PCGame.Load(key);
                    Check(w.balance==1927&&w.day==12&&w.Detective&&w.Fault==FaultType.DeadStorage&&w.CurrentYear==2026&&
                        w.os.wallpaper==2&&w.os.score==4412&&w.os.installed&&PlayerPrefs.GetString(key)==json,"0.8.0 disk "+i);
                    if(i>=1)Check(w.os.xmp&&w.os.tune.cpuMHz==100&&w.os.tune.gpuMHz==100&&w.os.tune.cpuMV==50,"pre-S4 OC");
                    if(i>=2)Check(w.os.rgbMode==RGBMode.Purple,"pre-S5 RGB");
                    if(i==3)Check(w.Selected(6).id=="rtx5090"&&w.os.fans.Speed(1)==72&&w.os.dimming==12&&w.linkedPc==2&&w.garageRgb.dimming==12,"S4 BIOS / garage");
                    json=JsonUtility.ToJson(w);
                }
            }
        }finally{PlayerPrefs.DeleteKey(key);}
        Debug.Log("PASS 0.8.0 save variants, diagnostic order, OC migration, BIOS and RGB round trips");
        Debug.Log("PASS Sprint 5 sliced UI, desktop atlas, no blur, GrabPass or material instancing");
    }
    static void RcTwo(){
        Check(ReleaseInfo.Compare("v0.8.1","0.8.0")>0&&ReleaseInfo.Compare("0.8.0","0.8.0")==0&&
            ReleaseInfo.Compare("v0.10.0","0.9.9")>0&&ReleaseInfo.Compare("0.8.0-rc.2","0.8.0")<0&&
            ReleaseInfo.Compare("0.8.0+build","0.8.0")==0&&ReleaseInfo.Compare("v0.8","0.8.0")==null,"SemVer");
        Check(ReleaseInfo.Read(null)==null&&ReleaseInfo.Read("offline")==null&&
            ReleaseInfo.Read("{\"tag_name\":\"v0.9.0\",\"html_url\":\"https://other.invalid\"}")==null,"offline / URL");
        string key="PCX.rc2."+Guid.NewGuid();
        try{
            var release=ReleaseInfo.Read("{\"tag_name\":\"v0.9.0\",\"html_url\":\"https://github.com/Mixd5564/pc-creator-x/releases/tag/v0.9.0\"}");
            Check(release!=null&&!release.Dismissed(key),"release");
            release.Dismiss(key);Check(release.Dismissed(key),"later");
            release.tag_name="v0.9.1";Check(!release.Dismissed(key),"new tag");
            PlayerPrefs.DeleteKey(key);
            var slot=new SaveSlot(key);
            var w=slot.Read();
            w.balance=1964;slot.Store(w);
            string old=PlayerPrefs.GetString(key);
            string code=SaveSlot.Export(w);
            Check(code!=null&&code.StartsWith("PCX1:"),"career export");
            foreach(string bad in new[]{"","PCX1:e30=","PCX1:!!!","PCX2:"+code.Substring(5),code.Substring(0,code.Length-4),
                "PCX1:"+Convert.ToBase64String(System.Text.Encoding.UTF8.GetBytes(System.Text.Encoding.UTF8.GetString(
                    Convert.FromBase64String(code.Substring(5))).Replace("1964","1965")))}){
                Check(!slot.Import(bad,w,out _)&&PlayerPrefs.GetString(key)==old&&!PlayerPrefs.HasKey(key+"_backup"),"bad transfer");
            }
            w.balance=2835;
            Check(slot.Import(code,w,out var loaded)&&loaded.balance==1964&&PCGame.Load(key+"_backup").balance==2835,"roundtrip and backup");
            for(int job=0;job<Workshop.Jobs.Length;job++){
                var test=new Workshop{balance=3108,done=8,startYear=2026}.EnableCatalog();
                test.StartJob(job);
                Check(slot.Import(SaveSlot.Export(test),w,out var active)&&active.job==job&&active.Catalog&&
                    active.balance==test.balance&&active.startYear==2026,"active career "+job);
            }
            var glass=new Workshop{difficulty=AssemblyDifficulty.Realistic}.EnableCatalog();
            glass.StartJob(7);
            Check(glass.BeginRepair(glass.Suspect)&&glass.fastenerPart==Workshop.Glass&&
                slot.Import(SaveSlot.Export(glass),w,out var open)&&open.Screwing,"realistic glass removal");
            Check(SaveSlot.Export(new Workshop{sandbox=true})==null,"sandbox isolation");
        }finally{PlayerPrefs.DeleteKey(key);PlayerPrefs.DeleteKey(key+"_backup");}
        Debug.Log("PASS RC2 SemVer, offline, dismiss, PCX1 roundtrip, checksum and rollback");
    }
    public static void Rules(){
        RcTwo();
        CandidateRules();
        SprintSix();
        SprintFive();
        SprintFour();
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
        Check(PlayerSettings.bundleVersion=="0.8.0"&&PlayerSettings.Android.bundleVersionCode==8,"version");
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
        var shafts=Resources.Load<Shader>("LightShaft");
        Check(shafts&&!ShaderUtil.ShaderHasError(shafts),"light shaft shader");
        foreach(string path in System.IO.Directory.GetFiles("Assets/PCX","*.shader",System.IO.SearchOption.AllDirectories)){
            var code=System.IO.File.ReadAllText(path);
            Check(!System.Text.RegularExpressions.Regex.IsMatch(code,@"DeclareDepthTexture|_CameraDepthTexture|SampleSceneDepth|SOFTPARTICLES"),"depth read "+path);
        }
        foreach(string target in new[]{"Mobile","PC"}){
            var rp=AssetDatabase.LoadAssetAtPath<UnityEngine.Rendering.Universal.UniversalRenderPipelineAsset>("Assets/Settings/"+target+"_RPAsset.asset");
            Check(rp&&rp.supportsHDR&&rp.useSRPBatcher&&rp.reflectionProbeBoxProjection&&rp.supportsSoftShadows&&
                rp.supportsAdditionalLightShadows&&!rp.supportsCameraOpaqueTexture&&rp.msaaSampleCount==1&&
                rp.mainLightShadowmapResolution==1024&&rp.shadowCascadeCount==1&&rp.shadowDistance==136&&
                rp.additionalLightsRenderingMode==UnityEngine.Rendering.Universal.LightRenderingMode.PerPixel&&
                rp.maxAdditionalLightsCount==2&&!rp.supportsCameraDepthTexture&&
                new SerializedObject(rp).FindProperty("m_SoftShadowQuality").intValue==1,"URP "+target);
            var ao=rp.rendererDataList[0].rendererFeatures.Find(f=>f is UnityEngine.Rendering.Universal.ScreenSpaceAmbientOcclusion);
            Check(ao&&!ao.isActive,"SSAO enabled "+target);
            foreach(var renderer in rp.rendererDataList)Check(!renderer.rendererFeatures.Exists(f=>f is UnityEngine.Rendering.Universal.ScreenSpaceAmbientOcclusion&&f.isActive),"runtime AO "+target);
            CheckAO(ao,target);
            Check(!rp.rendererDataList[2].rendererFeatures.Exists(f=>f is UnityEngine.Rendering.Universal.ScreenSpaceAmbientOcclusion&&f.isActive),"low renderer");
        }
        Check(PlayerSettings.GetStaticBatchingForPlatform(BuildTarget.Android)&&PlayerSettings.MTRendering&&PlayerSettings.Android.optimizedFramePacing,"Android batching / MT / pacing");
        var apis=PlayerSettings.GetGraphicsAPIs(BuildTarget.Android);
        Check(apis.Length>=2&&apis[0]==UnityEngine.Rendering.GraphicsDeviceType.Vulkan&&
            apis[1]==UnityEngine.Rendering.GraphicsDeviceType.OpenGLES3&&QualitySettings.vSyncCount==0,"Android Vulkan / GLES3");
        foreach(var lod in Resources.LoadAll<GameObject>("Models/LOD")){
            foreach(var r in lod.GetComponentsInChildren<MeshRenderer>())
                foreach(var m in r.sharedMaterials)Check(m&&m.shader.name=="Universal Render Pipeline/Lit","LOD material "+lod.name);
        }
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
        Debug.Log("PASS rules: 10 jobs, save roundtrip, refund, service costs, hiring, credit, socket, power, sandbox");
    }
    static void CheckAO(UnityEngine.Rendering.Universal.ScriptableRendererFeature feature,string target){
        var settings=new SerializedObject(feature);
        Check(settings.FindProperty("m_Settings.Downsample").boolValue&&
            !settings.FindProperty("m_Settings.AfterOpaque").boolValue&&
            settings.FindProperty("m_Settings.Source").intValue==0&&settings.FindProperty("m_Settings.Samples").intValue==2&&
            settings.FindProperty("m_Settings.Radius").floatValue<=.16f,target+" half-res depth SSAO");
    }
    public static void Preview(){
        Rules();
        PCModels.Validate();
        EditorSceneManager.OpenScene("Assets/Scenes/Workshop.unity");
        QualitySettings.SetQualityLevel(0,true);
        var profile=(UnityEngine.Rendering.Universal.UniversalRenderPipelineAsset)QualitySettings.renderPipeline;
        Check(profile.useSRPBatcher&&profile.supportsSoftShadows&&profile.supportsAdditionalLightShadows,"mobile URP");
        var probes=UnityEngine.Object.FindObjectsByType<ReflectionProbe>();
        Check(probes.Length==1&&probes[0].customBakedTexture&&probes[0].customBakedTexture.width==512&&
            probes[0].mode==UnityEngine.Rendering.ReflectionProbeMode.Realtime&&
            probes[0].refreshMode==UnityEngine.Rendering.ReflectionProbeRefreshMode.ViaScripting&&
            probes[0].timeSlicingMode==UnityEngine.Rendering.ReflectionProbeTimeSlicingMode.IndividualFaces&&
            probes[0].boxProjection&&probes[0].resolution==512&&probes[0].hdr&&probes[0].size==new Vector3(76,26.6f,64),"reflection");
        Check(RenderSettings.sun&&RenderSettings.sun.shadows==LightShadows.Soft,"main shadows");
        var volume=UnityEngine.Object.FindAnyObjectByType<UnityEngine.Rendering.Volume>();
        Check(volume&&volume.isGlobal&&volume.sharedProfile.TryGet(out UnityEngine.Rendering.Universal.Tonemapping tone)&&
            tone.mode.value==UnityEngine.Rendering.Universal.TonemappingMode.ACES&&
            volume.sharedProfile.TryGet(out UnityEngine.Rendering.Universal.Bloom bloom)&&!bloom.highQualityFiltering.value&&bloom.maxIterations.value==2&&
            bloom.downscale.value==UnityEngine.Rendering.Universal.BloomDownscaleMode.Half&&bloom.intensity.value<=.33f&&bloom.threshold.value>=1.25f&&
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
        bool settings=screen.StartsWith("Layout Settings ")||screen is "V8_SettingsGraphicsUltra" or "V8_Opt_SettingsFPS" or "V8_S5_UI_MainMenuAndSettings"||screen.StartsWith("V7_Settings_");
        if(settings){
            int sliders=host.GetComponentsInChildren<UnityEngine.UI.Slider>().Length;
            Check(sliders==(host.Find("Без звука")?4:host.Find("Вибрация")?1:0),screen+" slider count");
        }
        foreach(var button in host.GetComponentsInChildren<UnityEngine.UI.Selectable>()){
            if(button is not UnityEngine.UI.Button&&!((settings||screen.StartsWith("Layout ")||screen.StartsWith("V8_S4_")||screen.StartsWith("V8_S5_")||screen.StartsWith("V8_S6_"))&&button is UnityEngine.UI.Slider))continue;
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
        Check(seen.Count>=(screen.Contains("RC Receipt")||screen.StartsWith("Layout Help ")?1:3),"empty layout "+screen);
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
            var pcie=Array.Find(pc.GetComponentsInChildren<MeshFilter>(),f=>f.name=="PCIe");
            var blower=pc.Find("HD gpu_blower");
            Check(pcie&&blower&&Mathf.Abs(Envelope(pcie.transform).center.x-
                pc.InverseTransformPoint(blower.GetChild(0).position).x-1.03f)<.025f,"2008 PCIe plug alignment");
            void CheckMatte(Renderer renderer){
                var materials=renderer.sharedMaterials;
                for(int i=0;i<materials.Length;i++){
                    if(materials[i].name is "Ink" or "Paper" or "DriveLabel")continue;
                    float gloss=materials[i].GetFloat("_Smoothness");
                    Check(gloss>0&&gloss<=.1f&&materials[i].GetColor("_EmissionColor").maxColorComponent==0,"matte "+renderer.name+" "+materials[i].name);
                }
            }
            CheckMatte(atx.GetComponent<Renderer>());
            foreach(var renderer in pc.Find("HD drive_hdd").GetComponentsInChildren<MeshRenderer>())
                if(renderer.name!="Nameplate")CheckMatte(renderer);
            Check(!pc.Find("Intake RGB"),"office intake glare");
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
            var blades=pc.GetComponentsInChildren<MeshFilter>();
            var gpu=Array.FindAll(blades,f=>f.name.StartsWith("FanBlade_GPU"));
            var cooler=Array.FindAll(blades,f=>f.name.StartsWith("FanBlade_Rad"));
            Check(gpu.Length==3&&cooler.Length==3,"flagship rotor count");
            float floorClearance=float.MaxValue,radiatorClearance=float.MaxValue;
            foreach(var rotor in gpu)
                floorClearance=Mathf.Min(floorClearance,Envelope(rotor.transform).min.y-1.06f);
            foreach(var rotor in cooler)
                radiatorClearance=Mathf.Min(radiatorClearance,Envelope(rad.transform).min.y-Envelope(rotor.transform).max.y);
            Check(floorClearance>0&&radiatorClearance>0,"GPU shroud / radiator clearance");
            Debug.Log($"PASS geometry side fans, ATX, GPU clearance {floorClearance*100:F2} mm, radiator {radiatorClearance*100:F2} mm");
        }
    }
    static int peakScene,peakWithUI;
    static void CheckScreen(string screen,RectTransform host){
        if(screen.StartsWith("V8_RC3_Settings_"))CheckLayout(screen,host);
        if(screen.StartsWith("Full"))Canvas.ForceUpdateCanvases();
        if(screen.StartsWith("Layout ")||screen.StartsWith("HandsV6_")||screen is "V8_SettingsGraphicsUltra" or "V8_Opt_SettingsFPS" or "V8_S5_UI_MainMenuAndSettings"||screen.StartsWith("V7_Settings_")||screen.StartsWith("V7_HUD_")||screen.StartsWith("V7_WinOS_")||screen=="BazaarV5")CheckLayout(screen,host);
        if(screen.StartsWith("V8_Perf_")||screen.StartsWith("V8_Sharp_")){
            if(screen=="V8_Sharp_Workbench"){
                var lamp=GameObject.Find("Garage/workbench").GetComponentsInChildren<MeshRenderer>();
                Check(Array.Exists(lamp,r=>Array.Exists(r.sharedMaterials,m=>m.name=="TaskBulb"&&m.IsKeywordEnabled("_EMISSION")&&
                    m.GetColor("_EmissionColor").r>2&&m.GetColor("_EmissionColor").g>1)),"bench lamp emission");
            }
            if(!screen.EndsWith("SunsetClock")&&!screen.EndsWith("Garage_Wall")){
                CheckLayout(screen,host);
                var hud=host.Find("Frame time");
                Check(hud&&hud.GetComponent<Canvas>()&&hud.GetComponentInChildren<UnityEngine.UI.Text>().text.Contains(" ms"),"FPS overlay");
            }
            foreach(var r in UnityEngine.Object.FindObjectsByType<MeshRenderer>()){
                Check(!r.HasPropertyBlock(),"property block "+r.name);
                if(screen.EndsWith("CleanPSU"))foreach(var m in r.sharedMaterials)Check(m.name!="PSULabel","legacy menu PSU");
            }
            var camera=Camera.main.GetComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>();
            Check(!camera.requiresDepthTexture&&!camera.requiresColorTexture,"mobile camera copy");
            int particles=0;
            foreach(var shaft in UnityEngine.Object.FindObjectsByType<LightShaft>())
                particles+=shaft.transform.GetChild(0).GetComponent<MeshFilter>().sharedMesh.vertexCount/4;
            Check(particles<=25,"shaft particle limit");
        }
        if(screen.StartsWith("V8_S6_")){
            Canvas.ForceUpdateCanvases();
            var labels=host.GetComponentsInChildren<UnityEngine.UI.Text>();
            bool Has(string value)=>Array.Exists(labels,t=>t.text.Contains(value));
            if(!screen.EndsWith("Garage")&&!screen.EndsWith("SunsetNight"))CheckLayout(screen,host);
            if(screen.EndsWith("DeltaAndFix"))Check(!Camera.main&&Has("До / После")&&Has("От стока")&&Has(" / 1200 Вт")&&
                Array.Exists(labels,t=>t.text=="Норма"&&ColorUtility.ToHtmlStringRGB(t.color)=="6EE7B7"),"TuneX delta, PSU and status");
            if(screen.EndsWith("BenchDelta"))Check(!Camera.main&&Has("От стока")&&Has("Питание"),"Bench3D comparison");
            if(screen.EndsWith("DecorAndStaff"))Check(!Camera.main&&Has("Окупается с 3")&&Has("Зал славы")&&host.Find("Декор 4"),"decor and payroll");
            if(screen.EndsWith("HUDFix")){
                var badge=host.Find("Баланс").GetComponent<SurfaceImage>();
                Check(host.Find("Фото")&&Has(" FPS · ")&&Has(" ms")&&ColorUtility.ToHtmlStringRGB(badge.color)=="06372F"&&
                    badge.color.a<1&&badge.Selected,"workbench badge and ms");
            }
            if(screen.EndsWith("PhotoMode"))Check(Camera.main&&host.Find("Снимок")&&!host.Find("Фото")&&!Has(" FPS"),"photo controls");
        }
        if(screen.StartsWith("V8_S5_")){
            if(!screen.EndsWith("MainMenuAndSettings"))CheckLayout(screen,host);
            var labels=host.GetComponentsInChildren<UnityEngine.UI.Text>();
            bool Has(string value)=>Array.Exists(labels,t=>t.text.Contains(value));
            bool Tint(Color c,int rgb){
                Color32 p=c;
                return (p.r<<16|p.g<<8|p.b)==rgb;
            }
            if(screen.EndsWith("ThermalRPM")){
                var rpm=host.Find("RPM").GetComponent<SurfaceImage>();
                Check(Tint(rpm.color,0x0f172a)&&rpm.color.a>=.89f&&host.Find("Fan")&&
                    Array.Exists(labels,t=>t.text.Contains(" RPM")&&Tint(t.color,0xe2e8f0)),"thermal RPM contrast");
            }else if(screen.EndsWith("WorkbenchAndThermal")){
                var rgb=(RectTransform)host.Find("RGB");
                var power=host.Find("Сводка ПК");
                var consumption=power.GetComponentInChildren<UnityEngine.UI.Text>();
                Check(consumption.cachedTextGenerator.lineCount==1&&!consumption.text.Contains("+"),"power summary on one line");
                Check(rgb.rect.height>=58&&rgb.GetComponentsInChildren<UnityEngine.UI.Text>().Length==2&&
                    Has("Неон-пурпур")&&(power.Find("Down")||power.Find("Up")),"RGB margins and power chevron");
                foreach(var label in rgb.GetComponentsInChildren<UnityEngine.UI.Text>()){
                    float offset=-label.rectTransform.anchoredPosition.y;
                    Check(offset>=5&&offset+label.rectTransform.rect.height<=rgb.rect.height-5,"RGB padding");
                }
            }else if(!screen.EndsWith("MainMenuAndSettings")){
                Check(!Camera.main,"3D camera still enabled "+screen);
                if(screen.EndsWith("BIOS_UEFI"))Check(Has("PCX Firmware")&&!Has("WinOS 11")&&host.Find("Fan plot").GetComponent<FanPlot>().canvasRenderer.GetMesh().vertexCount==6,"firmware header and chart");
                if(screen.EndsWith("TuneX_Dark"))Check(Has("Норма")&&Has("Лист заказа")&&host.Find("К выдаче")&&
                    Tint(host.Find("Применить").GetComponent<SurfaceImage>().color,0x2563eb)&&
                    Array.Exists(labels,t=>t.text=="Норма"&&Tint(t.color,0x6ee7b7)),"TuneX palette");
                if(screen.EndsWith("RGBSync_Unified"))Check(host.Find("Неон-пурпур").GetComponent<SurfaceImage>().Selected&&
                    Array.Exists(host.Find("Связать ПК и гараж").GetComponentsInChildren<SurfaceImage>(),p=>Tint(p.color,0x2563eb)&&p.Radius>=13),"RGB preset and switch");
                if(screen.EndsWith("WinOS7_Shop"))Check(Has("WinOS 7")&&Has("Совместимо"),"Aero shop");
                if(screen.EndsWith("WinOS11_Mail"))Check(Has("WinOS 11")&&Has("Найти причину")&&!Has("[ ]"),"mail cards");
            }
        }
        if(screen.StartsWith("V8_S4_")){
            CheckLayout(screen,host);
            var labels=host.GetComponentsInChildren<UnityEngine.UI.Text>();
            bool Has(string value)=>Array.Exists(labels,t=>t.text.Contains(value));
            if(screen.EndsWith("MailAndClientRemove")){
                Check(Has("Лимит на детали: до")&&Has("Разгон")&&Has("Тихий ПК"),"diagnosis and tuning cards");
                Check(!Has("Бюджет на детали   $109"),"RAM spoiler");
            }
            if(screen.EndsWith("ThermalAndBench"))Check(Has("CPU  101 °C")&&host.Find("Стоп Bench3D"),"thermal stop");
            if(screen.EndsWith("BIOS_UEFI"))Check(!Camera.main&&Has("XMP / EXPO")&&Has("USB-флешка")&&Has("RPM"),"UEFI overview");
            if(screen.EndsWith("TuneX_OC"))Check(!Camera.main&&Has("дБА")&&Has("Норма")&&Has("Вт"),"TuneX telemetry");
            if(screen.EndsWith("RGBSync_App"))Check(!Camera.main&&Has("Связать ПК и гараж")&&Has("Яркость"),"RGB controls");
            if(screen.EndsWith("GarageResult"))Check(host.Find("Снять").GetComponentInChildren<UnityEngine.UI.Text>().text=="Снять","client remove price");
        }
        if(screen.StartsWith("V8_Diag_")){
            var rp=(UnityEngine.Rendering.Universal.UniversalRenderPipelineAsset)QualitySettings.renderPipeline;
            Check(rp.useSRPBatcher&&rp.msaaSampleCount==1&&rp.shadowDistance==136&&Mathf.Approximately(rp.renderScale,.76f),"diagnostic High preset");
            var texts=host.GetComponentsInChildren<UnityEngine.UI.Text>();
            bool Label(string value)=>Array.Exists(texts,t=>t.text.Contains(value));
            if(screen!="V8_Diag_BSOD_Artifacts")CheckLayout(screen,host);
            if(screen=="V8_Diag_SettingsFixed")Check(Label("FXAA · Bloom · Лучи и пыль"),"Ultra description");
            if(screen=="V8_Diag_MailDetective")Check(Label("Диагностика")&&Label("Найти причину")&&host.Find("Заказы/Карточки/Принять 7"),"detective card");
            if(screen=="V8_Diag_BSOD_Artifacts")Check(!Camera.main&&Label("VIDEO_TDR_FAILURE")&&host.Find("VRAM glitch"),"BSOD");
            if(screen=="V8_Diag_POST_Debug")Check(Label("DRAM")&&Label("C5")&&GameObject.Find("PC • Orion/POST"),"physical POST");
            if(screen=="V8_Diag_ThermalCam"){
                var shader=Resources.Load<Shader>("Thermal");
                Check(shader&&!ShaderUtil.ShaderHasError(shader),"thermal shader");
                Check(Label("CPU  101 °C")&&Label("ОЗУ  45 °C"),"IR readings "+string.Join(" / ",Array.ConvertAll(texts,t=>t.text)));
                Check(Array.Exists(GameObject.Find("PC • Orion").GetComponentsInChildren<MeshRenderer>(),r=>r.sharedMaterial.shader==shader),"IR materials");
            }
        }
        if(screen is "V8_Diag_POST_Debug" or "V8_Opt_PC2026_High"){
            var psu=GameObject.Find("PC • Orion/HD psu_pro");
            Check(psu&&psu.transform.Find("Nameplate"),"PSU plate");
            foreach(var renderer in psu.GetComponentsInChildren<MeshRenderer>())
                foreach(var m in renderer.sharedMaterials)Check(m.name!="PSULabel","legacy PSU print");
        }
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
        if(screen=="BazaarV5"){
            var list=host.GetComponentInChildren<UnityEngine.UI.ScrollRect>();
            Check(list&&!list.verticalScrollbar&&list.content.rect.height<=list.viewport.rect.height&&
                list.content.Find("Продать 0")&&list.content.Find("Продать 1")&&list.content.Find("Продать 2"),"all offers visible");
        }
        if(screen=="V7_WinOS_ShopScroll"||screen=="V7_WinOS_MailOrders"){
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
            Check(GameObject.Find("Новое письмо")&&GameObject.Find("Hour21")&&RenderSettings.ambientIntensity<.2f,"clock and mail");

        if(screen=="HandsV6_Final_CPU"||screen=="LoosePartsTable"){
            var cpu=GameObject.Find("Loose cpu");
            Check(cpu&&Mathf.Abs(cpu.transform.lossyScale.x-10)<.001f&&
                Mathf.Abs(cpu.transform.GetChild(0).lossyScale.x-10*39f/61f)<.001f,"CPU 1:1 "+screen);
        }
        int total=0,casters=0,shadowTriangles=0;
        void CountCaster(Renderer r,Mesh mesh){
            if(r.shadowCastingMode==UnityEngine.Rendering.ShadowCastingMode.Off)return;
            casters++;
            for(int i=0;i<mesh.subMeshCount;i++)shadowTriangles+=(int)mesh.GetIndexCount(i)/3;
        }
        foreach(var f in UnityEngine.Object.FindObjectsByType<MeshFilter>()){
            var mesh=f.sharedMesh;
            if(!mesh||!f.TryGetComponent<Renderer>(out var r)||!r.enabled)continue;
            CountCaster(r,mesh);
            // A static batch shares the combined mesh, but each renderer draws only its own submeshes.
            int start=r.isPartOfStaticBatch?((MeshRenderer)r).subMeshStartIndex:0;
            int count=r.isPartOfStaticBatch?r.sharedMaterials.Length:mesh.subMeshCount;
            for(int i=start;i<start+count;i++)total+=(int)mesh.GetIndexCount(i)/3;
        }
        foreach(var skin in UnityEngine.Object.FindObjectsByType<SkinnedMeshRenderer>()){
            if(!skin.enabled||!skin.sharedMesh)continue;
            CountCaster(skin,skin.sharedMesh);
            for(int i=0;i<skin.sharedMesh.subMeshCount;i++)total+=(int)skin.sharedMesh.GetIndexCount(i)/3;
        }
        foreach(var line in UnityEngine.Object.FindObjectsByType<LineRenderer>())
            if(line.enabled)total+=2*(line.positionCount-1);
        var lights=UnityEngine.Object.FindObjectsByType<Light>();
        int shadowLights=Array.FindAll(lights,l=>l.enabled&&l.shadows!=LightShadows.None).Length;
        Check(shadowLights<=1,screen+" multiple shadow lights");
        if(screen.StartsWith("V8_Opt_")){
            var rp=(UnityEngine.Rendering.Universal.UniversalRenderPipelineAsset)QualitySettings.renderPipeline;
            Check(Mathf.Approximately(rp.renderScale,.76f)&&rp.mainLightShadowmapResolution==1024&&
                rp.msaaSampleCount==1&&rp.shadowCascadeCount==1&&shadowLights==1,"High "+screen);
            var probe=UnityEngine.Object.FindAnyObjectByType<ReflectionProbe>();
            Check(probe.resolution==256&&probe.boxProjection&&probe.refreshMode==UnityEngine.Rendering.ReflectionProbeRefreshMode.ViaScripting,screen+" probe");
            Check(shadowTriangles>0&&shadowTriangles<=10064,screen+" shadow budget "+shadowTriangles);
            bool walk=screen is "V8_Opt_GarageDay" or "V8_Opt_GarageNight";
            var room=GameObject.Find("Garage").transform;
            foreach(string zone in new[]{"living","television","shelf_parts","room_garage/Outer","Reading","Moonlight","wall_clock"})
                Check(room.Find(zone).gameObject.activeInHierarchy==walk,screen+" zone "+zone);
            Check(Camera.main&&Camera.main.enabled&&rp.shadowDistance==Garage.ShadowDistance(room),screen+" camera and shadows");
            if(screen=="V8_Opt_MainMenu")Check(!room.Find("PersonalPC").gameObject.activeInHierarchy&&!room.Find("desk_terminal").gameObject.activeInHierarchy,"menu culling");
            if(walk){
                bool night=screen=="V8_Opt_GarageNight";
                Check((RenderSettings.sun.shadows==LightShadows.None)==night&&
                    (room.Find("Task").GetComponent<Light>().shadows!=LightShadows.None)==night,screen+" light handoff");
                var body=room.Find("room_garage/Body").GetComponent<Renderer>();
                Check(body.isPartOfStaticBatch,screen+" static batch");
            }
        }
        if(screen is "WinOS_2024" or "V7_WinOS_MailOrders" or "V7_WinOS_ShopScroll")
            Check(!Camera.main,screen+" garage camera still enabled");
        if(screen=="FullInventory"){
            Check(GameObject.Find("Зал славы")&&GameObject.Find("Рекордсмен Bench3D")&&GameObject.Find("PCX LAB")&&
                GameObject.Find("Органайзер")&&GameObject.Find("Контур полки")&&GameObject.Find("Схемы ПК"),"full inventory and decor");
        }
        if(screen=="FullGarage"){
            var lod=GameObject.Find("Garage/ClientPC").transform.Find("Shell");
            Check(lod&&lod.gameObject.activeInHierarchy&&lod.GetChild(0).Find("GlassPanel")&&
                AssetDatabase.GetAssetPath(lod.GetComponentInChildren<MeshFilter>().sharedMesh).Contains("/Models/LOD/"),"walking LOD1");
        }
        if(screen.StartsWith("V8_Opt_")||screen is "V7_Final_MainMenu" or "V7_Final_GarageHUD" or "V8_PC_Macro2026_Ultra" or "FullGarage" or "FullBench" or "FullInventory"){
            Debug.Log($"PROFILE {screen} tris {total} casters {casters} casterTris {shadowTriangles} shadowLights {shadowLights}");
        }
        if(screen=="V8_PC_Macro2026_Ultra"){
            var root=GameObject.Find("PC • Orion").transform;
            int pcTriangles=0;
            foreach(var filter in root.GetComponentsInChildren<MeshFilter>()){
                var renderer=filter.GetComponent<Renderer>();
                if(!renderer||!renderer.enabled||!filter.sharedMesh)continue;
                if(filter.name.StartsWith("FanBlade")||filter.name is "Hose0" or "Hose1" or "ATX" or "Radiator")
                    Check(renderer.shadowCastingMode==UnityEngine.Rendering.ShadowCastingMode.Off&&renderer.receiveShadows,"PC shadow "+filter.name);
                for(int i=0;i<filter.sharedMesh.subMeshCount;i++)pcTriangles+=(int)filter.sharedMesh.GetIndexCount(i)/3;
            }
            Check(pcTriangles>0&&pcTriangles<=55000,"flagship triangle count "+pcTriangles);
            Debug.Log($"PASS 2026 flagship PC {pcTriangles} triangles, scene {total}/200000");
        }
        if(screen=="V7_PC_Era2026_AIO"||screen=="FullBench"){
            var root=GameObject.Find("PC • Orion").transform;
            foreach(string name in new[]{"Radiator","Hose0","Hose1","FanBlade_Rad2","FanBlade_GPU2"}){
                Check(Array.Exists(root.GetComponentsInChildren<MeshFilter>(),f=>f.name==name),"HD component "+name);
            }
        }
        if(screen=="V7_PC_Era2026_AIO"||screen=="FullGarage"||screen=="FullBench"||screen=="FullInventory")Debug.Log($"Measured {screen} {total}/200000 triangles");
        Check(total<=200000,screen+" active scene triangles "+total);
        peakScene=Math.Max(peakScene,total);
        int combined=total;
        foreach(var renderer in host.GetComponentsInChildren<CanvasRenderer>()){
            if(renderer.cull)continue;
            var mesh=renderer.GetMesh();
            if(mesh)for(int i=0;i<mesh.subMeshCount;i++)combined+=(int)mesh.GetIndexCount(i)/3;
        }
        Check(combined<=200000,screen+" including HUD triangles "+combined);
        peakWithUI=Math.Max(peakWithUI,combined);
        if(screen.StartsWith("V8_S5_"))Debug.Log($"PASS geometry {screen} {combined} including {combined-total} UI");
        if(screen=="NoSignalV2"){
            var labels=host.GetComponentsInChildren<UnityEngine.UI.Text>();
            Check(Array.Exists(labels,l=>l.text=="Монитор")&&Array.Exists(labels,l=>l.text=="Нет сигнала")&&
                !Array.Exists(labels,l=>l.text.Contains("WinOS")||l.text=="Рабочий стол"),"monitor OSD without desktop");
        }
        if(screen=="Overclock"||screen=="UEFI_OC_2024")
            Check(host.GetComponentsInChildren<UnityEngine.UI.Slider>().Length==(screen=="Overclock"?2:3),"tuning sliders "+screen);
        if(screen=="OrdersV4"||screen=="WinOS_2024")
            foreach(var button in host.GetComponentsInChildren<UnityEngine.UI.Button>())
                Check(button.GetComponent<ButtonFeel>(),"press feedback "+button.name);
        if(screen=="BenchLive3D"||screen=="BenchmarkBase"||screen=="BSOD_2024"){
            var scene=UnityEngine.Object.FindAnyObjectByType<PCGame>().PreviewScene;
            bool live=screen=="BenchLive3D";
            if(live){
                var metrics=Array.Find(host.GetComponentsInChildren<UnityEngine.UI.Text>(),v=>v.text.Contains("дБА")&&v.text.Contains("RPM"));
                Check(metrics&&metrics.transform.parent.GetSiblingIndex()>host.Find("Bench telemetry").GetSiblingIndex(),"Bench3D readings behind panel");
            }
            Check(scene!=null&&scene.Active==live&&scene.Texture.IsCreated()==live&&scene.Texture.width==480&&
                scene.Texture.height==270&&scene.Triangles<=900,"benchmark lifecycle "+screen);
            Debug.Log($"PASS BenchScene {scene.Triangles} triangles, active {live}");
        }
        if(screen.StartsWith("Preset")){
            var profile=(UnityEngine.Rendering.Universal.UniversalRenderPipelineAsset)QualitySettings.renderPipeline;
            int id=screen[6]-'0';
            var data=profile.rendererDataList[id>=2?0:2];
            var ao=data.rendererFeatures.Find(f=>f is UnityEngine.Rendering.Universal.ScreenSpaceAmbientOcclusion);
            var camera=Camera.main.GetComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>();
            Check(camera.scriptableRenderer==profile.GetRenderer(id>=2?0:2),screen+" renderer");
            var probe=UnityEngine.Object.FindAnyObjectByType<ReflectionProbe>();
            Check((!ao||!ao.isActive)&&profile.msaaSampleCount==1&&profile.shadowCascadeCount==1&&
                !profile.supportsCameraDepthTexture&&!profile.supportsCameraOpaqueTexture&&!camera.requiresDepthTexture&&
                camera.renderPostProcessing==(id>0)&&profile.supportsHDR==(id>=2)&&Camera.main.allowHDR==(id>=2)&&
                profile.hdrColorBufferPrecision==UnityEngine.Rendering.Universal.HDRColorBufferPrecision._32Bits&&
                profile.shadowDistance==Garage.ShadowDistance(GameObject.Find("Garage").transform)&&
                profile.mainLightShadowmapResolution==Mathf.Min(1024,256<<id)&&PlayerPrefs.GetInt("graphics",-1)==id&&
                !camera.requiresColorTexture&&!Camera.main.allowMSAA&&camera.renderShadows==(id>0)&&
                camera.antialiasing==(id==0?UnityEngine.Rendering.Universal.AntialiasingMode.None:UnityEngine.Rendering.Universal.AntialiasingMode.FastApproximateAntialiasing)&&
                probe.resolution==new[]{128,128,256,512}[id]&&shadowLights==(id==0?0:1),screen+" quality");
            if(ao)CheckAO(ao,screen);
            Check(UnityEngine.Object.FindObjectsByType<LightShaft>().Length==(id>=2?2:0),screen+" light shafts");
            Check(profile.useSRPBatcher&&Mathf.Approximately(profile.renderScale,new[]{.58f,.68f,.76f,.84f}[id]),screen);
            var pipeline=(UnityEngine.Rendering.Universal.UniversalRenderPipeline)UnityEngine.Rendering.RenderPipelineManager.currentPipeline;
            Check(QualitySettings.globalTextureMipmapLimit==0&&QualitySettings.anisotropicFiltering==AnisotropicFiltering.Enable,screen+" mip limit");
            Check(!profile.fsrOverrideSharpness&&pipeline.activeUpscalerName=="Bilinear",screen+" upscaler "+pipeline.activeUpscalerName);
            Debug.Log($"PASS preset {id} {pipeline.activeUpscalerName} shadows {profile.mainLightShadowmapResolution} MSAA {profile.msaaSampleCount} scale {profile.renderScale}");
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
        int graphics=PlayerPrefs.GetInt("graphics",-1),limit=PlayerPrefs.GetInt("fpsLimit",-1),target=Application.targetFrameRate;
        string custom=PlayerPrefs.GetString("graphics.custom","");
        try{
            try{UnityEngine.Object.FindAnyObjectByType<PCGame>().Preview(CheckScreen);}
            finally{
                Application.targetFrameRate=target;
                if(custom=="")PlayerPrefs.DeleteKey("graphics.custom");else PlayerPrefs.SetString("graphics.custom",custom);
                if(limit<0)PlayerPrefs.DeleteKey("fpsLimit");else PlayerPrefs.SetInt("fpsLimit",limit);
                if(graphics<0)PlayerPrefs.DeleteKey("graphics");
                else PlayerPrefs.SetInt("graphics",graphics);
                PlayerPrefs.Save();
            }
            Debug.Log($"PASS active scene peak {peakScene}/200000 triangles, including UI {peakWithUI}/200000");
            Debug.Log("PASS UI and rendering, graphics presets, camera views, receipt and responsive shelf");
            EditorApplication.Exit(0);
        }catch(Exception e){Debug.LogException(e);EditorApplication.Exit(1);}
    }
}
