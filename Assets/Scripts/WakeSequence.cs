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
    public RectTransform skipHint;
    public Image fade;
    public Transform[] doors, latches;
    public Transform pad, head, progress;
    public TextMeshPro feedStatus;
    public Renderer sleeper, selection;
    public Light chamberLight, confirmation;
    public Material live, accepted;
    public AudioClip machinery, score, transmission, press, rebound, visorOnline, systemsOnline;
    AudioSource music, voice;
    bool pressed;
    float acceptedAt;
    public float Elapsed {get; private set;}

    Vector3 padStart;
    public const float Travel=.023f;
    public Vector3 PadTop => padStart+Vector3.up*(pad.localScale.y*.5f);

    // Called after the worker solves his arm, including any reach limits.
    public void FollowFinger(Vector3 tip)
    {
        var local=pad.InverseTransformPoint(tip);
        bool overCap=Abs(local.x)<.5f && Abs(local.z)<.5f;
        float depth=overCap?Clamp(PadTop.y-tip.y,0,Travel):0;
        pad.position=padStart-Vector3.up*depth;
        if(!selection.enabled && depth>=Travel*.6f)
        {
            pressed=true;
            acceptedAt=Elapsed;
            selection.enabled=true;
            menu.speaker.PlayOneShot(press);
            pad.GetComponent<Renderer>().sharedMaterial=accepted;
            status.color=new Color(.28f,1,.69f);
            status.text="OVERRIDE ACCEPTED\n\n<size=142%>P7-KESTREL</size>";
        }
        if(pressed && depth<=Travel*.05f)
        {
            pressed=false;
            menu.speaker.PlayOneShot(rebound);
        }
        if(selection.enabled)
            confirmation.intensity=Lerp(.072f,.021f,Cue(Elapsed,acceptedAt,.32f));
    }

    AudioSource StartStem(AudioClip clip,TransferAudio.Bus bus)
    {
        var source=gameObject.AddComponent<AudioSource>();
        source.playOnAwake=false;
        source.outputAudioMixerGroup=TransferAudio.Current.Group(bus);
        source.clip=clip;
        source.Play();
        return source;
    }

    bool online;
    public void Begin()
    {
        Cursor.visible=false;
        menu.terminal.gameObject.SetActive(false);

        padStart=pad.position;
        menu.worker.SelectFeed(2);
        status.text="MANUAL RELEASE\n\n<size=170%>POD   07</size>";
        menu.speaker.PlayOneShot(machinery);
        music=StartStem(score,TransferAudio.Bus.Music);
        voice=StartStem(transmission,TransferAudio.Bus.Master);
        titles.gameObject.SetActive(true);
        enabled=true;
    }
    public void Skip()
    {
        if(!enabled) return;
        enabled=false;
        menu.speaker.Stop();
        music.Stop();
        voice.Stop();
        menu.loader.LoadTutorial();
    }

    static float Cue(float t,float at,float length) => SmoothStep(0,1,(t-at)/length);
    void Shot(Vector3 a,Vector3 b,Vector3 point,float t,float fov)
    {
        var cam=menu.view;
        var p=Vector3.Lerp(a,b,t);
        cam.transform.SetPositionAndRotation(p,Quaternion.LookRotation(point-p));
        cam.fieldOfView=fov*Max(1,1.68f/cam.aspect);
        float height=2*titles.transform.localPosition.z*Tan(cam.fieldOfView*Deg2Rad*.5f);
        titles.transform.localScale=Vector3.one*(height/1080f);
        skipHint.anchoredPosition=new(540*cam.aspect-164,484);
        line.transform.localScale=Vector3.one*Min(1,cam.aspect/1.35f);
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

        // Each bolt has a separate stroke in the machinery recording.
        for(int i=0;i<latches.Length;i++)
        {
            var p=latches[i].localPosition;
            p.x=(i%2==0?-1:1)*(.742f+.158f*Cue(t,9.8f+.2f*i,.17f));
            latches[i].localPosition=p;
        }
        chamberLight.intensity=.73f*Cue(t,11.8f,1.49f)+.94f*Cue(t,13.28f,.22f)-.83f*Cue(t,13.54f,.63f);
        if(!online && t>=13.3f)
        {
            online=true;
            var mats=sleeper.sharedMaterials;
            for(int i=0;i<mats.Length;i++) if(mats[i].name=="Glass") mats[i]=live;
            sleeper.sharedMaterials=mats;
            menu.speaker.PlayOneShot(visorOnline);
            voice.PlayOneShot(systemsOnline);
        }
        float open=Cue(t,15.25f,1.68f);
        float rise=Cue(t,13.31f,.66f);
        float glance=Cue(t,15.38f,.55f)-Cue(t,16.73f,1.12f);
        head.localRotation=Quaternion.Euler(16-18*rise+3*Cue(t,14.03f,.42f)+10*glance,
            -11*glance+6*Cue(t,17.2f,.97f),-2*glance);
        for(int i=0;i<2;i++) doors[i].localPosition=new Vector3((i*2-1)*(.32f+.66f*open),1.41f,-.4f);
        fade.color=new Color(0,0,0,1-Cue(t,0,.66f)+Cue(t,25.24f,.75f));
        if(t<4)
        {
            float move=Cue(t,-.8f,5.4f);
            Shot(new(-4.85f,1.4f,5.52f),new(-.63f,1.9f,5.06f),
                Vector3.Lerp(new(-2.81f,1.76f,9),new(0,1.82f,9),move),move,47);
            Dialogue("W-03     /     MAINTENANCE","I used to clean the cages after their weapons tests.");
        }
        else if(t<6.9f)
        {
            Shot(new(.23f,1.31f,-1.21f),new(.36f,1.45f,-.98f),
                Vector3.Lerp(new(.91f,1.18f,.09f),new(.71f,1.04f,.29f),Cue(t,5.93f,1.45f)),(t-4)/2.9f,34);
            Dialogue("W-03     /     MAINTENANCE","This morning, they brought in people.");
        }
        else if(t<9.8f)
        {
            float move=Cue(t,6.76f,3.32f);
            Shot(new(.705f,1.137f,-.24f),new(.524f,1.046f,-.144f),
                Vector3.Lerp(new(.553f,.877f,.427f),new(.5f,.815f,.388f),move),move,30);
            if(t<8.35f) Dialogue("","");
            else Dialogue("W-03     /     PRIVATE CHANNEL","I chose you, Kestrel.");
        }
        else if(t<12)
        {
            float lift=Cue(t,10.39f,1.78f);
            Shot(new(-.46f,.81f,6.63f),new(.18f,1.69f,6.39f),new(0,Lerp(1.03f,1.89f,lift),8.74f),(t-9.8f)/2.2f,42);
            Dialogue("W-03     /     PRIVATE CHANNEL",t<10.16f?"I chose you, Kestrel.":"You're the only prototype.");
        }
        else if(t<15.25f)
        {
            Shot(new(.26f,1.92f,7.92f),new(.016f,2.016f,8.34f),new(0,1.995f,8.965f),Cue(t,11.55f,4.34f),31);
            if(t<13.53f) Dialogue("","");
            else Dialogue("POD 07     /     SYSTEM","P7. Systems online.");
        }
        else if(t<19.34f)
        {
            float pull=Cue(t,15,4.1f);
            Shot(new(-.07f,1.69f,7.57f),new(.49f,1.33f,5.52f),new(0,Lerp(1.74f,1.68f,pull),9),pull,44);
            if(t>=15.55f)
                Dialogue("W-03     /     PRIVATE CHANNEL",t<17.86f?"They haven't tested you yet.":"Let's keep it that way.");
            else Dialogue("POD 07     /     SYSTEM","P7. Systems online.");
        }
        else if(t<23.35f)
        {
            var screen=menu.worker.feedLabel.transform.parent;
            var overlay=feedStatus.transform.parent.gameObject;
            if(!overlay.activeSelf) overlay.SetActive(true);
            float loop=Cue(t,19.34f,2.15f);
            progress.localScale=new(.43f*loop,.005f,.001f);
            progress.localPosition=new(-.215f*(1-loop),-.026f,-.003f);
            if(t>=21.49f) feedStatus.text="LOOP ACTIVE     /     POD 07";
            Shot(screen.TransformPoint(.138f,.042f,-.732f),screen.TransformPoint(-.016f,0,-.533f),
                screen.TransformPoint(0,-.012f,-.033f),(t-19.34f)/4.01f,38);
            Dialogue("W-03     /     PRIVATE CHANNEL",t<21.49f?"I'm looping the security feed.":"They'll think you're still asleep.");
        }
        else
        {
            Shot(new(.72f,1.331f,1.025f),new(.88f,1.318f,.9f),new(1.06f,1.27f,.12f),Cue(t,23.15f,2.93f),33);
            Dialogue("W-03     /     PRIVATE CHANNEL","Get out, Kestrel. Shut this place down.");
        }
    }
}
