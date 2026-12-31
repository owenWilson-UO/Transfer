using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using TMPro;
using static AbilityFX;

// A tool can only be acquired by the player crossing its physical pickup.
// Campaign stages keep their original unlock triggers. Direct entry to a later
// stage places any missing earlier tools inside the starting elevator.
public sealed class LabStation : MonoBehaviour
{
    public Effect kind;
    public bool Taken {get;private set;}
    TransferThrowable player;
    PlayerUpgradeData inventory;
    Transform tool;
    Light glow;
    float height;
    float start;
    string Model => kind.ToString();

    public static void Prepare(TransferThrowable player,PlayerUpgradeData data)
    {
        var scene=player.gameObject.scene.name;
        var body=player.transform;
        var camera=player.cam.GetComponent<Camera>();
        var pipeline=camera.GetUniversalAdditionalCameraData();
        pipeline.renderPostProcessing=true;
        pipeline.antialiasing=AntialiasingMode.FastApproximateAntialiasing;
        var volume=new GameObject("Lab optics").AddComponent<Volume>();
        volume.isGlobal=true;
        volume.priority=6;
        var contrast=volume.profile.Add<ColorAdjustments>();
        contrast.contrast.Override(9);
        var vignette=volume.profile.Add<Vignette>();
        vignette.intensity.Override(.17f);
        vignette.smoothness.Override(.58f);
        var bloom=volume.profile.Add<Bloom>();
        bloom.threshold.Override(1.04f);
        bloom.intensity.Override(.24f);
        if(scene=="Relay07")
        {
            Place(player,data,Effect.Transfer,new(0,1.14f,9.6f));
            Place(player,data,Effect.Psylink,new(0,1.09f,39));
            Place(player,data,Effect.Ignition,new(0,1.1f,80.2f));
            return;
        }
        // Bounce from the white room surfaces and a small light on the chassis.
        RenderSettings.ambientMode=AmbientMode.Trilight;
        RenderSettings.ambientSkyColor=new Color(.67f,.72f,.75f);
        RenderSettings.ambientEquatorColor=new Color(.43f,.46f,.49f);
        RenderSettings.ambientGroundColor=new Color(.29f,.30f,.31f);
        var service=new GameObject("Optical fill").AddComponent<Light>();
        service.transform.SetParent(player.cam,false);
        service.transform.localPosition=new(-.22f,.38f,-.28f);
        service.type=LightType.Point;
        service.color=new(.74f,.9f,1);
        service.intensity=.39f;
        service.range=3.7f;
        bool later=scene=="Level1" || scene=="Level2" || scene=="Level3";
        if(later && data.maxTransferAmount==0)
            Place(player,data,Effect.Transfer,body.position+new Vector3(-1.04f,.13f,1.24f),true);
        if((scene=="Level2" || scene=="Level3") && data.maxIgnitionAmount==0)
            Place(player,data,Effect.Ignition,body.position+new Vector3(1.04f,.13f,scene=="Level2"?1.24f:2.78f),true);
        if(scene=="Level3" && data.maxPsylinkAmount==0)
            Place(player,data,Effect.Psylink,body.position+new Vector3(1.04f,.13f,1.24f),true);
    }

    static void Place(TransferThrowable owner,PlayerUpgradeData data,Effect type,Vector3 point,bool compact=false)
    {
        var station=new GameObject(type+" station").AddComponent<LabStation>();
        station.player=owner;
        station.inventory=data;
        station.kind=type;
        station.transform.position=point;
        station.gameObject.layer=LayerMask.NameToLayer("Ignore Raycast");
        var trigger=station.gameObject.AddComponent<BoxCollider>();
        trigger.isTrigger=true;
        trigger.size=compact?new Vector3(.88f,1.65f,.85f):new Vector3(2.35f,2.65f,1.6f);
        station.Build(compact);
    }

    // Give the existing pickups the same world models as the held tools.
    public static void Dress(MonoBehaviour original, Effect type)
    {
        foreach(var r in original.GetComponentsInChildren<MeshRenderer>()) r.enabled=false;
        foreach(var dock in FindObjectsByType<EquipmentDock>())
            if(dock.pickup==original)
            {
                dock.Load(type);
                return;
            }
        var station=new GameObject("Display").AddComponent<LabStation>();
        station.transform.SetParent(original.transform,false);
        station.transform.localScale=new(1/original.transform.lossyScale.x,1/original.transform.lossyScale.y,1/original.transform.lossyScale.z);
        station.kind=type;
        station.Build(false);
    }

