using System;
using System.Linq;
using Gridforge.Core;
using UnityEngine;
using UnityEngine.UI;
namespace Gridforge.UnityApp {
public sealed partial class Pitwall {
    static readonly Color MenuRed=new Color(.882f,.024f,.000f,1);
    MenuCinematic menuFilm;Material menuGlass;Font menuFont,menuBold;RawImage menuVideo,menuTeamTile,menuRaceTile;Text menuLoadText;
    Action settingsReturn,venueReturn,creatorReturn;
    int menuNewsSlide,chooseTeamIndex=-1,chooseTeamSubTab,settingsTab=1;

    void CloseMainMenu(){
        if(menuVideo){menuVideo.enabled=false;menuVideo.texture=null;Destroy(menuVideo.gameObject);}menuVideo=null;menuTeamTile=null;menuRaceTile=null;
        if(menuFilm){menuFilm.gameObject.SetActive(false);Destroy(menuFilm.gameObject);}menuFilm=null;
        if(menuGlass)Destroy(menuGlass);menuGlass=null;menuLoadText=null;
    }
    Text MenuText(Transform parent,string value,float x,float y,float w,float h,int size,Color c,TextAnchor align=TextAnchor.MiddleLeft,bool bold=false,bool italic=false){
        var t=Label(parent,value,x,y,w,h,size,c,align);
        if((bold||italic)&&menuBold)t.font=menuBold;
        else if(menuFont)t.font=menuFont;
        t.fontStyle=FontStyle.Normal;return t;
    }
    RectTransform GlassPanel(string name,float x,float y,float w,float h,Action action=null,bool chamfer=false){
        if(!f1CardSprite)EnsureTheme();
        var rt=Rect(screen,name,x,y,w,h);
        var panel=rt.gameObject.AddComponent<Image>();
        if(chamfer)SkinChamfer(panel);else SkinRound(panel);
        panel.color=F1CardDark;
        panel.raycastTarget=action!=null;
        if(action!=null){
            var b=rt.gameObject.AddComponent<Button>();b.targetGraphic=panel;
            var colors=b.colors;colors.highlightedColor=new Color(1.16f,1.18f,1.24f,1f);colors.pressedColor=new Color(.76f,.80f,.88f,1f);colors.disabledColor=new Color(.62f,.64f,.70f,.62f);b.colors=colors;
            b.onClick.AddListener(()=>action());
        }
        return rt;
    }
    void MenuIcon(Transform p,string kind,float x,float y,float w,float h,Color? tint=null){
        var r=Rect(p,kind+" icon",x,y,w,h);var icon=r.gameObject.AddComponent<MenuIconGraphic>();icon.Kind=kind;icon.color=tint??White;icon.raycastTarget=false;
    }
    void MenuLine(float x,float y,float w,float h,Color color){Block(screen,x,y,w,h,color).GetComponent<Image>().raycastTarget=false;}

    void RefreshMenuTiles(){
        if(!menuFilm)return;
        if(menuTeamTile&&menuFilm.CreateTeamTile){menuTeamTile.texture=menuFilm.CreateTeamTile;menuTeamTile.enabled=true;CoverCrop(menuTeamTile,414f,464f);}
        if(menuRaceTile&&menuFilm.QuickRaceTile){menuRaceTile.texture=menuFilm.QuickRaceTile;menuRaceTile.enabled=true;CoverCrop(menuRaceTile,618f,218f);}
    }

    bool bootSplashActive;
    void ShowBootSplash(){
        bootSplashActive=true;themedPage=true;EnsureTheme();
        if(screen){screen.gameObject.SetActive(false);Destroy(screen.gameObject);}
        if(fullBackdrop)fullBackdrop.SetActive(true);
        screen=Rect(safe,"Boot Splash",0,0,W,H);
        var bg=Block(screen,-160,-40,W+320,H+80,new Color(.024f,.032f,.052f,1f));
        var skipBtn=bg.gameObject.AddComponent<Button>();skipBtn.targetGraphic=bg.GetComponent<Image>();
        skipBtn.onClick.AddListener(()=>{if(bootSplashActive){bootSplashActive=false;MainMenu();}});

        var topFade=Rect(screen,"Splash top glow",-160,-40,W+320,300).gameObject.AddComponent<Image>();
        topFade.sprite=f1GradTopSprite;topFade.color=new Color(.12f,.02f,.03f,.26f);topFade.raycastTarget=false;
        MenuLine(-160,0,W+320,5,F1Red);
        MenuLine(-160,H-4,W+320,4,F1Teal);

        var frame=HudEdgeRect("SplashLogoFrame",.5f,1f,0f,-186f,200f,200f);
        var frameBg=ChildBox(frame,200,200,0,0,200,200,new Color(.055f,.075f,.118f,.98f),false,false);
        SkinChamfer(frameBg);
        ChildBox(frame,200,200,4,0,184,4,F1Red,false,false);
        ChildBox(frame,200,200,4,196,192,3,F1Teal,false,false);
        var iconTex=Resources.Load<Texture2D>("Gridforge/app-icon");
        if(iconTex){
            var ic=ChildRect(frame,200,200,14,14,172,172,"App Logo").gameObject.AddComponent<RawImage>();
            ic.texture=iconTex;ic.raycastTarget=false;
        }else{
            ChildIcon(frame,200,200,"brand",34,42,132,116,White);
        }

        MenuText(screen,"GRIDFORGE: PITWALL",200,418,1200,66,48,White,TextAnchor.MiddleCenter,true);
        MenuLine(640,492,320,4,F1Red);
        MenuText(screen,"FORMULA TEAM MANAGEMENT  ·  2026",200,510,1200,36,20,F1Teal,TextAnchor.MiddleCenter,true);

        MenuLine(560,594,480,6,new Color(.14f,.18f,.26f,1f));
        var progFill=Block(screen,560,594,480,6,F1Red).GetComponent<Image>();
        progFill.sprite=null;progFill.type=Image.Type.Filled;progFill.fillMethod=Image.FillMethod.Horizontal;progFill.fillOrigin=0;progFill.fillAmount=0;progFill.raycastTarget=false;
        MenuText(screen,"INITIALIZING TELEMETRY & 2026 PADDOCK...",200,614,1200,28,15,F1Sub,TextAnchor.MiddleCenter,true);

        MenuLine(640,762,320,1,F1Divider);
        MenuText(screen,"POWERED BY UNITY",200,778,1200,38,20,White,TextAnchor.MiddleCenter,true);
        MenuText(screen,"v"+Application.version+"  ·  TAP ANYWHERE TO CONTINUE",200,820,1200,28,14,F1Sub,TextAnchor.MiddleCenter,false);
        StartCoroutine(BootSplashRoutine(progFill));
    }
    System.Collections.IEnumerator BootSplashRoutine(Image bar){
        float t=0f,dur=2.1f;
        while(t<dur&&bootSplashActive){
            t+=Time.unscaledDeltaTime;
            if(bar)bar.fillAmount=Mathf.Clamp01(t/dur);
            yield return null;
        }
        if(bootSplashActive){bootSplashActive=false;MainMenu();}
    }

