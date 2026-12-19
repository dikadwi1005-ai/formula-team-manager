using System;
using Gridforge.Core;
using UnityEngine;
using UnityEngine.UI;
namespace Gridforge.UnityApp {
public sealed partial class Pitwall {
    int ctStep,ctOrigin,ctBalanceTier=2,ctFacTier=2,ctCarTier=2,ctPowertrain,ctLogoStyle,ctLiveryPreset,ctDiffDev=1,ctDiffRace=1;
    string ctName="Apex GP",ctCode="APX",ctNat="United Kingdom",ctColorHex="14D4C8",ctSecondaryHex="E10600",ctAccentHex="F4F6FA";
    string ctDrv1="A. Morgan",ctDrv2="R. Silva",ctNum1="2",ctNum2="4",ctPrincipalFirst="Team",ctPrincipalLast="Principal",ctError="";
    bool ctConfirmModal;

    static readonly string[] CtStepNames={"Team Profile","Team Set-Up","Team Members","Powertrain Selection","Team Branding","Team Principal"};
    static readonly string[] CtStepIcons={"user","gear","people","engine","shield","sliders"};
    static readonly string[] CtOrigins={"YOUR STORY","FRESH START","MIDFIELD CHALLENGER","WORKS ENTRY","CHAMPIONSHIP HUNGRY"};
    static readonly string[] CtOriginDesc={
        "Live the definitive Formula fantasy and create your own 12th team, then lead them to victory as Team Principal.",
        "Start from scratch with modest funding and develop your car and HQ facilities from the ground up.",
        "Enter the grid with a balanced midfield budget and experienced technical staff ready to fight for points.",
        "Backed by a major manufacturer with strong facilities and ambitious board targets from Round 1.",
        "Full championship investment targeting podiums and Constructors' glory immediately in 2026."
    };
    static readonly string[] CtPowertrains={"FERRARI","RENAULT","HONDA RBPT","MERCEDES"};
    static readonly int[,] CtPtStats={{94,82,78,76,72},{86,78,74,80,76},{92,86,84,82,78},{90,90,88,86,84}};
    static readonly Color[] CtPtCols={
        new Color(.52f,.08f,.14f,.92f),
        new Color(.42f,.38f,.09f,.92f),
        new Color(.12f,.18f,.36f,.92f),
        new Color(.08f,.38f,.36f,.92f)
    };
    static readonly string[] CtPaletteHex={"14D4C8","E10600","FF8700","00D2BE","1E5BC6","229971","A855F7","F5C518","F43F5E","38BDF8","22C55E","E2E8F0"};
    static readonly string[] CtCountries={"Indonesia","United Kingdom","United States","Italy","Germany","France","Spain","Netherlands","Japan","Australia","Brazil","Monaco"};

    void OpenCreateTeamWizard(){
        if(custom!=null){
            ctName=custom.name;ctCode=custom.code;ctColorHex=custom.color;
            if(custom.drivers!=null&&custom.drivers.Length>=2){
                ctDrv1=custom.drivers[0].name;ctNum1=custom.drivers[0].number.ToString();
                ctDrv2=custom.drivers[1].name;ctNum2=custom.drivers[1].number.ToString();
            }
        }
        ctStep=0;ctConfirmModal=false;ctError="";
        RenderCreateTeamWizard();
    }

