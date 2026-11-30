package com.gridforge.race;

import com.badlogic.gdx.*;
import com.badlogic.gdx.files.FileHandle;
import com.badlogic.gdx.graphics.*;
import com.badlogic.gdx.graphics.g2d.*;
import com.badlogic.gdx.graphics.g2d.freetype.FreeTypeFontGenerator;
import com.badlogic.gdx.math.*;
import com.badlogic.gdx.utils.*;
import java.util.Locale;

public final class PitwallGame extends ApplicationAdapter implements InputProcessor {
    private final static int W=1600,H=800,VIEW_X=264,VIEW_Y=76,VIEW_W=1000,VIEW_H=465;
    private final static Color BG=c("121619"),PANEL=c("1d252a"),CARD=c("252e33"),LINE=c("37434a"),WHITE=c("f0f2f0"),GRAY=c("9eacb3"),DIM=c("73828b"),ORANGE=c("ff9d42"),GREEN=c("50cfa5"),YELLOW=c("f1cc61"),RED=c("ec6b62");
    private static Color c(String s){return Color.valueOf(s);}
    private final boolean preview;
    private SpriteBatch batch;private Texture pixel;private BitmapFont small,body,bold,big,hero;private final GlyphLayout glyph=new GlyphLayout();
    private final Array<Hit> hits=new Array<>();
    private final Matrix4 projection=new Matrix4().setToOrtho2D(0,0,W,H);
    private final Color[] tc=new Color[5],team=new Color[11];
    private JsonValue calendar;private FileHandle trackRoot;
    private RaceRenderer renderer;private Track track;private RaceSim race;
    private Preferences prefs;
    private int timingPage=0;private int screen=0,course=5,quality=2,driver=6,cam=0,speedIndex=0,format=1,previewStep=0,previewFrames=0;
    private int start1=1,start2=0,savedPoints=0,savedRaces=0,tab=0;
    private boolean weather=true,loading=false,doneRecorded=false;
    private float accumulator=0,fps=60,clock=0;private String radio="";
    private static final int[] SPEEDS={0,1,2,4,8,16};
    private static final String[] QUAL={"BALANCED","HIGH","ULTRA"};
    private static class Hit{float x,y,w,h;Runnable action;Hit(float x,float y,float w,float h,Runnable a){this.x=x;this.y=y;this.w=w;this.h=h;action=a;}}
    public PitwallGame(boolean preview){this.preview=preview;}
    @Override public void create(){
        batch=new SpriteBatch(4096);batch.setProjectionMatrix(projection);
        Pixmap p=new Pixmap(1,1,Pixmap.Format.RGBA8888);p.setColor(Color.WHITE);p.fill();pixel=new Texture(p);p.dispose();
        FreeTypeFontGenerator regular=new FreeTypeFontGenerator(Gdx.files.internal("fonts/regular.ttf"));
        FreeTypeFontGenerator condensed=new FreeTypeFontGenerator(Gdx.files.internal("fonts/condensed.ttf"));
        small=font(regular,15);body=font(regular,19);bold=font(condensed,24);big=font(condensed,34);hero=font(condensed,55);regular.dispose();condensed.dispose();
        for(int i=0;i<5;i++)tc[i]=c(RaceSim.TYRE_COLORS[i]);for(int i=0;i<11;i++)team[i]=c(RaceSim.COLORS[i]);
        trackRoot=Gdx.files.internal("tracks");calendar=Track.read(trackRoot.child("calendar.track"));
        prefs=Gdx.app.getPreferences("gridforge-pitwall-v1");quality=prefs.getInteger("quality",2);course=prefs.getInteger("course",5);savedPoints=prefs.getInteger("points",0);savedRaces=prefs.getInteger("races",0);
        Gdx.input.setInputProcessor(this);Gdx.input.setCatchKey(Input.Keys.BACK,true);
        if(preview){course=5;quality=2;format=0;}
    }
    private BitmapFont font(FreeTypeFontGenerator gen,int size){FreeTypeFontGenerator.FreeTypeFontParameter p=new FreeTypeFontGenerator.FreeTypeFontParameter();p.size=size;p.minFilter=Texture.TextureFilter.Linear;p.magFilter=Texture.TextureFilter.Linear;p.characters=FreeTypeFontGenerator.DEFAULT_CHARS+"°•–—";return gen.generateFont(p);}
    private void start(){
        loading=true;
        Gdx.app.postRunnable(()->{
            track=new Track(trackRoot,calendar.get(course).getString("key"));
            if(renderer==null)renderer=new RaceRenderer();
            renderer.load(track);race=new RaceSim(track,format==0?Math.min(12,track.laps):format==1?track.laps:Math.max(15,track.laps/2),start1,start2,weather,27+course);
            screen=1;tab=0;speedIndex=0;driver=6;cam=0;accumulator=0;doneRecorded=false;loading=false;radio=race.radio;
            prefs.putInteger("course",course).flush();
        });
    }
    @Override public void render(){
        float dt=Math.min(.15f,Gdx.graphics.getDeltaTime());clock+=dt;fps=MathUtils.lerp(fps,1/Math.max(.001f,dt),.04f);
        if(screen==1&&race!=null){
            if(speedIndex>0&&!race.complete){accumulator+=dt*SPEEDS[speedIndex];int ticks=0;while(accumulator>=.1f&&ticks++<40){race.tick(.1f);accumulator-=.1f;}}
            if(race.complete&&!doneRecorded){int[] pt={25,18,15,12,10,8,6,4,2,1};for(int i:new int[]{6,7})if(race.rank(i)<=10)savedPoints+=pt[race.rank(i)-1];savedRaces++;prefs.putInteger("points",savedPoints).putInteger("races",savedRaces).flush();doneRecorded=true;speedIndex=0;}
        }
        Gdx.gl.glDepthMask(true);Gdx.gl.glClearColor(BG.r,BG.g,BG.b,1);Gdx.gl.glClear(GL20.GL_COLOR_BUFFER_BIT|GL20.GL_DEPTH_BUFFER_BIT);
        if(screen==1&&tab==0&&renderer!=null){
            int bw=Gdx.graphics.getBackBufferWidth(),bh=Gdx.graphics.getBackBufferHeight();
            renderer.render(race,driver,cam,quality,MathUtils.clamp(accumulator/.1f,0,1),VIEW_X*bw/W,(H-VIEW_Y-VIEW_H)*bh/H,VIEW_W*bw/W,VIEW_H*bh/H,dt);
        }
        Gdx.gl.glDisable(GL20.GL_DEPTH_TEST);Gdx.gl.glDisable(GL20.GL_CULL_FACE);batch.setProjectionMatrix(projection);batch.begin();hits.clear();
        if(screen==0)home();else raceBoard();
        if(loading){rect(0,0,W,H,new Color(.03f,.04f,.05f,.9f));txt(hero,"PREPARING THE CIRCUIT",800,346,WHITE,0);txt(body,"Building terrain, surface geometry and car rigs...",800,420,GRAY,0);}
        batch.end();
        if(preview)previewFrame();
    }
    private void previewFrame(){
        previewFrames++;
        if(previewStep==0&&previewFrames>24){capture("native-home.png");previewStep=1;previewFrames=0;start();}
        else if(previewStep==1&&screen==1&&previewFrames>58){for(int i=0;i<440;i++)race.tick(.1f);previewStep=2;previewFrames=0;}
        else if(previewStep==2&&previewFrames>40){capture("native-race.png");tab=1;previewStep=3;previewFrames=0;}
        else if(previewStep==3&&previewFrames>12){capture("native-strategy.png");tab=2;previewStep=4;previewFrames=0;}
        else if(previewStep==4&&previewFrames>12){capture("native-timing.png");Gdx.app.exit();}
    }
    private void capture(String name){Pixmap pix=Pixmap.createFromFrameBuffer(0,0,Gdx.graphics.getBackBufferWidth(),Gdx.graphics.getBackBufferHeight());PixmapIO.writePNG(Gdx.files.local("../native/"+name),pix,6,true);pix.dispose();}
    private void rect(float x,float y,float w,float h,Color color){batch.setColor(color);batch.draw(pixel,x,H-y-h,w,h);batch.setColor(Color.WHITE);}
    private void outline(float x,float y,float w,float h,Color color){rect(x,y,w,1,color);rect(x,y+h-1,w,1,color);rect(x,y,1,h,color);rect(x+w-1,y,1,h,color);}
    private void line(float x,float y,float x2,float y2,float width,Color col){float dx=x2-x,dy=y2-y;batch.setColor(col);batch.draw(pixel,x,H-y-width/2,0,width/2,(float)Math.sqrt(dx*dx+dy*dy),width,1,1,MathUtils.atan2(-dy,dx)*MathUtils.radiansToDegrees,0,0,1,1,false,false);batch.setColor(Color.WHITE);}
    private void txt(BitmapFont f,String s,float x,float y,Color col,int align){f.setColor(col);glyph.setText(f,s);float xx=align==0?x-glyph.width/2:align==1?x-glyph.width:x;f.draw(batch,glyph,xx,H-y);}
    private String f(float a){return String.format(Locale.ROOT,"%.1f",a);}
    private String time(float s){return s<=0?"--:--.---":String.format(Locale.ROOT,"%d:%06.3f",(int)(s/60),s%60);}
    private String elapsed(float s){return String.format(Locale.ROOT,"%02d:%02d",((int)s)/60,(int)s%60);}
    private void click(float x,float y,float w,float h,Runnable r){hits.add(new Hit(x,y,w,h,r));}
    private void button(String s,float x,float y,float w,float h,boolean active,Runnable r){rect(x,y,w,h,active?ORANGE:CARD);if(!active)outline(x,y,w,h,LINE);txt(body,s,x+w/2,y+(h-19)/2+1,active?BG:WHITE,0);click(x,y,w,h,r);}
    private void chip(String s,float x,float y,float w,Color color){rect(x,y,w,27,color);txt(small,s,x+w/2,y+6,BG,0);}
    private void tag(String s,float x,float y){txt(small,s.toUpperCase(Locale.ROOT),x,y,GRAY,-1);}
    private void header(String title,String sub){rect(0,0,W,66,PANEL);rect(0,0,9,66,ORANGE);txt(big,title,25,12,WHITE,-1);txt(small,sub,27,47,GRAY,-1);}
    private void home(){
        rect(0,0,W,H,BG);header("GRIDFORGE   /   PITWALL","2026  •  GRAND PRIX STRATEGY SIMULATOR");
        txt(body,"MANAGER  /  SEASON 01",1570,23,ORANGE,1);
        JsonValue v=calendar.get(course);
        rect(27,92,910,681,PANEL);tag("01   /   EVENT SELECTION",48,113);txt(hero,v.getString("name"),48,147,WHITE,-1);txt(bold,v.getString("location").toUpperCase(Locale.ROOT)+"   /   "+v.getString("country").toUpperCase(Locale.ROOT),50,217,GRAY,-1);
        button("‹   PREV",48,266,108,43,false,()->course=(course+calendar.size-1)%calendar.size);
        button("NEXT   ›",804,266,110,43,false,()->course=(course+1)%calendar.size);
        txt(bold,"ROUND "+(course+1)+"  /  "+calendar.size,482,276,WHITE,0);
        float x=50,y=335;for(int j=0;j<calendar.size;j++){int i=j;JsonValue vv=calendar.get(i);float xx=x+(i%5)*171, yy=y+(i/5)*67;rect(xx,yy,161,57,i==course?ORANGE:CARD);txt(small,String.format(Locale.ROOT,"%02d",i+1),xx+8,yy+5,i==course?BG:GRAY,-1);String name=vv.getString("location");txt(body,name,xx+8,yy+27,i==course?BG:WHITE,-1);click(xx,yy,161,57,()->course=i);}
        txt(bold,(format==0?Math.min(12,v.getInt("laps")):format==1?v.getInt("laps"):Math.max(15,v.getInt("laps")/2))+" LAPS   /   "+v.getInt("length")+" M",50,688,WHITE,-1);tag(v.getBoolean("survey")?"Telemetry-based line & terrain":"GPS line / estimated environment",50,731);
        rect(957,92,615,681,PANEL);tag("02   /   RACE CONFIGURATION",978,113);txt(big,"GRIDFORGE WORKS",978,145,WHITE,-1);
        txt(body,"D. Arman  #07     •     K. Ayala  #08",978,193,GRAY,-1);
        tag("RACE DISTANCE",978,242);
        for(int i=0;i<3;i++){int j=i;button(new String[]{"12 LAP","FULL GP","HALF GP"}[i],978+i*190,266,179,44,i==format,()->format=j);}
        tag("STARTING COMPOUNDS",978,331);
        for(int i=0;i<3;i++){int j=i;button(RaceSim.TYRES[i],978+i*190,355,179,43,start1==i,()->start1=j);button(RaceSim.TYRES[i],978+i*190,410,179,43,start2==i,()->start2=j);}
        tag("FORECAST",978,475);button(weather?"DYNAMIC WEATHER":"DRY SESSION",978,500,276,44,weather,()->weather=!weather);
        tag("GRAPHICS  /  60 FPS TARGET",978,568);
        for(int i=0;i<3;i++){int j=i;button(QUAL[i],978+i*190,590,179,44,i==quality,()->{quality=j;prefs.putInteger("quality",j).flush();});}
        txt(small,"Career results: "+savedRaces+" races  •  "+savedPoints+" points",978,651,GRAY,-1);
        rect(978,691,560,61,ORANGE);txt(big,"ENTER RACE WEEKEND   ›",1258,703,BG,0);click(978,691,560,61,this::start);
    }
    private void raceBoard(){
        int lap=Math.min(race.laps,Math.max(1,(int)race.leaderLap()+1));
        // The board uses one landscape composition with persistent driver commands.
        rect(0,0,W,68,PANEL);rect(0,0,7,68,ORANGE);txt(big,"PITWALL",22,11,WHITE,-1);tag("RACE CONTROL / LIVE",24,46);
        txt(bold,track.location.toUpperCase(Locale.ROOT)+"   /   "+track.country.toUpperCase(Locale.ROOT),269,10,WHITE,-1);
        txt(body,"LAP "+lap+" / "+race.laps+"     "+elapsed(race.time)+"     "+(race.wetness>.18f?"WET":"DRY")+" "+(int)race.trackTemp+"°C",269,40,GRAY,-1);
        int xx=672;for(int j=0;j<3;j++){int a=j;button(new String[]{"RACE","STRATEGY","TIMING"}[j],xx+j*103,19,96,36,tab==j,()->tab=a);}
        for(int j=0;j<SPEEDS.length;j++){int a=j;button(j==0?"II":SPEEDS[j]+"×",1000+j*58,19,53,36,speedIndex==j,()->speedIndex=a);}
        button("MENU",1360,19,78,36,false,()->{speedIndex=0;screen=0;});
        txt(small,QUAL[quality]+" / "+(int)fps+" FPS",1583,28,GRAY,1);
        timingTower();
        if(tab==0)raceView();else if(tab==1)strategy();else expandedTiming();
        sidePanel();
        driverCard(race.cars[6],264,551,650,222);driverCard(race.cars[7],924,551,650,222);
        rect(0,780,W,20,ORANGE);txt(small,race.complete?"CHEQUERED FLAG  /  SESSION COMPLETE":"GRIDFORGE     •     "+race.radio,20,782,BG,-1);
    }
    private void timingTower(){
        rect(12,76,242,697,PANEL);tag("POSITION  /  LIVE TIMING",24,87);rect(24,111,218,1,LINE);
        txt(small,"P",29,117,GRAY,-1);txt(small,"DRIVER",58,117,GRAY,-1);txt(small,"TYRE",153,117,GRAY,0);txt(small,"GAP",239,117,GRAY,1);
        for(int r=0;r<22;r++){
            int id=race.order[r];RaceSim.Car car=race.cars[id];float y=141+r*27.6f;
            rect(16,y,234,26,RaceSim.player(id)?c("2b424b"):r%2==0?CARD:PANEL);rect(16,y,4,26,team[id/2]);
            txt(body,String.format(Locale.ROOT,"%02d",r+1),27,y+2,WHITE,-1);txt(body,RaceSim.NAMES[id],58,y+2,WHITE,-1);
            rect(145,y+3,21,21,tc[car.tyre]);txt(small,RaceSim.TYRE_LETTERS[car.tyre],155.5f,y+5,BG,0);
            String gap=car.pit>=2?"PIT":r==0?"LEAD":car.finish>0?"FIN":"+"+f(car.gapLeader);
            txt(small,gap,239,y+5,car.pit>=2?ORANGE:GRAY,1);click(16,y,234,26,()->{driver=id;tab=0;});
        }
    }
    private void raceView(){
        rect(VIEW_X,VIEW_Y,VIEW_W,39,new Color(.08f,.11f,.13f,.86f));txt(small,"LIVE  /  CAMERA "+(cam+1),VIEW_X+15,VIEW_Y+10,WHITE,-1);
        RaceSim.Car car=race.cars[driver];chip("ONBOARD "+RaceSim.NAMES[driver],VIEW_X+164,VIEW_Y+6,160,team[driver/2]);
        for(int i=0;i<4;i++){int j=i;button(new String[]{"CHASE","TV","COCKPIT","AERIAL"}[i],VIEW_X+574+i*103,VIEW_Y+4,98,31,cam==i,()->cam=j);}
        rect(VIEW_X+13,VIEW_Y+51,196,107,new Color(.06f,.09f,.11f,.82f));
        txt(big,Math.round(car.speed*3.6f)+"",VIEW_X+24,VIEW_Y+60,WHITE,-1);tag("KM/H",VIEW_X+105,VIEW_Y+80);
        txt(small,car.straight?"AERO  /  STRAIGHT":"AERO  /  CORNER",VIEW_X+24,VIEW_Y+104,car.straight?GREEN:WHITE,-1);
        txt(small,car.boost?"BATTERY  /  BOOST":"BATTERY  /  "+Math.round(car.energy)+"%",VIEW_X+24,VIEW_Y+132,car.boost?ORANGE:GRAY,-1);
        float y=VIEW_Y+VIEW_H-38;rect(VIEW_X,y,VIEW_W,38,new Color(.08f,.10f,.12f,.9f));txt(body,"CAM "+(driver+1)+"  /  "+RaceSim.NAMES[driver]+"      "+RaceSim.TEAMS[driver/2]+"     P"+race.rank(driver),VIEW_X+15,y+7,WHITE,-1);
        txt(small,race.complete?"RACE FINISHED":"SECTOR "+(car.sector+1)+"   |   LAST LAP "+time(car.last),VIEW_X+VIEW_W-15,y+11,GRAY,1);
    }
    private void sidePanel(){
        rect(1274,76,300,465,PANEL);tag("CIRCUIT OVERVIEW",1284,89);map(1289,117,270,166);
        rect(1284,292,280,1,LINE);tag("RACE ENGINEER",1285,304);
        RaceSim.Car c=race.cars[driver];txt(bold,RaceSim.NAMES[driver],1285,325,WHITE,-1);txt(small,"GAP AHEAD",1285,361,GRAY,-1);txt(body,c.gapAhead>100?"CLEAR":f(c.gapAhead)+" s",1561,359,WHITE,1);
        txt(small,"PIT LOSS EST.",1285,389,GRAY,-1);txt(body,f(race.pitLoss())+" s",1561,387,WHITE,1);
        txt(small,"TYRE LIFE EST.",1285,417,GRAY,-1);txt(body,f(race.estimatedLife(c))+" laps",1561,415,race.estimatedLife(c)<3?ORANGE:WHITE,1);
        float rejoin=c.d-race.pitLoss()*Math.max(45,c.speed);int rank=1;for(RaceSim.Car a:race.cars)if(a.id!=c.id&&a.d>rejoin)rank++;
        txt(small,"REJOIN PROJECTION",1285,445,GRAY,-1);txt(body,"P"+rank,1561,443,ORANGE,1);
        txt(small,"FORECAST",1285,475,GRAY,-1);String fc=race.wetness>.17f?"WET "+(int)(race.wetness*100)+"%":race.changingWeather&&race.leaderLap()<race.weatherETA?"RAIN L"+(int)race.weatherETA:"DRY";txt(body,fc,1561,473,WHITE,1);
        txt(small,"SIMULATED PIT WALL ESTIMATES",1285,511,DIM,-1);
    }
    private void map(float x,float y,float w,float h){
        float mnX=Float.MAX_VALUE,mxX=-mnX,mnZ=mnX,mxZ=-mnX;
        for(Vector3 p:track.path){mnX=Math.min(mnX,p.x);mxX=Math.max(mxX,p.x);mnZ=Math.min(mnZ,p.z);mxZ=Math.max(mxZ,p.z);}
        float scale=Math.min(w/(mxX-mnX),h/(mxZ-mnZ))*.91f,ox=x+(w-(mxX-mnX)*scale)/2,oy=y+(h-(mxZ-mnZ)*scale)/2;
        for(int i=0;i<track.n;i+=3){Vector3 a=track.path[i],b=track.path[(i+3)%track.n];line(ox+(a.x-mnX)*scale,oy+(a.z-mnZ)*scale,ox+(b.x-mnX)*scale,oy+(b.z-mnZ)*scale,3.6f,GRAY);}
        Vector3 out=new Vector3();for(RaceSim.Car car:race.cars){track.point(car.d,out);float px=ox+(out.x-mnX)*scale,py=oy+(out.z-mnZ)*scale;rect(px-(RaceSim.player(car.id)?4:2.5f),py-(RaceSim.player(car.id)?4:2.5f),RaceSim.player(car.id)?8:5,RaceSim.player(car.id)?8:5,team[car.id/2]);}
    }
    private void meter(float x,float y,float w,String label,float value,String val,Color tint){tag(label,x,y);txt(small,val,x+w,y,WHITE,1);rect(x,y+22,w,5,LINE);rect(x,y+22,w*MathUtils.clamp(value,0,1),5,tint);}
    private void driverCard(RaceSim.Car car,float x,float y,float w,float h){
        rect(x,y,w,h,PANEL);rect(x,y,5,h,team[car.id/2]);rect(x+12,y+8,w-24,40,CARD);
        txt(bold,"P"+race.rank(car.id)+"   "+RaceSim.NAMES[car.id],x+22,y+16,WHITE,-1);txt(small,"#0"+(car.id+1),x+231,y+20,GRAY,-1);
        button("FOCUS",x+w-110,y+10,88,35,driver==car.id,()->{driver=car.id;tab=0;});
        float yy=y+59;meter(x+15,yy,190,"TYRE "+RaceSim.TYRE_LETTERS[car.tyre],car.wear/100,Math.round(car.wear)+"%  "+Math.round(car.temp)+"°C",tc[car.tyre]);
        meter(x+220,yy,190,"FUEL",car.fuel/(race.laps*race.fuelPerLap*1.055f+1.4f),(race.fuelDelta(car)>=0?"+":"")+f(race.fuelDelta(car))+" LAPS",race.fuelDelta(car)<0?RED:GREEN);
        meter(x+425,yy,208,"BATTERY",car.energy/100,Math.round(car.energy)+"%",GREEN);
        float row=y+98;tag("PACE",x+15,row+10);
        for(int j=0;j<5;j++){int k=j;button(RaceSim.PACE[j],x+82+j*71,row,68,30,j==car.pace,()->car.pace=k);}
        tag("FUEL",x+15,row+45);for(int j=0;j<3;j++){int k=j;button(RaceSim.FUEL[j],x+82+j*71,row+35,68,30,j==car.fuelMode,()->car.fuelMode=k);}
        tag("ERS",x+310,row+45);for(int j=0;j<3;j++){int k=j;button(RaceSim.ENERGY[j],x+354+j*89,row+35,85,30,j==car.energyMode,()->car.energyMode=k);}
        tag("BOX",x+15,row+83);for(int j=0;j<5;j++){int k=j;float bx=x+82+j*46;rect(bx,row+72,42,32,car.nextTyre==j?tc[j]:CARD);outline(bx,row+72,42,32,tc[j]);txt(body,RaceSim.TYRE_LETTERS[j],bx+21,row+78,car.nextTyre==j?BG:tc[j],0);click(bx,row+72,42,32,()->car.nextTyre=k);}
        button(car.pit==1?"CANCEL BOX":car.pit>=2?"PIT ACTIVE":"BOX THIS LAP",x+330,row+72,302,32,car.pit==1,()->race.callPit(car.id));
    }
    private void strategy(){
        rect(264,76,1000,465,PANEL);txt(big,"STRATEGY ROOM",283,91,WHITE,-1);tag("STINT PROJECTIONS  /  CURRENT WEAR & WEATHER",286,137);
        float left=420,width=810;for(int l=0;l<=race.laps;l+=Math.max(1,race.laps/10)){float xx=left+width*l/race.laps;line(xx,184,xx,418,1,LINE);txt(small,"L"+l,xx,164,GRAY,0);}
        for(int i=0;i<2;i++){
            RaceSim.Car c=race.cars[6+i];float yy=198+i*112;txt(bold,RaceSim.NAMES[c.id],285,yy+10,WHITE,-1);txt(small,"P"+race.rank(c.id)+"  /  "+c.stops+" STOP",285,yy+43,GRAY,-1);
            for(int j=0;j<c.stints;j++){float start=c.stintLap[j],end=j+1<c.stints?c.stintLap[j+1]:Math.max(0,c.d/track.length);rect(left+width*start/race.laps,yy,width*Math.max(0,end-start)/race.laps,39,tc[c.stintTyres[j]]);}
            float now=Math.max(0,c.d/track.length),life=Math.min(race.laps-now,race.estimatedLife(c));float bx=left+width*now/race.laps,bw=width*Math.max(0,life)/race.laps;rect(bx,yy,bw,39,new Color(tc[c.tyre].r*.55f,tc[c.tyre].g*.55f,tc[c.tyre].b*.55f,1));
            if(bw>90)txt(body,"CURRENT "+RaceSim.TYRE_LETTERS[c.tyre],bx+bw/2,yy+9,WHITE,0);
            float future=left+width*(now+life)/race.laps;rect(future,yy,Math.max(0,left+width-future),39,CARD);outline(future,yy,Math.max(0,left+width-future),39,LINE);
            if(left+width-future>75)txt(body,"NEXT "+RaceSim.TYRE_LETTERS[c.nextTyre],(future+left+width)/2,yy+9,GRAY,0);
            txt(small,"EST. BOX LAP "+Math.min(race.laps,Math.max(c.lap+1,(int)Math.ceil(now+life)))+"  /  PIT DELTA "+f(race.pitLoss())+"s  /  CURRENT TYRE "+Math.round(c.wear)+"%",left,yy+51,GRAY,-1);
        }
        float current=left+width*Math.min(race.laps,race.leaderLap())/race.laps;line(current,181,current,417,2,ORANGE);rect(281,437,966,87,CARD);
        tag("WEATHER WINDOW",295,451);txt(body,race.changingWeather?"Rain risk from lap "+(int)race.weatherETA+"; monitor grip and switch compounds as conditions change.":"Stable dry forecast for the entire session.",295,473,WHITE,-1);
        txt(small,"Stint projections update live; next compound can be selected on either driver card.",295,500,GRAY,-1);
    }
    private void expandedTiming(){
        rect(264,76,1000,465,PANEL);txt(big,"TIMING ANALYSIS",283,90,WHITE,-1);tag("GAP / INTERVAL / BEST / LAST / SECTORS",285,137);button("P1–11",1050,95,90,33,timingPage==0,()->timingPage=0);button("P12–22",1145,95,99,33,timingPage==1,()->timingPage=1);
        String[] heads={"POS","DRIVER","GAP","INTERVAL","LAST","BEST","S1","S2","S3","TYRE"};float[] xs={285,338,462,550,643,755,866,947,1028,1115};
        for(int j=0;j<heads.length;j++)txt(small,heads[j],xs[j],162,GRAY,-1);
        for(int r=0;r<11;r++){int id=race.order[r+timingPage*11];RaceSim.Car c=race.cars[id];float y=187+r*29.6f;rect(279,y,969,28,RaceSim.player(id)?c("2b424b"):r%2==0?CARD:PANEL);rect(279,y,3,27,team[id/2]);
            String[] row={""+(r+1+timingPage*11),RaceSim.NAMES[id],r==0?"LEAD":"+"+f(c.gapLeader),r==0?"--":"+"+f(c.interval),time(c.last),time(c.best),c.sectors[0]>0?f(c.sectors[0]):"--",c.sectors[1]>0?f(c.sectors[1]):"--",c.sectors[2]>0?f(c.sectors[2]):"--",RaceSim.TYRE_LETTERS[c.tyre]+" "+Math.round(c.wear)+"%"};
            for(int j=0;j<row.length;j++)txt(small,row[j],xs[j],y+6,j==9?tc[c.tyre]:WHITE,-1);
        }
    }
    @Override public boolean touchDown(int x,int y,int pointer,int button){if(loading)return true;float xx=x*W/(float)Gdx.graphics.getWidth(),yy=y*H/(float)Gdx.graphics.getHeight();for(int i=hits.size-1;i>=0;i--){Hit h=hits.get(i);if(xx>=h.x&&xx<h.x+h.w&&yy>=h.y&&yy<h.y+h.h){h.action.run();return true;}}return false;}
    @Override public boolean keyDown(int key){if(key==Input.Keys.BACK||key==Input.Keys.ESCAPE){if(screen==1){screen=0;speedIndex=0;}else Gdx.app.exit();return true;}if(screen==1&&key==Input.Keys.SPACE){speedIndex=speedIndex==0?1:0;return true;}return false;}
    @Override public boolean keyUp(int k){return false;}@Override public boolean keyTyped(char c){return false;}@Override public boolean touchUp(int x,int y,int ptr,int btn){return false;}@Override public boolean touchCancelled(int x,int y,int ptr,int btn){return false;}@Override public boolean touchDragged(int x,int y,int ptr){return false;}@Override public boolean mouseMoved(int x,int y){return false;}@Override public boolean scrolled(float x,float y){return false;}
    @Override public void pause(){speedIndex=0;}
    @Override public void dispose(){if(renderer!=null)renderer.dispose();batch.dispose();pixel.dispose();small.dispose();body.dispose();bold.dispose();big.dispose();hero.dispose();}
}