    // ════════════════════════════════════════════════════════════════════════════════
    //  1:1 F1 MANAGER 24 MAIN MENU (Exact Batch 1 image.png Layout & Aesthetic)
    // ════════════════════════════════════════════════════════════════════════════════
    void MainMenu(){bootSplashActive=false;checkpointEnabled=false;onlineScreenOpen=false;RestoreOfflineRosterIfNeeded();
        CloseMainMenu();EndGaragePreview();DestroySessionWorld();themedPage=true;EnsureTheme();
        if(screen){screen.gameObject.SetActive(false);Destroy(screen.gameObject);}
        if(fullBackdrop)fullBackdrop.SetActive(true);
        screen=Rect(safe,"Gridforge Title",0,0,W,H);
        screen.GetComponentInParent<Canvas>().additionalShaderChannels|=AdditionalCanvasShaderChannels.TexCoord1|AdditionalCanvasShaderChannels.TexCoord2;

        // Exact F1M24 Split Backdrop: Silver Architectural Grid Left -> Pure Black Right
        var splitBg=Rect(screen,"Menu Split Backdrop",-160,-40,W+320,H+80).gameObject.AddComponent<Image>();
        splitBg.sprite=f1MenuSplitSprite;splitBg.color=Color.white;splitBg.raycastTarget=false;

        var selected=roster.sourceTeam(team);
        bool savedWeekend=CheckpointFile.Exists(team);
        bool hasCareer=(SaveFile.HasCareer(selected)||savedWeekend)&&!saveLocked;
        var studioPhoto=Resources.Load<Texture2D>("Gridforge/title-garage-069");
        var teamPhoto=Resources.Load<Texture2D>("Gridforge/title-team-069");
        var racePhoto=Resources.Load<Texture2D>("Gridforge/title-race-069");

        // ── CENTER-LEFT HERO BRAND LOCKUP (Exact F1M24: Red Emblem Top + White MANAGER + Red 26) ──
        var logoRt=HudEdgeRect("MenuLogoLockup",.36f,1f,0f,-76f,560f,156f);
        ChildIcon(logoRt,560,156,"brand",186,0,188,78,F1Red);
        ChildText(logoRt,560,156,"MANAGER",20,82,366,68,54,White,TextAnchor.MiddleRight,true);
        ChildText(logoRt,560,156,"26",396,82,130,68,54,F1Red,TextAnchor.MiddleLeft,true);

        // ── 1. LEFT VERTICAL HERO TILE: CREATE A TEAM (x=28..452, y=286..760) ──
        F1DarkCard(28,286,424,474,false,new Color(.08f,.12f,.18f,1f),()=>{
            if(custom!=null){ChooseTeam(11);HQ();}else{creatorReturn=MainMenu;Creator();}
        });
        var ctArtRt=Rect(screen,"CreateTeamArt",32,290,416,466);
        menuTeamTile=ctArtRt.gameObject.AddComponent<RawImage>();menuTeamTile.raycastTarget=false;
        if(teamPhoto){menuTeamTile.texture=teamPhoto;CoverCrop(menuTeamTile,416f,466f);}
        var ctGrad=Rect(screen,"CreateTeamGrad",32,596,416,160).gameObject.AddComponent<Image>();
        ctGrad.sprite=f1GradTopSprite;ctGrad.color=new Color(.04f,.06f,.10f,.94f);ctGrad.raycastTarget=false;
        // Top-right cyan "NEW" badge (exact Batch 1 image.png!)
        var newTag=Block(screen,372,300,66,28,F1RibbonCyan);SkinRound(newTag.GetComponent<Image>());newTag.GetComponent<Image>().raycastTarget=false;
        MenuText(screen,custom==null?"NEW":"12TH",372,300,66,28,15,F1ActiveInk,TextAnchor.MiddleCenter,true);
        MenuIcon(screen,"wrench",48,708,30,30,White);
        MenuText(screen,custom==null?"CREATE A TEAM":"YOUR TEAM · "+custom.code,88,704,344,38,24,White,TextAnchor.MiddleLeft,true);

        // ── 2. TOP-RIGHT WIDE HERO TILE (WHITE FOCUS BORDER): CONTINUE / NEW CAREER (x=470..1110, y=286..514) ──
        F1DarkCard(470,286,640,228,true,new Color(.12f,.14f,.19f,1f),()=>{
            if(hasCareer){if(savedWeekend)ResumeCheckpoint();else HQ();}
            else CareerPicker(true);
        });
        var ncArtRt=Rect(screen,"CareerArt",474,290,632,220);
        var ncImg=ncArtRt.gameObject.AddComponent<RawImage>();ncImg.raycastTarget=false;
        if(studioPhoto){ncImg.texture=studioPhoto;CoverCrop(ncImg,632f,220f);}
        var ncGrad=Rect(screen,"CareerGrad",474,394,632,116).gameObject.AddComponent<Image>();
        ncGrad.sprite=f1GradTopSprite;ncGrad.color=new Color(.04f,.05f,.09f,.92f);ncGrad.raycastTarget=false;
        MenuIcon(screen,hasCareer?"play":"plus",494,458,28,28,White);
        MenuText(screen,hasCareer?(savedWeekend?"RESUME WEEKEND":"CONTINUE CAREER"):"NEW CAREER",532,452,370,40,24,White,TextAnchor.MiddleLeft,true);
        if(hasCareer){
            MenuText(screen,selected.name.ToUpperInvariant()+"  ·  P"+career.constructorRank(team)+"  ·  R"+(career.round+1),532,484,420,24,14,F1RibbonCyan,TextAnchor.MiddleLeft,true);
        }
        // Quick New / Load Career action pills on top-right of the Career tile
        var newCBtn=Block(screen,876,300,108,36,new Color(.10f,.12f,.18f,.92f));SkinRound(newCBtn.GetComponent<Image>());
        newCBtn.gameObject.AddComponent<Button>().onClick.AddListener(()=>CareerPicker(true));
        ChildText(newCBtn,108,36,"+ NEW",0,0,108,36,14,White,TextAnchor.MiddleCenter,true);
        var loadCBtn=Block(screen,992,300,104,36,new Color(.10f,.12f,.18f,.92f));SkinRound(loadCBtn.GetComponent<Image>());
        loadCBtn.gameObject.AddComponent<Button>().onClick.AddListener(()=>CareerPicker(false));
        ChildText(loadCBtn,104,36,"LOAD",0,0,104,36,14,F1RibbonCyan,TextAnchor.MiddleCenter,true);

        // ── 3. BOTTOM-RIGHT WIDE HERO TILE (MAGENTA BORDER): RACE REPLAY / QUICK RACE (x=470..1110, y=532..760) ──
        var rrOuter=Rect(screen,"RaceReplayBorder",470,532,640,228);
        var rrIm=rrOuter.gameObject.AddComponent<Image>();SkinRound(rrIm);rrIm.color=new Color(.62f,.24f,.58f,.95f);
        rrOuter.gameObject.AddComponent<Button>().onClick.AddListener(()=>{venueReturn=MainMenu;Venues();});
        var rrArtRt=Rect(screen,"RaceReplayArt",474,536,632,220);
        menuRaceTile=rrArtRt.gameObject.AddComponent<RawImage>();menuRaceTile.raycastTarget=false;
        if(racePhoto){menuRaceTile.texture=racePhoto;CoverCrop(menuRaceTile,632f,220f);}
        var rrTint=Rect(screen,"RaceReplayTint",474,536,632,220).gameObject.AddComponent<Image>();
        rrTint.color=new Color(.24f,.06f,.24f,.26f);rrTint.raycastTarget=false;
        var rrGrad=Rect(screen,"RaceReplayGrad",474,644,632,112).gameObject.AddComponent<Image>();
        rrGrad.sprite=f1GradTopSprite;rrGrad.color=new Color(.06f,.03f,.09f,.92f);rrGrad.raycastTarget=false;
        MenuIcon(screen,"flag",494,706,28,28,F1Magenta);
        MenuText(screen,"RACE REPLAY",532,700,320,40,24,White,TextAnchor.MiddleLeft,true);
        MenuText(screen,"QUICK RACE  ·  24 CIRCUITS",810,704,280,34,15,new Color(.88f,.74f,.92f,1f),TextAnchor.MiddleRight,true);

        // ── 4. TOP-RIGHT RED-BORDERED STATUS / UPDATE WIDGET (Exact Batch 1 image.png top-right box!) ──
        var newsOuter=Rect(screen,"NewsWidgetBorder",1154,28,418,196);
        var newsIm=newsOuter.gameObject.AddComponent<Image>();SkinRound(newsIm);newsIm.color=F1Red;
        var newsIn=Rect(screen,"NewsWidgetInner",1157,31,412,190);
        var newsInIm=newsIn.gameObject.AddComponent<Image>();SkinRound(newsInIm);newsInIm.color=new Color(.08f,.09f,.13f,.98f);
        int slide=Mathf.Abs(menuNewsSlide)%3;
        newsOuter.gameObject.AddComponent<Button>().onClick.AddListener(()=>{
            if(slide==0){onlineReturn=MainMenu;OpenOnlineLeague();}
            else if(slide==1){profileReturn=MainMenu;OpenProfile();}
            else{settingsReturn=MainMenu;UpdateSettings();}
        });
        MenuIcon(screen,slide==0?"trophy":slide==1?"user":"info",1326,52,74,74,slide==0?F1RibbonCyan:slide==1?TeamTint(ManagerHelmetHex()):White);
        string slideTitle=slide==0?"Online 12-Team League":slide==1?ManagerName()+" · "+ManagerRankTitle():"Update Installed · v"+Application.version;
        string slideSub=slide==0?"2 Human + 10 AI · Anti-Cheat Verified":slide==1?ManagerNat()+" · ELO "+ManagerRating():"Tap to check live APK updates";
        MenuText(screen,slideTitle,1174,148,378,30,19,White,TextAnchor.MiddleLeft,true);
        MenuText(screen,slideSub,1174,178,378,26,15,F1Sub,TextAnchor.MiddleLeft,false);

        // News Widget Pager (< • • • >)
        var pagerBg=Block(screen,1244,228,238,32,new Color(.11f,.12f,.17f,.95f));SkinPill(pagerBg.GetComponent<Image>());pagerBg.GetComponent<Image>().raycastTarget=false;
        var prevBtn=Block(screen,1252,230,44,28,new Color(0,0,0,0));prevBtn.gameObject.AddComponent<Button>().onClick.AddListener(()=>{menuNewsSlide=(menuNewsSlide+2)%3;MainMenu();});
        ChildText(prevBtn,44,28,"‹",0,0,44,28,22,White,TextAnchor.MiddleCenter,true);
        var nextBtn=Block(screen,1430,230,44,28,new Color(0,0,0,0));nextBtn.gameObject.AddComponent<Button>().onClick.AddListener(()=>{menuNewsSlide=(menuNewsSlide+1)%3;MainMenu();});
        ChildText(nextBtn,44,28,"›",0,0,44,28,22,White,TextAnchor.MiddleCenter,true);
        for(int d=0;d<3;d++){
            float sqW=10f/Mathf.Max(1f,safeAspectScale);
            var dt=Rect(screen,"SlideDot"+d,1336+d*24f,239,sqW,10).gameObject.AddComponent<Image>();
            dt.sprite=f1DotSprite;dt.color=d==slide?White:F1CardBorder;dt.raycastTarget=false;
        }

        // ── 5. RIGHT-SIDE ONLINE LEAGUE & MANAGER PROFILE QUICK CARDS (Clean, fits right column!) ──
        F1DarkCard(1154,286,418,228,false,new Color(.09f,.13f,.18f,.96f),()=>{onlineReturn=MainMenu;OpenOnlineLeague();});
        MenuLine(1158,288,410,4,F1RibbonCyan);
        MenuIcon(screen,"trophy",1178,314,44,44,F1RibbonCyan);
        MenuText(screen,"ONLINE LEAGUE",1236,314,316,44,24,White,TextAnchor.MiddleLeft,true);
        MenuText(screen,"12-TEAM SEASON · 2 HUMAN + 10 AI\nINSTANT IN-GAME LOBBY & ANTI-CHEAT",1178,376,374,64,15,F1Sub,TextAnchor.UpperLeft,false);
        var onCta=Block(screen,1178,448,370,46,F1RibbonTeal);SkinRound(onCta.GetComponent<Image>());onCta.GetComponent<Image>().raycastTarget=false;
        ChildText(onCta,370,46,"OPEN ONLINE PADDOCK  ›",0,0,370,46,16,F1RibbonCyan,TextAnchor.MiddleCenter,true);

        Color hCol=TeamTint(ManagerHelmetHex());
        F1DarkCard(1154,532,418,228,false,new Color(.10f,.11f,.16f,.96f),()=>{profileReturn=MainMenu;OpenProfile();});
        MenuLine(1158,534,410,4,hCol);
        MenuIcon(screen,"user",1178,560,44,44,hCol);
        MenuText(screen,"MANAGER PROFILE",1236,560,316,44,22,White,TextAnchor.MiddleLeft,true);
        MenuText(screen,ManagerName().ToUpperInvariant(),1178,618,370,36,24,White,TextAnchor.MiddleLeft,true);
        MenuText(screen,ManagerNat()+"  ·  "+ManagerRankTitle()+"  ·  ELO "+ManagerRating(),1178,658,370,28,15,F1RibbonCyan,TextAnchor.MiddleLeft,true);
        MenuText(screen,"TAP TO EDIT PROFILE & NATIONALITY  ›",1178,708,370,28,14,F1Sub,TextAnchor.MiddleLeft,true);

        // ── 6. BOTTOM-LEFT COMPACT UTILITY ROW (Exact Batch 1 image.png: [Quit] [⚙] [📋] [🌐]) ──
        F1DarkCard(28,796,174,56,false,F1CardDark,()=>Application.Quit());
        MenuText(screen,"←  Quit",28,796,174,56,18,White,TextAnchor.MiddleCenter,true);

        F1DarkCard(222,796,92,56,false,F1CardDark,()=>{settingsReturn=MainMenu;Settings();});
        MenuIcon(screen,"gear",254,810,28,28,White);

        F1DarkCard(326,796,92,56,false,F1CardDark,()=>{settingsReturn=MainMenu;UpdateSettings();});
        MenuIcon(screen,"info",358,810,28,28,F1RibbonCyan);

        F1DarkCard(430,796,92,56,false,F1CardDark,TitleCredits);
        MenuIcon(screen,"shield",462,810,28,28,White);

        // Bottom-right subtle build stamp (exact Batch 1 image.png!)
        menuLoadText=MenuText(screen,"",546,804,540,40,15,F1Sub,TextAnchor.MiddleLeft,false);
        menuUpdateStatus=MenuText(screen,"",1090,804,280,40,15,F1RibbonCyan,TextAnchor.MiddleRight,true);
        MenuText(screen,"Build "+Application.version,1378,804,196,40,15,F1Sub,TextAnchor.MiddleRight,false);
    }

