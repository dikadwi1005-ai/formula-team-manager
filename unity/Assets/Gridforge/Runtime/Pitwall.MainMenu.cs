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
        if(chamfer)SkinChamfer(panel);else Skin(panel);
        panel.color=new Color(.067f,.088f,.138f,.90f);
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
    Button GlassAction(string caption,string subtitle,string symbol,float x,float y,float w,float h,Action action){
        var p=GlassPanel(caption,x,y,w,h,action,true);
        MenuLine(x+2,y+2,w-14,3,new Color(.28f,.35f,.48f,.85f));
        MenuLine(x+2,y+4,5,h-14,F1Teal);
        MenuIcon(screen,symbol,x+22,y+(h-30)*.5f,30,30,F1Teal);
        MenuLine(x+66,y+18,1,h-36,new Color(.76f,.81f,.86f,.26f));
        MenuText(screen,caption,x+82,y+10,w-122,34,23,White,TextAnchor.MiddleLeft,true,true);
        MenuText(screen,subtitle,x+82,y+44,w-122,26,14,F1Sub,TextAnchor.MiddleLeft,true);
        MenuIcon(screen,"arrow",x+w-34,y+(h-22)*.5f,22,22,F1Sub);
        return p.GetComponent<Button>();
    }
    RawImage GlassTile(string caption,string badge,Color badgeCol,string symbol,float x,float y,float w,float h,Action action){
        GlassPanel(caption,x,y,w,h,action);
        float artH=h-74;
        var r=Rect(screen,caption+" photographic artwork",x+3,y+3,w-6,artH);
        var image=r.gameObject.AddComponent<RawImage>();image.raycastTarget=false;image.enabled=false;
        MenuLine(x+3,y+2,w-6,3,badgeCol);
        // Smooth gradient fade at bottom of photo artwork
        var fade=Rect(screen,caption+" fade",x+3,y+artH-48,w-6,48).gameObject.AddComponent<Image>();
        fade.sprite=f1GradTopSprite;fade.color=new Color(.045f,.060f,.095f,.92f);fade.raycastTarget=false;
        // Badge pill inside bottom-left of photo
        var bPill=Block(screen,x+14,y+artH-30,Mathf.Min(w-28,236),24,new Color(.04f,.055f,.09f,.88f));
        SkinPill(bPill.GetComponent<Image>());bPill.GetComponent<Image>().raycastTarget=false;
        MenuText(screen,badge,x+22,y+artH-30,w-36,24,13,badgeCol,TextAnchor.MiddleLeft,true,true);
        MenuLine(x+3,y+artH,w-6,71,new Color(.050f,.066f,.104f,.95f));
        MenuLine(x+3,y+artH,w-6,1,F1Border);
        MenuIcon(screen,symbol,x+20,y+artH+20,30,30,White);
        MenuLine(x+64,y+artH+16,1,38,new Color(.76f,.81f,.86f,.28f));
        MenuText(screen,caption,x+78,y+artH+3,w-120,64,23,White,TextAnchor.MiddleLeft,true,true);
        MenuIcon(screen,"arrow",x+w-34,y+artH+23,22,22,F1Sub);
        return image;
    }
    void RefreshMenuTiles(){
        if(!menuFilm)return;
        if(menuTeamTile&&menuFilm.CreateTeamTile){menuTeamTile.texture=menuFilm.CreateTeamTile;menuTeamTile.enabled=true;CoverCrop(menuTeamTile,399f,170f);}
        if(menuRaceTile&&menuFilm.QuickRaceTile){menuRaceTile.texture=menuFilm.QuickRaceTile;menuRaceTile.enabled=true;CoverCrop(menuRaceTile,399f,170f);}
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

        // Subtle motorsport carbon gradient & top/bottom accent lines (edge-to-edge past cutouts)
        var topFade=Rect(screen,"Splash top glow",-160,-40,W+320,300).gameObject.AddComponent<Image>();
        topFade.sprite=f1GradTopSprite;topFade.color=new Color(.12f,.02f,.03f,.26f);topFade.raycastTarget=false;
        MenuLine(-160,0,W+320,5,F1Red);
        MenuLine(-160,H-4,W+320,4,F1Teal);

        // Centered True 1:1 Square Logo Emblem Frame (200x200 exact square pixels!)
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

        // Game Title & Subtitle (Crisp upright typography)
        MenuText(screen,"GRIDFORGE: PITWALL",200,418,1200,66,48,White,TextAnchor.MiddleCenter,true);
        MenuLine(640,492,320,4,F1Red);
        MenuText(screen,"FORMULA TEAM MANAGEMENT  ·  2026",200,510,1200,36,20,F1Teal,TextAnchor.MiddleCenter,true);

        // Animated progress bar
        MenuLine(560,594,480,6,new Color(.14f,.18f,.26f,1f));
        var progFill=Block(screen,560,594,480,6,F1Red).GetComponent<Image>();
        progFill.sprite=null;progFill.type=Image.Type.Filled;progFill.fillMethod=Image.FillMethod.Horizontal;progFill.fillOrigin=0;progFill.fillAmount=0;progFill.raycastTarget=false;
        MenuText(screen,"INITIALIZING TELEMETRY & 2026 PADDOCK...",200,614,1200,28,15,F1Sub,TextAnchor.MiddleCenter,true);

        // Bottom Powered by Unity Footer
        MenuLine(640,762,320,1,F1Divider);
        MenuText(screen,"POWERED BY UNITY",200,778,1200,38,20,White,TextAnchor.MiddleCenter,true);
        MenuText(screen,"v"+Application.version+"  ·  TAP ANYWHERE TO CONTINUE",200,820,1200,28,14,F1Sub,TextAnchor.MiddleCenter,false);
        StartCoroutine(BootSplashRoutine(progFill));
    }
    System.Collections.IEnumerator BootSplashRoutine(Image bar){
        float t=0f,dur=2.3f;
        while(t<dur&&bootSplashActive){
            t+=Time.unscaledDeltaTime;
            if(bar)bar.fillAmount=Mathf.Clamp01(t/dur);
            yield return null;
        }
        if(bootSplashActive){bootSplashActive=false;MainMenu();}
    }

    void MainMenu(){bootSplashActive=false;checkpointEnabled=false;onlineScreenOpen=false;RestoreOfflineRosterIfNeeded();
        CloseMainMenu();EndGaragePreview();DestroySessionWorld();themedPage=true;EnsureTheme();
        if(screen){screen.gameObject.SetActive(false);Destroy(screen.gameObject);}
        if(fullBackdrop)fullBackdrop.SetActive(true);
        screen=Rect(safe,"Gridforge Title",0,0,W,H);
        screen.GetComponentInParent<Canvas>().additionalShaderChannels|=AdditionalCanvasShaderChannels.TexCoord1|AdditionalCanvasShaderChannels.TexCoord2;
        var filmRect=Rect(fullRoot,"Full display studio background",0,0,W,H);filmRect.SetSiblingIndex(1);
        menuVideo=filmRect.gameObject.AddComponent<RawImage>();menuVideo.color=Color.white;menuVideo.raycastTarget=false;
        var photo=Resources.Load<Texture2D>("Gridforge/title-garage-069");if(photo){menuVideo.texture=photo;CoverCropAspect(menuVideo,Screen.width/Mathf.Max(1f,Screen.height));}
        var selected=roster.sourceTeam(team);
        var teamCol=TeamTint(selected.color);
        try{
            menuFilm=new GameObject("Gridforge title cinema").AddComponent<MenuCinematic>();
            menuFilm.Begin(quality,teamCol,Screen.width/Mathf.Max(1f,Screen.height),message=>{if(menuLoadText)menuLoadText.text=message;RefreshMenuTiles();},selected.id);
            menuVideo.texture=menuFilm.SceneTexture;menuVideo.uvRect=new UnityEngine.Rect(0f,0f,1f,1f);
            var source=Resources.Load<Material>("Gridforge/MenuGlass");
            if(source){menuGlass=new Material(source);menuGlass.SetTexture("_SceneTex",menuFilm.SceneTexture);}
        }catch(Exception e){Debug.LogException(e);if(menuFilm){menuFilm.gameObject.SetActive(false);Destroy(menuFilm.gameObject);menuFilm=null;}menuVideo.texture=photo;CoverCropAspect(menuVideo,Screen.width/Mathf.Max(1f,Screen.height));}

        // Smooth F1 Manager 24 left-only gradient scrim (keeps the F1 studio car on the right crystal clear!)
        var leftGrad=Rect(screen,"Left gradient scrim",-160,-40,1080,H+80).gameObject.AddComponent<Image>();
        leftGrad.sprite=f1GradLeftSprite;leftGrad.color=new Color(.024f,.034f,.058f,.84f);leftGrad.raycastTarget=false;
        var botGrad=Rect(screen,"Bottom gradient scrim",-160,760,W+320,180).gameObject.AddComponent<Image>();
        botGrad.sprite=f1GradTopSprite;botGrad.color=new Color(.022f,.030f,.052f,.90f);botGrad.raycastTarget=false;

        // ── TOP SLEEK F1 MANAGER 24 BROADCAST BAR (y=0..84, full-bleed edge-to-edge) ──
        MenuLine(-160,-40,W+320,124,new Color(.043f,.056f,.090f,.92f));
        MenuLine(-160,84,W+320,1.5f,new Color(.30f,.38f,.52f,.60f));
        MenuLine(0,0,7,84,F1Red);

        // True 1:1 Brand Lockup pinned to far top-left (zero wordmark stretch on ultrawide phones!)
        var brandLock=HudEdgeRect("BrandLockup",0f,1f,20f,-18f,540f,48f);
        ChildIcon(brandLock,540,48,"brand",0,3,66,42,White);
        var brandRect=ChildRect(brandLock,540,48,76,5,292,38,"Original Gridforge wordmark");
        var brandImage=brandRect.gameObject.AddComponent<RawImage>();
        brandImage.texture=Resources.Load<Texture2D>("Gridforge/title-wordmark-069");brandImage.raycastTarget=false;
        ChildBox(brandLock,540,48,382,6,148,36,F1Red,true,false);
        ChildText(brandLock,540,48,"MANAGER 26",382,6,148,36,18,White,TextAnchor.MiddleCenter,true);

        // Top-Right Manager Profile Pill + Updates + Settings (Large 60px mobile touch targets!)
        Color hCol=TeamTint(ManagerHelmetHex());
        GlassPanel("Profile pill",890,12,334,60,()=>{profileReturn=MainMenu;OpenProfile();},true);
        MenuLine(890,12,6,60,hCol);
        MenuIcon(screen,"user",908,26,28,28,hCol);
        MenuText(screen,ManagerName().ToUpperInvariant(),944,14,234,30,19,White,TextAnchor.MiddleLeft,true);
        MenuText(screen,ManagerNat()+"  ·  "+ManagerRankTitle(),944,44,234,22,15,F1Teal,TextAnchor.MiddleLeft,true);
        MenuIcon(screen,"shield",1186,27,24,24,F1Green);

        GlassPanel("Updates pill",1238,12,166,60,()=>{settingsReturn=MainMenu;UpdateSettings();},true);
        MenuLine(1238,12,156,3,F1Teal);
        MenuIcon(screen,"info",1252,27,26,26,F1Teal);
        MenuText(screen,"UPDATES",1286,12,110,60,18,White,TextAnchor.MiddleLeft,true);

        GlassPanel("Settings pill",1416,12,164,60,()=>{settingsReturn=MainMenu;Settings();},true);
        MenuIcon(screen,"gear",1430,27,26,26,White);
        MenuText(screen,"SETTINGS",1464,12,108,60,18,White,TextAnchor.MiddleLeft,true);

        // ── FLOATING TOP-RIGHT NEXT GRAND PRIX CARD (compact, leaves F1 studio car unobstructed!) ──
        var ev=calendar.venues[Mathf.Clamp(career.round,0,calendar.venues.Length-1)];
        GlassPanel("Next event",1140,100,440,124);
        MenuLine(1142,100,436,4,F1Red);
        var eventMap=Rect(screen,"Next event circuit",1154,116,108,92);
        var map=eventMap.gameObject.AddComponent<TitleCircuitGraphic>();map.color=F1Teal;map.raycastTarget=false;
        var venueData=Load<VenueData>("Tracks/"+ev.key);map.Bind(venueData.path);
        MenuLine(1274,116,1,92,F1Divider);
        MenuText(screen,"NEXT GP  ·  R"+(career.seasonComplete()?calendar.venues.Length:career.round+1).ToString("00")+"/"+calendar.venues.Length,1288,108,280,26,16,F1Red,TextAnchor.MiddleLeft,true);
        MenuText(screen,ev.country.ToUpperInvariant(),1288,136,280,44,32,White,TextAnchor.MiddleLeft,true);
        MenuText(screen,ev.name.ToUpperInvariant(),1288,182,280,28,16,F1Sub,TextAnchor.MiddleLeft,true);

        // ── LEFT F1 MANAGER 24 VERTICAL MENU BENTO (x=34..860 — large thumb-friendly cards!) ──
        bool savedWeekend=CheckpointFile.Exists(team);
        bool has=(SaveFile.HasCareer(selected)||savedWeekend)&&!saveLocked;

        // 1. HERO CONTINUE CAREER CARD (826 x 154)
        var resume=GlassPanel("CONTINUE CAREER",34,104,826,154,()=>{if(savedWeekend)ResumeCheckpoint();else HQ();},true).GetComponent<Button>();
        resume.interactable=has;
        MenuLine(36,104,812,4,F1Red);
        MenuLine(34,106,9,142,has?teamCol:F1Border);
        var crestBox=Block(screen,60,132,94,96,has?new Color(teamCol.r*.28f,teamCol.g*.28f,teamCol.b*.28f,.96f):F1CardSub);
        SkinRound(crestBox.GetComponent<Image>());crestBox.GetComponent<Image>().raycastTarget=false;
        MenuLine(60,132,94,4,has?teamCol:F1Border);
        MenuText(screen,has?selected.code:"F1",60,136,94,88,30,White,TextAnchor.MiddleCenter,true);
        MenuLine(170,132,1,96,F1Divider);
        MenuText(screen,savedWeekend?"RESUME RACE WEEKEND":"CONTINUE CAREER",190,122,550,56,42,White,TextAnchor.MiddleLeft,true);
        string heroSub=has
            ?(selected.name.ToUpperInvariant()+"  ·  P"+career.constructorRank(team)+"  ·  $"+career.balance.ToString("0.0")+"M  ·  R"+(career.round+1))
            :"NO SAVED CAREER  ·  START NEW CAREER BELOW";
        MenuText(screen,heroSub,190,184,554,38,20,has?F1Teal:F1Sub,TextAnchor.MiddleLeft,true);
        var ctaBlock=Block(screen,762,104,98,154,has?F1Red:new Color(.14f,.18f,.26f,.72f));
        SkinChamfer(ctaBlock.GetComponent<Image>());ctaBlock.GetComponent<Image>().raycastTarget=false;
        MenuIcon(screen,"play",795,164,34,34,White);

        // 2. NEW CAREER / LOAD CAREER (405 x 94 each!)
        GlassAction("NEW CAREER","START 2026 CHAMPIONSHIP","plus",34,272,405,94,()=>CareerPicker(true));
        GlassAction("LOAD CAREER","OPEN SAVED TEAM HQ","folder",455,272,405,94,()=>CareerPicker(false));

        // 3. CREATE A TEAM & QUICK RACE PHOTO SHOWCASE TILES (405 x 244 each!)
        menuTeamTile=GlassTile(custom==null?"CREATE A TEAM":"YOUR TEAM",custom==null?"12TH TEAM ON THE GRID":"CUSTOM CONSTRUCTOR · "+custom.code,F1Red,"wrench",34,380,405,244,()=>{
            if(custom!=null){ChooseTeam(11);HQ();}else{creatorReturn=MainMenu;Creator();}
        });
        menuRaceTile=GlassTile("QUICK RACE","RACE REPLAY · 24 CIRCUITS",F1Teal,"flag",455,380,405,244,()=>{venueReturn=MainMenu;Venues();});
        RefreshMenuTiles();
        if(!menuFilm){
            menuTeamTile.texture=Resources.Load<Texture2D>("Gridforge/title-team-069");menuTeamTile.enabled=menuTeamTile.texture;CoverCrop(menuTeamTile,399f,170f);
            menuRaceTile.texture=Resources.Load<Texture2D>("Gridforge/title-race-069");menuRaceTile.enabled=menuRaceTile.texture;CoverCrop(menuRaceTile,399f,170f);
        }

        // 4. ONLINE 12-TEAM LEAGUE + MANAGER PROFILE ROW (h=126!)
        GlassPanel("ONLINE 12-TEAM LEAGUE",34,638,572,126,()=>{onlineReturn=MainMenu;OpenOnlineLeague();},true);
        MenuLine(36,638,558,3,F1Teal);MenuLine(34,640,9,114,F1Teal);
        MenuIcon(screen,"trophy",62,676,46,46,F1Teal);
        MenuLine(124,662,1,76,F1Divider);
        MenuText(screen,"ONLINE 12-TEAM LEAGUE",142,652,400,46,28,White,TextAnchor.MiddleLeft,true);
        MenuText(screen,"2 HUMAN + 10 AI  ·  INSTANT IN-GAME LOBBY",142,702,412,34,17,F1Teal,TextAnchor.MiddleLeft,true);
        MenuIcon(screen,"arrow",566,686,26,26,F1Teal);

        GlassPanel("PROFILE CARD",620,638,240,126,()=>{profileReturn=MainMenu;OpenProfile();},true);
        MenuLine(622,638,226,3,hCol);MenuLine(620,640,7,114,hCol);
        MenuIcon(screen,"user",640,654,30,30,hCol);
        MenuText(screen,"PROFILE",678,654,170,30,22,White,TextAnchor.MiddleLeft,true);
        MenuText(screen,ManagerName().ToUpperInvariant(),640,692,208,30,19,F1Teal,TextAnchor.MiddleLeft,true);
        MenuText(screen,"ELO "+ManagerRating()+" · "+ManagerNat(),640,724,208,26,16,F1Sub,TextAnchor.MiddleLeft,true);

        // ── BOTTOM STATUS TICKER ──
        menuLoadText=MenuText(screen,"",34,826,480,48,18,F1Sub);
        menuUpdateStatus=MenuText(screen,"",520,826,700,48,19,F1Teal,TextAnchor.MiddleRight,true);
        MenuText(screen,"v"+Application.version+"  ·  GRIDFORGE PITWALL 26",1224,826,356,48,18,F1Sub,TextAnchor.MiddleRight,true);
    }
    void CareerPicker(bool startNew){
        NewPage(startNew?"NEW CAREER  ·  SELECT CONSTRUCTOR":"LOAD CAREER",startNew?"SELECT 1 OF THE 2026 FORMULA TEAMS":"SELECT YOUR SAVED TEAM HEADQUARTERS");
        var list=rosterData.teams.Select((t,i)=>(t,i)).Where(x=>SaveFile.HasCareer(x.t)!=startNew).ToList();
        if(custom!=null&&SaveFile.HasCareer(custom)!=startNew)list.Add((custom,11));
        for(int i=0;i<list.Count;i++){
            int id=list[i].i;var t=list[i].t;var tc=TeamTint(t.color);
            float x=28+(i%3)*520,y=104+(i/3)*160;
            var card=Block(screen,x,y,500,142,F1Card);Skin(card.GetComponent<Image>());
            var btn=card.gameObject.AddComponent<Button>();btn.targetGraphic=card.GetComponent<Image>();
            var cols=btn.colors;cols.highlightedColor=new Color(1.16f,1.18f,1.24f,1f);cols.pressedColor=new Color(.76f,.80f,.86f,1f);btn.colors=cols;
            btn.onClick.AddListener(()=>{
                ChooseTeam(id);if(startNew&&!saveLocked&&!SaveFile.HasCareer(roster.sourceTeam(id)))Save();HQ();
            });
            HqLine(x+2,y+2,496,4,tc);HqLine(x+2,y+2,8,138,tc);
            var cBox=Block(screen,x+22,y+24,68,56,new Color(tc.r*.26f,tc.g*.26f,tc.b*.26f,.95f));SkinChamfer(cBox.GetComponent<Image>());cBox.GetComponent<Image>().raycastTarget=false;
            HqText(screen,t.code,x+22,y+24,68,56,22,White,TextAnchor.MiddleCenter,true,true);
            HqText(screen,t.name.ToUpperInvariant(),x+104,y+20,378,38,24,White,TextAnchor.MiddleLeft,true,true);
            HqText(screen,"#"+t.drivers[0].number+" "+t.drivers[0].name+"   /   #"+t.drivers[1].number+" "+t.drivers[1].name,x+104,y+58,378,28,16,F1Sub,TextAnchor.MiddleLeft,true);
            HqText(screen,startNew?"START CAREER  ›":"LOAD HQ  ›",x+22,y+98,456,30,17,F1Teal,TextAnchor.MiddleRight,true,true);
        }
        if(list.Count==0)HqText(screen,startNew?"All team slots already have an active career. Existing saves will not be overwritten.":"No saved careers found. Start a new career from the main menu.",48,280,1504,160,28,White,TextAnchor.MiddleCenter,true);
        HqButton("MAIN MENU",28,796,320,76,MainMenu,false,true,20);
    }
    void TitleCredits(){
        NewPage("CREDITS","INDEPENDENT MOTORSPORT SIMULATION");
        HqCard(28,108,1544,644,"GRIDFORGE: PITWALL  ·  ATTRIBUTIONS & LICENSES",F1Red,"v"+Application.version);
        HqText(screen,"Original game design and simulation. Independent car models: Tyler_Dave and CarlosCG31 (CC BY 4.0). Bahrain circuit: Peter Collings (Free Art License). Geographic data: OpenStreetMap contributors (ODbL) and credited sources. Full license notices are bundled with the game. No affiliation with the official championship, manufacturers or commercial racing games.",56,184,1488,360,24,F1Sub,TextAnchor.UpperLeft,false);
        HqButton("MAIN MENU",28,796,320,76,MainMenu,false,true,20);
    }
}
}
