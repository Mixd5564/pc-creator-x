using UnityEngine;
using UnityEngine.Rendering;

// Only a light transition can queue a new capture after the initial one.
public sealed class GarageLighting : MonoBehaviour
{
    LightSwitch main,bench;
    Light task,overhead,reading,window;
    LightSwitch cozy;
    bool walking;
    Vector3 position;
    // The ceiling fill replaces the decorative point lights while the workshop is lit.
    public void Zone(bool walk,Vector3 eye){
        walking=walk;position=eye;
        bool ceiling=walk&&main.On;
        if(overhead.enabled!=ceiling)overhead.enabled=ceiling;
        bool lounge=walk&&!ceiling&&cozy.On&&eye.z< -34;
        bool nearWindow=walk&&!ceiling&&eye.x< -16&&eye.z> -34;
        if(reading.enabled!=lounge)reading.enabled=lounge;
        if(window.enabled!=nearWindow)window.enabled=nearWindow;
    }
    ReflectionProbe probe;
    LightShadows shadows;
    float captureAt;
    int capture=-1;

    public void Connect(LightSwitch[] controls){
        main=controls[0];
        bench=controls[1];cozy=controls[2];
        overhead=transform.Find("Overhead").GetComponent<Light>();
        reading=transform.Find("Reading").GetComponent<Light>();
        window=transform.Find("Moonlight").GetComponent<Light>();
        Zone(false,Vector3.zero);
        task=transform.Find("Task").GetComponent<Light>();
        probe=FindAnyObjectByType<ReflectionProbe>();
        probe.mode=ReflectionProbeMode.Realtime;
        probe.refreshMode=ReflectionProbeRefreshMode.ViaScripting;
        probe.timeSlicingMode=ReflectionProbeTimeSlicingMode.IndividualFaces;
        probe.cullingMask&=~((1<<5)|(1<<28)); // UI and first-person overlay
        foreach(var control in controls)control.changed=Switched;
        captureAt=Time.unscaledTime;
    }
    public void Quality(int level,int shadowLevel){
        probe.resolution=level==3?512:level==2?256:128;
        shadows=shadowLevel>=2?LightShadows.Soft:shadowLevel==1?LightShadows.Hard:LightShadows.None;
        SelectCaster();
    }
    void SelectCaster(){
        RenderSettings.sun.shadows=LightShadows.None;
        task.shadows=LightShadows.None;
        if(main.On)RenderSettings.sun.shadows=shadows;
        else if(bench.On)task.shadows=shadows;
    }
    void Switched(){
        Zone(walking,position);
        SelectCaster();
        // Wait for the ambient fade, coalescing rapid toggles.
        captureAt=Time.unscaledTime+.36f;
        enabled=true;
    }
    void LateUpdate(){
        if(Time.unscaledTime<captureAt||capture>=0&&!probe.IsFinishedRendering(capture))return;
        capture=probe.RenderProbe();
        enabled=false;
    }
}
