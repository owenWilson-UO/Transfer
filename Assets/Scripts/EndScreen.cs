using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class EndScreen : MonoBehaviour
{
    [SerializeField] PlayerUpgradeData playerUpgradeData;
    [SerializeField] Timer timer;
    [SerializeField] UpgradeManagerUI upgradeManagerUI;
    [SerializeField] float battery1,battery2,battery3;

    public bool levelComplete {get;private set;}
    public bool animationDone {get;private set;}
    static readonly Color Aqua=new(.29f,1,.94f), Muted=new(.58f,.75f,.81f),
        Ink=new(.029f,.093f,.13f), Paper=new(.94f,.99f,1);
    CanvasGroup group;
    TMP_FontAsset font;
    RectTransform card,progress;
    readonly RectTransform[] doors=new RectTransform[2], indicators=new RectTransform[2];
    TMP_Text floor,status;
    Button next;
    string onward;
    bool mouseMode;
    bool changing;

    void Start()
    {
        group=GetComponent<CanvasGroup>();
        group.alpha=0;
        group.blocksRaycasts=group.interactable=false;
        foreach(Transform old in transform) old.gameObject.SetActive(false);
    }

    RectTransform Box(string id,float x,float y,float w,float h)
    {
        var r=new GameObject(id,typeof(RectTransform)).GetComponent<RectTransform>();
        r.SetParent(card?card:transform,false);
        r.anchoredPosition=new(x,y);
        r.sizeDelta=new(w,h);
        return r;
    }
    Image Panel(float x,float y,float w,float h,Color c)
    {
        var im=Box("Panel",x,y,w,h).gameObject.AddComponent<Image>();
        im.color=c;
        im.raycastTarget=false;
        return im;
    }
    TMP_Text Label(string s,float x,float y,float size,Color c,bool center=false)
    {
        var t=Box("Label",x,y,650,86).gameObject.AddComponent<TextMeshProUGUI>();
        t.font=font;
        t.text=s;
        t.color=c;
        t.fontSize=size;
        t.alignment=center?TextAlignmentOptions.Center:TextAlignmentOptions.Left;
        t.textWrappingMode=TextWrappingModes.NoWrap;
        t.raycastTarget=false;
        return t;
    }
    Button Action(string label,float x,float w,bool primary,string scene)
    {
        var surface=Panel(x,-188,w,62,Color.white);
        surface.raycastTarget=true;
        var b=surface.gameObject.AddComponent<Button>();
        b.targetGraphic=surface;
        ColorBlock colors=b.colors;
        colors.fadeDuration=.04f;
        colors.normalColor=primary?Aqua:new(.1f,.22f,.27f);
        colors.highlightedColor=colors.selectedColor=primary?Paper:new(.19f,.38f,.43f);
        colors.pressedColor=Muted;
        b.colors=colors;
        Label(label,x,-188,19,primary?Ink:Paper,true);
        b.onClick.AddListener(()=>Travel(scene));
        return b;
    }
    void Travel(string scene)
    {
        if(changing || !animationDone) return;
        changing=true;
        Time.timeScale=1;
        Time.fixedDeltaTime=.02f;
        SceneManager.LoadScene(scene);
    }
    void Display(int number,float seconds,int earned,int gained,int record)
    {
        font=Resources.Load<TMP_FontAsset>("Fonts & Materials/Anta-Regular SDF");
        // The split landing doors form the backdrop of the cabin readout.
        // Close them before the cabin moves beyond the original scenery.
        for(int i=0;i<2;i++)
        {
            int side=2*i-1;
            var pane=doors[i]=Panel(0,0,2,0,new(.025f,.068f,.094f)).rectTransform;
            pane.anchorMin=new(i*.5f,0);
            pane.anchorMax=new((i+1)*.5f,1);
            card=pane;
            void Line(float x,float w,Color color)
            {
                var r=Panel(0,0,w,0,color).rectTransform;
                r.anchorMin=new(x,0);r.anchorMax=new(x,1);
            }
            Line(.5f-side*.46f,4,Ink);
            Line(.5f+side*.33f,60,new(.039f,.10f,.128f));
            Line(.5f+side*.33f,3,new(.15f,.34f,.39f));
            var band=indicators[i]=Panel(0,0,4,117,Aqua).rectTransform;
            band.anchorMin=band.anchorMax=new(.5f+side*.33f,.5f);
            card=null;
        }
        var dim=Panel(0,0,0,0,new(.008f,.024f,.046f,.18f)).rectTransform;
        dim.anchorMin=Vector2.zero;
        dim.anchorMax=Vector2.one;
        card=Box("Ascent",0,0,804,516);
        card.gameObject.AddComponent<CanvasGroup>().alpha=0;
        Panel(0,0,804,516,new(.018f,.059f,.088f,.966f));
        Panel(0,256,804,4,Aqua);
        Panel(-263,0,278,507,new(.06f,.149f,.19f,.72f));
        Label("TRANSIT    /    07",-263,209,16,Muted,true);
        floor=Label(number==0?"B1":number.ToString("00"),-263,21,100,Paper,true);
        for(int j=0;j<3;j++)
            for(int s=-1;s<=1;s+=2)
                Panel(-263+s*15,104+15*j,36,5,Aqua*(1-.25f*j)).transform.localRotation=Quaternion.Euler(0,0,-s*31);
        status=Label("ASCENDING",-263,-72,17,Aqua,true);
        Panel(-263,-120,166,4,Ink);
        progress=Panel(-346,-120,166,4,Aqua).rectTransform;
        progress.pivot=new(0,.5f);
        progress.localScale=new(0,1,1);
        Label(number==0?"BASEMENT":$"FLOOR   {number:00}",-263,-189,19,Muted,true);
        Label("RUN COMPLETE",244,204,20,Aqua);
        Label(seconds.ToString("0.00")+" s",244,139,64,Paper);
        Label($"+{gained}   NEW      /      {playerUpgradeData.batteries}   IN RESERVE",244,70,17,Muted);
        float[] limits={battery1,battery2,battery3};
        for(int i=0;i<3;i++)
        {
            float x=-13+i*155;
            Color c=i<earned?Aqua:Muted;
            Panel(x,-10,138,96,Ink);
            Panel(x,36,138,3,i<record?Aqua:Muted*.5f);
            Panel(x,-1,28,16,c);
            Panel(x+16,-1,3,8,c);
            if(i>=earned) Panel(x,-1,24,12,Ink);
            Label("< "+limits[i].ToString("0.00")+" s",x,-36,16,c,true);
        }
        Label(record>=3?"All three batteries secured":$"Beat {limits[record]:0.00} s for the next battery",244,-102,18,Paper);
        next=Action(onward=="MainMenu"?"CONTROL ROOM":"NEXT FLOOR",42,246,true,onward);
        Action("RETRY",276,178,false,gameObject.scene.name);
    }
    public void StartEndScreen(Elevator lift,Rigidbody rider)
    {
        if(levelComplete) return;
        levelComplete=true;
        int number=CampaignFloors.Number(gameObject.scene.name);
        float seconds=timer.currentTime;
        int achieved=(seconds<battery1?1:0)+(seconds<battery2?1:0)+(seconds<battery3?1:0);
        int gained=CampaignFloors.Credit(playerUpgradeData,number,achieved);
        playerUpgradeData.batteriesCollectedByLevel.TryGetValue((LevelName)number,out int record);
        onward="Level"+(number+1);
        if(!Application.CanStreamedLevelBeLoaded(onward)) onward="MainMenu";
        Display(number,seconds,achieved,gained,record);
        StartCoroutine(Ascend(lift,rider,number));
    }
    IEnumerator Ascend(Elevator lift,Rigidbody rider,int number)
    {
        var movement=rider.GetComponent<PlayerMovement>();
        movement.StopAllCoroutines();
        rider.GetComponent<PlayerLook>().enabled=false;
        movement.enabled=false;
        rider.GetComponent<WallRun>().enabled=false;
        rider.GetComponent<TransferThrowable>().SetTransfferLockout(true);
        rider.GetComponent<IgnitionThrowable>().SetIgnitionLockout(true);
        rider.GetComponent<PsylinkThrowable>().enabled=false;
        rider.isKinematic=true;
        Time.timeScale=0;
        StartCoroutine(upgradeManagerUI.FadeUI(true));
        group.alpha=1;
        var result=card.GetComponent<CanvasGroup>();
        var width=((RectTransform)transform).rect.width;
        StartCoroutine(lift.Seal());
        for(float t=0;t<1;t+=Time.unscaledDeltaTime*1.29f)
        {
            float offset=(1-Mathf.SmoothStep(0,1,t))*width*.5f;
            doors[0].anchoredPosition=Vector2.left*offset;
            doors[1].anchoredPosition=Vector2.right*offset;
            yield return null;
        }
        doors[0].anchoredPosition=doors[1].anchoredPosition=Vector2.zero;
        var origin=lift.transform.position;
        var start=rider.position;
        for(float t=0;t<1;t+=Time.unscaledDeltaTime/1.46f)
        {
            float u=Mathf.SmoothStep(0,1,t);
            Vector3 rise=Vector3.up*(5*u);
            lift.transform.position=origin+rise;
            rider.transform.position=start+rise-Vector3.up*(.056f*Mathf.Sin(t*2*Mathf.PI));
            progress.localScale=new(u,1,1);
            if(t>.68f) floor.text=(number+1).ToString("00");
            result.alpha=Mathf.Clamp01(t*3);
            float travel=((RectTransform)transform).rect.height;
            indicators[0].anchoredPosition=indicators[1].anchoredPosition=Vector2.up*travel*(.42f-.84f*u);
            yield return null;
        }
        lift.transform.position=origin+5*Vector3.up;
        rider.transform.position=start+5*Vector3.up;
        result.alpha=1;
        progress.localScale=Vector3.one;
        floor.text=(number+1).ToString("00");
        status.text="ARRIVED";
        animationDone=group.interactable=group.blocksRaycasts=true;
        SetInput(Gamepad.current==null || Mouse.current!=null &&
            Mouse.current.lastUpdateTime>=Gamepad.current.lastUpdateTime);
    }
    void SetInput(bool pointer)
    {
        mouseMode=pointer;
        Cursor.lockState=pointer?CursorLockMode.None:CursorLockMode.Locked;
        Cursor.visible=pointer;
        if(EventSystem.current) EventSystem.current.SetSelectedGameObject(pointer?null:next.gameObject);
    }
    void Update()
    {
        if(!card) return;
        Vector2 size=((RectTransform)transform).rect.size;
        card.localScale=Vector3.one*Mathf.Min(size.x/1000,size.y/700);
        if(!animationDone) return;
        if(Mouse.current is Mouse m && (m.delta.ReadValue()!=Vector2.zero || m.leftButton.wasPressedThisFrame))
        {
            if(!mouseMode) SetInput(true);
        }
        else if(mouseMode && (Gamepad.current is Gamepad pad && (pad.dpad.ReadValue()!=Vector2.zero ||
            pad.leftStick.ReadValue().sqrMagnitude>.15f || pad.buttonSouth.wasPressedThisFrame) ||
            Keyboard.current?.anyKey.wasPressedThisFrame==true)) SetInput(false);
    }
}
