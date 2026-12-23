using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class Checks
{
    static void Check(bool condition,string message){
        if(!condition)throw new Exception("TEST FAILED: "+message);
    }
    public static void Rules(){
        var w=new Workshop();
        for(int i=0;i<5;i++){
            int old=w.balance;
            w.StartJob(i);
            if(i==0){
                Check(w.Fit(),"board");
                Check(!w.Fit(true),"socket");
                w.Undo();Check(w.balance==old,"refund");
            }
            while(!w.Ready)Check(w.Fit(w.Premium&&w.Hardware),"stage "+i);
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
        EditorSceneManager.OpenScene("Assets/Scenes/Workshop.unity");
        QualitySettings.SetQualityLevel(0,true);
        SessionState.SetBool("PCX.capture",true);
        EditorApplication.update+=Capture;
        EditorApplication.EnterPlaymode();
    }
    [InitializeOnLoadMethod]
    static void OnLoad(){
        if(!SessionState.GetBool("PCX.capture",false))return;
        EditorApplication.update+=Capture;
    }
    static void Capture(){
        if(!EditorApplication.isPlaying||Time.frameCount<14||!UnityEngine.Object.FindAnyObjectByType<PCGame>())return;
        EditorApplication.update-=Capture;
        SessionState.SetBool("PCX.capture",false);
        try{
            UnityEngine.Object.FindAnyObjectByType<PCGame>().Preview();
            Debug.Log("PASS UI and rendering");
            EditorApplication.Exit(0);
        }catch(Exception e){Debug.LogException(e);EditorApplication.Exit(1);}
    }
}
