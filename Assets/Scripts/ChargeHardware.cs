using UnityEngine;
using static UnityEngine.Mathf;
using Ability = UpgradeManagerUI.Ability;

// The wrist meshes and each index plate are rigid attachments. No colliders,
// animation overrides, or additional gameplay timers are required.
internal sealed class ChargeHardware
{
    readonly TransferThrowable transfer;
    readonly IgnitionThrowable fire;
    readonly PsylinkThrowable link;
    readonly Transform view, holder;
    readonly Renderer band, gauge, nozzle;
    public Transform Tip=>nozzle.transform;
    public Vector3 Port=>band.transform.TransformPoint(bulbs[0]);
    readonly Renderer[] plates=new Renderer[3];
    readonly Material glass;
    readonly MaterialPropertyBlock props=new();
    readonly SignalMesh light;
    readonly Vector3[] bulbs=new Vector3[3];
    readonly Vector3[] ringDirections=new Vector3[32];
    Vector3Int previousTier=new(-1,-1,-1), previousStock;
    static readonly int Cells=Shader.PropertyToID("_Cells");

    public ChargeHardware(TransferThrowable tool,IgnitionThrowable ignition,PsylinkThrowable psy,
                          Transform left,Transform right)
    {
        transfer=tool;
        fire=ignition;
        link=psy;
        view=tool.cam;
        holder=new GameObject("Charge glints").transform;
        holder.SetParent(view,false);
        light=new SignalMesh(holder);
        glass=new Material(Resources.Load<Shader>("ChargeGlass")) { hideFlags=HideFlags.HideAndDontSave };
        var parts=Resources.Load<GameObject>("ChargeHardware").transform;
        band=Seat(parts.Find("Capacitors"),right,158f);
        gauge=Seat(parts.Find("LinkMeter"),left);
        for(int i=0;i<ringDirections.Length;i++)
        {
            float a=i*2*PI/ringDirections.Length;
            ringDirections[i]=new Vector3(Cos(a),0,Sin(a));
        }
        const string name="mixamorig8:LeftHandIndex";
        var joint=left.Find(name+"1");
        for(int i=0;i<3;i++)
        {
            var next=i==2?null:joint.Find(name+(i+2));
            float length=next?Vector3.Distance(next.position,joint.position):.022f;
            var plate=Mount(parts.Find("ThermalPlate"),joint);
            var obj=plate.transform;
            obj.localPosition=Vector3.up*(length*.5f/Abs(joint.lossyScale.y));
            obj.localScale=Vector3.Scale(obj.localScale,new Vector3(1,(length-.005f)/.02f,1));
            plates[i]=plate;
            if(i==2)
            {
                nozzle=Mount(parts.Find("IgniterTip"),joint);
                nozzle.transform.localPosition=obj.localPosition;
                nozzle.transform.localScale=obj.localScale;
            }
            joint=next;
        }
        for(int i=0;i<3;i++)
        {
            float angle=(i-1)*38*Deg2Rad;
            bulbs[i]=new Vector3(-.0545f*Cos(angle),0,.0545f*Sin(angle));
        }
    }

    // Centre of the 27 mm recess in ManipulatorBuilder. The forearm is
    // rigid here, so wrist flexion cannot swing a module through the cuff.
    Renderer Seat(Transform part,Transform wrist,float roll=0f)
    {
        var module=Mount(part,wrist.parent);
        var axis=wrist.localPosition.normalized;
        var t=module.transform;
        t.localPosition=wrist.localPosition-axis*(.019f*t.localScale.y);
        t.localRotation=Quaternion.FromToRotation(Vector3.up,axis)*Quaternion.AngleAxis(roll,Vector3.up);
        return module;
    }

    Renderer Mount(Transform part,Transform bone)
    {
        var obj=new GameObject(part.name,typeof(MeshFilter),typeof(MeshRenderer));
        obj.layer=bone.gameObject.layer;
        obj.transform.SetParent(bone,false);
        obj.transform.localScale=Vector3.one/Abs(bone.lossyScale.x);
        obj.GetComponent<MeshFilter>().sharedMesh=part.GetComponent<MeshFilter>().sharedMesh;
        var r=obj.GetComponent<MeshRenderer>();
        r.sharedMaterial=glass;
        r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
        r.enabled=true;
        return r;
    }

    void Set(Renderer part,int capacity,int available)
    {
        props.SetVector(Cells,new Vector4(available>0?1:0,available>1?1:0,available>2?1:0,capacity));
        part.SetPropertyBlock(props);
    }

