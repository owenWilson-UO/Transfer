using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

public sealed partial class WristDisplay
{
    CanvasGroup guidance;
    RectTransform cue;
    TMP_Text keycap,instruction;
    string current;
    bool induction;
    float acquiredAt=-10;
    AbilityFX.Effect module;
    WallRun contact;
    void Guide(Transform parent)
    {
        induction=movement.gameObject.scene.name=="IntroSequence";
        contact=movement.GetComponent<WallRun>();
        cue=Group(parent,"Route guidance",0,0,398,72);
        guidance=cue.gameObject.AddComponent<CanvasGroup>();
        guidance.blocksRaycasts=guidance.interactable=false;
        guidance.alpha=0;
        Plate(cue,0,0,398,72,new(.013f,.042f,.069f,.83f));
        Plate(cue,-197,0,4,72,Cyan);
        keycap=Text(cue,"Input",8,15,370,17,Cyan);
        instruction=Text(cue,"Action",8,-11,370,22,Color.white);
    }
    public void Acquired(AbilityFX.Effect type)
    {
        module=type;
        acquiredAt=Time.time;
    }
    void Coach()
    {
        if(!cue) return;
        var pad=Gamepad.current;
        bool controller=pad!=null && pad.lastUpdateTime>System.Math.Max(Keyboard.current?.lastUpdateTime??0,Mouse.current?.lastUpdateTime??0);
        Vector3 p=movement.transform.position;
        string input=null,line=null;
        Color tone=Cyan;
        int side=1;
        if(Time.time-acquiredAt<4.4f)
        {
            bool right=module==AbilityFX.Effect.Transfer;
            input=right?(controller?"TRANSFER    /    RT":"TRANSFER    /    RMB"):
                module==AbilityFX.Effect.Psylink?(controller?"PSYLINK    /    LT":"PSYLINK    /    LMB"):
                (controller?"IGNITION    /    LT":"IGNITION    /    LMB");
            line=right?"Throw to warp. Tap again midair.":module==AbilityFX.Effect.Psylink?
                "Aim at a violet socket to link.":movement.gameObject.scene.name=="Level1"?
                "Burn the roots to your right.":"Launch at debris to burn it.";
            if(!right) tone=module==AbilityFX.Effect.Psylink?new(.83f,.65f,1):new(1,.64f,.22f);
        }
        else if(induction && p.y> -1 && p.z<95)
        {
            if(p.x>4 && p.z<4) {input=controller?"LEFT STICK":"W  A  S  D";line="Follow the blue track left.";side=-1;}
            else if(p.z>4 && p.z<17.4f){input=controller?"L3    +    A":"SHIFT    +    SPACE";line="Sprint. Jump at the edge.";}
            else if(p.z>=20 && p.z<29 && !movement.isSliding)
            { input=controller?"B    /    WHILE RUNNING":"C    /    WHILE RUNNING";line="Slide under the shutter.";tone=new(1,.68f,.28f);side=-1;}
            else if(p.z>=33 && p.z<78.2f)
            {
                bool first=p.z<55.22f;
                side=first?1:-1;
                if(contact.ContactSide!=0)
                {
                    if(first && p.z>48){input=controller?"A    /    PUSH OFF":"SPACE    /    PUSH OFF";line="Jump away or ride to the deck.";}
                }
                else if(p.z<(first?46:68)){
                    input=controller?"A    /    WALL RUN":"SPACE    /    WALL RUN";
                    line=first?"Jump toward the left wall.":"Cross over. Ride the right wall.";
                }
            }
        }
        if(line!=null)
        {
            if(line!=current){current=line;guidance.alpha=0;instruction.text=line;}
            if(input!=keycap.text) keycap.text=input;
            keycap.color=tone;
            var size=((RectTransform)cue.parent).rect.size;
            float scale=Mathf.Min(size.x/1260f,size.y/820f);
            cue.localScale=Vector3.one*scale;
            cue.anchoredPosition=new(side*size.x*.234f,size.y*.103f+9*scale*(1-guidance.alpha));
        }
        guidance.alpha=Mathf.MoveTowards(guidance.alpha,line==null?0:1,Time.deltaTime*7);
    }
}
