using TMPro;
using UnityEngine;

// The tray belongs to the building. Inventory, timing and acquisition stay
// on the original trigger, so the open empty case survives the pickup.
public sealed class EquipmentDock : MonoBehaviour
{
    public MonoBehaviour pickup;
    public Transform leftCover,rightCover,carrier;
    public Transform[] clamps;
    public TMP_Text indicator;
    public Light taskLight;
    Transform runner;
    GameObject payload;
    float opening,release;
    bool taken;

    public void Load(AbilityFX.Effect kind)
    {
        runner=FindAnyObjectByType<TransferThrowable>().transform;
        payload=Instantiate(Resources.Load<GameObject>("Lab"+kind),carrier,false);
        var link=kind==AbilityFX.Effect.Psylink;
        var t=payload.transform;
        t.localScale=Vector3.one*(link?2.8f:3.45f);
        t.localRotation=link?Quaternion.identity:Quaternion.Euler(0,0,-78);
        var centre=payload.GetComponent<MeshFilter>().sharedMesh.bounds.center;
        t.localPosition=-(t.localRotation*(centre*t.localScale.x));
        indicator.text="SEALED";
    }

    public void Empty()
    {
        taken=true;
        if(payload) Destroy(payload);
        indicator.text="ISSUED";
    }
    void Update()
    {
        // All pickup Start methods have run before the first Update.
        if(!taken && !payload) Empty();
        if(taken && release>=1) return;
        float d=runner?(runner.position-carrier.position).sqrMagnitude:0;
        bool proximity=taken || d<(opening>0?24:19);
        float step=Time.deltaTime;
        float old=opening;
        opening=Mathf.MoveTowards(opening,proximity?1:0,step*2.3f);
        if(!taken && old!=opening)
            indicator.text=opening==1?"READY":opening==0?"SEALED":"ACCESS";
        if(taken) release=Mathf.MoveTowards(release,1,step*1.55f);
        float u=Mathf.SmoothStep(0,1,opening);
        float lift=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.36f,1,opening))*(1-release);
        // The two shields telescope into pockets behind the side rails.
        leftCover.localScale=rightCover.localScale=new(1-.69f*u,1,1);
        leftCover.localPosition=Vector3.left*(u*.93f);
        rightCover.localPosition=Vector3.right*(u*.93f);
        carrier.localPosition=new(0,1.31f+lift*.05f,-.356f-lift*.12f);
        for(int i=0;i<clamps.Length;i++)
        {
            float sign=i<2?-1:1;
            clamps[i].localRotation=Quaternion.Euler(-sign*lift*58,0,0);
        }
        taskLight.intensity=Mathf.Lerp(.43f,1.03f,u)*(1-release*.95f);
    }
}
