using System;
using System.Linq;
using Gridforge.Core;
using UnityEngine;
using UnityEngine.UI;
namespace Gridforge.UnityApp {
public sealed partial class Pitwall {
    static readonly Color MenuRed=new Color(.91f,.14f,.20f,1);
    MenuCinematic menuFilm;Material menuGlass;Font menuFont,menuBold;RawImage menuVideo,menuTeamTile,menuRaceTile;Text menuLoadText;
    Action settingsReturn,venueReturn,creatorReturn;
    void CloseMainMenu(){
        if(menuVideo){menuVideo.enabled=false;menuVideo.texture=null;Destroy(menuVideo.gameObject);}menuVideo=null;menuTeamTile=null;menuRaceTile=null;
        if(menuFilm){menuFilm.gameObject.SetActive(false);Destroy(menuFilm.gameObject);}menuFilm=null;
        if(menuGlass)Destroy(menuGlass);menuGlass=null;menuLoadText=null;
    }
    Text MenuText(Transform parent,string value,float x,float y,float w,float h,int size,Color c,TextAnchor align=TextAnchor.MiddleLeft,bool bold=false){
        var t=Label(parent,value,x,y,w,h,size,c,align);if(menuFont)t.font=bold&&menuBold?menuBold:menuFont;t.fontStyle=FontStyle.Normal;return t;
    }
    RectTransform GlassPanel(string name,float x,float y,float w,float h,Action action=null){
        var rt=Rect(screen,name,x,y,w,h);Graphic g;
        if(menuGlass){var glass=rt.gameObject.AddComponent<MenuGlassGraphic>();glass.material=menuGlass;glass.color=Color.white;g=glass;}
        else{var panel=rt.gameObject.AddComponent<Image>();panel.color=new Color(.12f,.14f,.17f,.92f);g=panel;}
        g.raycastTarget=action!=null;if(action!=null){var b=rt.gameObject.AddComponent<Button>();b.targetGraphic=g;
            var colors=b.colors;colors.highlightedColor=new Color(1,.95f,.95f,1);colors.pressedColor=new Color(.75f,.78f,.82f,1);colors.disabledColor=new Color(.82f,.82f,.85f,.85f);b.colors=colors;b.onClick.AddListener(()=>action());}
        return rt;
    }
    void MenuIcon(Transform p,string kind,float x,float y,float w,float h){
        var r=Rect(p,kind+" icon",x,y,w,h);var icon=r.gameObject.AddComponent<MenuIconGraphic>();icon.Kind=kind;icon.color=White;icon.raycastTarget=false;
    }
    void MenuLine(float x,float y,float w,float h,Color color){Block(screen,x,y,w,h,color).GetComponent<Image>().raycastTarget=false;}
    Button GlassAction(string caption,string symbol,float x,float y,float w,float h,Action action){
        var p=GlassPanel(caption,x,y,w,h,action);
        MenuIcon(screen,symbol,x+30,y+(h-38)*.5f,38,38);
        MenuText(screen,caption,x+107,y,w-157,h,27,White,TextAnchor.MiddleLeft,true);
        MenuIcon(screen,"arrow",x+w-40,y+(h-30)*.5f,30,30);
        return p.GetComponent<Button>();
    }
    RawImage GlassTile(string caption,string symbol,float x,float y,float w,float h,Action action){
        GlassPanel(caption,x,y,w,h,action);
        var r=Rect(screen,caption+" photographic artwork",x+3,y+3,w-6,181);var image=r.gameObject.AddComponent<RawImage>();image.raycastTarget=false;image.enabled=false;
        MenuLine(x+5,y+184,w-10,1,new Color(.72f,.76f,.81f,.45f));
        MenuIcon(screen,symbol,x+31,y+200,37,39);
        MenuLine(x+89,y+202,1,33,new Color(.76f,.81f,.86f,.55f));
        MenuText(screen,caption,x+113,y+184,w-166,69,27,White,TextAnchor.MiddleLeft,true);
        MenuIcon(screen,"arrow",x+w-40,y+202,28,30);
        return image;
    }
    void RefreshMenuTiles(){
        if(!menuFilm)return;
        if(menuTeamTile&&menuFilm.CreateTeamTile){menuTeamTile.texture=menuFilm.CreateTeamTile;menuTeamTile.enabled=true;}
        if(menuRaceTile&&menuFilm.QuickRaceTile){menuRaceTile.texture=menuFilm.QuickRaceTile;menuRaceTile.enabled=true;}
    }
    void SmallGlass(string caption,string icon,float x,float w,Action action){
        GlassPanel(caption,x,796,w,58,action);MenuIcon(screen,icon,x+18,811,28,28);MenuText(screen,caption,x+60,796,w-70,58,20,White,TextAnchor.MiddleLeft,true);
    }
    void MainMenu(){checkpointEnabled=false;RestoreOfflineRosterIfNeeded();
        CloseMainMenu();EndGaragePreview();DestroySessionWorld();themedPage=false;if(screen){screen.gameObject.SetActive(false);Destroy(screen.gameObject);}
        if(fullBackdrop)fullBackdrop.SetActive(true);screen=Rect(safe,"Gridforge Title",0,0,W,H);menuFont=Resources.Load<Font>("Gridforge/Barlow-Medium");menuBold=Resources.Load<Font>("Gridforge/Barlow-SemiBold");if(!menuFont)menuFont=font;if(!menuBold)menuBold=menuFont;
        screen.GetComponentInParent<Canvas>().additionalShaderChannels|=AdditionalCanvasShaderChannels.TexCoord1|AdditionalCanvasShaderChannels.TexCoord2;
        var filmRect=Rect(fullRoot,"Full display studio background",0,0,W,H);filmRect.SetSiblingIndex(1);menuVideo=filmRect.gameObject.AddComponent<RawImage>();menuVideo.color=Color.white;menuVideo.raycastTarget=false;
        var photo=Resources.Load<Texture2D>("Gridforge/title-garage-069");if(photo)menuVideo.texture=photo;
        try{
            var color=Color.white;ColorUtility.TryParseHtmlString("#"+roster.sourceTeam(team).color,out color);
            menuFilm=new GameObject("Gridforge title cinema").AddComponent<MenuCinematic>();
            menuFilm.Begin(quality,color,Screen.width/Mathf.Max(1f,Screen.height),message=>{if(menuLoadText)menuLoadText.text=message;RefreshMenuTiles();},roster.sourceTeam(team).id);
            menuVideo.texture=menuFilm.SceneTexture;
            var source=Resources.Load<Material>("Gridforge/MenuGlass");
            if(source){menuGlass=new Material(source);menuGlass.SetTexture("_SceneTex",menuFilm.SceneTexture);}
        }catch(Exception e){Debug.LogException(e);if(menuFilm){menuFilm.gameObject.SetActive(false);Destroy(menuFilm.gameObject);menuFilm=null;}menuVideo.texture=photo;}
        MenuIcon(screen,"brand",67,52,94,57);
        var brandRect=Rect(screen,"Original Gridforge wordmark",168,55,400,49);var brandImage=brandRect.gameObject.AddComponent<RawImage>();brandImage.texture=Resources.Load<Texture2D>("Gridforge/title-wordmark-069");brandImage.raycastTarget=false;
        MenuText(screen,"/    P I T W A L L",166,103,250,30,23,new Color(.82f,.85f,.89f),TextAnchor.MiddleLeft,true);MenuText(screen,"2 0 2 6",378,103,156,30,24,F1Red,TextAnchor.MiddleLeft,true);
        var ev=calendar.venues[Mathf.Clamp(career.round,0,calendar.venues.Length-1)];
        GlassPanel("Next event",1180,30,384,116);
        MenuLine(1180,30,384,3,F1Red);
        var eventMap=Rect(screen,"Next event circuit",1202,54,94,68);var map=eventMap.gameObject.AddComponent<TitleCircuitGraphic>();map.color=F1Teal;map.raycastTarget=false;
        var venueData=Load<VenueData>("Tracks/"+ev.key);map.Bind(venueData.path);
        MenuLine(1312,52,1,72,new Color(.76f,.81f,.86f,.43f));
        MenuText(screen,"NEXT EVENT",1330,42,220,24,18,F1Teal,TextAnchor.MiddleLeft,true);
        MenuText(screen,ev.country.ToUpperInvariant(),1330,68,224,38,30,White,TextAnchor.MiddleLeft,true);
        MenuText(screen,"ROUND "+(career.seasonComplete()?calendar.venues.Length:career.round+1).ToString("00")+" / "+calendar.venues.Length,1330,108,224,26,18,Muted,TextAnchor.MiddleLeft,true);
        bool savedWeekend=CheckpointFile.Exists(team);bool has=(SaveFile.HasCareer(roster.sourceTeam(team))||savedWeekend)&&!saveLocked;
        var resume=GlassPanel("CONTINUE CAREER",45,190,799,154,()=>{if(savedWeekend)ResumeCheckpoint();else HQ();}).GetComponent<Button>();resume.interactable=has;
        MenuLine(45,190,7,154,F1Red);
        MenuIcon(screen,"career",85,229,100,78);
        MenuLine(209,228,1,82,new Color(.8f,.84f,.89f,.50f));
        MenuText(screen,savedWeekend?"RESUME WEEKEND":"CONTINUE CAREER",240,214,535,58,40,White,TextAnchor.MiddleLeft,true);
        MenuText(screen,has?roster.sourceTeam(team).name.ToUpperInvariant()+"  ·  TEAM HEADQUARTERS":"NO SAVED CAREER  ·  START A NEW CAREER",240,276,530,40,21,has?F1Teal:Muted,TextAnchor.MiddleLeft,true);
        MenuIcon(screen,"arrow",791,248,28,38);
        GlassAction("LOAD CAREER","folder",45,358,391,104,()=>CareerPicker(false));
        GlassAction("NEW CAREER","plus",453,358,391,104,()=>CareerPicker(true));
        menuTeamTile=GlassTile(custom==null?"CREATE A TEAM":"YOUR TEAM","wrench",45,478,391,260,()=>{
            if(custom!=null){ChooseTeam(11);HQ();}else{creatorReturn=MainMenu;Creator();}
        });
        menuRaceTile=GlassTile("QUICK RACE","flag",453,478,391,260,()=>{venueReturn=MainMenu;Venues();});
        RefreshMenuTiles();if(!menuFilm){menuTeamTile.texture=Resources.Load<Texture2D>("Gridforge/title-team-069");menuTeamTile.enabled=menuTeamTile.texture;menuRaceTile.texture=Resources.Load<Texture2D>("Gridforge/title-race-069");menuRaceTile.enabled=menuRaceTile.texture;}
        SmallGlass("SETTINGS","gear",45,186,()=>{settingsReturn=MainMenu;Settings();});
        SmallGlass("CREDITS","people",243,176,TitleCredits);
        SmallGlass("UPDATE","info",431,166,()=>{settingsReturn=MainMenu;UpdateSettings();});
        SmallGlass("ONLINE","trophy",609,182,()=>{onlineReturn=MainMenu;OpenOnlineLeague();});
        MenuLine(609,796,182,3,F1Teal);
        menuLoadText=MenuText(screen,"",804,796,230,58,18,Muted);
        menuUpdateStatus=MenuText(screen,"",1040,796,300,58,19,F1Teal,TextAnchor.MiddleRight,true);
        MenuText(screen,"v"+Application.version+"  /  GRIDFORGE",1348,812,220,46,18,Muted,TextAnchor.MiddleRight,true);
    }
    void CareerPicker(bool startNew){
        NewPage(startNew?"NEW CAREER":"LOAD CAREER",startNew?"Select a team without a saved career":"Select your saved team");
        var list=rosterData.teams.Select((t,i)=>(t,i)).Where(x=>SaveFile.HasCareer(x.t)!=startNew).ToList();
        if(custom!=null&&SaveFile.HasCareer(custom)!=startNew)list.Add((custom,11));
        for(int i=0;i<list.Count;i++){
            int id=list[i].i;var t=list[i].t;float x=32+(i%3)*520,y=112+(i/3)*155;
            Btn(screen,t.name+"\n"+t.drivers[0].name+"   /   "+t.drivers[1].name,x,y,496,132,()=>{
                ChooseTeam(id);if(startNew&&!saveLocked&&!SaveFile.HasCareer(roster.sourceTeam(id)))Save();HQ();
            });
        }
        if(list.Count==0)Label(screen,startNew?"All team slots already have a career. Existing saves will not be overwritten.":"There are no saved careers. Start a new career from the main menu.",48,280,1504,160,30,White,TextAnchor.MiddleCenter);
        Btn(screen,"MAIN MENU",32,790,360,82,MainMenu);
    }
    void TitleCredits(){
        NewPage("CREDITS","Independent motorsport simulation");
        Label(screen,"GRIDFORGE: PITWALL",40,112,1500,90,40,White);
        Label(screen,"Original game design and simulation. Independent car models: Tyler_Dave and CarlosCG31 (CC BY 4.0). Bahrain circuit: Peter Collings (Free Art License). Geographic data: OpenStreetMap contributors (ODbL) and credited sources. Full license notices are bundled with the game. No affiliation with the official championship, manufacturers or commercial racing games.",40,250,1500,320,26,Muted);
        Btn(screen,"MAIN MENU",40,786,370,80,MainMenu);
    }
}
}
