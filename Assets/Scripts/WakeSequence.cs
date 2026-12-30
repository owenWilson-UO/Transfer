using TMPro;
using UnityEngine;
using UnityEngine.UI;
using static UnityEngine.Mathf;

// All shots take place in the menu set. Timing follows the same clock as
// the camera and the override sound track, with no persistent campaign state.
[DefaultExecutionOrder(90)]
public sealed class WakeSequence : MonoBehaviour
{
    public MainMenuManager menu;
    public CanvasGroup titles;
    public TextMeshProUGUI line, sender;
    public TextMeshPro status;
    public Image fade;
    public Transform[] doors, tools;
    public Transform pad;
    public Renderer[] lamps;
    public Renderer sleeper;
    public Material live;
    public AudioClip track;
    public float Elapsed {get; private set;}
    Animator actor;
    Transform head, arm, forearm;
    Vector3 padStart;
    bool online;
    public void Begin()
    {
        Cursor.visible=false;
        menu.terminal.gameObject.SetActive(false);
        menu.worker.enabled=false;
        actor=menu.worker.GetComponent<Animator>();
        head=actor.GetBoneTransform(HumanBodyBones.Head);
        arm=actor.GetBoneTransform(HumanBodyBones.RightUpperArm);
        forearm=actor.GetBoneTransform(HumanBodyBones.RightLowerArm);
        actor.Play("Idle",0,0);
        actor.applyRootMotion=false;
        padStart=pad.position;
        menu.speaker.PlayOneShot(track);
        titles.gameObject.SetActive(true);
        enabled=true;
        for(int i=0;i<tools.Length;i++) AbilityFX.Attach(tools[i].gameObject,(AbilityFX.Effect)i,false);
    }
    public void Skip()
    {
        if(!enabled) return;
        enabled=false;
        menu.loader.LoadTutorial();
    }

    static float Cue(float t,float at,float length) => SmoothStep(0,1,(t-at)/length);
    void Shot(Vector3 a,Vector3 b,Vector3 point,float t,float fov)
    {
        var cam=menu.view;
        var p=Vector3.Lerp(a,b,t);
        cam.transform.SetPositionAndRotation(p,Quaternion.LookRotation(point-p));
        cam.fieldOfView=fov*Max(1,1.68f/cam.aspect);
        titles.transform.localScale=Vector3.one*(.9f*Tan(cam.fieldOfView*Deg2Rad*.5f)/1080f*Min(1,cam.aspect/1.78f));
    }

    void Dialogue(string label,string text)
    {
        if(sender.text!=label) sender.text=label;
        if(line.text!=text) line.text=text;
    }

    void LateUpdate()
    {
        float t=Elapsed+=Time.deltaTime;
        if(Input.GetKeyDown(KeyCode.Space)||Input.GetKeyDown(KeyCode.Escape)||t>=26) { Skip();return; }
        actor.transform.rotation=Quaternion.Euler(0,198-175*Cue(t,12.7f,2.4f),0);
        float press=Cue(t,6.75f,1.38f)-Cue(t,8.55f,.74f);
        float look=Cue(t,4.1f,1.6f)-Cue(t,10,1.8f);
        head.rotation=Quaternion.Euler(0,-12*look,0)*Quaternion.AngleAxis(24*look,actor.transform.right)*head.rotation;
        arm.rotation=Quaternion.Slerp(arm.rotation,Quaternion.FromToRotation(
            forearm.position-arm.position,new Vector3(-.26f,-.66f,-.71f))*arm.rotation,press);
        var hand=actor.GetBoneTransform(HumanBodyBones.RightHand);
        forearm.rotation=Quaternion.Slerp(forearm.rotation,
            Quaternion.FromToRotation(hand.position-forearm.position,padStart-forearm.position)*forearm.rotation,press);
        pad.position=padStart-Vector3.up*.033f*(Cue(t,8.03f,.1f)-Cue(t,8.4f,.27f));
        int selected=t<11.34f?((int)(Max(0,t-8.15f)*8)%7):3;
        for(int i=0;i<lamps.Length;i++) lamps[i].enabled=t>8.15f && i==selected;
        if(!online && t>=13.3f)
        {
            online=true;
            var mats=sleeper.sharedMaterials;
            for(int i=0;i<mats.Length;i++) if(mats[i].name=="Glass") mats[i]=live;
            sleeper.sharedMaterials=mats;
        }
        float open=Cue(t,15.25f,1.68f);
        for(int i=0;i<2;i++) doors[i].localPosition=new Vector3((i*2-1)*(.32f+.66f*open),1.41f,-.4f);
        fade.color=new Color(0,0,0,1-Cue(t,0,.66f)+Cue(t,25.24f,.75f));
        if(t<4)
        {
            Shot(new(-5.7f,3.12f,4.5f),new(-2.2f,1.74f,5.1f),new(.7f,1.43f,9),t/4,43);
            Dialogue("W-03     /     MAINTENANCE","I was sent to clean the test chambers.");
        }
        else if(t<8.15f)
        {
            Shot(new(.01f,1.64f,-1.48f),new(.36f,1.84f,-1.35f),
                Vector3.Lerp(new(1.06f,1.51f,.1f),new(.84f,1.14f,-.22f),Cue(t,5.8f,2.34f)),(t-4)/4.15f,39);
            Dialogue("W-03     /     MAINTENANCE","The company tested weapons and implants on live animals.");
        }
        else if(t<12)
        {
            status.text="WAKE OVERRIDE     /     RANDOM\n<size=180%>POD     "+(4+selected).ToString("00")+"</size>";
            Shot(new(.44f,1.42f,-1.43f),new(.59f,1.3f,-1.31f),new(.69f,.9f,-.45f),(t-8.15f)/3.85f,28);
            Dialogue("W-03     /     UNAUTHORIZED TRANSMISSION","Now they're testing them on people.");
        }
        else if(t<15)
        {
            Shot(new(.26f,1.93f,6.14f),new(.03f,2,8.09f),new(0,1.98f,9),Cue(t,12,3.5f),36);
            Dialogue("POD 07     /     EARLY WAKE","I picked a pod at random. Can you hear me?");
        }
        else if(t<18.7f)
        {
            Shot(new(0,1.98f,8.79f),new(0,1.72f,7.31f),new(.83f,1.21f,0),Cue(t,15.9f,3.8f),57);
            Dialogue("W-03     /     PRIVATE CHANNEL","You're awake. Good. I'm opening your chamber.");
        }
        else if(t<23.7f)
        {
            float u=t-18.7f;
            for(int i=0;i<3;i++)
            {
                tools[i].gameObject.SetActive(u>=1.3f*i);
                tools[i].rotation=Quaternion.Euler(0,158+25*Sin(u*1.4f+i),-13);
            }
            Shot(new(-.26f,11.02f,-1.49f),new(0,11,-1.64f),new(0,11,0),u/5,33);
            Dialogue("POD 07     /     EQUIPMENT LOCATIONS","Find the three tools. Start with Transfer.");
        }
        else
        {
            Shot(new(0,1.73f,7.26f),new(.28f,1.56f,3.17f),new(1.1f,1.4f,0),Pow((t-23.7f)/2.3f,1.6f),58);
            Dialogue("W-03     /     PRIVATE CHANNEL","Escape. Take the company down.");
        }
    }
}