    void RenderCreateTeamWizard(){
        ClearPauseOverlay();CloseMainMenu();EndGaragePreview();
        if(fullBackdrop)fullBackdrop.SetActive(true);
        if(screen){screen.gameObject.SetActive(false);Destroy(screen.gameObject);}
        themedPage=true;EnsureTheme();
        screen=Rect(safe,"CREATE A TEAM",0,0,W,H);

        // Authentic F1 Manager 24 Dark-Navy -> Cyan-Teal Blueprint Grid Backdrop (Batch 1 image_3..10)
        if(ctStep==4||ctStep==5){
            string[] liveries={"","team-mclaren","team-ferrari","team-red-bull-racing","team-mercedes","team-aston-martin"};
            string layId=liveries[Mathf.Abs(ctLiveryPreset)%liveries.Length];
            int n1=int.TryParse(ctNum1,out int p1)?p1:2;
            int n2=int.TryParse(ctNum2,out int p2)?p2:4;
            MountLiveStudio(
                ctStep==4?StudioMode.CreateBranding:StudioMode.CreatePrincipal,
                layId,
                TeamTint(ctColorHex),
                TeamTint(ctSecondaryHex),
                TeamTint(ctAccentHex),
                n1,n2,true,0,0,
                false,false,true);
        }else{
            F1CyanBackdrop();
        }

        // Top-Left: [←] // CREATE A TEAM
        F1LightHeader("CREATE A TEAM",null,()=>{
            if(ctStep>0){ctStep--;ctConfirmModal=false;RenderCreateTeamWizard();}
            else(creatorReturn??(Action)MainMenu)();
        },true);

        // Top-Center 6-Step Icon Stepper (Exact Batch 1 image_3..10!)
        float sx0=574f;
        for(int i=0;i<6;i++){
            int idx=i;bool act=i==ctStep,done=i<ctStep;
            float sx=sx0+i*68f;
            if(i<5)MenuLine(sx+54,40,14,2,done?F1RibbonCyan:F1CardBorder);
            var box=Block(screen,sx,15,54,52,act?F1ActiveWhite:F1CardDark);SkinRound(box.GetComponent<Image>());
            box.gameObject.AddComponent<Button>().onClick.AddListener(()=>{ctStep=idx;ctConfirmModal=false;RenderCreateTeamWizard();});
            ChildIcon(box,54,52,CtStepIcons[i],13,12,28,28,act?F1ActiveInk:done?F1RibbonCyan:F1Sub);
            if(done){
                ChildText(box,54,52,"✓",32,0,20,20,15,F1RibbonCyan,TextAnchor.MiddleCenter,true);
            }
        }

        // Top-Right Signature Ribbon (» Next Step [teal] or » Continue / Start New Game [crimson on Step 6])
        if(ctStep<5){
            F1ActionRibbon("Next Step",CtStepNames[ctStep+1],()=>{ctStep++;RenderCreateTeamWizard();},false,false);
        }else{
            F1ActionRibbon("Continue","Start New Game",()=>{ctConfirmModal=true;RenderCreateTeamWizard();},true,false);
        }

        // ── RENDER ACTIVE STEP ──
        if(ctStep==0)RenderCtStepProfile();
        else if(ctStep==1)RenderCtStepSetup();
        else if(ctStep==2)RenderCtStepMembers();
        else if(ctStep==3)RenderCtStepPowertrain();
        else if(ctStep==4)RenderCtStepBranding();
        else RenderCtStepPrincipal();

        if(!string.IsNullOrEmpty(ctError)){
            F1DarkCard(28,808,960,56,false,new Color(.42f,.08f,.12f,.95f));
            HqText(screen,ctError,46,808,924,56,19,White,TextAnchor.MiddleLeft,true);
        }

        // Centered "START NEW GAME" Confirmation Modal (Exact Batch 1 image_11!)
        if(ctConfirmModal)RenderCtConfirmModal();
    }

    void CtSectionTitle(string icon,string title,string subtitle,float x=42f,float y=114f){
        MenuIcon(screen,icon,x,y,44,44,F1Sub);
        HqText(screen,title,x+58,y-2,580,44,32,White,TextAnchor.MiddleLeft,true);
        MenuLine(x+58,y+46,250,3,F1Red);
        HqText(screen,subtitle,x,y+58,700,30,18,F1Sub,TextAnchor.MiddleLeft,false);
    }

