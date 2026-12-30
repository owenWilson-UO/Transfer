using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;
using TMPro;

public static partial class ControlRoom
{
    static RectTransform Frame(Transform parent,string name,float x,float y,float w,float h)
    {
        var r=new GameObject(name,typeof(RectTransform)).GetComponent<RectTransform>();
        r.SetParent(parent,false);
        r.sizeDelta=new(w,h);
        r.anchoredPosition=new(x,y);
        return r;
    }
    static CanvasGroup CanvasAt(string name,bool hud)
    {
        var r=Frame(hud?menu.view.transform:room,name,0,0,1920,1080);
        r.localPosition=hud?new Vector3(0,0,.45f):new Vector3(-1.61f,1.32f,1.643f);
        r.localScale=Vector3.one*(hud?.00032f:.00083f);
        var canvas=r.gameObject.AddComponent<Canvas>();
        canvas.renderMode=RenderMode.WorldSpace;
        canvas.worldCamera=menu.view;
        r.gameObject.AddComponent<GraphicRaycaster>();
        return r.gameObject.AddComponent<CanvasGroup>();
    }
    static Image Fill(Transform parent,float x,float y,float w,float h,Color c)
    {
        var img=Frame(parent,"Fill",x,y,w,h).gameObject.AddComponent<Image>();
        img.raycastTarget=false;
        img.color=c;
        return img;
    }
    static TextMeshProUGUI Text(Transform parent,string text,float x,float y,float size,Color color,bool left=false)
    {
        var tmp=Frame(parent,"Type",x+(left?640:0),y,1280,130).gameObject.AddComponent<TextMeshProUGUI>();
        tmp.font=face;
        tmp.text=text;
        tmp.fontSize=size;
        tmp.color=color;
        tmp.alignment=left?TextAlignmentOptions.MidlineLeft:TextAlignmentOptions.Midline;
        tmp.raycastTarget=false;
        tmp.textWrappingMode=TextWrappingModes.NoWrap;
        return tmp;
    }
    static Button Key(Transform parent,string text,float x,float y,float w,float h,UnityEngine.Events.UnityAction action,bool primary=false)
    {
        var img=Fill(parent,x,y,w,h,Color.white);
        img.name=text;
        img.raycastTarget=true;
        var btn=img.gameObject.AddComponent<Button>();
        btn.targetGraphic=img;
        var colors=btn.colors;
        colors.normalColor=primary?Cyan:new Color(.054f,.157f,.21f,.98f);
        colors.highlightedColor=primary?Snow:new Color(.06f,.45f,.56f);
        colors.selectedColor=primary?new(.32f,.98f,1):new(.05f,.32f,.41f);
        colors.pressedColor=new(.07f,.57f,.63f);
        colors.disabledColor=primary?new(.21f,.6f,.62f,.9f):new(.06f,.14f,.2f,.32f);
        colors.fadeDuration=.08f;
        btn.colors=colors;
        img.gameObject.AddComponent<ConsoleKey>().menu=menu;
        var label=Text(img.transform,text,0,0,42,primary?Ink:Snow);
        label.rectTransform.sizeDelta=new(w,h);
        label.characterSpacing=6;
        if(text.Length==1) label.fontSize=81;
        UnityEventTools.AddPersistentListener(btn.onClick,action);
        return btn;
    }

