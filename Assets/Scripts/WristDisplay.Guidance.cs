using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using Hint=TutorialGlyph.Action;

public sealed partial class WristDisplay
{
    CanvasGroup guidance;
    RectTransform cue;
    TMP_Text heading,instruction;
    readonly TMP_Text[] captions=new TMP_Text[4];
    TutorialGlyph glyph;
    UnityEngine.UI.Image stripe;
    string current;
    Gamepad shownPad;
    bool induction;
    float acquiredAt=-10;
    AbilityFX.Effect module;
    WallRun contact;

    void Guide(Transform parent)
    {
        induction=movement.gameObject.scene.name=="IntroSequence";
        contact=movement.GetComponent<WallRun>();
        cue=Group(parent,"Route guidance",0,0,478,92);
        guidance=cue.gameObject.AddComponent<CanvasGroup>();
        guidance.blocksRaycasts=guidance.interactable=false;
        guidance.alpha=0;
        Plate(cue,0,0,478,92,new(.013f,.042f,.069f,.91f));
        stripe=Plate(cue,-237,0,4,92,Cyan);
        Plate(cue,-49,0,1,62,new(.67f,.8f,.87f,.38f));
        glyph=Group(cue,"Control",-142,0,170,78).gameObject.AddComponent<TutorialGlyph>();
        glyph.raycastTarget=false;
        for(int i=0;i<captions.Length;i++)
            captions[i]=Text(glyph.transform,"",0,0,80,19,Color.white,TextAlignmentOptions.Center);
        heading=Text(cue,"Input",101,15,266,17,Cyan);
        instruction=Text(cue,"Action",101,-12,266,20,Color.white);
    }

    void Label(int slot,string text,float x=0,float y=0,float size=19)
    {
        var t=captions[slot];
        t.rectTransform.anchoredPosition=new(x,y);
        t.fontSize=size;
        t.text=text;
    }

    void Illustrate(Hint hint,Gamepad pad,Color tone)
    {
        shownPad=pad;
        stripe.color=heading.color=tone;
        glyph.Show(hint,pad!=null,tone);
        foreach(var caption in captions) caption.text="";
        if(pad!=null)
        {
            bool sony=pad is UnityEngine.InputSystem.DualShock.DualShockGamepad;
            switch(hint)
            {
                case Hint.Move: Label(0,"L"); break;
                case Hint.Sprint: Label(0,sony?"L3":"LS"); break;
                case Hint.SprintJump:
                    Label(0,sony?"L3":"LS",-38,0,16);
                    Label(1,"+");
                    Label(2,sony?"X":"A",38);
                    break;
                case Hint.Jump: Label(0,sony?"X":"A"); break;
                case Hint.Slide: Label(0,sony?"O":"B"); break;
                case Hint.Right: Label(0,sony?"R2":"RT",0,-3); break;
                case Hint.Left: Label(0,sony?"L2":"LT",0,-3); break;
            }
            return;
        }
        switch(hint)
        {
            case Hint.Move:
                Label(0,"W",0,18); Label(1,"A",-37,-17);
                Label(2,"S",0,-17); Label(3,"D",37,-17);
                break;
            case Hint.SprintJump:
                Label(0,"SHIFT",-44,0,16); Label(1,"+"); Label(2,"SPACE",46,0,16);
                break;
            case Hint.Sprint: Label(0,"SHIFT"); break;
            case Hint.Slide: Label(0,"C"); break;
            case Hint.Jump: Label(0,"SPACE"); break;
        }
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
        if(pad!=null && pad.lastUpdateTime<=System.Math.Max(Keyboard.current?.lastUpdateTime??0,Mouse.current?.lastUpdateTime??0))
            pad=null;
        Vector3 p=movement.transform.position;
        string title=null,line=null;
        Hint hint=Hint.Jump;
        Color tone=Cyan;
        int side=1;
        if(Time.time-acquiredAt<4.4f)
        {
            bool right=module==AbilityFX.Effect.Transfer;
            bool psy=module==AbilityFX.Effect.Psylink;
            // IgnitionThrowable uses Mouse0 directly, unlike the two action bindings.
            if(!right && !psy) pad=null;
            hint=right?Hint.Right:Hint.Left;
            title=right?(pad!=null?"TRANSFER":"TRANSFER    /    RIGHT CLICK"):
                psy?(pad!=null?"PSYLINK":"PSYLINK    /    LEFT CLICK"):"IGNITION    /    LEFT CLICK";
            line=right?"Throw. Tap again to warp.":psy?"Aim at a violet socket.":
                movement.gameObject.scene.name=="Level1"?"Burn the roots on the right.":"Burn through the debris.";
            if(!right) tone=psy?new(.83f,.65f,1):new(1,.64f,.22f);
        }
        else if(induction && p.y> -1 && p.z<95)
        {
            if(p.x>4 && p.z<4)
            {
                hint=Hint.Move; title=pad!=null?"MOVE LEFT STICK":"MOVE";
                line="Follow the blue track left."; side=-1;
            }
            else if(p.z>4 && p.z<13)
            {
                hint=Hint.Sprint; title="SPRINT";
                line=pad!=null?"Press the left stick.":"Hold while moving forward.";
            }
            else if(p.z>=13 && p.z<InductionRoute.Takeoff)
            {
                hint=Hint.SprintJump; title="SPRINT + JUMP";
                line=pad!=null?"Press stick, then jump.":"Jump at the edge.";
            }
            else if(p.z>=InductionRoute.Landing && p.z<InductionRoute.Shutter && !movement.isSliding)
            {
                hint=Hint.Slide; title="SLIDE    /    WHILE RUNNING";
                line="Slide under the shutter."; tone=new(1,.68f,.28f); side=-1;
            }
            else if(p.z>=InductionRoute.Clear && p.z<InductionRoute.Catch)
            {
                bool first=p.z<InductionRoute.Crossing;
                side=first?1:-1;
                if(contact.ContactSide!=0)
                {
                    if(first && p.z>48){title="PUSH OFF"; line="Jump away or ride on.";}
                }
                else if(p.z<(first?InductionRoute.Practice:InductionRoute.Launch))
                {
                    title="WALL RUN";
                    line=first?"Run left, then jump.":"Run right, then jump.";
                }
            }
            else if(p.z>=InductionRoute.Catch && p.z<InductionRoute.FastGate && !movement.isSliding)
            {
                hint=Hint.Slide; title="OPTIONAL SLIDE";
                line="Slide right or run left."; tone=new(1,.68f,.28f); side=-1;
            }
        }
        if(line!=null)
        {
            if(line!=current || shownPad!=pad)
            {
                if(line!=current) guidance.alpha=0;
                current=line;
                instruction.text=line;
                heading.text=title;
                Illustrate(hint,pad,tone);
            }
            var size=((RectTransform)cue.parent).rect.size;
            float scale=Mathf.Min(size.x/1260f,size.y/820f);
            cue.localScale=Vector3.one*scale;
            cue.anchoredPosition=new(side*size.x*.234f,size.y*.103f+9*scale*(1-guidance.alpha));
        }
        guidance.alpha=Mathf.MoveTowards(guidance.alpha,line==null?0:1,Time.deltaTime*7);
    }
}
