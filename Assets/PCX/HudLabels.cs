using System;
using UnityEngine;

// Pre-format the bounded live readouts away from the frame loop. No per-frame
// concatenation, string interpolation, material changes or canvas reconstruction.
public partial class PCGame
{
    static string[] Captions(int count,Func<int,string> format){
        var result=new string[count];
        for(int i=0;i<count;i++)result[i]=format(i);
        return result;
    }
    static readonly string[] percentText=Captions(101,i=>i+"%");
    static readonly string[] energyText=Captions(301,i=>$"{i/60}:{i%60:00}");
    static readonly string[] scanNames={"shell","core","net","drivers","audio","kernel"};
    static readonly string[] scanText=Captions(61,i=>@"C:\WinOS\System32\"+scanNames[i%6]+(120+i)+".dll");
    static readonly string[] dumpLegacy=Captions(101,i=>"Dumping physical memory: "+percentText[i]);
    static readonly string[] dumpModern=Captions(101,i=>"Сбор данных   "+percentText[i]);
    static readonly string[] rpmText=Captions(2501,i=>i+" RPM");
    static readonly string[] noiseText=Captions(49,i=>"/    "+i+" дБА");
    string[][] sensorText;
    void PrepareSensorText(){
        if(sensorText!=null)return;
        sensorText=new string[sensorNames.Length][];
        for(int i=0;i<sensorNames.Length;i++){
            string label=sensorNames[i];
            sensorText[i]=Captions(192,t=>label+"  "+t+" °C");
        }
    }

    // Bench3D already refreshes at 60 steps per run. Load rises during the
    // first fifth. Freeze the presentation samples, never the simulation.
    const int benchSteps=60;
    string[] benchFps;
    readonly string[] loadText=new string[benchSteps/5+1];
    readonly string[,] checklistText=new string[benchSteps+1,4];
    int checklistCount;
    void PrepareBenchText(){
        PrepareSensorText();
        int maxFps=Mathf.CeilToInt(OS.Points(game)*1.1f/78f);
        benchFps??=fpsValues;
        if(maxFps>=benchFps.Length)benchFps=Captions(maxFps+1,n=>n+" FPS");
        for(int i=0;i<loadText.Length;i++){
            var s=OS.Measure(game,i/(float)(loadText.Length-1));
            loadText[i]=s.watts+" Вт  /  "+s.noise+" дБА     "+s.rpm+" RPM    VRM "+s.vrm+" °C"+(s.Throttled?"    Троттлинг":"");
        }
    }
    void PrepareTuningRows(){
        int step=0;
        void Record(string caption,bool met)=>checklistText[step,checklistCount++]=caption;
        Action<string,bool> writer=Record;
        for(;step<=benchSteps;step++){
            checklistCount=0;
            game.TuningChecklist(writer,step/(float)benchSteps);
        }
    }
    void UpdateTuningRows(){
        if(!tuningRows[0]||!tuningRows[0].isActiveAndEnabled)return;
        int n=Mathf.FloorToInt(OS.progress*benchSteps);
        for(int i=0;i<checklistCount;i++)tuningRows[i].text=checklistText[n,i];
    }
}
