using TMPro;
using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;

// The legacy HUD owns cooldown coroutines. Present its state separately so
// hiding the graphics never suspends a recharge or changes the input bindings.
public sealed partial class WristDisplay : MonoBehaviour
{
    static readonly Color Ink=new(.019f,.072f,.102f,.91f), Cyan=new(.24f,.91f,1),
        Ice=new(.79f,.93f,.97f), Border=new(.23f,.76f,.87f,.59f);
    static readonly Vector2 Middle=new(.5f,.5f);
    TMP_FontAsset font;
    PlayerMovement movement;
    TransferThrowable transfer;
    PsylinkThrowable link;
    IgnitionThrowable fire;
    PlayerUpgradeData inventory;
    HUDManager state;
    CanvasGroup pause;
    RectTransform timing;
    Camera view;
    Transform wrist;
    RectTransform pane,scan,readout,power;
    TMP_Text cells,caption;
    Gauge focus;
    readonly List<Renderer> hidden=new();
    AudioSource speaker;
    AudioClip click,select;
    float progress;
    bool open;
    string sector;
    public Button ResumeKey {get;private set;}

    class Gauge
    {
        public RectTransform root;
        public AbilityDial dial;
        public RawImage icon;
        public TMP_Text value;
        public Color accent;
        int number=-1;

        public void Update(int cap,int amount,float fraction,ref float x,bool seconds=false,bool cooling=false)
        {
            if(root.gameObject.activeSelf!=(cap>0)) root.gameObject.SetActive(cap>0);
            if(cap<=0) return;
            float width=seconds?152:88;
            root.anchoredPosition=new(x+width/2,width*.433f);
            x+=width+6;
            if(number!=amount)
            {
                number=amount;
                if(seconds) value.SetText("{0:1}s",number*.1f);
                else value.SetText("{0}",number);
            }
            bool ready=amount>0 && !cooling;
            icon.color=ready?Color.white:Color.Lerp(accent,Color.gray,.57f);
            value.color=ready?Color.white:Ice;
            dial.SetCharge(amount>=cap?1:fraction);
        }
    }
    Gauge blue,purple,orange;

    static RectTransform Place(Transform child,Transform parent,float x,float y,float w,float h)
    {
        child.gameObject.layer=5;
        var t=(RectTransform)child;
        t.SetParent(parent,false);
        t.localScale=Vector3.one;
        t.localRotation=Quaternion.identity;
        t.anchorMin=t.anchorMax=t.pivot=Middle;
        t.sizeDelta=new(w,h);
        t.anchoredPosition3D=new(x,y,0);
        return t;
    }
    static RectTransform Group(Transform parent,string name,float x=0,float y=0,float w=0,float h=0)
        =>Place(new GameObject(name,typeof(RectTransform)).transform,parent,x,y,w,h);
    static Image Plate(Transform parent,float x,float y,float w,float h,Color color)
    {
        var image=Group(parent,"Panel",x,y,w,h).gameObject.AddComponent<Image>();
        image.raycastTarget=false;
        image.color=color;
        return image;
    }
    TMP_Text Text(Transform parent,string label,float x,float y,float w,float size,Color color,
        TextAlignmentOptions align=TextAlignmentOptions.Left,TMP_Text existing=null)
    {
        var t=existing?existing:Group(parent,label).gameObject.AddComponent<TextMeshProUGUI>();
        Place(t.transform,parent,x,y,w,size*1.55f);
        t.raycastTarget=false;
        t.font=font;
        t.fontSharedMaterial=font.material;
        t.enableAutoSizing=false;
        t.fontSize=size;
        t.fontStyle=FontStyles.Normal;
        t.textWrappingMode=TextWrappingModes.NoWrap;
        t.alignment=align;
        t.color=color;
        t.margin=Vector4.zero;
        t.text=label;
        return t;
    }
    Gauge Tool(string label,Color accent,bool large=false)
    {
        float width=large?152:88;
        var root=Group(readout,label,0,0,width,width*.866f);
        var dial=root.gameObject.AddComponent<AbilityDial>();
        dial.raycastTarget=false;
        dial.color=accent;
        float size=large?70:49;
        var icon=Group(root,"Icon",0,large?15:0,size,size).gameObject.AddComponent<RawImage>();
        icon.raycastTarget=false;
        icon.texture=Resources.Load<Texture2D>("Glyphs/"+label);
        dial.HasCountTab=!large;
        var count=Text(root,"0",0,large?-33:56,large?92:48,large?23:28,
            Color.white,TextAlignmentOptions.Center);
        count.name="Count";
        return new Gauge{root=root,dial=dial,icon=icon,value=count,accent=accent};
    }

