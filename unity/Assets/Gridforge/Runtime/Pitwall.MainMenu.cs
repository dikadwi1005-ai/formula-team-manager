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
        if(italic&&!timingItalic)timingItalic=Resources.Load<Font>("Gridforge/Barlow-BoldItalic");
        if(italic&&timingItalic)t.font=timingItalic;
        else if(bold&&menuBold)t.font=menuBold;
        else if(menuFont)t.font=menuFont;
        t.fontStyle=FontStyle.Normal;return t;
    }
    RectTransform GlassPanel(string name,float x,float y,float w,float h,Action action=null){
        // F1 Manager 24 sleek dark slate translucent card with 1px hairline border
        MenuLine(x-1,y-1,w+2,h+2,new Color(.24f,.30f,.42f,.58f));
        var rt=Rect(screen,name,x,y,w,h);Graphic g;
        if(menuGlass){var glass=rt.gameObject.AddComponent<MenuGlassGraphic>();glass.material=menuGlass;glass.color=new Color(.86f,.89f,.95f,.96f);g=glass;}
        else{var panel=rt.gameObject.AddComponent<Image>();panel.color=new Color(.067f,.086f,.133f,.92f);g=panel;}
        g.raycastTarget=action!=null;
        if(action!=null){
            var b=rt.gameObject.AddComponent<Button>();b.targetGraphic=g;
            var colors=b.colors;colors.highlightedColor=new Color(1,.96f,.96f,1);colors.pressedColor=new Color(.74f,.78f,.84f,1);colors.disabledColor=new Color(.70f,.72f,.76f,.72f);b.colors=colors;
            b.onClick.AddListener(()=>action());
        }
        return rt;
    }
    void MenuIcon(Transform p,string kind,float x,float y,float w,float h,Color? tint=null){
        var r=Rect(p,kind+" icon",x,y,w,h);var icon=r.gameObject.AddComponent<MenuIconGraphic>();icon.Kind=kind;icon.color=tint??White;icon.raycastTarget=false;
    }
    void MenuLine(float x,float y,float w,float h,Color color){Block(screen,x,y,w,h,color).GetComponent<Image>().raycastTarget=false;}
    Button GlassAction(string caption,string subtitle,string symbol,float x,float y,float w,float h,Action action){
        var p=GlassPanel(caption,x,y,w,h,action);
        MenuLine(x,y,w,3,new Color(.28f,.35f,.48f,.70f));
        MenuLine(x,y,5,h,F1Border);
        MenuIcon(screen,symbol,x+24,y+(h-32)*.5f,32,32,F1Teal);
        MenuLine(x+72,y+18,1,h-36,new Color(.76f,.81f,.86f,.26f));
        MenuText(screen,caption,x+90,y+10,w-134,36,24,White,TextAnchor.MiddleLeft,true,true);
        MenuText(screen,subtitle,x+90,y+46,w-134,26,15,F1Sub,TextAnchor.MiddleLeft,true);
        MenuIcon(screen,"arrow",x+w-36,y+(h-24)*.5f,24,24,F1Sub);
        return p.GetComponent<Button>();
    }
    RawImage GlassTile(string caption,string badge,Color badgeCol,string symbol,float x,float y,float w,float h,Action action){
        GlassPanel(caption,x,y,w,h,action);
        float artH=h-76;
        var r=Rect(screen,caption+" photographic artwork",x+2,y+2,w-4,artH);
        var image=r.gameObject.AddComponent<RawImage>();image.raycastTarget=false;image.enabled=false;
        MenuLine(x,y,w,3,badgeCol);
        // Dark gradient footer over bottom of tile (exact F1M24 feature tile look)
        MenuLine(x+2,y+artH-26,w-4,26,new Color(.043f,.055f,.086f,.82f));
        MenuText(screen,badge,x+14,y+artH-26,w-28,26,13,badgeCol,TextAnchor.MiddleLeft,true,true);
        MenuLine(x+2,y+artH,w-4,74,new Color(.055f,.071f,.110f,.94f));
        MenuLine(x+2,y+artH,w-4,1,F1Border);
        MenuIcon(screen,symbol,x+22,y+artH+21,32,32,White);
        MenuLine(x+68,y+artH+18,1,38,new Color(.76f,.81f,.86f,.30f));
        MenuText(screen,caption,x+84,y+artH+4,w-130,66,24,White,TextAnchor.MiddleLeft,true,true);
        MenuIcon(screen,"arrow",x+w-36,y+artH+24,24,24,F1Sub);
        return image;
    }
    void RefreshMenuTiles(){
        if(!menuFilm)return;
        if(menuTeamTile&&menuFilm.CreateTeamTile){menuTeamTile.texture=menuFilm.CreateTeamTile;menuTeamTile.enabled=true;}
        if(menuRaceTile&&menuFilm.QuickRaceTile){menuRaceTile.texture=menuFilm.QuickRaceTile;menuRaceTile.enabled=true;}
    }
    void SmallGlass(string caption,string icon,float x,float w,Action action,Color? accent=null){
        GlassPanel(caption,x,806,w,56,action);
        if(accent.HasValue)MenuLine(x,806,w,3,accent.Value);
        MenuIcon(screen,icon,x+16,820,26,26,accent??F1Sub);
        MenuText(screen,caption,x+54,806,w-64,56,19,White,TextAnchor.MiddleLeft,true,true);
    }
    void MainMenu(){checkpointEnabled=false;RestoreOfflineRosterIfNeeded();
        CloseMainMenu();EndGaragePreview();DestroySessionWorld();themedPage=false;
        if(screen){screen.gameObject.SetActive(false);Destroy(screen.gameObject);}
        if(fullBackdrop)fullBackdrop.SetActive(true);
        screen=Rect(safe,"Gridforge Title",0,0,W,H);
        menuFont=Resources.Load<Font>("Gridforge/Barlow-Medium");
        menuBold=Resources.Load<Font>("Gridforge/Barlow-SemiBold");
        timingItalic=Resources.Load<Font>("Gridforge/Barlow-BoldItalic");
        if(!menuFont)menuFont=font;if(!menuBold)menuBold=menuFont;
        screen.GetComponentInParent<Canvas>().additionalShaderChannels|=AdditionalCanvasShaderChannels.TexCoord1|AdditionalCanvasShaderChannels.TexCoord2;
        var filmRect=Rect(fullRoot,"Full display studio background",0,0,W,H);filmRect.SetSiblingIndex(1);
        menuVideo=filmRect.gameObject.AddComponent<RawImage>();menuVideo.color=Color.white;menuVideo.raycastTarget=false;
        var photo=Resources.Load<Texture2D>("Gridforge/title-garage-069");if(photo)menuVideo.texture=photo;
        var selected=roster.sourceTeam(team);
        var teamCol=TeamTint(selected.color);
        try{
            menuFilm=new GameObject("Gridforge title cinema").AddComponent<MenuCinematic>();
            menuFilm.Begin(quality,teamCol,Screen.width/Mathf.Max(1f,Screen.height),message=>{if(menuLoadText)menuLoadText.text=message;RefreshMenuTiles();},selected.id);
            menuVideo.texture=menuFilm.SceneTexture;
            var source=Resources.Load<Material>("Gridforge/MenuGlass");
            if(source){menuGlass=new Material(source);menuGlass.SetTexture("_SceneTex",menuFilm.SceneTexture);}
        }catch(Exception e){Debug.LogException(e);if(menuFilm){menuFilm.gameObject.SetActive(false);Destroy(menuFilm.gameObject);menuFilm=null;}menuVideo.texture=photo;}

        // Subtle F1 Manager 24 dark-left cinematic scrim so text pops sharply over 3D garage
        MenuLine(0,0,640,H,new Color(.035f,.047f,.075f,.52f));
        MenuLine(640,0,340,H,new Color(.035f,.047f,.075f,.26f));
        MenuLine(0,0,W,138,new Color(.035f,.047f,.075f,.56f));
        MenuLine(0,784,W,116,new Color(.035f,.047f,.075f,.78f));
        MenuLine(0,784,W,1,new Color(.26f,.33f,.46f,.52f));

        // ── TOP-LEFT F1M24 OFFICIAL BRAND LOCKUP ──
        MenuLine(42,34,7,76,F1Red);
        MenuIcon(screen,"brand",62,36,84,50,White);
        var brandRect=Rect(screen,"Original Gridforge wordmark",156,36,368,46);
        var brandImage=brandRect.gameObject.AddComponent<RawImage>();
        brandImage.texture=Resources.Load<Texture2D>("Gridforge/title-wordmark-069");brandImage.raycastTarget=false;
        MenuLine(156,88,126,24,F1Red);
        MenuText(screen,"MANAGER 26",156,88,126,24,15,White,TextAnchor.MiddleCenter,true,true);
        MenuText(screen,"PITWALL  ·  2026 CHAMPIONSHIP",294,86,440,28,17,new Color(.82f,.86f,.92f),TextAnchor.MiddleLeft,true);

        // ── TOP-RIGHT NEXT GRAND PRIX BROADCAST CARD ──
        var ev=calendar.venues[Mathf.Clamp(career.round,0,calendar.venues.Length-1)];
        GlassPanel("Next event",1140,22,424,112);
        MenuLine(1140,22,424,4,F1Red);
        MenuLine(1142,26,118,106,new Color(.043f,.055f,.086f,.72f));
        var eventMap=Rect(screen,"Next event circuit",1154,38,94,80);
        var map=eventMap.gameObject.AddComponent<TitleCircuitGraphic>();map.color=F1Teal;map.raycastTarget=false;
        var venueData=Load<VenueData>("Tracks/"+ev.key);map.Bind(venueData.path);
        MenuLine(1262,38,1,80,F1Divider);
        MenuText(screen,"NEXT GRAND PRIX  ·  R"+(career.seasonComplete()?calendar.venues.Length:career.round+1).ToString("00")+"/"+calendar.venues.Length,1278,30,276,24,14,F1Red,TextAnchor.MiddleLeft,true,true);
        MenuText(screen,ev.country.ToUpperInvariant(),1278,56,276,38,30,White,TextAnchor.MiddleLeft,true,true);
        MenuText(screen,ev.name.ToUpperInvariant(),1278,96,276,24,14,F1Sub,TextAnchor.MiddleLeft,true);

        // ── LEFT VERTICAL F1M24 MENU STACK ──
        bool savedWeekend=CheckpointFile.Exists(team);
        bool has=(SaveFile.HasCareer(selected)||savedWeekend)&&!saveLocked;

        // 1. HERO CONTINUE CAREER / RESUME WEEKEND CARD
        var resume=GlassPanel("CONTINUE CAREER",42,154,824,140,()=>{if(savedWeekend)ResumeCheckpoint();else HQ();}).GetComponent<Button>();
        resume.interactable=has;
        MenuLine(42,154,824,4,F1Red);
        MenuLine(42,154,10,140,has?teamCol:F1Border);
        // Team code crest badge
        MenuLine(68,184,84,80,has?new Color(teamCol.r*.26f,teamCol.g*.26f,teamCol.b*.26f,.92f):F1CardSub);
        MenuLine(68,184,84,4,has?teamCol:F1Border);
        MenuText(screen,has?selected.code:"F1",68,188,84,74,26,White,TextAnchor.MiddleCenter,true,true);
        MenuLine(168,182,1,84,F1Divider);
        MenuText(screen,savedWeekend?"RESUME RACE WEEKEND":"CONTINUE CAREER",188,170,586,52,38,White,TextAnchor.MiddleLeft,true,true);
        string heroSub=has
            ?(selected.name.ToUpperInvariant()+"   ·   P"+career.constructorRank(team)+"   ·   $"+career.balance.ToString("0.0")+"M   ·   ROUND "+(career.round+1))
            :"NO SAVED CAREER  ·  START A NEW CAREER BELOW";
        MenuText(screen,heroSub,188,228,586,34,18,has?F1Teal:F1Sub,TextAnchor.MiddleLeft,true);
        MenuLine(790,154,76,140,has?new Color(F1Red.r,F1Red.g,F1Red.b,.92f):new Color(.14f,.18f,.26f,.72f));
        MenuIcon(screen,"arrow",812,208,32,32,White);

        // 2. NEW CAREER / LOAD CAREER
        GlassAction("NEW CAREER","START A 2026 SEASON","plus",42,308,404,88,()=>CareerPicker(true));
        GlassAction("LOAD CAREER","OPEN SAVED TEAM","folder",462,308,404,88,()=>CareerPicker(false));

        // 3. CREATE A TEAM & QUICK RACE FEATURE TILES
        menuTeamTile=GlassTile(custom==null?"CREATE A TEAM":"YOUR TEAM",custom==null?"12TH TEAM ON THE GRID":"CUSTOM CONSTRUCTOR · "+custom.code,F1Red,"wrench",42,410,404,230,()=>{
            if(custom!=null){ChooseTeam(11);HQ();}else{creatorReturn=MainMenu;Creator();}
        });
        menuRaceTile=GlassTile("QUICK RACE","24 CIRCUITS · RACE REPLAY",F1Teal,"flag",462,410,404,230,()=>{venueReturn=MainMenu;Venues();});
        RefreshMenuTiles();
        if(!menuFilm){
            menuTeamTile.texture=Resources.Load<Texture2D>("Gridforge/title-team-069");menuTeamTile.enabled=menuTeamTile.texture;
            menuRaceTile.texture=Resources.Load<Texture2D>("Gridforge/title-race-069");menuRaceTile.enabled=menuRaceTile.texture;
        }

        // 4. FEATURED ONLINE 12-TEAM LEAGUE BANNER
        GlassPanel("ONLINE 12-TEAM LEAGUE",42,654,824,104,()=>{onlineReturn=MainMenu;OpenOnlineLeague();});
        MenuLine(42,654,824,3,F1Teal);
        MenuLine(42,654,10,104,F1Teal);
        MenuIcon(screen,"trophy",72,684,42,42,F1Teal);
        MenuLine(132,676,1,60,F1Divider);
        MenuText(screen,"ONLINE 12-TEAM LEAGUE",152,664,530,42,27,White,TextAnchor.MiddleLeft,true,true);
        MenuText(screen,"2 HUMAN PLAYERS + 10 AI TEAMS   ·   CLOUD ANTI-CHEAT SHIELD",152,708,580,32,16,F1Teal,TextAnchor.MiddleLeft,true);
        MenuLine(790,654,76,104,new Color(F1Teal.r*.22f,F1Teal.g*.22f,F1Teal.b*.22f,.92f));
        MenuIcon(screen,"arrow",814,692,28,28,F1Teal);

        // ── BOTTOM BROADCAST UTILITY FOOTER ──
        SmallGlass("SETTINGS","gear",42,190,()=>{settingsReturn=MainMenu;Settings();});
        SmallGlass("UPDATES","info",246,190,()=>{settingsReturn=MainMenu;UpdateSettings();},F1Teal);
        SmallGlass("CREDITS","people",450,180,TitleCredits);
        menuLoadText=MenuText(screen,"",648,806,280,56,17,F1Sub);
        menuUpdateStatus=MenuText(screen,"",936,806,368,56,18,F1Teal,TextAnchor.MiddleRight,true,true);
        MenuText(screen,"v"+Application.version+"  ·  GRIDFORGE PITWALL",1316,806,248,56,17,F1Sub,TextAnchor.MiddleRight,true);
    }
    void CareerPicker(bool startNew){
        NewPage(startNew?"NEW CAREER  ·  SELECT TEAM":"LOAD CAREER",startNew?"SELECT 1 OF THE 2026 FORMULA TEAMS":"SELECT YOUR SAVED TEAM HEADQUARTERS");
        var list=rosterData.teams.Select((t,i)=>(t,i)).Where(x=>SaveFile.HasCareer(x.t)!=startNew).ToList();
        if(custom!=null&&SaveFile.HasCareer(custom)!=startNew)list.Add((custom,11));
        for(int i=0;i<list.Count;i++){
            int id=list[i].i;var t=list[i].t;var tc=TeamTint(t.color);
            float x=28+(i%3)*520,y=108+(i/3)*160;
            HqLine(x-1,y-1,502,144,F1Border);
            var card=Block(screen,x,y,500,142,F1Card);
            var btn=card.gameObject.AddComponent<Button>();btn.targetGraphic=card.GetComponent<Image>();
            var cols=btn.colors;cols.highlightedColor=F1CardHi;cols.pressedColor=F1CardSub;btn.colors=cols;
            btn.onClick.AddListener(()=>{
                ChooseTeam(id);if(startNew&&!saveLocked&&!SaveFile.HasCareer(roster.sourceTeam(id)))Save();HQ();
            });
            HqLine(x,y,500,4,tc);HqLine(x,y,8,142,tc);
            HqLine(x+22,y+24,68,56,new Color(tc.r*.26f,tc.g*.26f,tc.b*.26f,.95f));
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