    void CtDotStepper(float x,float y,float w,string icon,string label,string valueText,int current,int max,Action<int> onChange){
        F1DarkCard(x,y,w,78,false,F1CardDark);
        MenuIcon(screen,icon,x+18,y+21,36,36,F1Sub);
        HqText(screen,label,x+68,y+10,280,58,23,White,TextAnchor.MiddleLeft,true);
        if(!string.IsNullOrEmpty(valueText))
            HqText(screen,valueText,x+280,y+10,160,58,21,F1RibbonCyan,TextAnchor.MiddleRight,true);
        var dec=Block(screen,x+w-236,y+16,46,46,F1CardRow);SkinRound(dec.GetComponent<Image>());
        dec.gameObject.AddComponent<Button>().onClick.AddListener(()=>onChange(Mathf.Clamp(current-1,0,max-1)));
        ChildText(dec,46,46,"‹",0,0,46,46,26,White,TextAnchor.MiddleCenter,true);
        for(int d=0;d<max;d++){
            var dot=Rect(screen,"StepDot"+d,x+w-178+d*24f,y+32,14,14).gameObject.AddComponent<Image>();
            dot.sprite=f1DotSprite;dot.color=d<=current?White:F1CardBorder;dot.raycastTarget=false;
        }
        var inc=Block(screen,x+w-56,y+16,46,46,F1CardRow);SkinRound(inc.GetComponent<Image>());
        inc.gameObject.AddComponent<Button>().onClick.AddListener(()=>onChange(Mathf.Clamp(current+1,0,max-1)));
        ChildText(inc,46,46,"›",0,0,46,46,26,White,TextAnchor.MiddleCenter,true);
    }

    void RenderCtStepProfile(){
        CtSectionTitle("user","TEAM PROFILE","Choose your team's name, 3-letter code, nationality and origin story.");

        MenuLine(42,222,4,18,F1Red);
        var nameIn=Entry("TEAM NAME",ctName,218,54,480);
        nameIn.onEndEdit.AddListener(v=>{if(!string.IsNullOrWhiteSpace(v))ctName=v.Trim();});
        var codeIn=Entry("CODE (3 LETTERS)",ctCode,218,554,180);
        codeIn.onEndEdit.AddListener(v=>{if(!string.IsNullOrWhiteSpace(v))ctCode=v.Trim().ToUpperInvariant().Substring(0,Math.Min(3,v.Trim().Length));});

        MenuLine(42,334,4,18,F1Red);
        HqText(screen,"NATIONALITY",54,328,300,28,17,F1Sub,TextAnchor.MiddleLeft,true);
        F1DarkCard(42,360,692,64,false,F1CardDark,()=>{
            int idx=(Array.IndexOf(CtCountries,ctNat)+1)%CtCountries.Length;ctNat=CtCountries[idx];RenderCreateTeamWizard();
        });
        HqText(screen,ctNat,66,360,560,64,22,White,TextAnchor.MiddleLeft,true);
        HqText(screen,"CHANGE  ▾",560,360,152,64,16,F1RibbonCyan,TextAnchor.MiddleRight,true);

        MenuLine(42,452,4,18,F1Red);
        HqText(screen,"ORIGIN",54,446,300,28,17,F1Sub,TextAnchor.MiddleLeft,true);
        for(int i=0;i<5;i++){
            int idx=i;bool act=ctOrigin==i;
            float ox=42+i*140f;
            F1DarkCard(ox,482,128,128,act,act?new Color(.14f,.20f,.32f,.98f):F1CardDark,()=>{
                ctOrigin=idx;ctBalanceTier=idx;ctFacTier=idx;ctCarTier=idx;RenderCreateTeamWizard();
            });
            HqText(screen,"0"+(i+1),ox,504,128,60,38,act?White:F1Sub,TextAnchor.MiddleCenter,true);
            HqText(screen,i==0?"CUSTOM":"TIER "+i,ox,568,128,28,13,act?F1RibbonCyan:F1Sub,TextAnchor.MiddleCenter,true);
            if(act){
                var chk=Block(screen,ox+98,486,24,24,F1ActiveWhite);SkinRound(chk.GetComponent<Image>());chk.GetComponent<Image>().raycastTarget=false;
                ChildText(chk,24,24,"✓",0,0,24,24,15,F1ActiveInk,TextAnchor.MiddleCenter,true);
            }
        }

        // Right-Hand "YOUR STORY" Summary Panel (Exact Batch 1 image_3!)
        F1DarkCard(778,180,784,480,false,new Color(.09f,.15f,.22f,.86f));
        HqText(screen,CtOrigins[ctOrigin],810,214,720,46,32,White,TextAnchor.MiddleLeft,true);
        HqText(screen,CtOriginDesc[ctOrigin],810,270,720,96,19,new Color(.82f,.88f,.94f,1f),TextAnchor.UpperLeft,false);
        MenuLine(810,390,720,1,F1Divider);
        HqText(screen,"Team Rating",810,410,220,26,15,F1Sub);HqText(screen,new string('★',ctOrigin+1),810,438,220,30,19,White);
        HqText(screen,"Starting Balance",1050,410,220,26,15,F1Sub);HqText(screen,"$"+new[]{"2M","5M","10M","18M","25M"}[ctBalanceTier],1050,438,220,30,19,F1RibbonCyan);
        HqText(screen,"Powertrain",1290,410,240,26,15,F1Sub);HqText(screen,CtPowertrains[ctPowertrain],1290,438,240,30,19,White);
        MenuLine(810,490,720,1,F1Divider);
        HqText(screen,"QUALITY",810,512,300,26,15,F1Sub,TextAnchor.MiddleLeft,true);
        HqText(screen,"You can freely customise starting balance, HQ facilities, drivers, powertrain, livery and team branding across the next steps.",810,546,720,84,17,F1Sub,TextAnchor.UpperLeft,false);
    }