    public void Build(UpgradeManagerUI owner,PlayerMovement runner,PlayerUpgradeData data,CanvasGroup hud,CanvasGroup panel)
    {
        movement=runner;
        inventory=data;
        transfer=runner.GetComponent<TransferThrowable>();
        link=runner.GetComponent<PsylinkThrowable>();
        fire=runner.GetComponent<IgnitionThrowable>();
        view=transfer.cam.GetComponent<Camera>();
        pause=panel;
        font=Resources.Load<TMP_FontAsset>("Fonts & Materials/Anta-Regular SDF");
        sector=runner.gameObject.scene.name switch {
            "Level1"=>"01    /    CULTIVATION","Level2"=>"02    /    CRYOGENICS",
            "Level3"=>"03    /    LOCKDOWN","Relay07"=>"07    /    RELAY",_=>"00    /    DIAGNOSTICS"};
        Guide(hud.transform);
        var relay=FindAnyObjectByType<RelayTrial>();
        if(relay)
        {
            // Keep the split and live timer on the same display as the HUD.
            timing=Group(hud.transform,"Course time");
            timing.anchorMin=timing.anchorMax=new(.5f,1);
            Plate(timing,0,-41,404,56,Ink);
            Plate(timing,-200,-41,4,56,Cyan);
            Text(timing,"RELAY   07",-130,-41,105,17,Cyan);
            var live=relay.timer.transform.Find("Time").GetComponent<TMP_Text>();
            Text(timing,live.text,0,-41,137,34,Color.white,TextAlignmentOptions.Center,live);
            Text(timing,relay.readout.text,128,-41,122,16,Ice,TextAlignmentOptions.Right,relay.readout);
            Plate(timing,0,-86,768,34,new(.014f,.04f,.068f,.80f));
            Text(timing,relay.prompt.text,0,-86,756,17,Ice,TextAlignmentOptions.Center,relay.prompt);
            var watch=hud.transform.Find("StopWatch");
            if(watch) watch.gameObject.SetActive(false);
        }
        var old=hud.transform.Find("HUD");
        state=runner.transform.root.GetComponentInChildren<HUDManager>(true);
        if(!old.TryGetComponent<CanvasGroup>(out var invisible)) invisible=old.gameObject.AddComponent<CanvasGroup>();
        invisible.alpha=0;
        invisible.blocksRaycasts=false;
        power=Group(hud.transform,"Charge");
        power.anchorMin=power.anchorMax=new(1,0);
        Plate(power,0,0,110,48,Ink);
        Plate(power,-23,0,34,20,Ice);
        Plate(power,-23,0,30,16,Ink);
        Plate(power,-4,0,4,10,Ice);
        for(int i=0;i<3;i++) Plate(power,-32+9*i,0,7,12,Cyan);
        cells=Text(power,"",25,0,50,25,Color.white,TextAlignmentOptions.Center);
        readout=Group(hud.transform,"Tools");
        readout.anchorMin=readout.anchorMax=Vector2.zero;
        if(hud.transform.Find("Fade") is Transform fade) fade.SetAsLastSibling();
        focus=Tool("Slow",Cyan,true);
        blue=Tool("Transfer",new(.16f,.66f,1));
        purple=Tool("Psylink",new(.79f,.48f,1));
        orange=Tool("Ignition",new(1,.46f,.13f));
        speaker=panel.gameObject.AddComponent<AudioSource>();
        speaker.playOnAwake=false;
        speaker.outputAudioMixerGroup=TransferAudio.Current.Group(TransferAudio.Bus.Interface);
        speaker.volume=.63f;
        click=Resources.Load<AudioClip>("Cues/Latch");
        select=Resources.Load<AudioClip>("Cues/Tick");
        BuildMenu(owner);
        var source=Resources.Load<GameObject>("WristConsole");
        if(source)
        {
            wrist=Instantiate(source,view.transform,false).transform;
            wrist.gameObject.SetActive(false);
        }
    }