    public void Tick()
    {
        var tiers=transfer.upgradeManagerUI;
        int blue=tiers.Tier(Ability.Transfer), orange=tiers.Tier(Ability.Ignition);
        int purple=tiers.Tier(Ability.Psylink);
        // Transfer deducts its charge on resolution. Reserve it visually on launch.
        int ready=transfer.TransferLockout?0:Clamp(transfer.transferAmount-(transfer.HasActiveTransfer?1:0),0,blue);
        int heat=fire.IgnitionLockout?0:Clamp(fire.ignitionAmount,0,orange);
        int free=Max(0,purple-(link?.activePsylinks?.Count??0));
        var tier=new Vector3Int(blue,purple,orange);
        var stock=new Vector3Int(ready,free,heat);
        if(tier!=previousTier || stock!=previousStock)
        {
            previousTier=tier;
            previousStock=stock;
            Set(band,blue,ready);
            Set(gauge,purple,free);
            // Insulated cells stay seated even when empty. Fill from the tip.
            Set(nozzle,orange>0?1:0,heat>0?1:0);
            for(int i=0;i<3;i++) Set(plates[2-i],orange>i?1:0,heat>i?1:0);
        }
        if(heat==0 && ready==0 && free==0) { Hide(); return; }
        light.Begin(view);
        if(free>0) RingGlow(free);
        for(int i=0;i<3;i++)
        {
            if(i<heat)
            {
                var p=plates[2-i].transform.position;
                // Place the halo just above the ceramic cage, not inside it.
                light.Glow(p+(view.position-p).normalized*.016f,.022f,new Color(1.95f,.31f,.018f,.42f));
            }
            if(i>=ready) continue;
            var point=band.transform.TransformPoint(bulbs[i]);
            light.Glow(point,.021f,new Color(.006f,.44f,2.4f,.68f));
            if(i>0) Bridge(i);
        }
        light.End();
        if(!holder.gameObject.activeSelf) holder.gameObject.SetActive(true);
    }

    // The lens supplies the bright core. A soft fringe on the visible arc
    // shares the existing glint draw and follows each powered ring.
    void RingGlow(int count)
    {
        var unit=gauge.transform;
        var eye=unit.InverseTransformDirection((view.position-unit.position).normalized);
        var step=unit.up*.00645f;
        foreach(var dir in ringDirections)
        {
            float facing=Vector3.Dot(dir,eye);
            if(facing<=0) continue;
            var center=unit.TransformPoint(dir*.049f)-step;
            var tint=new Color(.34f,.044f,1.46f,.19f*Clamp01(facing*2.4f));
            for(int i=0;i<count;i++) light.Glow(center+i*step,.015f,tint);
        }
    }

    void Bridge(int i)
    {
        // A soft, continuous corona with a faster arc inside. Follow the
        // curved surface so the arc never cuts through the bracelet.
        float t=Time.time;
        float spark=Pow(.5f+.5f*Sin(18*t+4*i+Sin(29*t)),5);
        var bandSpace=band.transform;
        Vector3 start=bulbs[i-1], end=bulbs[i];
        Vector3 radial=(start+end).normalized;
        Vector3 fork=default;
        for(int k=0;k<=12;k++)
        {
            float u=k/12f;
            float falloff=Sin(PI*u);
            float noise=Sin(k*12.1f+t*57)*.58f+Sin(k*4.27f-t*34)*.42f;
            var p=Vector3.Lerp(start,end,u)+falloff*(radial*(.006f+.002f*spark)+
                Vector3.up*(noise*(.0029f+.0039f*spark)));
            var world=bandSpace.TransformPoint(p);
            if(k==6) fork=world;
            light.Stroke(world,bandSpace.TransformDirection(end-start),
                .0027f+spark*.0011f,new Color(.095f,1.17f,3.8f,.93f+.07f*spark),k==0);
        }
        if(spark>.35f)
        {
            var tail=bandSpace.up*(i==1?.008f:-.008f)+bandSpace.TransformVector(radial*.003f);
            light.Spark(fork,tail,.0017f,new Color(.12f,1.2f,3.3f,spark));
        }
    }

    public void Hide()
    {
        if(holder && holder.gameObject.activeSelf) holder.gameObject.SetActive(false);
    }

    public void Dispose()
    {
        light.Dispose();
        if(holder) Object.Destroy(holder.gameObject);
        if(glass) Object.Destroy(glass);
        if(nozzle) Object.Destroy(nozzle.gameObject);
        if(band) Object.Destroy(band.gameObject);
        if(gauge) Object.Destroy(gauge.gameObject);
        foreach(var part in plates) if(part) Object.Destroy(part.gameObject);
    }
}