    void RenderCtStepSetup(){
        CtSectionTitle("gear","TEAM SET-UP","Choose your team's starting finances and infrastructure.");
        string[] bals={"$2,000,000","$5,000,000","$10,000,000","$18,000,000","$25,000,000"};
        MenuLine(42,226,4,18,F1Red);HqText(screen,"STARTING BALANCE",54,220,400,28,17,F1Sub,TextAnchor.MiddleLeft,true);
        CtDotStepper(42,256,740,"chart",bals[ctBalanceTier],"",ctBalanceTier,5,v=>{ctBalanceTier=v;RenderCreateTeamWizard();});

        MenuLine(42,374,4,18,F1Red);HqText(screen,"INFRASTRUCTURE",54,368,360,28,17,F1Sub,TextAnchor.MiddleLeft,true);
        HqText(screen,"QUALITY",560,368,200,28,15,F1Sub,TextAnchor.MiddleRight,true);
        CtDotStepper(42,404,740,"home","Facilities","LVL "+(ctFacTier+1)+"/5",ctFacTier,5,v=>{ctFacTier=v;RenderCreateTeamWizard();});
        CtDotStepper(42,494,740,"car","Car Performance","TIER "+(ctCarTier+1)+"/5",ctCarTier,5,v=>{ctCarTier=v;RenderCreateTeamWizard();});

        HqText(screen,"FACILITIES & PERFORMANCE\nHigher starting infrastructure improves early-season pace and aero design capacity.",42,606,740,80,17,F1Sub,TextAnchor.UpperLeft,false);
    }

