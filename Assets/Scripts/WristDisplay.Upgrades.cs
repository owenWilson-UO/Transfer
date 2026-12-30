using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Ability = UpgradeManagerUI.Ability;

public sealed partial class WristDisplay
{
    sealed class TierNode
    {
        public UpgradeNode button;
        public Image rail, connector;
        public RectTransform price, tick;
        public TMP_Text stat, numeral;
    }

    sealed class Branch
    {
        public Ability ability;
        public Color accent;
        public RectTransform root;
        public string title;
        public TierNode[] nodes=new TierNode[3];
    }

    UpgradeManagerUI owner;
    RectTransform upgradePane,upgradeScan;
    TMP_Text balance,detail,hint;
    Branch[] branches;
    Branch selectedBranch;
    int selectedTier;
    Button closeUpgrades;
    public Button FirstUpgrade { get; private set; }

    static readonly string[] Numerals={"I","II","III"};

    static void Battery(Transform parent,float x,float y,Color accent)
    {
        Plate(parent,x,y,17,24,accent);
        Plate(parent,x,y+13,8,4,accent);
        Plate(parent,x,y,12,19,Ink);
        for(int i=-1;i<=1;i++) Plate(parent,x,y+i*5,8,3,accent);
    }

    int layoutCount;
    RectTransform selection;

    void OpenUpgrades()
    {
        int count=(inventory.maxSlowMotionDuration>0?1:0)+(inventory.maxTransferAmount>0?1:0)
            +(inventory.maxPsylinkAmount>0?1:0)+(inventory.maxIgnitionAmount>0?1:0);
        if(!upgradePane || count!=layoutCount)
        {
            if(upgradePane)
            {
                upgradePane.gameObject.SetActive(false);
                Destroy(upgradePane.gameObject);
            }
            layoutCount=count;
            BuildUpgrades();
        }
        selectedBranch=null;
        selection.gameObject.SetActive(false);
        upgradePane.gameObject.SetActive(true);
        RefreshUpgrades();
    }

    void BuildUpgrades()
    {
        float width=layoutCount==4?1120:872;
        float edge=width*.5f;
        upgradePane=Frame("Upgrades",width,660);
        upgradeScan=Plate(upgradePane,0,0,width-10,2,new(.28f,.99f,1,.065f)).rectTransform;
        Text(upgradePane,"Upgrades",301-edge,195,506,62,Color.white);
        Battery(upgradePane,edge-258,193,Cyan);
        balance=Text(upgradePane,"",edge-141,194,186,25,Ice,TextAlignmentOptions.Right);
        branches=new[]{
            Tree(Ability.Slow,"Slow Motion",focus),
            Tree(Ability.Transfer,"Transfer",blue),
            Tree(Ability.Psylink,"Psylink",purple),
            Tree(Ability.Ignition,"Ignition",orange)
        };
        Plate(upgradePane,0,-234,width-96,1,Border);
        detail=Text(upgradePane,"",-104,-263,width-304,21,Color.white);
        detail.enableAutoSizing=true;
        detail.fontSizeMin=16;
        detail.fontSizeMax=21;
        hint=Text(upgradePane,"",-104,-297,width-304,18,Ice);
        var close=Plate(upgradePane,edge-136,-281,176,52,Color.white);
        close.raycastTarget=true;
        closeUpgrades=close.gameObject.AddComponent<Button>();
        closeUpgrades.name="Close upgrades";
        closeUpgrades.targetGraphic=close;
        closeUpgrades.colors=ResumeKey.colors;
        closeUpgrades.onClick.AddListener(owner.CloseUpgrades);
        Text(close.transform,"CLOSE",0,0,160,20,Color.white,TextAlignmentOptions.Center);
        Plate(close.transform,0,-25,176,2,Cyan);
        selection=Group(upgradePane,"Selected tier");
        foreach(int sign in new[]{-1,1})
        {
            Plate(selection,0,sign*31,246,2,Ice);
            Plate(selection,sign*122,0,2,62,Ice);
        }
    }

    Branch Tree(Ability ability,string title,Gauge source)
    {
        var root=Group(upgradePane,ability+" tree");
        var tree=new Branch{ability=ability,title=title,root=root,accent=source.accent};
        var header=Group(root,"Header");
        if(layoutCount==1)
        {
            header.anchoredPosition=new(-325,-155);
            header.localScale=Vector3.one*1.62f;
        }
        var dial=Group(header,"Badge",0,101,94,81).gameObject.AddComponent<AbilityDial>();
        dial.raycastTarget=false;
        dial.color=source.accent;
        var icon=Group(dial.transform,"Glyph",0,0,52,52).gameObject.AddComponent<RawImage>();
        icon.raycastTarget=false;
        icon.texture=source.icon.texture;
        Text(header,title,0,35,244,26,Color.Lerp(source.accent,Color.white,.23f),TextAlignmentOptions.Center);

        for(int i=0;i<3;i++)
        {
            int tier=i+1;
            var item=new TierNode();
            tree.nodes[i]=item;
            float y=(layoutCount==1?48:-25)-80*i;
            if(i>0) item.connector=Plate(root,0,y+40,3,21,Border);
            var panel=Plate(root,0,y,242,60,Color.white);
            panel.raycastTarget=true;
            var button=item.button=panel.gameObject.AddComponent<UpgradeNode>();
            button.name=title+" "+Numerals[i];
            button.targetGraphic=panel;
            button.Focused=()=>
            {
                Place(selection,button.transform,0,0,0,0);
                selection.gameObject.SetActive(true);
                ShowTier(tree,tier);
            };
            button.Blurred=()=>
            {
                if(selection && selection.parent==button.transform) selection.gameObject.SetActive(false);
            };
            button.onClick.AddListener(()=>
            {
                ShowTier(tree,tier);
                bool installed=owner.Install(ability,tier);
                speaker.PlayOneShot(installed?click:select,installed?.93f:.38f);
            });
            item.rail=Plate(panel.transform,-119,0,4,60,source.accent);
            item.numeral=Text(panel.transform,Numerals[i],-94,0,42,20,Ice,TextAlignmentOptions.Center);
            Plate(panel.transform,-72,0,1,26,Border);
            item.stat=Text(panel.transform,Stat(ability,tier),0,0,133,20,Ice,TextAlignmentOptions.Center);
            item.price=Group(panel.transform,"Cost",91,0);
            Battery(item.price,11,0,Ice);
            Text(item.price,UpgradeManagerUI.Cost(tier).ToString(),-12,0,21,20,Ice,TextAlignmentOptions.Center);
            item.tick=Group(panel.transform,"Installed",92,0);
            Plate(item.tick,-6,-3,12,4,source.accent).rectTransform.localEulerAngles=new(0,0,-45);
            Plate(item.tick,4,0,21,4,source.accent).rectTransform.localEulerAngles=new(0,0,48);
        }
        return tree;
    }