    // ════════════════════════════════════════════════════════════════════════════════
    //  1:1 F1 MANAGER 24 CHOOSE TEAM (Exact Batch 1 image_2.png)
    // ════════════════════════════════════════════════════════════════════════════════
    void CareerPicker(bool startNew){
        CloseMainMenu();EndGaragePreview();DestroySessionWorld();themedPage=true;EnsureTheme();
        if(screen){screen.gameObject.SetActive(false);Destroy(screen.gameObject);}
        if(fullBackdrop)fullBackdrop.SetActive(true);
        screen=Rect(safe,"Choose Team",0,0,W,H);

        var allTeams=rosterData.teams.Select((t,i)=>(t,i)).ToList();
        if(custom!=null)allTeams.Add((custom,11));
        if(chooseTeamIndex<0||chooseTeamIndex>=allTeams.Count)chooseTeamIndex=Mathf.Clamp(team,0,allTeams.Count-1);
        var pick=allTeams[chooseTeamIndex];
        var selTeam=pick.t;int selId=pick.i;Color tc=TeamTint(selTeam.color);
        bool hasSave=SaveFile.HasCareer(selTeam);

        // Full-bleed Studio Car Backdrop with light-frosted top-left F1M24 header blend
        F1LightBackdrop(true);
        var topFog=Rect(screen,"TopFrostedBand",-160,-40,W+320,126).gameObject.AddComponent<Image>();
        topFog.color=new Color(.82f,.85f,.90f,.78f);topFog.raycastTarget=false;

        // Top-Left: [←] // CHOOSE TEAM
        F1LightHeader("CHOOSE TEAM",startNew?"NEW CAREER":"LOAD / SWITCH TEAM",MainMenu,false);

        // Top-Right Signature Teal Ribbon: » Continue / Start Career
        F1ActionRibbon("Continue",hasSave&&!startNew?"Open Team Headquarters":"Start Career as "+selTeam.name,()=>{
            ChooseTeam(selId);
            if(startNew&&!saveLocked&&!SaveFile.HasCareer(roster.sourceTeam(selId)))Save();
            HQ();
        },false,false);

        // 4 Small Icon Sub-Tabs above the Left Card (Overview | Car | Drivers | Info)
        string[] tabIcons={"bars","car","people","info"};
        for(int i=0;i<4;i++){
            int tIdx=i;bool act=chooseTeamSubTab==i;
            var tb=Block(screen,26+i*62,102,54,42,act?F1ActiveWhite:F1CardDark);SkinRound(tb.GetComponent<Image>());
            tb.gameObject.AddComponent<Button>().onClick.AddListener(()=>{chooseTeamSubTab=tIdx;CareerPicker(startNew);});
            MenuIcon(tb,tabIcons[i],15,9,24,24,act?F1ActiveInk:White);
        }

        // Left Dark Floating Team Dossier Card (x=26..522, y=154..694)
        F1DarkCard(26,154,496,540,false,F1CardDark);
        // Top Team Crest Showcase Block
        var crestArea=Block(screen,30,158,488,186,new Color(.085f,.098f,.142f,.98f));crestArea.GetComponent<Image>().raycastTarget=false;
        MenuLine(30,158,488,4,tc);
        var markRt=Rect(screen,"ChooseMark",226,184,96,76);
        var mk=markRt.gameObject.AddComponent<TimingTeamMark>();mk.SetIdentity(selId,tc);mk.raycastTarget=false;
        MenuText(screen,selTeam.name.ToUpperInvariant(),44,274,460,52,32,White,TextAnchor.MiddleCenter,true);

        int stars=Mathf.Clamp(5-(selId/3),1,5);
        string starStr=new string('★',stars)+new string('☆',5-stars);
        string seasonObj=stars>=5?"1st":stars==4?"3rd or Above":stars==3?"5th or Above":stars==2?"7th or Above":"9th or Above";
        string longObj=stars>=4?"Constructors' Champion":stars==3?"Podium Contender":"Points Contender";
        string budgetTier=stars>=4?"High":stars==3?"Medium":"Modest";

        if(chooseTeamSubTab==0){
            MenuText(screen,"Team Name",48,364,200,32,17,F1Sub);
            MenuLine(332,370,4,20,tc);
            MenuText(screen,selTeam.name,346,364,158,32,17,White,TextAnchor.MiddleRight,true);
            MenuLine(48,400,452,1,F1Divider);

            MenuText(screen,"Team Rating",48,408,200,32,17,F1Sub);
            MenuText(screen,starStr,260,408,240,32,20,White,TextAnchor.MiddleRight,true);

            MenuText(screen,"TARGETS",48,462,452,26,15,F1Sub,TextAnchor.MiddleLeft,true);
            MenuLine(48,490,452,1,F1Divider);
            MenuText(screen,"Season Objective",48,500,220,30,17,F1Sub);
            MenuText(screen,seasonObj,260,500,240,30,17,White,TextAnchor.MiddleRight,true);
            MenuText(screen,"Long-Term Objective",48,538,220,30,17,F1Sub);
            MenuText(screen,longObj,240,538,260,30,17,White,TextAnchor.MiddleRight,true);

            MenuText(screen,"BOARD BUDGET",48,592,452,26,15,F1Sub,TextAnchor.MiddleLeft,true);
            MenuLine(48,620,452,1,F1Divider);
            MenuText(screen,"Starting Balance",48,630,220,32,17,F1Sub);
            MenuText(screen,budgetTier+(hasSave?"  ·  SAVED":""),240,630,260,32,17,hasSave?F1RibbonCyan:White,TextAnchor.MiddleRight,true);
        }else if(chooseTeamSubTab==1){
            MenuText(screen,"CAR PERFORMANCE OVERVIEW",48,364,452,30,16,F1RibbonCyan,TextAnchor.MiddleLeft,true);
            string[] attrs={"Aero Efficiency","Power Unit","Cornering","Tyre Preservation","Chassis Weight"};
            for(int a=0;a<attrs.Length;a++){
                float ay=408+a*52;
                int val=Mathf.Clamp(92-selId*3+((a*7+selId*5)%11)-5,55,96);
                MenuText(screen,attrs[a],48,ay,240,26,16,White);
                MenuText(screen,val+" / 100",360,ay,140,26,16,F1RibbonCyan,TextAnchor.MiddleRight,true);
                HqBar(48,ay+30,452,8,val/100f,tc);
            }
        }else if(chooseTeamSubTab==2){
            MenuText(screen,"2026 DRIVER LINEUP",48,364,452,30,16,F1RibbonCyan,TextAnchor.MiddleLeft,true);
            for(int d=0;d<2;d++){
                var drv=selTeam.drivers[d];
                float dy=410+d*126;
                var dBox=Block(screen,48,dy,452,108,F1CardRow);SkinRound(dBox.GetComponent<Image>());dBox.GetComponent<Image>().raycastTarget=false;
                MenuLine(48,dy+10,6,88,tc);
                MenuText(screen,"#"+drv.number,68,dy+14,68,80,30,tc,TextAnchor.MiddleCenter,true);
                MenuText(screen,"CAR "+(d+1),148,dy+16,200,24,14,F1Sub,TextAnchor.MiddleLeft,true);
                MenuText(screen,drv.name.ToUpperInvariant(),148,dy+44,336,40,24,White,TextAnchor.MiddleLeft,true);
            }
        }else{
            MenuText(screen,"CONSTRUCTOR BRIEFING",48,364,452,30,16,F1RibbonCyan,TextAnchor.MiddleLeft,true);
            MenuText(screen,"Lead "+selTeam.name+" through the 24-round 2026 Championship with "+selTeam.drivers[0].name+" and "+selTeam.drivers[1].name+". Manage car design, wind tunnel & CFD hours, facilities, sponsors, and live pit-wall race strategy.",48,408,452,240,18,White,TextAnchor.UpperLeft,false);
        }

        // Bottom-Center Commentator Quote Box (Exact Batch 1 image_2.png!)
        F1DarkCard(620,544,820,148,false,new Color(.10f,.11f,.16f,.92f));
        MenuText(screen,"PADDOCK COMMENTARY",644,558,772,26,15,F1Sub,TextAnchor.MiddleLeft,true);
        MenuLine(644,588,772,1,F1Divider);
        MenuText(screen,"\""+selTeam.name+" line up with "+selTeam.drivers[0].name+" and "+selTeam.drivers[1].name+" targeting "+seasonObj+" in the 2026 Constructors' Championship. Can your pit wall guide them to silverware this season?\"",644,598,772,82,18,White,TextAnchor.UpperLeft,false);

        // Bottom Horizontal Team Logo Strip (11-12 crisp square tiles — Exact Batch 1 image_2.png!)
        int n=allTeams.Count;
        float gap=8f,totalW=W-52f,tileW=(totalW-gap*(n-1))/Mathf.Max(1,n);
        for(int i=0;i<n;i++){
            int idx=i;var t=allTeams[i].t;int tid=allTeams[i].i;Color col=TeamTint(t.color);bool act=i==chooseTeamIndex;
            float tx=26+i*(tileW+gap);
            F1DarkCard(tx,726,tileW,134,act,act?new Color(col.r*.22f,col.g*.22f,col.b*.22f,.98f):F1CardDark,()=>{chooseTeamIndex=idx;CareerPicker(startNew);});
            MenuLine(tx+4,730,tileW-8,4,col);
            var tmRt=Rect(screen,"StripMark"+i,tx+tileW*.24f,752,tileW*.52f,52);
            var tmk=tmRt.gameObject.AddComponent<TimingTeamMark>();tmk.SetIdentity(tid,col);tmk.raycastTarget=false;
            MenuText(screen,t.code,tx+4,812,tileW-8,34,17,White,TextAnchor.MiddleCenter,true);
            if(act){
                var chk=Block(screen,tx+tileW-28,730,24,24,F1ActiveWhite);SkinRound(chk.GetComponent<Image>());chk.GetComponent<Image>().raycastTarget=false;
                ChildText(chk,24,24,"✓",0,0,24,24,16,F1ActiveInk,TextAnchor.MiddleCenter,true);
            }
        }
    }