    void RenderCtStepMembers(){
        CtSectionTitle("helmet","DRIVERS & STAFF","Configure the two main drivers and key technical staff for your 12th team.");
        // Left: 2 Driver Portrait Cards (Exact Batch 1 image_5!)
        for(int d=0;d<2;d++){
            float dx=42+d*340f;
            F1DarkCard(dx,222,322,330,d==0,F1CardDark);
            MenuLine(dx+4,226,314,4,TeamTint(ctColorHex));
            HqText(screen,"★ "+(74+ctCarTier*3+d*2),dx+18,240,120,30,19,White,TextAnchor.MiddleLeft,true);
            HqText(screen,"CAR "+(d+1),dx+210,240,94,30,17,F1RibbonCyan,TextAnchor.MiddleRight,true);
            MenuIcon(screen,"helmet",dx+96,292,130,130,TeamTint(ctColorHex));
            HqText(screen,(d==0?ctDrv1:ctDrv2).ToUpperInvariant(),dx+18,450,286,44,24,White,TextAnchor.MiddleLeft,true);
            HqText(screen,"#"+(d==0?ctNum1:ctNum2)+"  ·  "+ctNat,dx+18,496,286,28,16,F1Sub,TextAnchor.MiddleLeft,true);
        }
        // Swap drivers button
        var swp=Block(screen,334,568,68,48,F1CardRow);SkinRound(swp.GetComponent<Image>());
        swp.gameObject.AddComponent<Button>().onClick.AddListener(()=>{
            (ctDrv1,ctDrv2)=(ctDrv2,ctDrv1);(ctNum1,ctNum2)=(ctNum2,ctNum1);RenderCreateTeamWizard();
        });
        ChildText(swp,68,48,"⇄",0,0,68,48,26,White,TextAnchor.MiddleCenter,true);

        // Quick editable inputs for Driver 1 & Driver 2 right below
        var d1In=Entry("DRIVER 1 NAME",ctDrv1,632,42,240);d1In.onEndEdit.AddListener(v=>{if(!string.IsNullOrWhiteSpace(v))ctDrv1=v.Trim();});
        var n1In=Entry("#",ctNum1,632,292,76);n1In.onEndEdit.AddListener(v=>{if(int.TryParse(v,out _))ctNum1=v.Trim();});
        var d2In=Entry("DRIVER 2 NAME",ctDrv2,632,382,240);d2In.onEndEdit.AddListener(v=>{if(!string.IsNullOrWhiteSpace(v))ctDrv2=v.Trim();});
        var n2In=Entry("#",ctNum2,632,632,76);n2In.onEndEdit.AddListener(v=>{if(int.TryParse(v,out _))ctNum2=v.Trim();});

        // Right: 5 Staff Cards (Exact Batch 1 image_5!)
        HqText(screen,"STAFF  ·  KEY TECHNICAL PERSONNEL",760,180,760,32,20,White,TextAnchor.MiddleLeft,true);
        string[] roles={"TECHNICAL CHIEF","HEAD OF AERO","SPORTING DIRECTOR","RACE ENGINEER 1","RACE ENGINEER 2"};
        string[] staffNames={"M. HARMAN","A. CINELLI","J. VAN DER VEN","A. LARDON","A. CHAN"};
        int[] ratings={78,80,70,74,77};
        for(int s=0;s<5;s++){
            float sx=760+(s%3)*264f,sy=222+(s/3)*248f;
            F1DarkCard(sx,sy,246,230,false,F1CardDark);
            HqText(screen,"★ "+(ratings[s]+ctFacTier),sx+16,sy+14,100,26,17,White,TextAnchor.MiddleLeft,true);
            MenuIcon(screen,"user",sx+72,sy+54,102,94,F1Sub);
            HqText(screen,roles[s],sx+16,sy+158,214,22,12,F1RibbonCyan,TextAnchor.MiddleLeft,true);
            HqText(screen,staffNames[s],sx+16,sy+182,214,32,19,White,TextAnchor.MiddleLeft,true);
        }
    }

