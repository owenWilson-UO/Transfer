using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public sealed class MainMenuManager : MonoBehaviour
{
    public SceneLoader loader;
    public Camera view;
    public IdleBehaviorController worker;
    public CanvasGroup home, terminal;
    public Button play, start, next, prev;
    public TextMeshProUGUI title, index, detail;
    public Image[] segments;
    public AudioSource speaker;
    public AudioClip focus, click, travel;
    public WakeSequence opening;
    public Transform screen;
    public int Selection {get; private set;}
    public bool Docked => pan>=1 && !opening.enabled;
    public static readonly Vector3 HomePosition=new(1.14f,1.20f,-2.72f);
    public static readonly Vector3 HomeTarget=new(.175f,.977f,0);
    static readonly string[] Names={"Tutorial","Level 1","Level 2","Level 3","Relay 07"};
    float pan, goal;
    bool loading;
    TransferAudio audioRig;
    UnityEngine.Rendering.Volume boothLighting;

    void Start()
    {
        Time.timeScale=1;
        audioRig=TransferAudio.Current;
        audioRig.Enter(this);
        Cursor.lockState=CursorLockMode.None;
        Cursor.visible=true;
        var volume=gameObject.AddComponent<UnityEngine.Rendering.Volume>();
        volume.isGlobal=true;
        var bloom=volume.profile.Add<UnityEngine.Rendering.Universal.Bloom>();
        bloom.threshold.Override(.96f);
        bloom.intensity.Override(.38f);
        bloom.scatter.Override(.51f);
        boothLighting=gameObject.AddComponent<UnityEngine.Rendering.Volume>();
        boothLighting.isGlobal=true;
        var color=boothLighting.profile.Add<UnityEngine.Rendering.Universal.ColorAdjustments>();
        color.postExposure.Override(-.51f);
        color.contrast.Override(16);
        boothLighting.profile.Add<UnityEngine.Rendering.Universal.Vignette>().intensity.Override(.26f);
        var glow=boothLighting.profile.Add<UnityEngine.Rendering.Universal.Bloom>();
        glow.threshold.Override(.62f);
        glow.intensity.Override(.51f);
        Refresh();
        Compose();
        EventSystem.current.SetSelectedGameObject(play.gameObject);
    }

    void Update()
    {
        if(loading || opening.enabled) return;
        if(goal==1 && Input.GetKeyDown(KeyCode.Escape)) GoToIdleScreen();
        float prior=pan;
        pan=Mathf.MoveTowards(pan,goal,Time.deltaTime/1.19f);
        Compose();
        if(prior!=pan && pan==goal)
            EventSystem.current.SetSelectedGameObject((Docked?start:play).gameObject);
    }

    void Compose()
    {
        float t=pan*pan*(3-2*pan);
        boothLighting.weight=1-t;
        float ratio=Mathf.Max(1,1.68f/view.aspect);
        var from=HomePosition;
        from.z*=ratio;
        var to=screen.position-Vector3.forward*1.54f*ratio;
        var position=Vector3.Lerp(from,to,t)+new Vector3(-.19f,.115f,0)*Mathf.Sin(t*Mathf.PI);
        var look=Vector3.Lerp(HomeTarget,screen.position,Mathf.SmoothStep(0,1,pan*1.42f));
        view.transform.SetPositionAndRotation(position,Quaternion.LookRotation(look-position));
        view.fieldOfView=Mathf.Lerp(42,39,t);
        home.alpha=1-Mathf.SmoothStep(0,1,pan*3);
        home.transform.localScale=Vector3.one*(.00032f/ratio);
        home.interactable=home.blocksRaycasts=pan==0 && goal==0;
        terminal.alpha=Mathf.SmoothStep(0,1,(pan-.19f)*2);
        terminal.interactable=terminal.blocksRaycasts=pan==1 && goal==1;
        worker.GetComponent<Collider>().enabled=home.interactable;
    }

    public void Hover()
    {
        if(audioRig && !loading) audioRig.Hover();
    }

    public void GoToLevelSelectScreen() => MoveTo(1);
    public void GoToIdleScreen() => MoveTo(0);
    void MoveTo(int target)
    {
        if(loading || opening.enabled || goal==target) return;
        audioRig.Pan(target==1);
        goal=target;
        EventSystem.current.SetSelectedGameObject(null);
        Compose();
    }
    public void NextButton() => Select(1);
    public void PrevButton() => Select(-1);
    void Select(int direction)
    {
        if(!Docked || loading) return;
        Selection=Mathf.Clamp(Selection+direction,0,Names.Length-1);
        audioRig.Select();
        Refresh();
        if(!next.interactable || !prev.interactable)
            EventSystem.current.SetSelectedGameObject(start.gameObject);
    }
    void Refresh()
    {
        next.interactable=Selection<Names.Length-1;
        prev.interactable=Selection>0;
        title.text=Names[Selection].ToUpperInvariant();
        index.text=$"0{Selection+1}    /    05";
        detail.text=Selection switch {0=>"OPENING FILM    /    TRAINING",4=>"TIME TRIAL    /    FIELD PICKUPS",_=>"CAMPAIGN    /    LAB ESCAPE"};
        for(int i=0;i<segments.Length;i++) segments[i].color=i==Selection?Color.cyan:new Color(.12f,.28f,.34f);
    }
    public void PlayLevel()
    {
        if(!Docked || loading) return;
        audioRig.Launch();
        loading=true;
        terminal.interactable=terminal.blocksRaycasts=false;
        Invoke(nameof(Launch),.17f);
    }

    void Launch()
    {
        switch(Selection)
        {
            case 0: opening.Begin(); break;
            case 1: loader.LoadLevel1(); break;
            case 2: loader.LoadLevel2(); break;
            case 3: loader.LoadLevel3(); break;
            case 4: loader.LoadRelay(); break;
        }
    }
    public void Quit()
    {
        if(loading) return;
        loading=true;
        audioRig.Select(true);
        Invoke(nameof(Close),.18f);
    }
    void Close() => Application.Quit();
}