    // ════════════════════════════════════════════════════════════════════════════════
    //  1:1 F1 MANAGER 24 SETTINGS (Exact Batch 2 image_4.png — Light Silver Grid + 5 Tabs)
    // ════════════════════════════════════════════════════════════════════════════════
    void RenderF1Settings(){
        ClearPauseOverlay();CloseMainMenu();EndGaragePreview();
        if(fullBackdrop)fullBackdrop.SetActive(true);
        if(screen){screen.gameObject.SetActive(false);Destroy(screen.gameObject);}
        themedPage=true;EnsureTheme();
        screen=Rect(safe,"SETTINGS",0,0,W,H);

        F1LightBackdrop(false);
        F1LightHeader("SETTINGS",null,settingsReturn??(Action)HQ,false);

        string[] tabs={"GAMEPLAY","AUDIO","DISPLAY","GRAPHICS","ACCESSIBILITY"};
        settingsTab=Mathf.Clamp(settingsTab,0,tabs.Length-1);
        F1SubTabBar(tabs,settingsTab,26,96,idx=>{settingsTab=idx;RenderF1Settings();});

        // Main Left Dark Settings Card (x=26..830, y=156..848 — Exact Batch 2 image_4.png!)
        F1DarkCard(26,156,804,692,true,F1CardDark);
        MenuText(screen,"//",50,174,30,36,24,F1Red,TextAnchor.MiddleLeft,true);
        MenuText(screen,tabs[settingsTab]+" SETTINGS",82,174,600,36,23,White,TextAnchor.MiddleLeft,true);
        MenuLine(50,218,756,1,F1Divider);

        void SettingRow(float ry,string name,string valText,float frac,bool highlight,Action onClick){
            var rBg=Block(screen,48,ry,760,54,highlight?F1CardRow:new Color(.135f,.148f,.208f,.92f));
            SkinRound(rBg.GetComponent<Image>());
            if(highlight){
                var ol=Block(screen,46,ry-2,764,58,F1ActiveWhite);SkinRound(ol.GetComponent<Image>());ol.GetComponent<Image>().raycastTarget=false;
                rBg.SetAsLastSibling();
            }
            rBg.gameObject.AddComponent<Button>().onClick.AddListener(()=>onClick());
            ChildText(rBg,760,54,name,18,0,360,54,18,White,TextAnchor.MiddleLeft,false);
            ChildText(rBg,760,54,valText,380,0,170,54,18,highlight?White:F1RibbonCyan,TextAnchor.MiddleRight,true);
            if(frac>=0f){
                ChildBox(rBg,760,54,570,24,166,6,new Color(.26f,.29f,.38f,1f),true,false);
                ChildBox(rBg,760,54,570,24,Mathf.Max(6f,166f*Mathf.Clamp01(frac)),6,White,true,false);
                ChildBox(rBg,760,54,570+160f*Mathf.Clamp01(frac),16,6,22,F1ActiveWhite,false,false);
            }
        }

        if(settingsTab==0){ // GAMEPLAY
            MenuText(screen,"RACE & SIMULATION",50,234,500,26,14,F1Sub,TextAnchor.MiddleLeft,true);
            SettingRow(268,"Race Distance Preset",lapMode==0?"12 LAPS":lapMode==1?"HALF GP":"FULL GP",lapMode/2f,true,()=>{lapMode=(lapMode+1)%3;RenderF1Settings();});
            SettingRow(332,"Dynamic Weather",rain?"ENABLED":"DRY ONLY",rain?1f:0f,false,()=>{rain=!rain;RenderF1Settings();});
            SettingRow(396,"Auto-Save Checkpoints","ENABLED",1f,false,()=>{});
            SettingRow(460,"Race Realism & Rules","OPEN PANEL ›",-1f,false,RealismSettings);
            SettingRow(524,"Online 12-Team League","OPEN LOBBY ›",-1f,false,()=>{onlineReturn=RenderF1Settings;OpenOnlineLeague();});
            SettingRow(588,"Manager Profile","EDIT ›",-1f,false,()=>{profileReturn=RenderF1Settings;OpenProfile();});
        }else if(settingsTab==1){ // AUDIO (Exact Batch 2 image_4.png!)
            MenuText(screen,"GENERAL SETTINGS",50,234,500,26,14,F1Sub,TextAnchor.MiddleLeft,true);
            int eng=PlayerPrefs.GetInt("engineAudio",1);
            int voice=PlayerPrefs.GetInt("commentaryVoice",0);
            int master=PlayerPrefs.GetInt("volMaster",80);
            int radio=PlayerPrefs.GetInt("volRadio",100);
            SettingRow(268,"Master Volume",master.ToString(),master/100f,true,()=>{int nv=(master+20)%120;PlayerPrefs.SetInt("volMaster",nv);PlayerPrefs.Save();RenderF1Settings();});
            SettingRow(332,"Car Engine Volume",eng==1?"100":"0",eng,false,()=>{PlayerPrefs.SetInt("engineAudio",1-eng);PlayerPrefs.Save();RenderF1Settings();});
            SettingRow(396,"Race Commentary Voice",voice==1?"ON":"OFF",voice,false,()=>{PlayerPrefs.SetInt("commentaryVoice",1-voice);PlayerPrefs.Save();RenderF1Settings();});
            SettingRow(460,"Team Radio Volume",radio.ToString(),radio/100f,false,()=>{int nv=(radio+25)%125;PlayerPrefs.SetInt("volRadio",nv);PlayerPrefs.Save();RenderF1Settings();});
            SettingRow(524,"Sound Pack Configuration","CONFIGURE ›",-1f,false,SoundPackSettings);
        }else if(settingsTab==2){ // DISPLAY
            MenuText(screen,"DISPLAY & FRAME RATE",50,234,500,26,14,F1Sub,TextAnchor.MiddleLeft,true);
            bool fps60=Application.targetFrameRate>=60;
            SettingRow(268,"Target Frame Rate",fps60?"60 FPS":"30 FPS",fps60?1f:.5f,true,()=>{int nf=fps60?30:60;Application.targetFrameRate=nf;PlayerPrefs.SetInt("fps",nf);PlayerPrefs.Save();RenderF1Settings();});
            SettingRow(332,"HUD Safe Area Mode","FULL EDGE-TO-EDGE",1f,false,()=>{});
            SettingRow(396,"Performance Profiler",profilerVisible?"VISIBLE":"HIDDEN",profilerVisible?1f:0f,false,()=>{profilerVisible=!profilerVisible;PlayerPrefs.SetInt("showProfiler",profilerVisible?1:0);PlayerPrefs.Save();RenderF1Settings();});
        }else if(settingsTab==3){ // GRAPHICS
            MenuText(screen,"3D RENDERING QUALITY",50,234,500,26,14,F1Sub,TextAnchor.MiddleLeft,true);
            string[] qNames={"BALANCED","HIGH","ULTRA"};
            SettingRow(268,"Graphics Preset",qNames[quality],quality/2f,true,()=>{Quality((quality+1)%3);PlayerPrefs.Save();RenderF1Settings();});
            SettingRow(332,"Anti-Aliasing",quality==2?"4× MSAA":"2× MSAA",quality==2?1f:.5f,false,()=>{Quality((quality+1)%3);PlayerPrefs.Save();RenderF1Settings();});
            SettingRow(396,"Track Shadows",quality==0?"HARD ONLY":"SOFT ALL",quality==0?.33f:1f,false,()=>{Quality((quality+1)%3);PlayerPrefs.Save();RenderF1Settings();});
        }else{ // ACCESSIBILITY & UPDATES
            MenuText(screen,"UPDATES & NOTIFICATIONS",50,234,500,26,14,F1Sub,TextAnchor.MiddleLeft,true);
            SettingRow(268,"Live APK Update Channel",ChannelConnected()?"CONNECTED":"READY ›",-1f,true,UpdateSettings);
            SettingRow(332,"Installed Version","v"+Application.version,-1f,false,UpdateSettings);
            SettingRow(396,"UI High-Contrast Readability","ACTIVE",1f,false,()=>{});
            SettingRow(460,"Credits & Licenses","VIEW ›",-1f,false,TitleCredits);
        }

        // Bottom Restore Defaults button (Exact Batch 2 image_4.png!)
        var rst=Block(screen,48,778,760,50,F1CardRow);SkinRound(rst.GetComponent<Image>());
        rst.gameObject.AddComponent<Button>().onClick.AddListener(()=>{
            Quality(1);Application.targetFrameRate=60;PlayerPrefs.SetInt("fps",60);PlayerPrefs.SetInt("engineAudio",1);PlayerPrefs.SetInt("volMaster",80);PlayerPrefs.Save();RenderF1Settings();
        });
        ChildText(rst,760,50,"↺   Restore Defaults",0,0,760,50,18,White,TextAnchor.MiddleCenter,true);

        // Right-Side System Summary Card (Online / Updates / Version)
        F1DarkCard(858,156,714,340,false,F1CardDark);
        MenuText(screen,"//  SYSTEM & LIVE UPDATES",882,174,660,34,20,White,TextAnchor.MiddleLeft,true);
        MenuLine(882,216,666,1,F1Divider);
        MenuText(screen,"Gridforge: Pitwall  v"+Application.version+"\n"+(ChannelConnected()?"Update channel connected · Auto background download ready":"Tap below to check latest APK build"),882,232,666,74,17,F1Sub,TextAnchor.UpperLeft,false);
        var updBtn=Block(screen,882,324,666,58,F1ActiveWhite);SkinRound(updBtn.GetComponent<Image>());
        updBtn.gameObject.AddComponent<Button>().onClick.AddListener(UpdateSettings);
        ChildText(updBtn,666,58,"CHECK FOR UPDATES & NOTIFICATIONS  ›",0,0,666,58,18,F1ActiveInk,TextAnchor.MiddleCenter,true);
        var onlBtn=Block(screen,882,398,324,62,F1RibbonTeal);SkinRound(onlBtn.GetComponent<Image>());
        onlBtn.gameObject.AddComponent<Button>().onClick.AddListener(()=>{onlineReturn=RenderF1Settings;OpenOnlineLeague();});
        ChildText(onlBtn,324,62,"ONLINE LEAGUE  ›",0,0,324,62,17,F1RibbonCyan,TextAnchor.MiddleCenter,true);
        var profBtn=Block(screen,1224,398,324,62,F1CardRow);SkinRound(profBtn.GetComponent<Image>());
        profBtn.gameObject.AddComponent<Button>().onClick.AddListener(()=>{profileReturn=RenderF1Settings;OpenProfile();});
        ChildText(profBtn,324,62,"MANAGER PROFILE  ›",0,0,324,62,17,White,TextAnchor.MiddleCenter,true);
    }

    void TitleCredits(){
        ClearPauseOverlay();CloseMainMenu();EndGaragePreview();
        if(fullBackdrop)fullBackdrop.SetActive(true);
        if(screen){screen.gameObject.SetActive(false);Destroy(screen.gameObject);}
        themedPage=true;EnsureTheme();
        screen=Rect(safe,"CREDITS",0,0,W,H);
        F1LightBackdrop(false);
        F1LightHeader("CREDITS","v"+Application.version,MainMenu,false);
        F1DarkCard(28,112,1544,680,false,F1CardDark);
        MenuText(screen,"GRIDFORGE: PITWALL  ·  ATTRIBUTIONS & LICENSES",56,142,1480,40,24,F1RibbonCyan,TextAnchor.MiddleLeft,true);
        MenuLine(56,192,1488,1,F1Divider);
        MenuText(screen,"Original game design and simulation. Independent car models: Tyler_Dave and CarlosCG31 (CC BY 4.0). Bahrain circuit: Peter Collings (Free Art License). Geographic data: OpenStreetMap contributors (ODbL) and credited sources. Full license notices are bundled with the game. No affiliation with the official championship, manufacturers or commercial racing games.",56,220,1488,360,22,White,TextAnchor.UpperLeft,false);
    }
}
}
