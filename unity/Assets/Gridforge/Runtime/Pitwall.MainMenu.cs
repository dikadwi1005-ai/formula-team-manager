using System;
using System.Linq;
using Gridforge.Core;
using UnityEngine;
using UnityEngine.UI;
namespace Gridforge.UnityApp {
public sealed partial class Pitwall {
    static readonly Color MenuRed=new Color(.91f,.14f,.20f,1);
    MenuCinematic menuFilm;Material menuGlass;Font menuFont;RawImage menuVideo,menuTeamTile,menuRaceTile;Text menuLoadText;
    Action settingsReturn,venueReturn,creatorReturn;
    void CloseMainMenu(){
        if(menuVideo){menuVideo.enabled=false;menuVideo.texture=null;}menuVideo=null;menuTeamTile=null;menuRaceTile=null;
        if(menuFilm){menuFilm.gameObject.SetActive(false);Destroy(menuFilm.gameObject);}menuFilm=null;
        if(menuGlass)Destroy(menuGlass);menuGlass=null;menuLoadText=null;
    }
    Text MenuText(Transform parent,string value,float x,float y,float w,float h,int size,Color c,TextAnchor align=TextAnchor.MiddleLeft,bool bold=false){
        var t=Label(parent,value,x,y,w,h,size,c,align);if(menuFont)t.font=menuFont;if(bold)t.fontStyle=FontStyle.Bold;return t;
    }
    Button GlassButton(string caption,string sub,string symbol,float x,float y,float w,float h,Action action,bool primary=false){
        var rt=Rect(screen,caption,x,y,w,h);Graphic g;
        if(menuGlass){var glass=rt.gameObject.AddComponent<MenuGlassGraphic>();glass.material=menuGlass;glass.color=Color.white;g=glass;}
        else{var panel=rt.gameObject.AddComponent<Image>();panel.color=new Color(.09f,.11f,.15f,.91f);g=panel;}
        var button=rt.gameObject.AddComponent<Button>();button.targetGraphic=g;var colors=button.colors;colors.highlightedColor=new Color(1,.90f,.91f,1);colors.pressedColor=new Color(.68f,.7f,.75f,1);colors.disabledColor=new Color(.65f,.65f,.68f,.72f);button.colors=colors;button.onClick.AddListener(()=>action());
        if(primary)Block(rt,14,45,12,810,MenuRed).GetComponent<Image>().raycastTarget=false;
        float textX=string.IsNullOrEmpty(symbol)?56:255;
        if(!string.IsNullOrEmpty(symbol))MenuText(rt,symbol,60,65,165,770,primary?45:32,primary?MenuRed:White,TextAnchor.MiddleCenter,true);
        MenuText(rt,caption,textX,sub==""?115:80,1300-textX,sub==""?670:445,primary?35:26,White,TextAnchor.MiddleLeft,true);
        if(sub!="")MenuText(rt,sub,textX,510,1300-textX,260,18,Muted);
        MenuText(rt,"›",1420,50,115,800,38,Muted,TextAnchor.MiddleCenter);
        return button;
    }
    RawImage GlassTile(string caption,string sub,float x,float y,float w,float h,Action action){
        var rt=Rect(screen,caption,x,y,w,h);
        Graphic graphic;if(menuGlass){var g=rt.gameObject.AddComponent<MenuGlassGraphic>();g.material=menuGlass;graphic=g;}else{var g=rt.gameObject.AddComponent<Image>();g.color=new Color(.09f,.11f,.15f,.92f);graphic=g;}
        var button=rt.gameObject.AddComponent<Button>();button.targetGraphic=graphic;button.onClick.AddListener(()=>action());
        var r=Rect(rt,"Car thumbnail",35,30,1530,505);var image=r.gameObject.AddComponent<RawImage>();image.raycastTarget=false;image.enabled=false;
        Block(rt,35,535,1530,335,new Color(.06f,.075f,.10f,.78f)).GetComponent<Image>().raycastTarget=false;
        MenuText(rt,caption,78,540,1405,215,25,White,TextAnchor.MiddleLeft,true);
        MenuText(rt,sub,78,752,1395,100,15,Muted);
        return image;
    }
    void RefreshMenuTiles(){
        if(!menuFilm||!menuFilm.Ready)return;
        if(menuTeamTile&&menuFilm.CreateTeamTile){menuTeamTile.texture=menuFilm.CreateTeamTile;menuTeamTile.enabled=true;}
        if(menuRaceTile&&menuFilm.QuickRaceTile){menuRaceTile.texture=menuFilm.QuickRaceTile;menuRaceTile.enabled=true;}
    }
    void GlassInfo(string title,string detail,float x,float y,float w,float h){
        var r=Rect(screen,title,x,y,w,h);if(menuGlass){var g=r.gameObject.AddComponent<MenuGlassGraphic>();g.material=menuGlass;g.raycastTarget=false;}else r.gameObject.AddComponent<Image>().color=new Color(.09f,.12f,.15f,.90f);
        MenuText(r,title,65,65,1460,330,17,Muted);
        MenuText(r,detail,65,395,1460,420,23,White,TextAnchor.MiddleLeft,true);
    }
    void MainMenu(){
        CloseMainMenu();DestroySessionWorld();if(screen){screen.gameObject.SetActive(false);Destroy(screen.gameObject);}
        screen=Rect(safe,"Gridforge Title",0,0,W,H);menuFont=Resources.Load<Font>("Gridforge/condensed");if(!menuFont)menuFont=font;
        screen.GetComponentInParent<Canvas>().additionalShaderChannels|=AdditionalCanvasShaderChannels.TexCoord1;
        Block(screen,0,0,W,H,Ink);
        var filmRect=Rect(screen,"Animated studio background",0,0,W,H);menuVideo=filmRect.gameObject.AddComponent<RawImage>();menuVideo.color=Color.white;menuVideo.raycastTarget=false;menuVideo.enabled=false;
        try{
            var color=Color.white;ColorUtility.TryParseHtmlString("#"+roster.sourceTeam(team).color,out color);
            menuFilm=new GameObject("Gridforge title cinema").AddComponent<MenuCinematic>();
            menuFilm.Begin(quality,color,Screen.safeArea.width/Mathf.Max(1,Screen.safeArea.height),message=>{if(menuLoadText)menuLoadText.text=message;RefreshMenuTiles();});
            menuVideo.texture=menuFilm.SceneTexture;menuVideo.enabled=true;
            var source=Resources.Load<Material>("Gridforge/MenuGlass");
            if(source){menuGlass=new Material(source);menuGlass.SetTexture("_SceneTex",menuFilm.SceneTexture);}
        }catch(Exception e){Debug.LogException(e);CloseMainMenu();}
        // Keep the photograph full-screen; a small translucent scrim improves text contrast.
        Block(screen,0,0,880,900,new Color(.025f,.032f,.045f,.34f)).GetComponent<Image>().raycastTarget=false;
        Block(screen,48,55,12,81,MenuRed).GetComponent<Image>().raycastTarget=false;
        MenuText(screen,"GRIDFORGE",77,35,790,92,62,White,TextAnchor.MiddleLeft,true).fontStyle=FontStyle.BoldAndItalic;
        MenuText(screen,"P I T W A L L   /   2 0 2 6",83,132,620,43,23,White);
        var ev=calendar.venues[Mathf.Clamp(career.round,0,calendar.venues.Length-1)];
        GlassInfo("NEXT EVENT",ev.country.ToUpperInvariant()+"   ·   ROUND "+(career.seasonComplete()?calendar.venues.Length:career.round+1).ToString("00")+" / "+calendar.venues.Length,1165,37,391,109);
        bool has=SaveFile.HasCareer(roster.sourceTeam(team))&&!saveLocked;
        var resume=GlassButton("CONTINUE CAREER",has?roster.sourceTeam(team).name.ToUpperInvariant()+"  /  "+ev.name:"No saved career yet","01",48,214,794,151,HQ,true);
        resume.interactable=has;
        GlassButton("LOAD CAREER","","02",48,383,389,99,()=>CareerPicker(false));
        GlassButton("NEW CAREER","","+",453,383,389,99,()=>CareerPicker(true));
        menuTeamTile=GlassTile(custom==null?"CREATE A TEAM":"YOUR TEAM",custom==null?"Build your own 12th team":custom.name,48,500,389,235,()=>{
            if(custom!=null){ChooseTeam(11);HQ();}else{creatorReturn=MainMenu;Creator();}
        });
        menuRaceTile=GlassTile("QUICK RACE","Select any circuit",453,500,389,235,()=>{venueReturn=MainMenu;Venues();});
        RefreshMenuTiles();
        GlassButton("SETTINGS","","",48,791,210,56,()=>{settingsReturn=MainMenu;Settings();});
        GlassButton("CREDITS","","",272,791,210,56,TitleCredits);
        menuLoadText=MenuText(screen,menuFilm&&!menuFilm.Ready?"Loading cinematic…":"",516,790,420,54,17,Muted);
        MenuText(screen,"v0.6.8",1350,807,205,42,18,Muted,TextAnchor.MiddleRight);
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