    void RenderCtStepPowertrain(){
        CtSectionTitle("engine","POWERTRAIN SELECTION","Select a powertrain supplier for the 2026 season. This can only be changed between seasons.");
        for(int i=0;i<4;i++){
            int idx=i;bool act=ctPowertrain==i;
            float px=42+(i%2)*440f,py=224+(i/2)*256f;
            F1DarkCard(px,py,422,238,act,CtPtCols[i],()=>{ctPowertrain=idx;RenderCreateTeamWizard();});
            MenuIcon(screen,"engine",px+172,py+58,78,78,new Color(1,1,1,.78f));
            HqText(screen,CtPowertrains[i],px+20,py+150,382,42,26,White,TextAnchor.MiddleCenter,true);
            if(act){
                var chk=Block(screen,px+14,py+14,30,30,F1ActiveWhite);SkinRound(chk.GetComponent<Image>());chk.GetComponent<Image>().raycastTarget=false;
                ChildText(chk,30,30,"✓",0,0,30,30,18,F1ActiveInk,TextAnchor.MiddleCenter,true);
            }
        }
        // Right Attributes Comparison Panel (Exact Batch 1 image_7!)
        F1DarkCard(960,224,600,494,false,new Color(.08f,.13f,.20f,.84f));
        HqText(screen,"ATTRIBUTES  ·  "+CtPowertrains[ctPowertrain],992,248,536,34,20,White,TextAnchor.MiddleLeft,true);
        string[] labels={"Power","Engine Durability","ERS Durability","Gearbox Durability","Fuel Efficiency"};
        for(int a=0;a<5;a++){
            float ay=306+a*76f;
            int val=CtPtStats[ctPowertrain,a];
            HqText(screen,labels[a],992,ay,320,28,18,F1Sub);
            HqText(screen,val.ToString(),1410,ay,116,28,20,val>=84?F1RibbonCyan:White,TextAnchor.MiddleRight,true);
            HqBar(992,ay+36,534,8,val/100f,val>=84?F1RibbonCyan:White);
        }
    }

    void RenderCtStepBranding(){
        CtSectionTitle("shield","TEAM BRANDING","Edit your team colours, livery style and constructor emblem.");
        Color c1=TeamTint(ctColorHex),c2=TeamTint(ctSecondaryHex),c3=TeamTint(ctAccentHex);

        MenuLine(42,226,4,18,F1Red);HqText(screen,"TEAM COLOURS",54,220,300,28,17,F1Sub,TextAnchor.MiddleLeft,true);
        Color[] sw={c1,c2,c3};
        for(int i=0;i<3;i++){
            var b=Block(screen,42+i*94,256,82,62,sw[i]);SkinRound(b.GetComponent<Image>());
            if(i==0){var ol=Block(screen,40,254,86,66,F1ActiveWhite);SkinRound(ol.GetComponent<Image>());ol.GetComponent<Image>().raycastTarget=false;b.SetAsLastSibling();}
        }

        // Quick 12-Color Studio Swatch Grid
        HqText(screen,"PRIMARY LIVERY COLOUR  (#"+ctColorHex+")",42,338,540,26,15,F1Sub,TextAnchor.MiddleLeft,true);
        for(int i=0;i<CtPaletteHex.Length;i++){
            string hex=CtPaletteHex[i];bool act=string.Equals(ctColorHex,hex,StringComparison.OrdinalIgnoreCase);
            float sx=42+(i%6)*86f,sy=372+(i/6)*58f;
            var pBtn=Block(screen,sx,sy,74,46,TeamTint(hex));SkinRound(pBtn.GetComponent<Image>());
            if(act){var ol=Block(screen,sx-2,sy-2,78,50,F1ActiveWhite);SkinRound(ol.GetComponent<Image>());ol.GetComponent<Image>().raycastTarget=false;pBtn.SetAsLastSibling();}
            pBtn.gameObject.AddComponent<Button>().onClick.AddListener(()=>{ctColorHex=hex;RenderCreateTeamWizard();});
        }

        // Exact Batch 1 image_8 cards: CAR LIVERY | DRIVER SUIT | LOGO | ACCENT COLOUR (clears right 60% for live 3D Car + 2 Drivers!)
        F1DarkCard(42,510,256,136,false,F1CardDark,()=>{ctLiveryPreset=(ctLiveryPreset+1)%6;RenderCreateTeamWizard();});
        MenuIcon(screen,"car",146,530,48,48,c1);
        HqText(screen,"CAR LIVERY  #"+(ctLiveryPreset+1),42,590,256,36,19,White,TextAnchor.MiddleCenter,true);

        F1DarkCard(314,510,256,136,false,F1CardDark,()=>{ctSecondaryHex=CtPaletteHex[(Array.IndexOf(CtPaletteHex,ctSecondaryHex)+1)%CtPaletteHex.Length];RenderCreateTeamWizard();});
        MenuIcon(screen,"helmet",418,530,48,48,c2);
        HqText(screen,"DRIVER SUIT",314,590,256,36,19,White,TextAnchor.MiddleCenter,true);

        F1DarkCard(42,664,256,136,false,F1CardDark,()=>{ctLogoStyle=(ctLogoStyle+1)%12;RenderCreateTeamWizard();});
        var lgRt=Rect(screen,"BrandLogoPick",136,682,68,54);
        var lg=lgRt.gameObject.AddComponent<TimingTeamMark>();lg.SetIdentity(ctLogoStyle,c1);lg.raycastTarget=false;
        HqText(screen,"LOGO  #"+(ctLogoStyle+1),42,746,256,36,19,White,TextAnchor.MiddleCenter,true);

        F1DarkCard(314,664,256,136,false,F1CardDark,()=>{ctAccentHex=CtPaletteHex[(Array.IndexOf(CtPaletteHex,ctAccentHex)+1)%CtPaletteHex.Length];RenderCreateTeamWizard();});
        var acSw=Block(screen,410,686,64,44,c3);SkinRound(acSw.GetComponent<Image>());acSw.GetComponent<Image>().raycastTarget=false;
        HqText(screen,"ACCENT TRIM",314,746,256,36,19,White,TextAnchor.MiddleCenter,true);

        // Bottom-Right Live 3D Rotate Button (Matches Batch 1 image_8 "Rotate"!)
        F1DarkCard(1354,804,218,58,false,new Color(.09f,.11f,.16f,.92f),()=>{if(studioShowcase)studioShowcase.RotateBy(45f);});
        HqText(screen,"↻   ROTATE 3D",1354,804,218,58,20,White,TextAnchor.MiddleCenter,true);
    }

