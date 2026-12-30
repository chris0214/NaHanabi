using UdonSharp;
using UnityEngine;
using VRC.SDKBase;
using VRC.Udon.Common.Interfaces;

// A single synchronized start time. Only new launches and active slots cost work per frame.
[UdonBehaviourSyncMode(BehaviourSyncMode.Manual)]
public class HanabiShowPlayer : UdonSharpBehaviour
{
    [HideInInspector] public string scoreGuid;
    [HideInInspector] public int version;
    [HideInInspector] public float duration;
    [HideInInspector] public MeshRenderer[] pool;
    [HideInInspector] public float[] times, ends;
    [HideInInspector] public int[] slots, routes;
    [HideInInspector] public Vector3[] pads;
    [HideInInspector] public Vector4[] aims;
    [HideInInspector] public Color[] sky;
    [UdonSynced] private double epoch;
    [UdonSynced] private int run;
    [UdonSynced] private int showVersion;
    private int seen, next, skyID;
    private double startAt;
    private bool ready, playing;
    private Material[] displays;
    private int[] current;

    private void Start()
    {
        if(pool==null || pool.Length==0)return;
        displays=new Material[pool.Length];
        current=new int[pool.Length];
        for(int i=0;i<pool.Length;i++) {
            if(!Utilities.IsValid(pool[i]))return;
            current[i]=-1;
            displays[i]=pool[i].material;
            pool[i].enabled=false;
        }
        if(sky!=null && sky.Length>0)skyID=VRCShader.PropertyToID("_UdonHanabiRGB");
        ready=true;
        Restore();
    }
    public override void Interact()
    {
        if(ready && !playing)SendCustomNetworkEvent(NetworkEventTarget.Owner,nameof(RequestShow));
    }
    public void RequestShow()
    {
        if(!ready || !Networking.IsOwner(gameObject))return;
        double now=Networking.GetServerTimeInSeconds();
        if(run>0 && Networking.CalculateServerDeltaTime(now,epoch)<duration+.35)return;
        epoch=now;
        run++;
        showVersion=version;
        RequestSerialization();
        Restore();
    }
    public override void OnDeserialization(){Restore();}
    private void Restore()
    {
        if(!ready || run<=seen)return;
        ClearDisplay();
        seen=run;
        startAt=epoch;
        if(showVersion!=version)return;
        next=0;playing=true;
        Tick();
    }
    private void Update(){if(playing)Tick();}
    private void Tick()
    {
        float time=(float)Networking.CalculateServerDeltaTime(Networking.GetServerTimeInSeconds(),startAt)-.35f;
        if(time<0)return;
        if(time>=duration){ClearDisplay();return;}
        while(next<times.Length && times[next]<=time) {
            int n=next;
            next++;
            if(ends[n]<=time)continue;
            int slot=slots[n];
            current[slot]=n;
            pool[slot].transform.position=pads[n];
            displays[slot].SetVector("_Aim",aims[n]);
            if(routes[n]>=0)displays[slot].SetFloat("_Route",routes[n]);
        }
        for(int i=0;i<pool.Length;i++) {
            int j=current[i];
            if(j<0)continue;
            if(time>=ends[j]) {
                pool[i].enabled=false;
                current[i]=-1;
            } else {
                displays[i].SetFloat("_Age",time-times[j]);
                if(!pool[i].enabled)pool[i].enabled=true;
            }
        }
        if(sky!=null && sky.Length>0) {
            float x=Mathf.Min(time*15,sky.Length-1);
            Color c=Color.Lerp(sky[(int)x],sky[Mathf.CeilToInt(x)],x-(int)x);
            VRCShader.SetGlobalVector(skyID,new Vector4(c.r,c.g,c.b,0));
        }
    }
    private void ClearDisplay()
    {
        if(!ready)return;
        for(int i=0;i<pool.Length;i++){
            current[i]=-1;
            if(Utilities.IsValid(pool[i]))pool[i].enabled=false;
        }
        if(playing && sky!=null && sky.Length>0)VRCShader.SetGlobalVector(skyID,Vector4.zero);
        playing=false;
    }
    private void OnDisable(){ClearDisplay();}
    private void OnEnable(){if(ready){seen=0;Restore();}}
}
