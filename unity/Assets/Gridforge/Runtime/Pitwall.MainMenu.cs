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
        if(menuTeamTile&&menuFilm.CreateTeamTile){menuTeamTile.texture=menuFilm.CreateTeamTile;menuTeamTile.enabled=true;}
        if(menuRaceTile&&menuFilm.QuickRaceTile){menuRaceTile.texture=menuFilm.QuickRaceTile;menuRaceTile.enabled=true;}
    }
    void MainMenu(){checkpointEnabled=false;onlineScreenOpen=false;RestoreOfflineRosterIfNeeded();
        CloseMainMenu();EndGaragePreview();DestroySessionWorld();themedPage=true;EnsureTheme();
        if(screen){screen.gameObject.SetActive(false);Destroy(screen.gameObject);}
        if(fullBackdrop)fullBackdrop.SetActive(true);
        screen=Rect(safe,"Gridforge Title",0,0,W,H);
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

        // Smooth F1 Manager 24 cinematic gradient scrims (leaves 3D garage brightly showcased on right!)
        var leftGrad=Rect(screen,"Left gradient scrim",0,0,1040,H).gameObject.AddComponent<Image>();
        leftGrad.sprite=f1GradLeftSprite;leftGrad.color=new Color(.028f,.038f,.064f,.88f);leftGrad.raycastTarget=false;
        var botGrad=Rect(screen,"Bottom gradient scrim",0,740,W,160).gameObject.AddComponent<Image>();
        botGrad.sprite=f1GradTopSprite;botGrad.color=new Color(.025f,.034f,.058f,.92f);botGrad.raycastTarget=false;

        // ── TOP SLEEK F1 MANAGER 24 BROADCAST BAR (y=0..76) ──
        MenuLine(0,0,W,76,new Color(.043f,.056f,.090f,.90f));
        MenuLine(0,76,W,1,new Color(.26f,.33f,.46f,.55f));
        MenuLine(0,0,7,76,F1Red);

        // Brand Lockup
        MenuIcon(screen,"brand",24,18,62,38,White);
        var brandRect=Rect(screen,"Original Gridforge wordmark",94,18,286,36);
        var brandImage=brandRect.gameObject.AddComponent<RawImage>();
        brandImage.texture=Resources.Load<Texture2D>("Gridforge/title-wordmark-069");brandImage.raycastTarget=false;
        var mgrBadge=Block(screen,392,22,126,30,F1Red);SkinChamfer(mgrBadge.GetComponent<Image>());mgrBadge.GetComponent<Image>().raycastTarget=false;
        MenuText(screen,"MANAGER 26",392,22,126,30,15,White,TextAnchor.MiddleCenter,true,true);

        // Top-Right Manager Profile Pill + Updates + Settings (1:1 F1M24 header controls!)
        Color hCol=TeamTint(ManagerHelmetHex());
        var profPill=GlassPanel("Profile pill",890,12,298,52,()=>{profileReturn=MainMenu;OpenProfile();},true);
        MenuLine(890,12,6,52,hCol);
        MenuIcon(screen,"user",906,24,26,26,hCol);
        MenuText(screen,ManagerName().ToUpperInvariant(),940,14,190,26,16,White,TextAnchor.MiddleLeft,true,true);
        MenuText(screen,ManagerNat()+"  ·  "+ManagerRankTitle(),940,38,200,20,12,F1Teal,TextAnchor.MiddleLeft,true);
        MenuIcon(screen,"shield",1154,25,22,22,F1Green);

        var updBtn=GlassPanel("Updates pill",1200,12,158,52,()=>{settingsReturn=MainMenu;UpdateSettings();},true);
        MenuLine(1200,12,148,3,F1Teal);
        MenuIcon(screen,"info",1214,25,24,24,F1Teal);
        MenuText(screen,"UPDATES",1246,12,102,52,16,White,TextAnchor.MiddleLeft,true,true);

        var setBtn=GlassPanel("Settings pill",1370,12,142,52,()=>{settingsReturn=MainMenu;Settings();},true);
        MenuIcon(screen,"gear",1384,25,24,24,White);
        MenuText(screen,"SETTINGS",1414,12,92,52,15,White,TextAnchor.MiddleLeft,true,true);

        var crdBtn=GlassPanel("Credits pill",1522,12,56,52,TitleCredits,true);
        MenuIcon(screen,"people",1536,24,26,26,F1Sub);

        // ── FLOATING TOP-RIGHT NEXT GRAND PRIX CARD (compact, leaves 3D car showcase clean!) ──
        var ev=calendar.venues[Mathf.Clamp(career.round,0,calendar.venues.Length-1)];
        GlassPanel("Next event",1180,96,396,110);
        MenuLine(1182,96,392,3,F1Red);
        var eventMap=Rect(screen,"Next event circuit",1194,112,94,78);
        var map=eventMap.gameObject.AddComponent<TitleCircuitGraphic>();map.color=F1Teal;map.raycastTarget=false;
        var venueData=Load<VenueData>("Tracks/"+ev.key);map.Bind(venueData.path);
        MenuLine(1298,112,1,78,F1Divider);
        MenuText(screen,"NEXT GP  ·  ROUND "+(career.seasonComplete()?calendar.venues.Length:career.round+1).ToString("00")+"/"+calendar.venues.Length,1312,104,252,22,13,F1Red,TextAnchor.MiddleLeft,true,true);
        MenuText(screen,ev.country.ToUpperInvariant(),1312,128,252,36,28,White,TextAnchor.MiddleLeft,true,true);
        MenuText(screen,ev.name.ToUpperInvariant(),1312,166,252,24,13,F1Sub,TextAnchor.MiddleLeft,true);

        // ── LEFT F1 MANAGER 24 VERTICAL MENU BENTO (x=42..834) ──
        bool savedWeekend=CheckpointFile.Exists(team);
        bool has=(SaveFile.HasCareer(selected)||savedWeekend)&&!saveLocked;

        // 1. HERO CONTINUE CAREER CARD
        var resume=GlassPanel("CONTINUE CAREER",42,104,792,146,()=>{if(savedWeekend)ResumeCheckpoint();else HQ();},true).GetComponent<Button>();
        resume.interactable=has;
        MenuLine(44,104,778,4,F1Red);
        MenuLine(42,106,9,134,has?teamCol:F1Border);
        var crestBox=Block(screen,68,132,86,88,has?new Color(teamCol.r*.26f,teamCol.g*.26f,teamCol.b*.26f,.95f):F1CardSub);
        SkinChamfer(crestBox.GetComponent<Image>());crestBox.GetComponent<Image>().raycastTarget=false;
        MenuLine(68,132,76,4,has?teamCol:F1Border);
        MenuText(screen,has?selected.code:"F1",68,136,86,80,26,White,TextAnchor.MiddleCenter,true,true);
        MenuLine(170,132,1,88,F1Divider);
        MenuText(screen,savedWeekend?"RESUME RACE WEEKEND":"CONTINUE CAREER",190,122,530,52,38,White,TextAnchor.MiddleLeft,true,true);
        string heroSub=has
            ?(selected.name.ToUpperInvariant()+"   ·   P"+career.constructorRank(team)+"   ·   $"+career.balance.ToString("0.0")+"M   ·   R"+(career.round+1))
            :"NO SAVED CAREER  ·  SELECT NEW CAREER BELOW";
        MenuText(screen,heroSub,190,180,530,36,18,has?F1Teal:F1Sub,TextAnchor.MiddleLeft,true);
        var ctaBlock=Block(screen,744,104,90,146,has?F1Red:new Color(.14f,.18f,.26f,.72f));
        SkinChamfer(ctaBlock.GetComponent<Image>());ctaBlock.GetComponent<Image>().raycastTarget=false;
        MenuIcon(screen,"play",774,160,32,32,White);

        // 2. NEW CAREER / LOAD CAREER
        GlassAction("NEW CAREER","START 2026 CHAMPIONSHIP","plus",42,266,388,88,()=>CareerPicker(true));
        GlassAction("LOAD CAREER","OPEN SAVED TEAM HQ","folder",446,266,388,88,()=>CareerPicker(false));

        // 3. CREATE A TEAM & QUICK RACE PHOTO SHOWCASE TILES
        menuTeamTile=GlassTile(custom==null?"CREATE A TEAM":"YOUR TEAM",custom==null?"12TH TEAM ON THE GRID":"CUSTOM CONSTRUCTOR · "+custom.code,F1Red,"wrench",42,370,388,242,()=>{
            if(custom!=null){ChooseTeam(11);HQ();}else{creatorReturn=MainMenu;Creator();}
        });
        menuRaceTile=GlassTile("QUICK RACE","RACE REPLAY · 24 CIRCUITS",F1Teal,"flag",446,370,388,242,()=>{venueReturn=MainMenu;Venues();});
        RefreshMenuTiles();
        if(!menuFilm){
            menuTeamTile.texture=Resources.Load<Texture2D>("Gridforge/title-team-069");menuTeamTile.enabled=menuTeamTile.texture;
            menuRaceTile.texture=Resources.Load<Texture2D>("Gridforge/title-race-069");menuRaceTile.enabled=menuRaceTile.texture;
        }

        // 4. ONLINE 12-TEAM LEAGUE + MANAGER PROFILE ROW
        GlassPanel("ONLINE 12-TEAM LEAGUE",42,628,554,116,()=>{onlineReturn=MainMenu;OpenOnlineLeague();},true);
        MenuLine(44,628,540,3,F1Teal);MenuLine(42,630,9,104,F1Teal);
        MenuIcon(screen,"trophy",68,664,42,42,F1Teal);
        MenuLine(126,652,1,66,F1Divider);
        MenuText(screen,"ONLINE 12-TEAM LEAGUE",144,642,370,42,26,White,TextAnchor.MiddleLeft,true,true);
        MenuText(screen,"2 HUMAN + 10 AI  ·  INSTANT IN-GAME LOBBY",144,688,390,30,15,F1Teal,TextAnchor.MiddleLeft,true);
        MenuIcon(screen,"arrow",554,672,26,26,F1Teal);

        GlassPanel("PROFILE CARD",610,628,224,116,()=>{profileReturn=MainMenu;OpenProfile();},true);
        MenuLine(612,628,210,3,hCol);MenuLine(610,630,7,104,hCol);
        MenuIcon(screen,"user",630,644,28,28,hCol);
        MenuText(screen,"PROFILE",666,644,154,28,19,White,TextAnchor.MiddleLeft,true,true);
        MenuText(screen,ManagerName().ToUpperInvariant(),630,680,188,26,16,F1Teal,TextAnchor.MiddleLeft,true);
        MenuText(screen,"ELO "+ManagerRating()+" · "+ManagerNat(),630,708,188,22,13,F1Sub,TextAnchor.MiddleLeft,true);

        // ── BOTTOM STATUS TICKER ──
        menuLoadText=MenuText(screen,"",42,824,460,46,16,F1Sub);
        menuUpdateStatus=MenuText(screen,"",540,824,680,46,18,F1Teal,TextAnchor.MiddleRight,true,true);
        MenuText(screen,"v"+Application.version+"  ·  GRIDFORGE PITWALL 26",1236,824,336,46,16,F1Sub,TextAnchor.MiddleRight,true);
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