    void RenderCtStepPrincipal(){
        CtSectionTitle("sliders","TEAM PRINCIPAL","Set up your name and career difficulty settings.");
        // Team Logo Banner (Exact Batch 1 image_10!)
        F1DarkCard(42,222,580,142,true,F1CardDark);
        var mkRt=Rect(screen,"PrinMark",84,252,102,82);
        var mk=mkRt.gameObject.AddComponent<TimingTeamMark>();mk.SetIdentity(ctLogoStyle,TeamTint(ctColorHex));mk.raycastTarget=false;
        MenuLine(216,252,1,82,F1Divider);
        HqText(screen,ctName.ToUpperInvariant(),242,256,356,74,28,White,TextAnchor.MiddleLeft,true);

        MenuLine(42,388,4,18,F1Red);HqText(screen,"YOUR NAME",54,382,300,28,16,F1Sub,TextAnchor.MiddleLeft,true);
        var fIn=Entry("FORENAME",ctPrincipalFirst,414,42,280);fIn.onEndEdit.AddListener(v=>{if(!string.IsNullOrWhiteSpace(v))ctPrincipalFirst=v.Trim();});
        var lIn=Entry("SURNAME",ctPrincipalLast,414,342,280);lIn.onEndEdit.AddListener(v=>{if(!string.IsNullOrWhiteSpace(v))ctPrincipalLast=v.Trim();});

        string[] diffs={"Easy","Standard","Hard"};
        MenuLine(42,542,4,18,F1Red);HqText(screen,"CAREER DIFFICULTY",54,536,360,28,16,F1Sub,TextAnchor.MiddleLeft,true);
        F1DarkCard(42,572,580,62,false,F1CardDark,()=>{ctDiffDev=(ctDiffDev+1)%3;RenderCreateTeamWizard();});
        HqText(screen,"Car Development",64,572,280,62,19,F1Sub);
        HqText(screen,"‹  "+diffs[ctDiffDev]+"  ›",380,572,220,62,19,White,TextAnchor.MiddleRight,true);

        F1DarkCard(42,646,580,62,false,F1CardDark,()=>{ctDiffRace=(ctDiffRace+1)%3;RenderCreateTeamWizard();});
        HqText(screen,"Race",64,646,280,62,19,F1Sub);
        HqText(screen,"‹  "+diffs[ctDiffRace]+"  ›",380,646,220,62,19,White,TextAnchor.MiddleRight,true);

        HqText(screen,"Difficulty options can be adjusted at any time via the Settings menu.",42,728,580,32,15,F1Sub);
    }

