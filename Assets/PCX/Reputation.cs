using System;
using UnityEngine;

public partial class Workshop
{
    [SerializeField] int ratingSum,ratedOrders,vipClient;
    [SerializeField] int wrongReplacements;
    static readonly string[] Clients={"Анна Белова","Марк Лебедев","Алиса Орлова","Олег Романов","Даша Петрова","Илья Серов"};
    static readonly string[] VipNames={"Лера • стример","Марат • киберспортсмен","Артём • техноблогер","Ева • композитор"};
    static readonly RGBMode[] Colors={RGBMode.Purple,RGBMode.Blue,RGBMode.Orange,RGBMode.Emerald};
    static readonly string[] Tints={"Пурпур","Синий","Янтарь","Изумруд"};
    public float Rating=>ratedOrders<=0?4:Mathf.Clamp((float)ratingSum/ratedOrders,1,5);
    public string RatingLabel=>Rating.ToString("0.0",System.Globalization.CultureInfo.InvariantCulture);
    public bool Vip=>job==9&&vipClient>=1&&vipClient<=VipNames.Length;
    // A repeatable roll per day and delivery count. Reopening mail never rerolls the offer.
    uint MailSeed{
        get{
            unchecked{
                uint seed=(uint)(day*73856093^done*19349663^CurrentYear*83492791);
                seed=(seed^(seed>>16))*0x7feb352du;
                return seed^(seed>>15);
            }
        }
    }
    public bool VipOffer=>Catalog&&!sandbox&&job<0&&Rating>=4.5f&&MailSeed%5==0;
    int VipIndex=>Vip?vipClient-1:(int)(MailSeed/5%4);
    public string VipName=>VipNames[VipIndex];
    public string VipTint=>Tints[VipIndex];
    public RGBMode VipColor=>Colors[VipIndex];
    public int VipLabor=>Vip?Labor(9):Percent(Labor(9),122);
    public bool VipRgb=>!Vip||os.rgbMode==VipColor&&os.effect==RgbEffect.Static&&os.dimming<100;
    public bool StartVip(){
        if(!VipOffer)return false;
        int client=VipIndex+1,fee=VipLabor;
        StartJob(9);
        if(job!=9)return false;
        vipClient=client;quotedWork=fee;
        return true;
    }
    public bool NeedsRepairHelp{
        get{
            if(!Repair||!Broken||!Contract)return false;
            // Do not leak the faulty part through the price or a changing hint.
            if(Detective)return balance<Budget(7);
            int slot=FaultSlot(Fault);
            return balance<PartsEstimate(job)&&(slot==5||Personal.Count(Selected(slot))==0);
        }
    }

    public sealed class Review
    {
        public string client,order,comment;
        public int stars,work,parts,bonus,score,peak,noise,delta;
        public bool diagnosis;
    }
    [NonSerialized] public Review lastReview;
    void ReviewOrder(){
        var r=new Review{
            order=JobTitle,client=Vip?VipName:Clients[(done+job)%Clients.Length],
            work=Contract?Labor(job):Fee(job),bonus=Bonus,diagnosis=Detective
        };
        r.parts=Fee(job)-r.work-r.bonus;
        if(os!=null&&os.score>0){
            var s=os.Measure(this,1);
            r.score=os.score;r.peak=s.Peak;r.noise=s.noise;
            r.delta=r.score-os.Measure(this,1,default,default,false).points;
        }
        bool quiet=job==9&&r.noise<=NoiseLimit;
        bool fast=r.score>0&&(r.delta>0||targetScore>0&&r.score>targetScore);
        bool precise=Detective&&r.bonus>0;
        int mistakes=Math.Max(wrongReplacements,repairMistake?1:0);
        r.stars=Mathf.Clamp(4+(precise||fast||quiet||r.bonus>0||Repair&&!repairMistake?1:0)
            -Math.Min(3,mistakes)-(tuningCrash?1:0),1,5);
        r.comment=mistakes>0?"Всё работает, но часть замен оказалась лишней.":
            tuningCrash?"После сбоя ПК настроили заново. Теперь всё стабильно.":
            precise?"Сразу нашли причину и заменили только нужное.":
            quiet?"Даже под нагрузкой почти не слышно вентиляторов.":
            fast?"В тестах есть запас. Именно на это я рассчитывал!":
            Repair?"Поломка устранена, и лишних расходов нет.":
            Cleaning?"Пыли как не бывало. Спасибо за аккуратность!":
            "Работу проверил. Всё сделано по заказу.";
        ratingSum+=r.stars;ratedOrders++;lastReview=r;
    }
}