using UdonSharp;
using UnityEngine;
using VRC.SDKBase;
using VRC.Udon.Common.Interfaces;

[UdonBehaviourSyncMode(BehaviourSyncMode.Manual)]
public class HanabiTrigger : UdonSharpBehaviour
{
    public MeshRenderer firework;
    public float duration;
    public int version;
    public bool lightDemoSky;
    public float ascent;
    [HideInInspector] public Color[] skyCurve;
    [HideInInspector] public int flightCount;
    private int skyID, colorID;

    [UdonSynced] private int shot;
    [UdonSynced] private int activeVersion;
    [UdonSynced] private double epoch;
    private int accepted;
    private double startAt;
    private Material display;
    private bool playing;

    private void Start()
    {
        if(!Utilities.IsValid(firework)) return;
        display=firework.material;
        if(lightDemoSky) {
            skyID=VRCShader.PropertyToID("_UdonHanabiPulse");
            colorID=VRCShader.PropertyToID("_UdonHanabiRGB");
        }
        firework.enabled=false;
        Restore();
    }

    public override void Interact()
    {
        if(playing) return;
        SendCustomNetworkEvent(NetworkEventTarget.Owner,nameof(RequestShot));
    }

    public void RequestShot()
    {
        if(!Networking.IsOwner(gameObject) || !Utilities.IsValid(display)) return;
        double now=Networking.GetServerTimeInSeconds();
        if(shot>0 && Networking.CalculateServerDeltaTime(now,epoch)<duration+.35) return;
        epoch=now;
        activeVersion=version;
        shot++;
        RequestSerialization();
        Restore();
    }

    public override void OnDeserialization(){ Restore(); }

    private void Restore()
    {
        if(shot<=accepted || !Utilities.IsValid(display)) return;
        accepted=shot;
        startAt=epoch;
        playing=activeVersion==version;
        if(!playing) {
            firework.enabled=false;
            Debug.LogWarning("[Hanabi] preset mismatch");
            return;
        }
        if(flightCount>0)display.SetFloat("_Route",(shot-1)%flightCount);
        UpdateDisplay();
    }

    private void Update(){ if(playing) UpdateDisplay(); }

    private void Sky(float t)
    {
        if(skyCurve==null || skyCurve.Length<2) {
            VRCShader.SetGlobalFloat(skyID,t<0?0:Mathf.Exp(-t*1.3f));
            return;
        }
        float f=Mathf.Clamp01(t/6f)*(skyCurve.Length-1);
        Color c=t<0?Color.clear:Color.Lerp(skyCurve[(int)f],skyCurve[Mathf.CeilToInt(f)],f-(int)f);
        VRCShader.SetGlobalVector(colorID,new Vector4(c.r,c.g,c.b,0));
    }

    private void UpdateDisplay()
    {
        float age=(float)Networking.CalculateServerDeltaTime(Networking.GetServerTimeInSeconds(),startAt)-.35f;
        if(age>=duration) {
            firework.enabled=false;
            if(lightDemoSky)Sky(-1);
            playing=false;
            return;
        }
        if(age>=0) {
            display.SetFloat("_Age",age);
            if(lightDemoSky)Sky(age-ascent);
            if(!firework.enabled) firework.enabled=true;
        }
    }

    private void OnDisable()
    {
        if(lightDemoSky && skyID!=0)Sky(-1);
        if(Utilities.IsValid(firework))firework.enabled=false;
    }
}