    void RenderCtConfirmModal(){
        var dim=Block(screen,-500,-120,W+1000,H+240,new Color(.04f,.05f,.09f,.84f));
        F1DarkCard(360,156,880,572,false,new Color(.11f,.12f,.17f,.98f));
        HqText(screen,"START NEW GAME",380,206,840,46,32,White,TextAnchor.MiddleCenter,true);
        HqText(screen,(ctPrincipalFirst+" "+ctPrincipalLast).ToUpperInvariant(),380,256,840,30,18,F1Sub,TextAnchor.MiddleCenter,true);

        MenuLine(460,304,680,1,F1Divider);
        HqText(screen,"Team",460,318,260,32,18,F1Sub);
        MenuLine(920,324,4,20,TeamTint(ctColorHex));
        HqText(screen,ctName,934,318,206,32,18,White,TextAnchor.MiddleRight,true);
        HqText(screen,"Powertrain",460,356,260,32,18,F1Sub);
        HqText(screen,CtPowertrains[ctPowertrain],840,356,300,32,18,White,TextAnchor.MiddleRight,true);

        HqText(screen,"CAREER DIFFICULTY",460,414,680,26,15,F1Sub,TextAnchor.MiddleCenter,true);
        string[] diffs={"Easy","Standard","Hard"};
        HqText(screen,"Car Development",460,448,300,30,18,F1Sub);HqText(screen,diffs[ctDiffDev],840,448,300,30,18,White,TextAnchor.MiddleRight,true);
        HqText(screen,"Race",460,484,300,30,18,F1Sub);HqText(screen,diffs[ctDiffRace],840,484,300,30,18,White,TextAnchor.MiddleRight,true);
        HqText(screen,"You will not be able to change your team mid-season.\nAre you sure you want to continue?",440,540,720,66,16,F1Sub,TextAnchor.MiddleCenter,false);

        var cBtn=Block(screen,520,626,266,58,F1CardRow);SkinRound(cBtn.GetComponent<Image>());
        cBtn.gameObject.AddComponent<Button>().onClick.AddListener(CommitCreateTeam);
        ChildText(cBtn,266,58,"Confirm",0,0,266,58,20,White,TextAnchor.MiddleCenter,true);

        var xBtn=Block(screen,814,626,266,58,F1CardRow);SkinRound(xBtn.GetComponent<Image>());
        xBtn.gameObject.AddComponent<Button>().onClick.AddListener(()=>{ctConfirmModal=false;RenderCreateTeamWizard();});
        ChildText(xBtn,266,58,"Cancel",0,0,266,58,20,White,TextAnchor.MiddleCenter,true);
    }

    void CommitCreateTeam(){
        try{
            int n1=int.TryParse(ctNum1,out int p1)?Mathf.Clamp(p1,1,99):2;
            int n2=int.TryParse(ctNum2,out int p2)?Mathf.Clamp(p2,1,99):4;
            if(n2==n1)n2=(n1%99)+1;
            var t=SeasonRoster.createCustom(tuning,ctName,ctCode,ctColorHex,ctDrv1,n1,ctDrv2,n2);
            standard.withCustom(t);SaveFile.SaveCustom(t);custom=t;ChooseTeam(11);
            if(career!=null){
                career.balance=new double[]{2,5,10,18,25}[Mathf.Clamp(ctBalanceTier,0,4)];
                for(int f=0;f<career.facilities.Length;f++)career.facilities[f]=Mathf.Clamp(ctFacTier+1,1,5);
            }
            Save();ctConfirmModal=false;HQ();
        }catch(Exception e){
            ctError=e.Message;ctConfirmModal=false;RenderCreateTeamWizard();
        }
    }
}
}