    RectTransform Frame(string title,float width,float height)
    {
        float x=width/2, y=height/2;
        var frame=Group(pause.transform,title,0,0,width,height);
        var fan=Group(frame,"Emitter",0,-y-66,width-24,132).gameObject.AddComponent<ProjectionBeam>();
        fan.raycastTarget=false;
        float run=x-47;
        float length=Mathf.Sqrt(run*run+132*132);
        Plate(frame,0,0,width,height,new(.013f,.082f,.12f,.95f));
        foreach(int sign in new[]{-1,1})
        {
            var beam=Plate(frame,sign*(35+run/2),-y-66,length,2,Border).rectTransform;
            beam.localEulerAngles=new(0,0,sign*Mathf.Atan2(132,run)*Mathf.Rad2Deg);
            Plate(frame,0,sign*(y-1),width,2,Cyan);
            Plate(frame,sign*(x-1),0,2,height-2,Border);
            Plate(frame,sign*(x-4),y-26,7,48,Cyan);
            Plate(frame,sign*(x-4),26-y,7,48,Cyan);
        }
        Plate(frame,0,y-78,width-96,1,Border);
        Text(frame,"T R A N S F E R      /      UNIT  07",248-x,y-42,400,19,Cyan);
        Text(frame,sector,x-238,y-42,380,19,Ice,TextAlignmentOptions.Right);
        return frame;
    }

    void BuildMenu(UpgradeManagerUI owner)
    {
        var root=pause.transform;
        root.Find("Text (TMP)").gameObject.SetActive(false);
        var retry=root.Find("retry").GetComponent<Button>();
        var home=root.Find("main menu").GetComponent<Button>();
        var settings=root.Find("Sensitivity");
        var shade=Plate(root,0,0,0,0,new(.009f,.036f,.052f,.44f)).rectTransform;
        shade.anchorMin=Vector2.zero;
        shade.anchorMax=Vector2.one;
        pane=Frame("Projection",848,562);
        Text(pane,"Paused",-163,132,430,70,Color.white);
        caption=Text(pane,"",230,127,290,21,Ice,TextAlignmentOptions.Right);
        ResumeKey=Group(pane,"Resume").gameObject.AddComponent<Image>().gameObject.AddComponent<Button>();
        ResumeKey.onClick.AddListener(owner.Resume);
        Key(ResumeKey,"RESUME",-255);
        Key(retry,"RETRY",0);
        Key(home,"MAIN MENU",255);
        Place(settings,pane,0,-120,754,112);
        var slider=settings.GetComponentInChildren<Slider>();
        Place(slider.transform,settings,0,-22,736,36);
        Text(settings,"Look sensitivity",-183,29,384,23,Ice,
            TextAlignmentOptions.Left,settings.Find("Text (TMP)").GetComponent<TMP_Text>());
        var number=settings.Find("sliderVal").GetComponent<TMP_Text>();
        Text(settings,number.text,298,29,156,23,Cyan,TextAlignmentOptions.Right,number);
        foreach(var i in slider.GetComponentsInChildren<Image>())
        {
            i.sprite=null;
            i.type=Image.Type.Simple;
            i.color=i.name=="Background"?new(.14f,.29f,.34f):i.name=="Fill"?Cyan:Color.white;
        }
        Plate(pane,0,-201,752,1,Border);
        Text(pane,"WRIST TERMINAL",-196,-238,360,17,Cyan);
        for(int i=0;i<24;i++) Plate(pane,193+i*7.82f,-238,i%3==0?4:2,i%4==0?22:14,Border);
        scan=Plate(pane,0,0,838,2,new(.28f,.99f,1,.11f)).rectTransform;
        this.owner=owner;
        pane.gameObject.SetActive(false);
    }

    void Key(Button button,string label,float x)
    {
        Place(button.transform,pane,x,14,241,70);
        var bg=button.GetComponent<Image>();
        bg.sprite=null;
        bg.type=Image.Type.Simple;
        bg.color=Color.white;
        bg.raycastTarget=true;
        button.targetGraphic=bg;
        button.transition=Selectable.Transition.ColorTint;
        var colors=ColorBlock.defaultColorBlock;
        colors.normalColor=button==ResumeKey?new(.037f,.41f,.49f):new(.072f,.21f,.27f);
        colors.highlightedColor=colors.selectedColor=new(.06f,.52f,.62f);
        colors.pressedColor=new(.04f,.29f,.38f);
        button.colors=colors;
        button.navigation=Navigation.defaultNavigation;
        Text(button.transform,label,0,0,226,23,Color.white,TextAlignmentOptions.Center,
            button.GetComponentInChildren<TMP_Text>());
        Plate(button.transform,0,-34,241,2,button==ResumeKey?Cyan:Border);
    }