    static string Stat(Ability ability,int tier) => ability switch
    {
        Ability.Slow => tier==1?"1 second":tier+" seconds",
        Ability.Psylink => tier==1?"1 link":tier+" links",
        _ => tier==1?"1 charge":tier+" charges"
    };

    void ShowTier(Branch tree,int tier)
    {
        selectedBranch=tree;
        selectedTier=tier;
        int level=owner.Tier(tree.ability);
        string effect=tree.ability switch
        {
            Ability.Slow => "Slow time for "+Stat(tree.ability,tier)+" at normal look speed.",
            Ability.Psylink => "Maintain "+Stat(tree.ability,tier)+" on marked objects.",
            Ability.Transfer => "Store "+Stat(tree.ability,tier)+" for teleporting.",
            _ => "Store "+Stat(tree.ability,tier)+" for igniting flammable targets."
        };
        detail.text=tree.title+"  "+Numerals[tier-1]+"     /     "+effect;
        int cost=UpgradeManagerUI.Cost(tier);
        string price=cost==1?"1 battery":cost+" batteries";
        hint.color=Ice;
        if(level>=tier) hint.text="Installed";
        else if(level+1<tier) hint.text="Install tier II first.";
        else if(inventory.batteries<cost) hint.text="Requires "+price+".";
        else
        {
            hint.text="Confirm to install for "+price+".";
            hint.color=Cyan;
        }
    }

    public void RefreshUpgrades()
    {
        balance.text=inventory.batteries+(inventory.batteries==1?"  BATTERY":"  BATTERIES");
        int visible=0;
        foreach(var tree in branches)
        {
            bool acquired=owner.Tier(tree.ability)>0;
            tree.root.gameObject.SetActive(acquired);
            if(acquired) visible++;
        }

        int column=0;
        Branch last=null;
        FirstUpgrade=null;
        foreach(var tree in branches)
        {
            if(!tree.root.gameObject.activeSelf) continue;
            int level=owner.Tier(tree.ability);
            tree.root.anchoredPosition=visible==1?new Vector2(183,0):
                new Vector2((column++-(visible-1)*.5f)*(visible==2?343:260),0);
            tree.root.localScale=Vector3.one*(visible==1?1.26f:visible==2?1.08f:1);
            if(!FirstUpgrade) FirstUpgrade=tree.nodes[Mathf.Min(level,2)].button;
            for(int i=0;i<3;i++)
            {
                var node=tree.nodes[i];
                bool installed=i<level;
                bool available=i==level && inventory.batteries>=UpgradeManagerUI.Cost(i+1);
                node.tick.gameObject.SetActive(installed);
                node.price.gameObject.SetActive(!installed);
                node.rail.color=installed||available?tree.accent:Border;
                if(node.connector) node.connector.color=installed?tree.accent:Border;
                node.stat.color=installed||available?Color.white:Ice;
                node.numeral.color=installed?tree.accent:Ice;
                var palette=ColorBlock.defaultColorBlock;
                palette.normalColor=installed?Color.Lerp(Ink,tree.accent,.24f):
                    available?new Color(.045f,.28f,.34f):new Color(.065f,.158f,.199f,.94f);
                palette.highlightedColor=palette.selectedColor=Color.Lerp(Ink,tree.accent,.48f);
                palette.pressedColor=tree.accent;
                palette.fadeDuration=.07f;
                node.button.colors=palette;

                var nav=new Navigation{mode=Navigation.Mode.Explicit};
                if(i>0) nav.selectOnUp=tree.nodes[i-1].button;
                nav.selectOnDown=i<2?tree.nodes[i+1].button:closeUpgrades;
                if(last!=null)
                {
                    var left=last.nodes[i].button;
                    nav.selectOnLeft=left;
                    var other=left.navigation;
                    other.selectOnRight=node.button;
                    left.navigation=other;
                }
                node.button.navigation=nav;
            }
            last=tree;
        }
        closeUpgrades.navigation=new Navigation{mode=Navigation.Mode.Explicit,
            selectOnUp=last?.nodes[2].button};
        if(selectedBranch!=null && selectedBranch.root.gameObject.activeSelf)
            ShowTier(selectedBranch,selectedTier);
        else
        {
            detail.text="Select a tier to inspect its effect and battery cost.";
            hint.text="Installed tiers are marked with a check.";
            hint.color=Ice;
        }
    }
}
