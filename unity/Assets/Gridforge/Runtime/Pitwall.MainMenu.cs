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
        var bg=Block(screen,-500,-120,W+1000,H+240,new Color(.024f,.032f,.052f,1f));
        var skipBtn=bg.gameObject.AddComponent<Button>();skipBtn.targetGraphic=bg.GetComponent<Image>();
        skipBtn.onClick.AddListener(()=>{if(bootSplashActive){bootSplashActive=false;MainMenu();}});

        var topFade=Rect(screen,"Splash top glow",-500,-120,W+1000,380).gameObject.AddComponent<Image>();
        topFade.sprite=f1GradTopSprite;topFade.color=new Color(.12f,.02f,.03f,.26f);topFade.raycastTarget=false;
        MenuLine(-500,0,W+1000,5,F1Red);
        MenuLine(-500,H-4,W+1000,4,F1Teal);

        var frame=HudEdgeRect("SplashLogoFrame",.5f,1f,0f,-186f,210f,210f);
        var frameBg=ChildBox(frame,210,210,0,0,210,210,new Color(.055f,.075f,.118f,.98f),false,false);
        SkinChamfer(frameBg);
        ChildBox(frame,210,210,4,0,194,4,F1Red,false,false);
        ChildBox(frame,210,210,4,206,202,3,F1Teal,false,false);
        var iconTex=Resources.Load<Texture2D>("Gridforge/app-icon");
        if(iconTex){
            var ic=ChildRect(frame,210,210,14,14,182,182,"App Logo").gameObject.AddComponent<RawImage>();
            ic.texture=iconTex;ic.raycastTarget=false;
        }else{
            ChildIcon(frame,210,210,"brand",36,44,138,122,White);
        }

        MenuText(screen,"GRIDFORGE: PITWALL",200,418,1200,68,50,White,TextAnchor.MiddleCenter,true);
        MenuLine(620,494,360,4,F1Red);
        MenuText(screen,"FORMULA TEAM MANAGEMENT  ·  2026",200,512,1200,38,22,F1Teal,TextAnchor.MiddleCenter,true);

        MenuLine(540,594,520,7,new Color(.14f,.18f,.26f,1f));
        var progFill=Block(screen,540,594,520,7,F1Red).GetComponent<Image>();
        progFill.sprite=null;progFill.type=Image.Type.Filled;progFill.fillMethod=Image.FillMethod.Horizontal;progFill.fillOrigin=0;progFill.fillAmount=0;progFill.raycastTarget=false;
        MenuText(screen,"INITIALIZING TELEMETRY & 2026 PADDOCK...",200,614,1200,32,18,F1Sub,TextAnchor.MiddleCenter,true);

        MenuLine(620,758,360,1,F1Divider);
        MenuText(screen,"POWERED BY UNITY",200,774,1200,40,22,White,TextAnchor.MiddleCenter,true);
        MenuText(screen,"v"+Application.version+"  ·  TAP ANYWHERE TO CONTINUE",200,818,1200,32,17,F1Sub,TextAnchor.MiddleCenter,false);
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
        CloseMainMenu();EndGaragePreview();EndStudioShowcase();DestroySessionWorld();themedPage=true;EnsureTheme();EnsureMenuMusic();
        if(screen){screen.gameObject.SetActive(false);Destroy(screen.gameObject);}
        if(fullBackdrop)fullBackdrop.SetActive(true);
        screen=Rect(safe,"Gridforge Title",0,0,W,H);
        screen.GetComponentInParent<Canvas>().additionalShaderChannels|=AdditionalCanvasShaderChannels.TexCoord1|AdditionalCanvasShaderChannels.TexCoord2;

        // Exact F1M24 Split Backdrop: Full-bleed 1:1 Silver Architectural Grid Left -> Pure Black Right
        var splitBg=Rect(screen,"Menu Split Backdrop",-500,-120,W+1000,H+240).gameObject.AddComponent<Image>();
        splitBg.sprite=f1MenuSplitSprite;splitBg.color=Color.white;splitBg.raycastTarget=false;

        var selected=roster.sourceTeam(team);
        bool savedWeekend=CheckpointFile.Exists(team);
        bool hasCareer=(SaveFile.HasCareer(selected)||savedWeekend)&&!saveLocked;
        var studioPhoto=Resources.Load<Texture2D>("Gridforge/title-garage-069");
        var teamPhoto=Resources.Load<Texture2D>("Gridforge/title-team-069");
        var racePhoto=Resources.Load<Texture2D>("Gridforge/title-race-069");

        float pad=Mathf.Min(sideExtra,190f);
        float x0=24f-pad;
        float rightEdge=W+pad-24f;
        float createW=464f+pad*.42f;
        float wideX=x0+createW+18f;
        float wideW=674f+pad*.72f;
        float newsW=406f+pad*.32f;
        float newsX=rightEdge-newsW;

        // ── CENTER-LEFT HERO BRAND LOCKUP (Exact Batch 1 image.png: Red Emblem Top + White MANAGER + Red 26) ──
        var logoRt=Rect(screen,"MenuLogoLockup",x0+(createW+18f+wideW)*.5f-290f,36,580,176);
        ChildIcon(logoRt,580,176,"brand",186,0,208,86,F1Red);
        ChildText(logoRt,580,176,"MANAGER",10,92,386,78,64,White,TextAnchor.MiddleRight,true);
        ChildText(logoRt,580,176,"26",408,92,150,78,64,F1Red,TextAnchor.MiddleLeft,true);

        // ── 1. LEFT VERTICAL HERO TILE: CREATE A TEAM ──
        F1DarkCard(x0,248,createW,518,false,new Color(.08f,.12f,.18f,1f),()=>{
            creatorReturn=MainMenu;Creator();
        });
        var ctArtRt=Rect(screen,"CreateTeamArt",x0+4,252,createW-8,510);
        menuTeamTile=ctArtRt.gameObject.AddComponent<RawImage>();menuTeamTile.raycastTarget=false;
        if(teamPhoto){menuTeamTile.texture=teamPhoto;CoverCrop(menuTeamTile,createW-8,510f);}
        var ctGrad=Rect(screen,"CreateTeamGrad",x0+4,590,createW-8,172).gameObject.AddComponent<Image>();
        ctGrad.sprite=f1GradTopSprite;ctGrad.color=new Color(.04f,.06f,.10f,.95f);ctGrad.raycastTarget=false;
        var newTag=Block(screen,x0+createW-88,264,74,34,F1RibbonCyan);SkinRound(newTag.GetComponent<Image>());newTag.GetComponent<Image>().raycastTarget=false;
        MenuText(screen,custom==null?"NEW":"EDIT",x0+createW-88,264,74,34,17,F1ActiveInk,TextAnchor.MiddleCenter,true);
        MenuIcon(screen,"wrench",x0+22,704,36,36,White);
        MenuText(screen,custom==null?"CREATE A TEAM":"EDIT TEAM · "+custom.code,x0+68,698,createW-82,48,29,White,TextAnchor.MiddleLeft,true);

        // ── 2. TOP-RIGHT WIDE HERO TILE (WHITE FOCUS BORDER): CONTINUE / NEW CAREER ──
        F1DarkCard(wideX,248,wideW,250,true,new Color(.12f,.14f,.19f,1f),()=>{
            if(hasCareer){if(savedWeekend)ResumeCheckpoint();else HQ();}
            else CareerPicker(true,false);
        });
        var ncArtRt=Rect(screen,"CareerArt",wideX+4,252,wideW-8,242);
        var ncImg=ncArtRt.gameObject.AddComponent<RawImage>();ncImg.raycastTarget=false;
        if(studioPhoto){ncImg.texture=studioPhoto;CoverCrop(ncImg,wideW-8,242f);}
        var ncGrad=Rect(screen,"CareerGrad",wideX+4,372,wideW-8,122).gameObject.AddComponent<Image>();
        ncGrad.sprite=f1GradTopSprite;ncGrad.color=new Color(.04f,.05f,.09f,.94f);ncGrad.raycastTarget=false;
        MenuIcon(screen,hasCareer?"play":"plus",wideX+24,432,34,34,White);
        MenuText(screen,hasCareer?(savedWeekend?"RESUME WEEKEND":"CONTINUE CAREER"):"NEW CAREER",wideX+68,424,wideW-120,44,29,White,TextAnchor.MiddleLeft,true);
        if(hasCareer){
            MenuText(screen,selected.name.ToUpperInvariant()+"  ·  P"+career.constructorRank(team)+"  ·  R"+(career.round+1),wideX+68,464,wideW-100,26,18,F1RibbonCyan,TextAnchor.MiddleLeft,true);
        }
        var newCBtn=Block(screen,wideX+wideW-248,264,116,42,new Color(.10f,.12f,.18f,.94f));SkinRound(newCBtn.GetComponent<Image>());
        newCBtn.gameObject.AddComponent<Button>().onClick.AddListener(()=>CareerPicker(true,false));
        ChildText(newCBtn,116,42,"+ NEW",0,0,116,42,17,White,TextAnchor.MiddleCenter,true);
        var loadCBtn=Block(screen,wideX+wideW-122,264,110,42,new Color(.10f,.12f,.18f,.94f));SkinRound(loadCBtn.GetComponent<Image>());
        loadCBtn.gameObject.AddComponent<Button>().onClick.AddListener(()=>CareerPicker(false,false));
        ChildText(loadCBtn,110,42,"LOAD",0,0,110,42,17,F1RibbonCyan,TextAnchor.MiddleCenter,true);

        // ── 3. BOTTOM-RIGHT WIDE HERO TILE (MAGENTA BORDER): RACE REPLAY / QUICK RACE (2-step: Team -> Circuit!) ──
        var rrOuter=Rect(screen,"RaceReplayBorder",wideX,516,wideW,250);
        var rrIm=rrOuter.gameObject.AddComponent<Image>();SkinRound(rrIm);rrIm.color=new Color(.66f,.24f,.60f,.96f);
        rrOuter.gameObject.AddComponent<Button>().onClick.AddListener(()=>{chooseTeamIndex=team;venueReturn=MainMenu;CareerPicker(false,true);});
        var rrArtRt=Rect(screen,"RaceReplayArt",wideX+4,520,wideW-8,242);
        menuRaceTile=rrArtRt.gameObject.AddComponent<RawImage>();menuRaceTile.raycastTarget=false;
        if(racePhoto){menuRaceTile.texture=racePhoto;CoverCrop(menuRaceTile,wideW-8,242f);}
        var rrTint=Rect(screen,"RaceReplayTint",wideX+4,520,wideW-8,242).gameObject.AddComponent<Image>();
        rrTint.color=new Color(.24f,.06f,.24f,.26f);rrTint.raycastTarget=false;
        var rrGrad=Rect(screen,"RaceReplayGrad",wideX+4,642,wideW-8,120).gameObject.AddComponent<Image>();
        rrGrad.sprite=f1GradTopSprite;rrGrad.color=new Color(.06f,.03f,.09f,.94f);rrGrad.raycastTarget=false;
        MenuIcon(screen,"flag",wideX+24,704,34,34,F1Magenta);
        MenuText(screen,"RACE REPLAY",wideX+68,698,320,46,29,White,TextAnchor.MiddleLeft,true);
        MenuText(screen,"QUICK RACE  ·  CHOOSE TEAM & CIRCUIT",wideX+wideW-360,704,342,36,17,new Color(.90f,.78f,.95f,1f),TextAnchor.MiddleRight,true);

        // ── 4. TOP-RIGHT RED-BORDERED NEWS / STATUS WIDGET (Pinned near actual right screen edge!) ──
        var newsOuter=Rect(screen,"NewsWidgetBorder",newsX,24,newsW,212);
        var newsIm=newsOuter.gameObject.AddComponent<Image>();SkinRound(newsIm);newsIm.color=F1Red;
        var newsIn=Rect(screen,"NewsWidgetInner",newsX+3,27,newsW-6,206);
        var newsInIm=newsIn.gameObject.AddComponent<Image>();SkinRound(newsInIm);newsInIm.color=new Color(.08f,.09f,.13f,.98f);
        int slide=Mathf.Abs(menuNewsSlide)%3;
        newsOuter.gameObject.AddComponent<Button>().onClick.AddListener(()=>{
            if(slide==0){onlineReturn=MainMenu;OpenOnlineLeague();}
            else if(slide==1){profileReturn=MainMenu;OpenProfile();}
            else{settingsReturn=MainMenu;UpdateSettings();}
        });
        MenuIcon(screen,slide==0?"trophy":slide==1?"user":"info",newsX+newsW*.5f-42f,44,84,84,slide==0?F1RibbonCyan:slide==1?TeamTint(ManagerHelmetHex()):White);
        string slideTitle=slide==0?"Online 12-Team League":slide==1?ManagerName()+" · "+ManagerRankTitle():"Update Installed · v"+Application.version;
        string slideSub=slide==0?"2 Human + 10 AI · Anti-Cheat Verified":slide==1?ManagerNat()+" · ELO "+ManagerRating():"Tap to check live APK updates";
        MenuText(screen,slideTitle,newsX+18,148,newsW-36,34,21,White,TextAnchor.MiddleLeft,true);
        MenuText(screen,slideSub,newsX+18,184,newsW-36,30,17,F1Sub,TextAnchor.MiddleLeft,false);

        // News Widget Pager (< • • • >)
        float pgX=newsX+newsW*.5f-127f;
        var pagerBg=Block(screen,pgX,242,254,38,new Color(.11f,.12f,.17f,.96f));SkinPill(pagerBg.GetComponent<Image>());pagerBg.GetComponent<Image>().raycastTarget=false;
        var prevBtn=Block(screen,pgX+8,244,48,34,new Color(0,0,0,0));prevBtn.gameObject.AddComponent<Button>().onClick.AddListener(()=>{menuNewsSlide=(menuNewsSlide+2)%3;MainMenu();});
        ChildText(prevBtn,48,34,"‹",0,0,48,34,26,White,TextAnchor.MiddleCenter,true);
        var nextBtn=Block(screen,pgX+198,244,48,34,new Color(0,0,0,0));nextBtn.gameObject.AddComponent<Button>().onClick.AddListener(()=>{menuNewsSlide=(menuNewsSlide+1)%3;MainMenu();});
        ChildText(nextBtn,48,34,"›",0,0,48,34,26,White,TextAnchor.MiddleCenter,true);
        for(int d=0;d<3;d++){
            var dt=Rect(screen,"SlideDot"+d,pgX+98+d*26f,255,12,12).gameObject.AddComponent<Image>();
            dt.sprite=f1DotSprite;dt.color=d==slide?White:F1CardBorder;dt.raycastTarget=false;
        }

        // ── 4B. MULTI-SERIES MOTORSPORT CARDS (WEC ENDURANCE + F2/F3 ACADEMY) ──
        F1DarkCard(newsX,298,newsW,224,false,new Color(.12f,.10f,.07f,.96f),()=>{seriesReturn=MainMenu;OpenWecHub();});
        MenuLine(newsX+4,302,newsW-8,5,F1Amber);
        MenuIcon(screen,"trophy",newsX+20,322,36,36,F1Amber);
        MenuText(screen,"ENDURANCE SERIES",newsX+66,320,newsW-84,24,14,F1Amber,TextAnchor.MiddleLeft,true);
        MenuText(screen,"WEC ENDURANCE",newsX+20,368,newsW-40,42,27,White,TextAnchor.MiddleLeft,true);
        MenuText(screen,"Hypercar & LMGT3 · 3-Driver Crews · 6H–10H Endurance Rounds",newsX+20,414,newsW-40,56,16,F1Sub,TextAnchor.UpperLeft,false);
        MenuText(screen,"ENTER WEC PADDOCK  ›",newsX+20,478,newsW-40,30,17,F1Amber,TextAnchor.MiddleLeft,true);

        F1DarkCard(newsX,540,newsW,226,false,new Color(.07f,.11f,.16f,.96f),()=>{seriesReturn=MainMenu;OpenAcademyHub();});
        MenuLine(newsX+4,544,newsW-8,5,F1RibbonCyan);
        MenuIcon(screen,"user",newsX+20,564,36,36,F1RibbonCyan);
        MenuText(screen,"FEEDER SERIES · DRIVER DIDIKAN",newsX+66,562,newsW-84,24,14,F1RibbonCyan,TextAnchor.MiddleLeft,true);
        MenuText(screen,"F2 / F3 ACADEMY",newsX+20,610,newsW-40,42,27,White,TextAnchor.MiddleLeft,true);
        MenuText(screen,"Scout F2 & F3 Talents · Train Juniors · Promote to F1 Seats",newsX+20,656,newsW-40,56,16,F1Sub,TextAnchor.UpperLeft,false);
        MenuText(screen,"OPEN JUNIOR ACADEMY  ›",newsX+20,722,newsW-40,30,17,F1RibbonCyan,TextAnchor.MiddleLeft,true);

        // ── 5. BOTTOM CHUNKY UTILITY ROW (Edge-aligned to phone width!) ──
        F1DarkCard(x0,792,190,72,false,F1CardDark,()=>Application.Quit());
        MenuText(screen,"←  Quit",x0,792,190,72,22,White,TextAnchor.MiddleCenter,true);

        F1DarkCard(x0+204,792,90,72,false,F1CardDark,()=>{settingsReturn=MainMenu;Settings();});
        MenuIcon(screen,"gear",x0+233,812,32,32,White);

        F1DarkCard(x0+308,792,222,72,false,new Color(.08f,.16f,.20f,.96f),()=>{onlineReturn=MainMenu;OpenOnlineLeague();});
        MenuIcon(screen,"trophy",x0+326,812,30,30,F1RibbonCyan);
        MenuText(screen,"Online League",x0+366,792,156,72,21,F1RibbonCyan,TextAnchor.MiddleLeft,true);

        Color hCol=TeamTint(ManagerHelmetHex());
        F1DarkCard(x0+544,792,232,72,false,F1CardDark,()=>{profileReturn=MainMenu;OpenProfile();});
        MenuIcon(screen,"user",x0+562,812,30,30,hCol);
        MenuText(screen,ManagerName(),x0+602,792,164,72,21,White,TextAnchor.MiddleLeft,true);

        F1DarkCard(x0+790,792,90,72,false,F1CardDark,()=>{settingsReturn=MainMenu;UpdateSettings();});
        MenuIcon(screen,"info",x0+819,812,32,32,F1RibbonCyan);

        F1DarkCard(x0+894,792,90,72,false,F1CardDark,TitleCredits);
        MenuIcon(screen,"shield",x0+923,812,32,32,White);

        // Bottom-right subtle build stamp (pinned to actual right phone edge!)
        menuLoadText=MenuText(screen,"",x0+998,804,160,44,16,F1Sub,TextAnchor.MiddleLeft,false);
        menuUpdateStatus=MenuText(screen,"",rightEdge-420,804,210,44,18,F1RibbonCyan,TextAnchor.MiddleRight,true);
        MenuText(screen,"Build "+Application.version,rightEdge-200,804,200,44,19,F1Sub,TextAnchor.MiddleRight,false);
    }

    // ════════════════════════════════════════════════════════════════════════════════
    //  1:1 F1 MANAGER 24 CHOOSE TEAM (Career & Quick Race Step 1: Select Team!)
    // ════════════════════════════════════════════════════════════════════════════════
    void CareerPicker(bool startNew,bool forQuickRace=false){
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

        // Exact Batch 1 image_2.png: Live 3D Animated Team Car + Standing 3D Drivers + Soft Frosted Light Top Header Band
        MountLiveStudio(
            StudioMode.ChooseTeam,selTeam.id,tc,new Color(.10f,.12f,.16f,1f),Color.Lerp(tc,White,.28f),
            selTeam.drivers[0].number,selTeam.drivers[1].number,false,0,chooseTeamSubTab,
            true,false,false);

        if(forQuickRace){
            // Quick Race Step 1: Select Team -> Step 2: Select Circuit (NEVER jumps to HQ!)
            F1LightHeader("RACE REPLAY","STEP 1 OF 2  ·  SELECT TEAM",venueReturn??(Action)MainMenu,false);
            F1ActionRibbon("Select Circuit","Step 2 · Choose Track as "+selTeam.name,()=>{
                ChooseTeam(selId);
                venueReturn=()=>{venueReturn=MainMenu;CareerPicker(false,true);};
                Venues();
            },true,false);
        }else{
            // Top-Left: [←] // CHOOSE TEAM
            F1LightHeader("CHOOSE TEAM",startNew?"NEW CAREER":"LOAD / SWITCH TEAM",MainMenu,false);
            // Top-Right Signature Teal Ribbon: » Continue / Start Career
            F1ActionRibbon("Continue",hasSave&&!startNew?"Open Team Headquarters":"Start Career as "+selTeam.name,()=>{
                ChooseTeam(selId);
                if(startNew&&!saveLocked&&!SaveFile.HasCareer(roster.sourceTeam(selId)))Save();
                HQ();
            },false,false);
        }

        // 4 Crisp Icon Sub-Tabs above the Left Card (Overview | Car | Drivers | Info)
        string[] tabIcons={"bars","car","people","info"};
        for(int i=0;i<4;i++){
            int tIdx=i;bool act=chooseTeamSubTab==i;
            var tb=Block(screen,24+i*68,98,60,48,act?F1ActiveWhite:F1CardDark);SkinRound(tb.GetComponent<Image>());
            tb.gameObject.AddComponent<Button>().onClick.AddListener(()=>{chooseTeamSubTab=tIdx;CareerPicker(startNew,forQuickRace);});
            ChildIcon(tb,60,48,tabIcons[i],16,10,28,28,act?F1ActiveInk:White);
        }

        // Left Dark Floating Team Dossier Card (x=24..544, y=154..702)
        F1DarkCard(24,154,520,548,false,F1CardDark);
        // Top Team Crest Showcase Block
        var crestArea=Block(screen,28,158,512,188,new Color(.085f,.098f,.142f,.98f));crestArea.GetComponent<Image>().raycastTarget=false;
        MenuLine(28,158,512,4,tc);
        var markRt=Rect(screen,"ChooseMark",230,180,108,82);
        var mk=markRt.gameObject.AddComponent<TimingTeamMark>();mk.SetIdentity(selId,tc);mk.raycastTarget=false;
        MenuText(screen,selTeam.name.ToUpperInvariant(),40,274,488,54,34,White,TextAnchor.MiddleCenter,true);

        int stars=Mathf.Clamp(5-(selId/3),1,5);
        string starStr=new string('★',stars)+new string('☆',5-stars);
        string seasonObj=stars>=5?"1st":stars==4?"3rd or Above":stars==3?"5th or Above":stars==2?"7th or Above":"9th or Above";
        string longObj=stars>=4?"Constructors' Champion":stars==3?"Podium Contender":"Points Contender";
        string budgetTier=stars>=4?"High":stars==3?"Medium":"Modest";

        if(chooseTeamSubTab==0){
            MenuText(screen,"Team Name",46,362,210,36,20,F1Sub);
            MenuLine(332,370,4,22,tc);
            MenuText(screen,selTeam.name,346,362,178,36,20,White,TextAnchor.MiddleRight,true);
            MenuLine(46,404,476,1,F1Divider);

            MenuText(screen,"Team Rating",46,412,210,36,20,F1Sub);
            MenuText(screen,starStr,264,412,258,36,23,White,TextAnchor.MiddleRight,true);

            MenuText(screen,"TARGETS",46,466,476,28,17,F1Sub,TextAnchor.MiddleLeft,true);
            MenuLine(46,496,476,1,F1Divider);
            MenuText(screen,"Season Objective",46,506,230,34,19,F1Sub);
            MenuText(screen,seasonObj,274,506,248,34,19,White,TextAnchor.MiddleRight,true);
            MenuText(screen,"Long-Term Objective",46,546,240,34,19,F1Sub);
            MenuText(screen,longObj,254,546,268,34,19,White,TextAnchor.MiddleRight,true);

            MenuText(screen,"BOARD BUDGET",46,598,476,28,17,F1Sub,TextAnchor.MiddleLeft,true);
            MenuLine(46,628,476,1,F1Divider);
            MenuText(screen,"Starting Balance",46,638,230,36,19,F1Sub);
            MenuText(screen,budgetTier+(hasSave&&!forQuickRace?"  ·  SAVED":""),254,638,268,36,19,hasSave&&!forQuickRace?F1RibbonCyan:White,TextAnchor.MiddleRight,true);
        }else if(chooseTeamSubTab==1){
            MenuText(screen,"CAR PERFORMANCE OVERVIEW",46,362,476,32,18,F1RibbonCyan,TextAnchor.MiddleLeft,true);
            string[] attrs={"Aero Efficiency","Power Unit","Cornering","Tyre Preservation","Chassis Weight"};
            for(int a=0;a<attrs.Length;a++){
                float ay=406+a*56;
                int val=Mathf.Clamp(92-selId*3+((a*7+selId*5)%11)-5,55,96);
                MenuText(screen,attrs[a],46,ay,260,30,19,White);
                MenuText(screen,val+" / 100",366,ay,156,30,19,F1RibbonCyan,TextAnchor.MiddleRight,true);
                HqBar(46,ay+34,476,10,val/100f,tc);
            }
        }else if(chooseTeamSubTab==2){
            MenuText(screen,"2026 DRIVER LINEUP",46,362,476,32,18,F1RibbonCyan,TextAnchor.MiddleLeft,true);
            for(int d=0;d<2;d++){
                var drv=selTeam.drivers[d];
                float dy=408+d*132;
                var dBox=Block(screen,46,dy,476,116,F1CardRow);SkinRound(dBox.GetComponent<Image>());dBox.GetComponent<Image>().raycastTarget=false;
                MenuLine(46,dy+10,6,96,tc);
                DrawDriverPortrait(screen,60,dy+10,96,96,selTeam.id+"_"+drv.number,tc,new Color(.10f,.12f,.16f,1f),Color.Lerp(tc,White,.28f),drv.number+(d==1?7:0),d==1);
                MenuText(screen,"CAR "+(d+1)+"  ·  #"+drv.number,168,dy+18,330,26,16,tc,TextAnchor.MiddleLeft,true);
                MenuText(screen,drv.name.ToUpperInvariant(),168,dy+48,338,44,24,White,TextAnchor.MiddleLeft,true);
            }
        }else{
            MenuText(screen,"CONSTRUCTOR BRIEFING",46,362,476,32,18,F1RibbonCyan,TextAnchor.MiddleLeft,true);
            MenuText(screen,"Lead "+selTeam.name+" through the 24-round 2026 Championship with "+selTeam.drivers[0].name+" and "+selTeam.drivers[1].name+". Manage car design, wind tunnel & CFD hours, facilities, sponsors, and live pit-wall race strategy.",46,408,476,260,20,White,TextAnchor.UpperLeft,false);
        }

        // Bottom-Right Paddock Commentary Card (1:1 F1 Manager 24 Choose Team — live 3D car & drivers frame cleanly above!)
        F1DarkCard(584,548,992,154,false,new Color(.10f,.11f,.16f,.90f));
        MenuText(screen,forQuickRace?"RACE REPLAY · STEP 1":"PADDOCK COMMENTARY",610,562,940,28,17,forQuickRace?F1Magenta:F1Sub,TextAnchor.MiddleLeft,true);
        MenuLine(610,594,940,1,F1Divider);
        MenuText(screen,forQuickRace
            ? "Select your constructor below to inspect the live 3D car & driver lineup, then tap 'Select Circuit' at top-right to pick any of the 24 Grand Prix tracks."
            : "\""+selTeam.name+" line up with "+selTeam.drivers[0].name+" and "+selTeam.drivers[1].name+" targeting "+seasonObj+" in the 2026 Constructors' Championship. Can your pit wall guide them to silverware this season?\"",
            610,604,940,88,20,White,TextAnchor.UpperLeft,false);

        // Bottom Horizontal Team Logo Strip (11-12 crisp 1:1 tiles — Exact Batch 1 image_2.png!)
        int n=allTeams.Count;
        float gap=8f,totalW=W-48f,tileW=(totalW-gap*(n-1))/Mathf.Max(1,n);
        for(int i=0;i<n;i++){
            int idx=i;var t=allTeams[i].t;int tid=allTeams[i].i;Color col=TeamTint(t.color);bool act=i==chooseTeamIndex;
            float tx=24+i*(tileW+gap);
            F1DarkCard(tx,720,tileW,144,act,act?new Color(col.r*.22f,col.g*.22f,col.b*.22f,.98f):F1CardDark,()=>{chooseTeamIndex=idx;CareerPicker(startNew,forQuickRace);});
            MenuLine(tx+4,724,tileW-8,5,col);
            var tmRt=Rect(screen,"StripMark"+i,tx+tileW*.20f,748,tileW*.60f,56);
            var tmk=tmRt.gameObject.AddComponent<TimingTeamMark>();tmk.SetIdentity(tid,col);tmk.raycastTarget=false;
            MenuText(screen,t.code,tx+4,814,tileW-8,38,19,White,TextAnchor.MiddleCenter,true);
            if(act){
                var chk=Block(screen,tx+tileW-30,726,26,26,F1ActiveWhite);SkinRound(chk.GetComponent<Image>());chk.GetComponent<Image>().raycastTarget=false;
                ChildText(chk,26,26,"✓",0,0,26,26,17,F1ActiveInk,TextAnchor.MiddleCenter,true);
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
        F1LightHeader("SETTINGS",null,settingsReturn??(Action)MainMenu,false);

        string[] tabs={"GAMEPLAY","AUDIO","DISPLAY","GRAPHICS","ACCESSIBILITY"};
        settingsTab=Mathf.Clamp(settingsTab,0,tabs.Length-1);
        F1SubTabBar(tabs,settingsTab,26,96,idx=>{settingsTab=idx;RenderF1Settings();});

        // Main Left Dark Settings Card (x=26..836, y=156..862 — Exact Batch 2 image_4.png!)
        F1DarkCard(26,156,810,706,true,F1CardDark);
        MenuText(screen,"//",50,174,34,38,26,F1Red,TextAnchor.MiddleLeft,true);
        MenuText(screen,tabs[settingsTab]+" SETTINGS",86,174,600,38,25,White,TextAnchor.MiddleLeft,true);
        MenuLine(50,220,762,1,F1Divider);

        void SettingRow(float ry,string name,string valText,float frac,bool highlight,Action onClick){
            var rBg=Block(screen,48,ry,766,60,highlight?F1CardRow:new Color(.135f,.148f,.208f,.92f));
            SkinRound(rBg.GetComponent<Image>());
            if(highlight){
                var ol=Block(screen,46,ry-2,770,64,F1ActiveWhite);SkinRound(ol.GetComponent<Image>());ol.GetComponent<Image>().raycastTarget=false;
                rBg.SetAsLastSibling();
            }
            rBg.gameObject.AddComponent<Button>().onClick.AddListener(()=>onClick());
            ChildText(rBg,766,60,name,18,0,350,60,20,White,TextAnchor.MiddleLeft,false);
            ChildText(rBg,766,60,valText,372,0,180,60,20,highlight?White:F1RibbonCyan,TextAnchor.MiddleRight,true);
            if(frac>=0f){
                ChildBox(rBg,766,60,572,26,172,8,new Color(.26f,.29f,.38f,1f),true,false);
                ChildBox(rBg,766,60,572,26,Mathf.Max(8f,172f*Mathf.Clamp01(frac)),8,White,true,false);
                ChildBox(rBg,766,60,572+164f*Mathf.Clamp01(frac),17,8,26,F1ActiveWhite,false,false);
            }
        }

        if(settingsTab==0){ // GAMEPLAY
            MenuText(screen,"RACE & SIMULATION",50,234,500,28,16,F1Sub,TextAnchor.MiddleLeft,true);
            SettingRow(268,"Race Distance Preset",lapMode==0?"12 LAPS":lapMode==1?"HALF GP":"FULL GP",lapMode/2f,true,()=>{lapMode=(lapMode+1)%3;RenderF1Settings();});
            SettingRow(338,"Dynamic Weather",rain?"ENABLED":"DRY ONLY",rain?1f:0f,false,()=>{rain=!rain;RenderF1Settings();});
            SettingRow(408,"Auto-Save Checkpoints","ENABLED",1f,false,()=>{});
            SettingRow(478,"Race Realism & Rules","OPEN PANEL ›",-1f,false,RealismSettings);
            SettingRow(548,"Online 12-Team League","OPEN LOBBY ›",-1f,false,()=>{onlineReturn=RenderF1Settings;OpenOnlineLeague();});
            SettingRow(618,"Manager Profile","EDIT ›",-1f,false,()=>{profileReturn=RenderF1Settings;OpenProfile();});
        }else if(settingsTab==1){ // AUDIO (Exact Batch 2 image_4.png!)
            MenuText(screen,"GENERAL SETTINGS",50,234,500,28,16,F1Sub,TextAnchor.MiddleLeft,true);
            int eng=PlayerPrefs.GetInt("engineAudio",1);
            int voice=PlayerPrefs.GetInt("commentaryVoice",0);
            int master=PlayerPrefs.GetInt("volMaster",80);
            int radio=PlayerPrefs.GetInt("volRadio",100);
            SettingRow(268,"Master Volume",master.ToString(),master/100f,true,()=>{int nv=(master+20)%120;PlayerPrefs.SetInt("volMaster",nv);PlayerPrefs.Save();RenderF1Settings();});
            SettingRow(338,"Car Engine Volume",eng==1?"100":"0",eng,false,()=>{PlayerPrefs.SetInt("engineAudio",1-eng);PlayerPrefs.Save();RenderF1Settings();});
            SettingRow(408,"Race Commentary Voice",voice==1?"ON":"OFF",voice,false,()=>{PlayerPrefs.SetInt("commentaryVoice",1-voice);PlayerPrefs.Save();RenderF1Settings();});
            SettingRow(478,"Team Radio Volume",radio.ToString(),radio/100f,false,()=>{int nv=(radio+25)%125;PlayerPrefs.SetInt("volRadio",nv);PlayerPrefs.Save();RenderF1Settings();});
            SettingRow(548,"Sound Pack Configuration","CONFIGURE ›",-1f,false,SoundPackSettings);
        }else if(settingsTab==2){ // DISPLAY
            MenuText(screen,"DISPLAY & FRAME RATE",50,234,500,28,16,F1Sub,TextAnchor.MiddleLeft,true);
            bool fps60=Application.targetFrameRate>=60;
            SettingRow(268,"Target Frame Rate",fps60?"60 FPS":"30 FPS",fps60?1f:.5f,true,()=>{int nf=fps60?30:60;Application.targetFrameRate=nf;PlayerPrefs.SetInt("fps",nf);PlayerPrefs.Save();RenderF1Settings();});
            SettingRow(338,"Menu Aspect Mode","TRUE 1:1 UNSTRETCHED",1f,false,()=>{});
            SettingRow(408,"Performance Profiler",profilerVisible?"VISIBLE":"HIDDEN",profilerVisible?1f:0f,false,()=>{profilerVisible=!profilerVisible;PlayerPrefs.SetInt("showProfiler",profilerVisible?1:0);PlayerPrefs.Save();RenderF1Settings();});
        }else if(settingsTab==3){ // GRAPHICS
            MenuText(screen,"3D RENDERING QUALITY",50,234,500,28,16,F1Sub,TextAnchor.MiddleLeft,true);
            string[] qNames={"LOW (FAST)","MEDIUM","HIGH"};
            SettingRow(268,"Graphics Preset",qNames[quality],quality/2f,true,()=>{Quality((quality+1)%3);PlayerPrefs.Save();RenderF1Settings();});
            SettingRow(338,"Anti-Aliasing",quality==2?"4× MSAA":quality==1?"2× MSAA":"OFF (FAST)",quality/2f,false,()=>{Quality((quality+1)%3);PlayerPrefs.Save();RenderF1Settings();});
            SettingRow(408,"Track Shadows",quality==0?"OFF (MAX FPS)":quality==1?"HARD":"SOFT ALL",quality/2f,false,()=>{Quality((quality+1)%3);PlayerPrefs.Save();RenderF1Settings();});
        }else{ // ACCESSIBILITY & UPDATES
            MenuText(screen,"UPDATES & NOTIFICATIONS",50,234,500,28,16,F1Sub,TextAnchor.MiddleLeft,true);
            SettingRow(268,"Live APK Update Channel",ChannelConnected()?"CONNECTED":"READY ›",-1f,true,UpdateSettings);
            SettingRow(338,"Installed Version","v"+Application.version,-1f,false,UpdateSettings);
            SettingRow(408,"UI High-Contrast Readability","ACTIVE",1f,false,()=>{});
            SettingRow(478,"Credits & Licenses","VIEW ›",-1f,false,TitleCredits);
        }

        // Bottom Restore Defaults button (Exact Batch 2 image_4.png!)
        var rst=Block(screen,48,784,766,56,F1CardRow);SkinRound(rst.GetComponent<Image>());
        rst.gameObject.AddComponent<Button>().onClick.AddListener(()=>{
            Quality(1);Application.targetFrameRate=60;PlayerPrefs.SetInt("fps",60);PlayerPrefs.SetInt("engineAudio",1);PlayerPrefs.SetInt("volMaster",80);PlayerPrefs.Save();RenderF1Settings();
        });
        ChildText(rst,766,56,"↺   Restore Defaults",0,0,766,56,20,White,TextAnchor.MiddleCenter,true);

        // Right-Side System Summary Card (Online / Updates / Version)
        F1DarkCard(860,156,714,358,false,F1CardDark);
        MenuText(screen,"//  SYSTEM & LIVE UPDATES",884,174,660,36,23,White,TextAnchor.MiddleLeft,true);
        MenuLine(884,218,666,1,F1Divider);
        MenuText(screen,"Gridforge: Pitwall  v"+Application.version+"\n"+(ChannelConnected()?"Update channel connected · Auto background download ready":"Tap below to check latest APK build"),884,234,666,78,19,F1Sub,TextAnchor.UpperLeft,false);
        var updBtn=Block(screen,884,330,666,62,F1ActiveWhite);SkinRound(updBtn.GetComponent<Image>());
        updBtn.gameObject.AddComponent<Button>().onClick.AddListener(UpdateSettings);
        ChildText(updBtn,666,62,"CHECK FOR UPDATES & NOTIFICATIONS  ›",0,0,666,62,20,F1ActiveInk,TextAnchor.MiddleCenter,true);
        var onlBtn=Block(screen,884,410,324,66,F1RibbonTeal);SkinRound(onlBtn.GetComponent<Image>());
        onlBtn.gameObject.AddComponent<Button>().onClick.AddListener(()=>{onlineReturn=RenderF1Settings;OpenOnlineLeague();});
        ChildText(onlBtn,324,66,"ONLINE LEAGUE  ›",0,0,324,66,19,F1RibbonCyan,TextAnchor.MiddleCenter,true);
        var profBtn=Block(screen,1226,410,324,66,F1CardRow);SkinRound(profBtn.GetComponent<Image>());
        profBtn.gameObject.AddComponent<Button>().onClick.AddListener(()=>{profileReturn=RenderF1Settings;OpenProfile();});
        ChildText(profBtn,324,66,"MANAGER PROFILE  ›",0,0,324,66,19,White,TextAnchor.MiddleCenter,true);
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