    public void SetOpen(bool on,bool upgrades)
    {
        open=on;
        if(timing) timing.gameObject.SetActive(!on);
        speaker.PlayOneShot(on?click:select);
        if(on)
        {
            pane.gameObject.SetActive(!upgrades);
            if(upgrades) OpenUpgrades();
            else if(upgradePane) upgradePane.gameObject.SetActive(false);
            caption.text=inventory.batteries+(inventory.batteries==1?"   BATTERY":"   BATTERIES");
            if(wrist && !wrist.gameObject.activeSelf)
            {
                foreach(var r in view.transform.parent.GetComponentsInChildren<Renderer>(true))
                    if(!r.forceRenderingOff && !r.transform.IsChildOf(wrist))
                    {
                        hidden.Add(r);
                        r.forceRenderingOff=true;
                    }
                wrist.gameObject.SetActive(true);
            }
        }
        else if(progress<=0) Lower();
    }

    void Lower()
    {
        pane.gameObject.SetActive(false);
        if(upgradePane) upgradePane.gameObject.SetActive(false);
        if(wrist) wrist.gameObject.SetActive(false);
        foreach(var r in hidden) if(r) r.forceRenderingOff=false;
        hidden.Clear();
    }
    int previous=-1;
    void LateUpdate()
    {
        if(!view) return;
        Coach();
        progress=Mathf.MoveTowards(progress,open?1:0,Time.unscaledDeltaTime/(open?.32f:.15f));
        if(!open && progress<=0 && (pane.gameObject.activeSelf || (upgradePane && upgradePane.gameObject.activeSelf))) Lower();
        Layout();
    }
    public void Layout()
    {
        var bounds=((RectTransform)power.parent).rect.size;
        float unit=Mathf.Min(bounds.x/1200,bounds.y/1080);
        power.localScale=readout.localScale=Vector3.one*unit;
        if(timing) timing.localScale=Vector3.one*unit;
        power.anchoredPosition=new Vector2(-85,54)*unit;
        readout.anchoredPosition=new Vector2(30,30)*unit;
        if(inventory.batteries!=previous)
            cells.SetText("{0}",previous=inventory.batteries);
        float x=0;
        int tenths=Mathf.RoundToInt(inventory.maxSlowMotionDuration*10);
        focus.Update(tenths,Mathf.RoundToInt(tenths*movement.SlowCharge),
            movement.SlowCharge,ref x,true,movement.slowMotionCoolingDown);
        blue.Update(inventory.maxTransferAmount,transfer.transferAmount,state.TransferCharge,ref x);
        int capacity=inventory.maxPsylinkAmount;
        int available=Mathf.Max(0,capacity-link.activePsylinks.Count);
        purple.Update(capacity,available,capacity==0?0:(float)available/capacity,ref x);
        orange.Update(inventory.maxIgnitionAmount,fire.ignitionAmount,state.IgnitionCharge,ref x);
        if(!open && progress<=0)
        {
            pause.alpha=0;
            return;
        }
        float t=Mathf.SmoothStep(0,1,progress);
        float project=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.41f,1,progress));
        pause.alpha=project;
        var size=((RectTransform)pause.transform).rect.size;
        bool upgrades=upgradePane && upgradePane.gameObject.activeSelf;
        var frame=upgrades?upgradePane:pane;
        var line=upgrades?upgradeScan:scan;
        float scale=Mathf.Min(size.y/1080,size.x/(frame.sizeDelta.x+100));
        float half=frame.sizeDelta.y/2;
        frame.localScale=Vector3.one*scale*(.77f+.23f*project);
        frame.anchoredPosition=new(0,scale*(half-174-223*(1-project)));
        line.anchoredPosition=new(0,half-6-Mathf.Repeat(Time.unscaledTime*117,2*half-12));
        if(!wrist) return;
        float depth=.105f;
        float height=2*depth*Mathf.Tan(view.fieldOfView*Mathf.Deg2Rad*.5f);
        wrist.localScale=Vector3.one*height*1.65f;
        wrist.localPosition=new(-height*(1-t)*.51f,height*(-.38f-.44f*(1-t)),depth);
        wrist.localRotation=Quaternion.Euler(-7,-4,7+37*(1-t));
    }
}