    void Build(bool compact)
    {
        var model=LabTool.DisplayModel(kind,transform);
        tool=model.transform;
        height=tool.localScale.x;
        Attach(model,kind,false);
        glow=new GameObject("Beacon").AddComponent<Light>();
        glow.transform.SetParent(transform,false);
        glow.transform.localPosition=new(0,.23f,-.31f);
        glow.type=LightType.Point;
        glow.range=3;
        glow.color=kind==Effect.Transfer?new(.11f,.69f,1):kind==Effect.Psylink?new(.62f,.16f,1):new(1,.34f,.04f);
        if(!compact && gameObject.scene.name!="Relay07")
            StationField.Create(transform,glow.color);
        if(!player) return;
        var label=new GameObject("Identification",typeof(TextMeshPro)).GetComponent<TextMeshPro>();
        label.transform.SetParent(transform,false);
        label.transform.localPosition=new(0,.68f,0);
        label.alignment=TextAlignmentOptions.Center;
        label.fontSize=compact?.93f:2.35f;
        label.color=Color.Lerp(glow.color,Color.white,.65f);
        label.outlineWidth=.18f;
        label.text=Model.ToUpperInvariant();
    }

    void Update()
    {
        if(!tool) return;
        float clock=Time.time;
        float u=Taken?Mathf.Clamp01((clock-start)/.22f):0;
        float wave=Mathf.Sin(clock*2.8f);
        tool.localPosition=new(0,wave*.065f+.24f*u,0);
        tool.localRotation=Quaternion.Euler(0,169+Mathf.Sin(clock*1.6f)*33+u*u*165,-17+wave*4);
        tool.localScale=Vector3.one*(height*(1-u*u));
        glow.intensity=(1.32f+.24f*wave)*(1+u);
        if(u>=1) Destroy(gameObject);
    }

    void OnTriggerEnter(Collider other)
    {
        if(!player || Taken || other.attachedRigidbody!=player.GetComponent<Rigidbody>()) return;
        Taken=true;
        start=Time.time;
        GetComponent<Collider>().enabled=false;
        if(kind==Effect.Transfer)
        {
            inventory.maxTransferAmount=1;
            player.transferAmount=1;
            player.SpawnHandKnife();
        }
        else if(kind==Effect.Ignition)
        {
            inventory.maxIgnitionAmount=1;
            var fire=player.GetComponent<IgnitionThrowable>();
            fire.ignitionAmount=1;
            fire.SpawnHandKnife();
        }
        else inventory.maxPsylinkAmount=1;
        Pulse(transform.position,kind);
    }

    public static void Pulse(Vector3 point,Effect type)
    {
        var actor=FindAnyObjectByType<TransferThrowable>();
        bool inRoom=false;
        if(actor && actor.gameObject.scene.name!="Relay07")
        {
            Transform model=null;
            foreach(var dock in FindObjectsByType<EquipmentDock>())
                if(dock.pickup && (dock.pickup.transform.position-point).sqrMagnitude<.01f)
                {
                    model=dock.Issue();
                    inRoom=true;
                    break;
                }
            if(actor.Motion) StationField.Receive(actor.cam,actor.Motion,type,model);
            else if(model) Destroy(model.gameObject);
            FindAnyObjectByType<WristDisplay>()?.Acquired(type);
        }
        if(!inRoom)
        {
            var signal=type==Effect.Transfer?Effect.Arrival:type==Effect.Psylink?Effect.LinkPulse:Effect.Scorch;
            Burst(signal,point,Vector3.up,.61f,.32f);
        }
        var audio=TransferAudio.Current;
        audio.ReleaseModule(type,point);
        // Relay and legacy rigs have no hand animation to signal contact.
        if(!actor || !actor.Motion || actor.gameObject.scene.name=="Relay07")
            audio.SeatModule(type,StationField.ContactTime(type));
    }
}