    static void Layout()
    {
        menu.home=CanvasAt("Title",true);
        var h=menu.home.transform;
        Fill(h,-2030,0,2840,4000,new(.004f,.025f,.043f,.96f));
        Fill(h,-172,0,876,4000,new(.004f,.025f,.043f,.96f)).gameObject.AddComponent<TitleShade>();
        for(int i=0;i<3;i++) Fill(h,-774+i*21,188,11,35,Cyan).transform.localRotation=Quaternion.Euler(0,0,-24);
        Text(h,"C O N T R O L     /     0 3",-695,188,23,Cyan,true);
        Text(h,"TRANSFER",-795,63,152,Snow,true);
        Fill(h,-388,-51,781,2,new Color(.35f,.75f,.83f,.55f));
        menu.play=Key(h,"PLAY    >",-592,-164,374,100,menu.GoToLevelSelectScreen,true);
        Key(h,"QUIT",-252,-164,269,100,menu.Quit);
        menu.terminal=CanvasAt("Level select",false);
        var s=menu.screen=menu.terminal.transform;
        Fill(s,0,0,1920,1080,Ink);
        for(int i=0;i<15;i++) Fill(s,0,-504+i*72,1920,1,new(.1f,.29f,.34f,.36f));
        Text(s,"TRANSFER    /    LEVEL SELECT",-794,387,38,Cyan,true);
        menu.index=Text(s,"",662,387,42,Snow);
        Fill(s,0,300,1600,3,Muted);
        menu.title=Text(s,"",0,95,139,Snow);
        menu.detail=Text(s,"",0,-46,36,Muted);
        menu.prev=Key(s,"<",-707,42,175,175,menu.PrevButton);
        menu.next=Key(s,">",707,42,175,175,menu.NextButton);
        menu.segments=new Image[5];
        for(int i=0;i<5;i++) menu.segments[i]=Fill(s,(i-2)*102,-170,88,10,Cyan);
        Key(s,"BACK",-551,-362,491,125,menu.GoToIdleScreen);
        menu.start=Key(s,"START    >",498,-362,596,125,menu.PlayLevel,true);
        var seq=menu.opening;
        seq.titles=CanvasAt("Transmission",true);
        seq.titles.blocksRaycasts=false;
        var t=seq.titles.transform;
        Fill(t,0,1268,6200,1600,Color.black);
        Fill(t,0,-1170,6200,1600,Color.black);
        seq.sender=Text(t,"",0,-420,27,Cyan);
        seq.line=Text(t,"",0,-480,41,Snow);
        Text(t,"SPACE    /    SKIP",766,504,22,Muted);
        seq.fade=Fill(t,0,0,5000,3000,Color.black);
        t.gameObject.SetActive(false);
    }

    [MenuItem("Transfer/Rebuild control room")]
    public static void Generate()
    {
        var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
        room=new GameObject("Control room").transform;
        face=AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/TextMesh Pro/Resources/Fonts & Materials/Anta-Regular SDF.asset");
        ivory=Mat("Porcelain");steel=Mat("Carbide");rubber=Mat("Seal");blue=Mat("TransferBlue");
        amber=Mat("IgnitionAmber");lamp=Mat("Light");deck=Mat("Deck");glass=Mat("Glass");
        black=RelayBuilder.Surface("Obsidian","091522",.18f,.45f);
        menu=new GameObject("Director").AddComponent<MainMenuManager>();
        menu.view=new GameObject("Camera",typeof(AudioListener),typeof(PhysicsRaycaster)).GetComponent<Camera>();
        menu.view.tag="MainCamera";
        menu.view.transform.position=new(.36f,1.21f,-3.17f);
        menu.view.transform.LookAt(new Vector3(0,1.03f,0));
        menu.view.fieldOfView=42;
        menu.view.nearClipPlane=.025f;
        menu.view.clearFlags=CameraClearFlags.SolidColor;
        menu.view.backgroundColor=Ink;
        var pipeline=menu.view.GetComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>();
        if(!pipeline) pipeline=menu.view.gameObject.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>();
        pipeline.renderPostProcessing=true;
        pipeline.antialiasing=UnityEngine.Rendering.Universal.AntialiasingMode.FastApproximateAntialiasing;
        new GameObject("EventSystem",typeof(EventSystem),typeof(InputSystemUIInputModule));
        menu.worker=WorkerRig.Create(menu.view,amber);
        menu.worker.transform.position+=Vector3.right*.16f;
        menu.loader=menu.gameObject.AddComponent<SceneLoader>();
        var data=new SerializedObject(menu.loader);
        data.FindProperty("playerUpgradeData").objectReferenceValue=AssetDatabase.LoadAssetAtPath<PlayerUpgradeData>("Assets/ScriptableObjects/PlayerUpgradeData.asset");
        data.ApplyModifiedPropertiesWithoutUndo();
        menu.speaker=menu.gameObject.AddComponent<AudioSource>();
        menu.speaker.playOnAwake=false;
        menu.focus=Sound("Focus");menu.click=Sound("Switch");menu.travel=Sound("Travel");
        menu.opening=menu.gameObject.AddComponent<WakeSequence>();
        menu.opening.enabled=false;
        menu.opening.menu=menu;
        menu.opening.track=Sound("Override");
        menu.opening.live=blue;
        Set();
        Layout();
        EditorSceneManager.SaveScene(scene,"Assets/Scenes/Owen/MainMenu.unity");
        AssetDatabase.SaveAssets();
    }
}
