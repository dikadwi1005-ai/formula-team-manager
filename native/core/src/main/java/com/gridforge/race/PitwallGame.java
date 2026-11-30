package com.gridforge.race;

import com.badlogic.gdx.*;
import com.badlogic.gdx.files.FileHandle;
import com.badlogic.gdx.graphics.*;
import com.badlogic.gdx.graphics.g2d.*;
import com.badlogic.gdx.graphics.g2d.freetype.FreeTypeFontGenerator;
import com.badlogic.gdx.graphics.glutils.FrameBuffer;
import com.badlogic.gdx.math.*;
import com.badlogic.gdx.utils.*;
import java.util.Locale;

public final class PitwallGame extends ApplicationAdapter implements InputProcessor {
    private static final int W=1600,H=800,VX=236,VY=92,VW=920,VH=464;
    private static final Color BG=c("0a0c0f"),PANEL=c("171c24"),CARD=c("222a35"),LINE=c("394454"),WHITE=c("f1f5f9"),GRAY=c("a0afbf"),DIM=c("64798c"),ACCENT=c("71e0cf"),ORANGE=c("ffab64"),GREEN=c("65dea5"),YELLOW=c("f5cf67"),RED=c("ef7378"),BLUE=c("7ea8f3");
    private static final Color OVER=new Color(.035f,.06f,.095f,.88f);
    private static Color c(String s){return Color.valueOf(s);}
    private final boolean preview;private SpriteBatch batch;private Texture pixel;private BitmapFont tiny,small,body,bold,big,hero;private final GlyphLayout glyph=new GlyphLayout();
    private final Array<Hit> hits=new Array<>();private final Matrix4 projection=new Matrix4().setToOrtho2D(0,0,W,H);
    private final Color[] tc=new Color[5],team=new Color[11];private JsonValue calendar;private FileHandle root;
    private RaceRenderer renderer;private Track track;private RaceSim race;private Weekend weekend;
    private Preferences prefs;private FrameBuffer worldFbo;private int fboWidth,fboHeight;
    private int screen=0,homeTab=0,course=5,format=1,quality=2,tab=0,cameraDriver=6,controlDriver=6,camera=0,speed=0,preDriver=0,commandTab=0,timingMetric=0,timingPage=0;
    private int teamChoice=3,frameCap=60,renderScale=100,actualScale=100,savedRaces=0,savedPoints=0,previewStep=0,previewFrames=0;
    private boolean allEvents=false,teamPicker=false,weather=true,loading=false,recorded=false,settings=false,confirmLeave=false,adaptive=true,showFPS=true,autoPause=false,pausedOnBox=false;
    private float accumulator=0,fps=60,clock=0,scaleClock=0;private static final int[] SPEEDS={0,1,2,4,8,16};
    private static final String[] QUAL={"BALANCED","HIGH","ULTRA"};
    private static final String[] PREP={"Calendar","Car setup","Qualifying","Race plan"};
    private static final String[] NAV={"Race","Strategy","Timing","Telemetry","Director"};
    private static final String[] PACE={"SAVE","LIGHT","STANDARD","PUSH","ATTACK"};
    private static final String[] FUEL={"SAVE","BALANCED","PUSH"}, ENERGY={"HARVEST","BALANCED","DEPLOY"};
    private static class Hit{float x,y,w,h;Runnable action;Hit(float x,float y,float w,float h,Runnable a){this.x=x;this.y=y;this.w=w;this.h=h;action=a;}}
    public PitwallGame(boolean preview){this.preview=preview;}
    @Override public void create(){
        batch=new SpriteBatch(4096);batch.setProjectionMatrix(projection);
        Pixmap p=new Pixmap(1,1,Pixmap.Format.RGBA8888);p.setColor(Color.WHITE);p.fill();pixel=new Texture(p);p.dispose();
        FreeTypeFontGenerator regular=new FreeTypeFontGenerator(Gdx.files.internal("fonts/regular.ttf")),condensed=new FreeTypeFontGenerator(Gdx.files.internal("fonts/condensed.ttf"));
        tiny=font(regular,13);small=font(regular,16);body=font(regular,20);bold=font(condensed,25);big=font(condensed,36);hero=font(condensed,54);regular.dispose();condensed.dispose();
        for(int i=0;i<5;i++)tc[i]=c(RaceSim.TYRE_COLORS[i]);
        root=Gdx.files.internal("tracks");calendar=Track.read(root.child("calendar.track"));prefs=Gdx.app.getPreferences("gridforge-pitwall-v1");
        teamChoice=preview?3:MathUtils.clamp(prefs.getInteger("teamChoice",3),0,10);RaceSim.selectTeam(teamChoice);for(int i=0;i<11;i++)team[i]=c(RaceSim.COLORS[i]);
        quality=prefs.getInteger("quality",2);course=MathUtils.clamp(prefs.getInteger("course",5),0,calendar.size-1);
        frameCap=prefs.getInteger("frameCap",60);renderScale=prefs.getInteger("renderScale",100);actualScale=renderScale;adaptive=prefs.getBoolean("adaptive",true);showFPS=prefs.getBoolean("showFPS",true);autoPause=prefs.getBoolean("autoPause",false);
        savedPoints=prefs.getInteger("points",0);savedRaces=prefs.getInteger("races",0);
        Gdx.graphics.setForegroundFPS(frameCap);Gdx.input.setInputProcessor(this);Gdx.input.setCatchKey(Input.Keys.BACK,true);
        if(preview){course=5;quality=2;format=0;adaptive=false;actualScale=100;}
        prepare();
    }
    private BitmapFont font(FreeTypeFontGenerator gen,int size){FreeTypeFontGenerator.FreeTypeFontParameter p=new FreeTypeFontGenerator.FreeTypeFontParameter();p.size=size;p.minFilter=Texture.TextureFilter.Linear;p.magFilter=Texture.TextureFilter.Linear;p.characters=FreeTypeFontGenerator.DEFAULT_CHARS+"°•–—×";return gen.generateFont(p);}
    private int laps(){int n=calendar.get(course).getInt("laps");return format==0?Math.min(12,n):format==1?n:Math.max(15,n/2);}
    private void prepare(){track=new Track(root,calendar.get(course).getString("key"));weekend=new Weekend(track,laps(),weather);}
    private void chooseCourse(int n){if(course==n)return;course=n;prepare();prefs.putInteger("course",course).flush();}
    private void changeFormat(int n){format=n;prepare();}
    private void start(){
        loading=true;Gdx.app.postRunnable(()->{
            if(renderer==null)renderer=new RaceRenderer();renderer.load(track);
            race=new RaceSim(track,weekend.laps,weekend.drivers[0].compound[0],weekend.drivers[1].compound[0],weather,27+course);weekend.apply(race);
            screen=1;tab=0;speed=0;cameraDriver=controlDriver=6;camera=0;commandTab=0;accumulator=0;recorded=false;loading=false;settings=false;pausedOnBox=false;
        });
    }
    @Override public void render(){
        float measured=Gdx.graphics.getDeltaTime(),dt=Math.min(.2f,measured);clock+=dt;fps=MathUtils.lerp(fps,1/Math.max(.001f,measured),.04f);
        if(screen==1&&race!=null){
            if(speed>0&&!race.complete&&!settings&&!confirmLeave){accumulator+=dt*SPEEDS[speed];int ticks=0;while(accumulator>=.1f&&ticks++<40){weekend.update(race);race.tick(.1f);accumulator-=.1f;
                if(autoPause&&!pausedOnBox&&(race.cars[6].pit==1||race.cars[7].pit==1)){pausedOnBox=true;speed=0;accumulator=0;break;}}
            }
            if(race.cars[6].pit!=1&&race.cars[7].pit!=1)pausedOnBox=false;
            if(race.complete&&!recorded){int[] p={25,18,15,12,10,8,6,4,2,1};for(int i:new int[]{6,7})if(race.rank(i)<=10)savedPoints+=p[race.rank(i)-1];savedRaces++;prefs.putInteger("points",savedPoints).putInteger("races",savedRaces).flush();recorded=true;speed=0;}
        }
        if(screen==1&&tab==0&&!settings&&!confirmLeave&&renderer!=null){
            if(adaptive){scaleClock+=dt;if(scaleClock>3){scaleClock=0;if(fps<frameCap*.82f)actualScale=Math.max(55,actualScale-10);else if(fps>frameCap*.97f)actualScale=Math.min(renderScale,actualScale+5);}}else actualScale=renderScale;
            int targetW=Math.max(320,(int)(Gdx.graphics.getBackBufferWidth()*VW/(float)W*actualScale/100f)),targetH=Math.max(160,(int)(Gdx.graphics.getBackBufferHeight()*VH/(float)H*actualScale/100f));
            if(worldFbo==null||targetW!=fboWidth||targetH!=fboHeight){if(worldFbo!=null)worldFbo.dispose();worldFbo=new FrameBuffer(Pixmap.Format.RGBA8888,targetW,targetH,true);fboWidth=targetW;fboHeight=targetH;worldFbo.getColorBufferTexture().setFilter(Texture.TextureFilter.Linear,Texture.TextureFilter.Linear);}
            worldFbo.begin();Gdx.gl.glDepthMask(true);renderer.render(race,cameraDriver,camera,quality,speed==0?1:MathUtils.clamp(accumulator/.1f,0,1),0,0,fboWidth,fboHeight,dt);worldFbo.end();
        }
        Gdx.gl.glViewport(0,0,Gdx.graphics.getBackBufferWidth(),Gdx.graphics.getBackBufferHeight());Gdx.gl.glDepthMask(true);Gdx.gl.glClearColor(BG.r,BG.g,BG.b,1);Gdx.gl.glClear(GL20.GL_COLOR_BUFFER_BIT|GL20.GL_DEPTH_BUFFER_BIT);
        Gdx.gl.glDisable(GL20.GL_DEPTH_TEST);Gdx.gl.glDisable(GL20.GL_CULL_FACE);batch.setProjectionMatrix(projection);batch.begin();hits.clear();
        if(screen==0)home();else raceScreen();
        if(settings)settingsOverlay();if(confirmLeave)leaveOverlay();if(teamPicker)teamOverlay();
        if(loading){hits.clear();rect(0,0,W,H,OVER);txt(hero,"PREPARING THE GRID",800,340,WHITE,0);txt(body,"Loading circuit and 2026 car rigs",800,410,GRAY,0);}
        batch.end();if(preview)previewFrame();
    }
    private void previewFrame(){
        previewFrames++;
        if(previewStep==0&&previewFrames>18){capture("native-home.png");teamPicker=true;previewStep=20;previewFrames=0;}
        else if(previewStep==20&&previewFrames>8){capture("native-team.png");teamPicker=false;homeTab=1;weekend.practice();previewStep=1;previewFrames=0;}
        else if(previewStep==1&&previewFrames>8){capture("native-setup.png");homeTab=2;weekend.qualify();previewStep=2;previewFrames=0;}
        else if(previewStep==2&&previewFrames>8){capture("native-qualifying.png");homeTab=3;previewStep=3;previewFrames=0;}
        else if(previewStep==3&&previewFrames>8){capture("native-preparation.png");settings=true;previewStep=4;previewFrames=0;}
        else if(previewStep==4&&previewFrames>8){capture("native-settings.png");settings=false;previewStep=5;previewFrames=0;start();}
        else if(previewStep==5&&screen==1&&previewFrames>25){for(int i=0;i<10000&&race.cars[6].lap<3;i++){weekend.update(race);race.tick(.1f);}previewStep=6;previewFrames=0;}
        else if(previewStep==6&&previewFrames>25){capture("native-race.png");commandTab=1;previewStep=7;previewFrames=0;}
        else if(previewStep==7&&previewFrames>5){capture("native-tactics.png");tab=1;previewStep=8;previewFrames=0;}
        else if(previewStep==8&&previewFrames>8){capture("native-strategy.png");tab=2;previewStep=9;previewFrames=0;}
        else if(previewStep==9&&previewFrames>8){capture("native-timing.png");tab=3;previewStep=10;previewFrames=0;}
        else if(previewStep==10&&previewFrames>8){capture("native-telemetry.png");tab=4;previewStep=11;previewFrames=0;}
        else if(previewStep==11&&previewFrames>8){capture("native-director.png");tab=0;commandTab=3;previewStep=12;previewFrames=0;}
        else if(previewStep==12&&previewFrames>18){capture("native-dual.png");Gdx.app.exit();}
    }
    private void capture(String name){Pixmap p=Pixmap.createFromFrameBuffer(0,0,Gdx.graphics.getBackBufferWidth(),Gdx.graphics.getBackBufferHeight());PixmapIO.writePNG(Gdx.files.local("../native/"+name),p,6,true);p.dispose();}
    private void rect(float x,float y,float w,float h,Color col){if(w<=0||h<=0)return;batch.setColor(col);batch.draw(pixel,x,H-y-h,w,h);batch.setColor(Color.WHITE);}
    private void outline(float x,float y,float w,float h,Color col){rect(x,y,w,1,col);rect(x,y+h-1,w,1,col);rect(x,y,1,h,col);rect(x+w-1,y,1,h,col);}
    private void line(float x,float y,float x2,float y2,float width,Color col){float dx=x2-x,dy=y2-y;batch.setColor(col);batch.draw(pixel,x,H-y-width/2,0,width/2,(float)Math.sqrt(dx*dx+dy*dy),width,1,1,MathUtils.atan2(-dy,dx)*MathUtils.radiansToDegrees,0,0,1,1,false,false);batch.setColor(Color.WHITE);}
    private void txt(BitmapFont f,String s,float x,float y,Color col,int align){f.setColor(col);glyph.setText(f,s);float xx=align==0?x-glyph.width/2:align==1?x-glyph.width:x;f.draw(batch,glyph,xx,H-y);}
    private void fit(BitmapFont a,BitmapFont b,String s,float x,float y,float width,Color col){glyph.setText(a,s);txt(glyph.width<=width?a:b,s,x,y,col,-1);}
    private String f(float a){return String.format(Locale.ROOT,"%.1f",a);}
    private String gap(float a){return a>120?"+2m":String.format(Locale.ROOT,"+%.2f",a);}
    private String time(float s){return s<=0?"– : –":String.format(Locale.ROOT,"%d:%06.3f",(int)(s/60),s%60);}
    private String elapsed(float s){return String.format(Locale.ROOT,"%02d:%02d",((int)s)/60,(int)s%60);}
    private void click(float x,float y,float w,float h,Runnable r){hits.add(new Hit(x,y,w,h,r));}
    private void btn(String s,float x,float y,float w,float h,boolean active,Runnable r){rect(x,y,w,h,active?ACCENT:CARD);if(!active)outline(x,y,w,h,LINE);txt(w<86?small:body,s,x+w/2,y+(h-(w<86?16:20))/2+1,active?BG:WHITE,0);click(x,y,w,h,r);}
    private void primary(String s,float x,float y,float w,float h,Runnable r){rect(x,y,w,h,ACCENT);rect(x,y,6,h,WHITE);txt(bold,s,x+w/2,y+(h-25)/2,BG,0);click(x,y,w,h,r);}
    private void tag(String s,float x,float y){txt(small,s.toUpperCase(Locale.ROOT),x,y,GRAY,-1);}
    private void separator(float x,float y,float w){rect(x,y,w,1,LINE);}
    private void pill(String s,float x,float y,float w,Color col){rect(x,y,w,30,col);txt(small,s,x+w/2,y+7,BG,0);}
    private void tyre(int k,float x,float y,float size){
        rect(x,y,size,size,BG);outline(x+1,y+1,size-2,size-2,tc[k]);rect(x+3,y+3,3,size-6,tc[k]);
        txt(size>=31?body:small,RaceSim.TYRE_LETTERS[k],x+size*.57f,y+(size-(size>=31?20:16))/2,tc[k],0);
    }
    private void mark(int id,float x,float y,float size){
        Color t=team[id];rect(x,y,size,size,c("11161c"));rect(x,y,3,size,t);
        int bars=2+id%3;for(int b=0;b<bars;b++){float sx=x+6+b*(size-10)/bars;line(sx,y+size-5,sx+5+(id%2)*2,y+5,2.6f,t);}
    }
    private Color flagColor(){return race.control.flag==RaceControl.GREEN?GREEN:YELLOW;}
    private String advice(RaceSim.Car a){
        if(race.wetness>.68f&&a.tyre!=4)return "Full wet tyre crossover";
        if(race.wetness>.21f&&a.tyre<3)return "Consider intermediates";
        if(race.wetness<.10f&&a.tyre>=3)return "Slicks are quicker now";
        if(a.wear<34)return "Tyre cliff approaching";
        if(race.fuelDelta(a)<-.15f)return "Fuel save recommended";
        if(race.control.flag==RaceControl.VSC&&a.wear<72)return "Reduced pit-loss opportunity";
        if(a.gapAhead<1.0f&&a.energy>45)return "Deploy to challenge ahead";
        return "Maintain target pace";
    }
    private void metric(String label,String value,float x,float y,float w,Color col){tag(label,x,y);txt(big,value,x,y+24,col,-1);}
    private void bar(float x,float y,float w,float val,Color col){rect(x,y,w,7,LINE);rect(x,y,w*MathUtils.clamp(val,0,1),7,col);}
    private void labelValue(String a,String b,float x,float y,float w,Color col){txt(small,a,x,y,GRAY,-1);txt(body,b,x+w,y-2,col,1);}
    private void driverSwitch(float x,float y,float w,int idx,java.util.function.IntConsumer action){for(int i=0;i<2;i++){int j=i;float bx=x+i*(w/2+4);float bw=w/2-4;rect(bx,y,bw,45,idx==i?ACCENT:CARD);rect(bx,y,5,45,team[3]);txt(bold,RaceSim.NAMES[6+i],bx+15,y+10,idx==i?BG:WHITE,-1);txt(small,"#"+RaceSim.NUMBERS[6+i],bx+bw-13,y+15,idx==i?BG:GRAY,1);click(bx,y,bw,45,()->action.accept(j));}}
    private void home(){
        rect(0,0,W,H,BG);rect(0,0,W,78,PANEL);rect(0,0,8,78,ACCENT);txt(big,"GRIDFORGE   /   MOTORSPORT",27,13,WHITE,-1);tag("SEASON 2026    •    WEEKEND OPERATIONS",30,53);
        btn("SETTINGS",1410,18,166,46,false,()->settings=true);
        rect(20,96,260,683,PANEL);tag("RACE WEEKEND",37,114);
        String[] descriptions={"Choose event","Practice & balance","Set the grid","Plan the race"};
        for(int i=0;i<4;i++){int j=i;float y=151+i*88;rect(30,y,240,78,homeTab==i?CARD:PANEL);if(homeTab==i)rect(30,y,5,78,ACCENT);txt(small,String.format(Locale.ROOT,"%02d",i+1),46,y+11,homeTab==i?ACCENT:GRAY,-1);txt(bold,PREP[i],80,y+9,WHITE,-1);txt(small,descriptions[i],46,y+43,GRAY,-1);click(30,y,240,78,()->homeTab=j);}
        separator(38,513,222);tag("YOUR TEAM",37,528);rect(36,550,228,37,CARD);rect(36,550,4,37,team[3]);fit(bold,small,RaceSim.TEAM_NAMES[3],47,556,177,WHITE);txt(body,">",253,557,ACCENT,1);click(36,550,228,37,()->teamPicker=true);txt(body,RaceSim.NAMES[6],37,596,WHITE,-1);txt(body,RaceSim.NAMES[7],37,625,WHITE,-1);tag("SEASON RESULTS",37,655);txt(big,savedPoints+" PTS",37,678,ACCENT,-1);txt(body,savedRaces+" races completed",37,728,GRAY,-1);
        if(homeTab==0)calendarScreen();else if(homeTab==1)setupScreen();else if(homeTab==2)qualifyingScreen();else planScreen(false);
    }
    private void calendarScreen(){
        rect(294,96,1285,683,PANEL);tag("ROUND "+String.format(Locale.ROOT,"%02d",course+1)+" / "+calendar.size,320,117);
        fit(hero,big,track.name,320,146,1115,WHITE);txt(body,track.location.toUpperCase(Locale.ROOT)+"  •  "+track.country.toUpperCase(Locale.ROOT),322,213,GRAY,-1);
        rect(321,247,493,265,CARD);tag("CIRCUIT PROFILE",337,264);drawMap(track,null,348,299,440,187);
        rect(826,247,727,265,CARD);metric("DISTANCE",f(track.length/1000)+" km",849,266,210,WHITE);metric("RACE LAPS",""+weekend.laps,1082,266,200,WHITE);metric("PIT LOSS EST.",f(weekend.pitLoss)+"s",1309,266,200,ACCENT);
        separator(846,339,685);tag("RACE DISTANCE",849,356);String[] formats={"12 LAPS","FULL GP","HALF GP"};for(int i=0;i<3;i++){int j=i;btn(formats[i],849+227*i,382,214,45,format==i,()->changeFormat(j));}
        tag("WEATHER",849,449);btn(weather?"VARIABLE":"DRY",1000,440,188,50,weather,()->{weather=!weather;prepare();});txt(small,track.surveyed?"Telemetry / terrain dataset":"GPS / estimated terrain",1529,457,GRAY,1);
        tag("SEASON CALENDAR",321,530);
        for(int i=0;i<calendar.size;i++){int j=i;float x=321+(i%5)*244,y=558+(i/5)*37;JsonValue v=calendar.get(i);rect(x,y,234,32,i==course?ACCENT:CARD);txt(small,String.format(Locale.ROOT,"%02d",i+1),x+10,y+8,i==course?BG:DIM,-1);fit(body,small,v.getString("location"),x+43,y+5,180,i==course?BG:WHITE);click(x,y,234,32,()->chooseCourse(j));}
        primary("NEXT  /  CAR SETUP",1279,744,273,30,()->homeTab=1);
    }
    private void setupScreen(){
        rect(294,96,1285,683,PANEL);tag("WEEKEND  /  PRACTICE",321,115);txt(hero,"Car balance & preparation",320,147,WHITE,-1);driverSwitch(320,220,1234,preDriver,j->preDriver=j);
        Weekend.Driver a=weekend.drivers[preDriver];rect(320,280,800,424,CARD);tag("ADJUST CAR SETUP",339,299);
        for(int i=0;i<5;i++){int k=i;float yy=339+i*62;txt(body,Weekend.SETUP[i],339,yy+11,WHITE,-1);btn("-",544,yy,53,45,false,()->weekend.tune(preDriver,k,-1));btn("+",1001,yy,53,45,false,()->weekend.tune(preDriver,k,1));float xx=613;for(int n=-2;n<=2;n++){rect(xx+(n+2)*75,yy+15,68,13,n==a.setup[i]?ACCENT:LINE);}txt(small,""+a.setup[i],810,yy+31,GRAY,0);}
        rect(1130,280,423,424,CARD);tag("DRIVER FEEDBACK",1151,299);txt(hero,Math.round(weekend.confidence(preDriver)*100)+"%",1151,335,ACCENT,-1);bar(1151,399,381,weekend.confidence(preDriver),ACCENT);txt(small,weekend.practiceDone?"Practice data collected":"Predicted setup confidence",1151,422,GRAY,-1);
        for(int i=0;i<5;i++)labelValue(Weekend.SETUP[i],weekend.practiceDone?weekend.feedback(preDriver,i):"Not tested",1151,467+i*34,381,weekend.practiceDone?WHITE:DIM);
        btn("RUN PRACTICE",320,718,265,45,false,weekend::practice);txt(small,"Simulated feedback changes qualifying pace",604,734,GRAY,-1);primary("NEXT  /  QUALIFYING",1264,715,290,52,()->{if(!weekend.practiceDone)weekend.practice();homeTab=2;});
    }
    private void qualifyingScreen(){
        rect(294,96,1285,683,PANEL);tag("WEEKEND  /  QUALIFYING",321,117);txt(hero,"Set the starting grid",320,146,WHITE,-1);
        btn(weekend.qualified?"RUN AGAIN":"SIMULATE QUALIFYING",1254,159,298,49,false,weekend::qualify);
        rect(321,224,1232,490,CARD);
        for(int page=0;page<2;page++){float x=340+page*608;String[] h={"POS","DRIVER","TEAM","BEST LAP","DELTA"};float[] xx={0,57,234,342,490};for(int i=0;i<h.length;i++)tag(h[i],x+xx[i],246);
            for(int r=0;r<11;r++){int pos=r+page*11,id=weekend.grid[pos];float y=279+r*37;rect(x-5,y,590,33,RaceSim.player(id)?c("294450"):r%2==0?PANEL:CARD);rect(x-5,y,4,33,team[id/2]);txt(body,String.format(Locale.ROOT,"%02d",pos+1),x+4,y+6,WHITE,-1);txt(body,RaceSim.NAMES[id],x+57,y+6,WHITE,-1);txt(small,RaceSim.TEAMS[id/2],x+234,y+9,GRAY,-1);txt(body,weekend.qualified?time(weekend.qualifying[id]):"– : –",x+342,y+6,WHITE,-1);txt(small,weekend.qualified?(pos==0?"POLE":gap(weekend.qualifying[id]-weekend.qualifying[weekend.grid[0]])):"—",x+490,y+9,weekend.qualified&&pos==0?ACCENT:GRAY,-1);}
        }
        txt(small,weekend.qualified?"Starting grid saved. Car balance and driver performance determined lap times.":"Simulate qualifying to determine grid positions.",321,742,GRAY,-1);
        primary("NEXT  /  RACE PLAN",1264,720,288,49,()->{if(!weekend.qualified)weekend.qualify();homeTab=3;});
    }
    private void planScreen(boolean live){
        float x=live?236:294,y=live?92:96,w=live?1343:1285,h=live?687:683;
        rect(x,y,w,h,PANEL);tag(live?"RACE CONTROL  /  STRATEGY EDITOR":"PRE-RACE  /  STRATEGY",x+24,y+17);
        txt(big,live?"Review and revise stint plans":"Build your race strategy",x+23,y+44,WHITE,-1);
        driverSwitch(x+24,y+94,w-48,preDriver,j->preDriver=j);
        Weekend.Driver a=weekend.drivers[preDriver];RaceSim.Car car=live?race.cars[6+preDriver]:null;int current=live?car.lap+1:0;float timelineX=x+28,timelineW=w-56;
        rect(x+24,y+153,w-48,120,CARD);tag("RACE STINTS    /    "+a.stops+" PLANNED STOPS",x+39,y+166);
        timeline(preDriver,timelineX+12,y+208,timelineW-24,34,live);if(weekend.weather){float wx=timelineX+12+(timelineW-24)*weekend.forecastLap/weekend.laps,ww=(timelineW-24)*.42f;rect(wx,y+191,ww,6,BLUE);txt(tiny,"RAIN RISK",wx+ww/2,y+188,WHITE,0);}
        float l=x+24,top=y+284;rect(l,top,w-48,220,CARD);
        String[] cols={"STINT","COMPOUND","START LAP","BOX LAP","WEAR AT END"};float[] px={l+15,l+121,l+345,l+550,l+853};for(int i=0;i<cols.length;i++)tag(cols[i],px[i],top+14);
        for(int j=0;j<=a.stops;j++){int k=j;float yy=top+47+j*40;rect(l+11,yy,w-70,36,j%2==0?PANEL:CARD);txt(body,"0"+(j+1),px[0],yy+6,WHITE,-1);
            tyre(a.compound[j],px[1],yy+3,30);txt(body,RaceSim.TYRES[a.compound[j]],px[1]+41,yy+6,WHITE,-1);
            if(!(live&&j<=a.planIndex)){btn(">",px[1]+166,yy+2,48,32,false,()->weekend.cycleTyre(preDriver,k,1));}
            txt(body,"L"+Math.max(1,a.boxLap[j]+(j==0?1:0)),px[2],yy+6,WHITE,-1);
            if(j<a.stops){int next=j+1;int lap=a.boxLap[next];if(!live||next>a.planIndex){btn("-",px[3],yy+2,46,32,false,()->weekend.moveStop(preDriver,next,-1,current));btn("+",px[3]+145,yy+2,46,32,false,()->weekend.moveStop(preDriver,next,1,current));}txt(body,"L"+lap,px[3]+94,yy+6,WHITE,0);}else txt(body,"FINISH",px[3]+94,yy+6,GRAY,0);
            float end=weekend.projectedWear(preDriver,j);txt(body,Math.round(end)+"%",px[4]+133,yy+6,end<25?RED:WHITE,1);bar(px[4],yy+15,77,end/100,end<25?RED:tc[a.compound[j]]);
        }
        float bottom=y+518;rect(l,bottom,w-48,83,CARD);
        if(!live){tag("STRATEGY PRESETS",l+15,bottom+12);for(int i=0;i<3;i++){int k=i;btn(Weekend.PRESETS[i],l+15+i*148,bottom+34,139,39,false,()->weekend.preset(preDriver,k));}
            tag("STOPS",l+482,bottom+12);btn("-",l+480,bottom+34,40,39,false,()->weekend.changeStops(preDriver,a.stops-1));txt(body,""+a.stops,l+543,bottom+43,WHITE,0);btn("+",l+567,bottom+34,40,39,false,()->weekend.changeStops(preDriver,a.stops+1));
            tag("FUEL MARGIN",l+653,bottom+12);btn("-",l+652,bottom+34,40,39,false,()->weekend.fuel(preDriver,-.5f));txt(body,(a.fuelMargin>=0?"+":"")+f(a.fuelMargin)+"L",l+751,bottom+43,WHITE,0);btn("+",l+807,bottom+34,40,39,false,()->weekend.fuel(preDriver,.5f));}
        else{metric("CURRENT TYRE",RaceSim.TYRES[car.tyre],l+15,bottom+10,230,tc[car.tyre]);metric("PIT LOSS",f(race.pitLoss())+"s",l+275,bottom+10,200,WHITE);metric("PIT DISTANCE",f(track.wrap(track.pitEntry-car.d)/1000)+" km",l+470,bottom+10,210,WHITE);metric("EXPECTED REJOIN","P"+rejoin(car),l+735,bottom+10,200,ACCENT);}
        btn(a.autoBox?"AUTO BOX: ON":"AUTO BOX: OFF",x+w-236,bottom+30,195,43,a.autoBox,()->a.autoBox=!a.autoBox);
        float footer=y+h-62;
        if(live){txt(small,"Edit future stops. Auto Box follows your plan.",x+28,footer+24,GRAY,-1);btn(speed==0?"RESUME":"PAUSE",x+w-430,footer+4,138,46,false,()->speed=speed==0?1:0);primary("RETURN TO RACE",x+w-280,footer+4,252,46,()->{tab=0;});}
        else{txt(small,"EST. RACE TIME   "+time(weekend.projectedTime(preDriver))+"   •   "+(!weekend.stockValid(preDriver)?"TYRE SET LIMIT EXCEEDED":weekend.dryRule(preDriver)?"COMPOUND PLAN VALID":"CHANGE DRY COMPOUND"),x+28,footer+24,weekend.dryRule(preDriver)&&weekend.stockValid(preDriver)?GRAY:ORANGE,-1);primary("ENTER GRAND PRIX",x+w-300,footer+4,272,46,this::start);}
    }
    private void timeline(int d,float x,float y,float w,float h,boolean live){
        Weekend.Driver a=weekend.drivers[d];int nn=weekend.laps;
        for(int j=0;j<=a.stops;j++){int start=a.boxLap[j],end=j==a.stops?nn:a.boxLap[j+1];float xx=x+w*start/nn,ww=w*(end-start)/nn;rect(xx,y,ww-2,h,tc[a.compound[j]]);if(ww>80)txt(body,RaceSim.TYRES[a.compound[j]],xx+ww/2,y+(h-20)/2,BG,0);}
        for(int n=0;n<=nn;n+=Math.max(1,nn/12)){float px=x+w*n/nn;rect(px,y+h+2,1,5,GRAY);txt(tiny,"L"+n,px,y+h+8,GRAY,0);}
        if(live){float lap=Math.min(nn,Math.max(0,race.cars[d+6].d/track.length));float xx=x+w*lap/nn;rect(xx-1,y-6,3,h+10,WHITE);}
    }
    private void raceScreen(){
        rect(0,0,W,78,PANEL);rect(0,0,8,78,ACCENT);txt(big,"PITWALL",22,11,WHITE,-1);tag("RACE CONTROL",24,52);
        int lap=Math.min(race.laps,Math.max(1,(int)race.leaderLap()+1));
        fit(bold,body,track.location.toUpperCase(Locale.ROOT)+"  /  GRAND PRIX",236,11,361,WHITE);
        txt(body,"LAP "+lap+" / "+race.laps+"   •   "+elapsed(race.time),236,45,GRAY,-1);
        for(int i=0;i<NAV.length;i++){int j=i;float x=608+i*105;rect(x,14,101,48,tab==i?CARD:PANEL);if(tab==i)rect(x,61,101,3,ACCENT);txt(small,NAV[i],x+50.5f,31,tab==i?ACCENT:WHITE,0);click(x,14,101,51,()->{tab=j;if(j==1||j==3)preDriver=controlDriver-6;});}
        btn("SETTINGS",1136,16,135,44,false,()->{speed=0;settings=true;});btn("EXIT",1280,16,85,44,false,()->{speed=0;confirmLeave=true;});
        pill(race.complete?"FINISHED":speed==0?"PAUSED":"LIVE",1376,21,95,race.complete?WHITE:speed==0?YELLOW:GREEN);
        if(showFPS)txt(small,Math.round(fps)+" FPS",1578,17,GRAY,1);
        txt(tiny,QUAL[quality]+" / "+actualScale+"%",1578,45,GRAY,1);
        tower();if(tab==0){raceView();engineer();commands();}else if(tab==1)planScreen(true);else if(tab==2)timing();else if(tab==3)telemetry();else director();
        rect(0,783,W,17,race.complete?WHITE:flagColor());txt(tiny,race.complete?"CHEQUERED FLAG  /  SESSION COMPLETE":race.control.label()+"  •  "+race.radio,18,785,BG,-1);click(0,783,W,17,()->tab=4);
    }
    private void tower(){
        rect(13,92,211,687,PANEL);tag("LIVE TIMING",25,105);btn(new String[]{"GAP","INT","TYRE","BEST"}[timingMetric],139,99,73,34,false,()->timingMetric=(timingMetric+1)%4);
        txt(tiny,"POS",25,143,GRAY,-1);txt(tiny,"DRIVER",59,143,GRAY,-1);txt(tiny,"TYRE",152,143,GRAY,0);txt(tiny,new String[]{"GAP","INT","WEAR","BEST"}[timingMetric],214,143,GRAY,1);
        for(int r=0;r<22;r++){int id=race.order[r];RaceSim.Car car=race.cars[id];float y=162+r*27.35f;rect(17,y,203,25,id==cameraDriver?c("37586a"):RaceSim.player(id)?c("1c4249"):r%2==0?CARD:PANEL);rect(17,y,4,25,team[id/2]);
            txt(body,String.format(Locale.ROOT,"%02d",r+1),26,y+1,WHITE,-1);String[] n=RaceSim.NAMES[id].split(" ");String shortName=n[n.length-1].toUpperCase(Locale.ROOT);if(shortName.length()>5)shortName=shortName.substring(0,5);mark(id/2,60,y+3,20);txt(body,shortName.substring(0,Math.min(3,shortName.length())),86,y+1,WHITE,-1);tyre(car.tyre,139,y+3,21);
            String value=car.finish>0?"FIN":car.pit>=2?"PIT":timingMetric==0?(r==0?"LEAD":gap(car.gapLeader)):timingMetric==1?(r==0?"—":gap(car.interval)):timingMetric==2?Math.round(car.wear)+"%":car.best>0?f(car.best):"—";
            txt(tiny,value,214,y+6,car.pit>=2?ORANGE:WHITE,1);click(17,y,203,25,()->{cameraDriver=id;tab=0;if(RaceSim.player(id))controlDriver=id;});
        }
        txt(tiny,"TAP A DRIVER TO FOLLOW",118,766,DIM,0);
    }
    private void raceView(){
        if(worldFbo!=null){Texture t=worldFbo.getColorBufferTexture();batch.setColor(Color.WHITE);batch.draw(t,VX,H-VY-VH,VW,VH,0,0,t.getWidth(),t.getHeight(),false,true);}else rect(VX,VY,VW,VH,BG);
        RaceSim.Car a=race.cars[cameraDriver];rect(VX,VY,VW,51,OVER);rect(VX,VY,4,51,team[a.id/2]);txt(small,"CAMERA",VX+14,VY+8,GRAY,-1);txt(bold,RaceSim.NAMES[a.id],VX+14,VY+24,WHITE,-1);
        String[] cameras={"CHASE","TRACK","ONBOARD","AERIAL"};for(int i=0;i<4;i++){int j=i;btn(cameras[i],VX+505+i*101,VY+8,96,35,camera==i,()->camera=j);}
        if(race.control.flag!=RaceControl.GREEN){rect(VX+204,VY+61,300,34,YELLOW);txt(small,race.control.label(),VX+354,VY+70,BG,0);}
        rect(VX+13,VY+68,178,118,OVER);txt(small,"P"+race.rank(a.id)+"   •   "+RaceSim.TEAMS[a.id/2],VX+25,VY+79,WHITE,-1);
        txt(big,Math.round(a.speed*3.6f)+"",VX+25,VY+105,WHITE,-1);txt(small,"KM/H",VX+107,VY+123,GRAY,-1);
        txt(small,a.straight?"STRAIGHT MODE":"CORNER MODE",VX+25,VY+153,a.straight?ACCENT:GRAY,-1);
        if(a.boost)pill("BOOST",VX+13,VY+195,93,ORANGE);
        rect(VX,VY+VH-45,VW,45,OVER);
        txt(body,"S"+(a.sector+1)+"  /  LAST "+time(a.last),VX+13,VY+VH-31,WHITE,-1);
        txt(small,"SESSION SPEED",VX+390,VY+VH-28,GRAY,-1);for(int i=0;i<SPEEDS.length;i++){int j=i;btn(i==0?"II":SPEEDS[i]+"×",VX+521+i*64,VY+VH-40,60,35,speed==i,()->speed=j);}
    }
    private void engineer(){
        float y=568;rect(VX,y,VW,211,PANEL);
        rect(VX+10,y+10,258,190,CARD);tag("TRACK MAP  /  LIVE",VX+22,y+22);drawMap(track,race,VX+19,y+45,240,138);
        rect(VX+278,y+10,310,190,CARD);tag("TRACK CONDITIONS",VX+292,y+22);
        RaceSim.Car a=race.cars[controlDriver];labelValue("Track temp",Math.round(race.trackTemp)+"°C",VX+292,y+54,282,WHITE);
        labelValue("Surface",race.wetness>.18f?"Wet":"Dry",VX+292,y+82,282,race.wetness>.18f?BLUE:WHITE);
        labelValue("Water level",Math.round(race.wetness*100)+"%",VX+292,y+110,282,WHITE);
        txt(tiny,weather?"RAIN RISK AT LAP "+Math.round(race.weatherETA):"CLEAR FOR THE SESSION",VX+292,y+148,weather?BLUE:GRAY,-1);
        bar(VX+292,y+170,282,race.wetness,BLUE);
        rect(VX+598,y+10,312,190,CARD);tag("ENGINEER  /  "+RaceSim.NAMES[a.id],VX+612,y+22);labelValue("Interval ahead",a.gapAhead>100?"Clear":f(a.gapAhead)+" s",VX+612,y+54,284,WHITE);
        labelValue("Pit loss estimate",f(race.pitLoss())+" s",VX+612,y+82,284,ACCENT);labelValue("Rejoin forecast","P"+rejoin(a),VX+612,y+110,284,WHITE);
        labelValue("Pit entry",f(track.wrap(track.pitEntry-a.d)/1000)+" km",VX+612,y+138,284,WHITE);
        fit(small,tiny,advice(a),VX+612,y+172,284,ACCENT);
    }
    private void drawMap(Track t,RaceSim sim,float x,float y,float w,float h){
        float minX=Float.MAX_VALUE,maxX=-minX,minZ=minX,maxZ=-minX;
        for(Vector3 p:t.path){minX=Math.min(minX,p.x);maxX=Math.max(maxX,p.x);minZ=Math.min(minZ,p.z);maxZ=Math.max(maxZ,p.z);}
        float scale=Math.min(w/(maxX-minX),h/(maxZ-minZ))*.94f,ox=x+(w-(maxX-minX)*scale)/2,oy=y+(h-(maxZ-minZ)*scale)/2;
        for(int i=0;i<t.n;i+=3){Vector3 a=t.path[i],b=t.path[(i+3)%t.n];Color sector=i<t.n/3?GRAY:i<2*t.n/3?c("899fba"):c("637b99");line(ox+(a.x-minX)*scale,oy+(a.z-minZ)*scale,ox+(b.x-minX)*scale,oy+(b.z-minZ)*scale,3.2f,sector);}
        Vector3 start=t.path[0];rect(ox+(start.x-minX)*scale-3,oy+(start.z-minZ)*scale-3,6,6,WHITE);
        if(sim!=null){Vector3 out=new Vector3();for(RaceSim.Car car:sim.cars){t.point(car.d,out);float px=ox+(out.x-minX)*scale,py=oy+(out.z-minZ)*scale,sz=RaceSim.player(car.id)?9:4.5f;rect(px-sz/2,py-sz/2,sz,sz,team[car.id/2]);if(car.id==cameraDriver)outline(px-sz/2-2,py-sz/2-2,sz+4,sz+4,WHITE);}}
    }
    private int rejoin(RaceSim.Car a){float d=a.d-race.pitLoss()*Math.max(45,a.speed);int r=1;for(RaceSim.Car car:race.cars)if(car.id!=a.id&&car.d>d)r++;return r;}
    private void commands(){
        float x=1168,y=92,w=411;rect(x,y,w,687,PANEL);tag("DRIVER COMMAND STATION",x+15,y+15);
        for(int i=0;i<2;i++){int id=i+6;RaceSim.Car a=race.cars[id];float xx=x+12+i*194,yy=y+44;rect(xx,yy,188,97,id==controlDriver?c("244c54"):CARD);rect(xx,yy,188,3,id==controlDriver?ACCENT:LINE);
            txt(big,"P"+race.rank(id),xx+11,yy+12,WHITE,-1);tyre(a.tyre,xx+146,yy+15,30);txt(bold,RaceSim.NAMES[id],xx+12,yy+51,WHITE,-1);txt(tiny,Math.round(a.wear)+"% TYRE   /   "+Math.round(a.energy)+"% ERS",xx+12,yy+78,GRAY,-1);click(xx,yy,188,97,()->{controlDriver=id;cameraDriver=id;});}
        RaceSim.Car a=race.cars[controlDriver];rect(x+12,y+151,w-24,74,CARD);
        float[] mp={x+23,x+153,x+282};String[] labs={"TYRE","FUEL Δ","BATTERY"};String[] vals={Math.round(a.wear)+"%",(race.fuelDelta(a)>=0?"+":"")+f(race.fuelDelta(a)),Math.round(a.energy)+"%"};
        float[] vs={a.wear/100,a.fuel/Math.max(1,a.startFuel),a.energy/100};Color[] colors={tc[a.tyre],race.fuelDelta(a)<0?RED:GREEN,ACCENT};
        for(int j=0;j<3;j++){tag(labs[j],mp[j],y+162);txt(bold,vals[j],mp[j],y+184,WHITE,-1);bar(mp[j],y+211,104,vs[j],colors[j]);}
        for(int i=0;i<4;i++){int j=i;btn(new String[]{"PACE","TACTICS","PIT","BOTH"}[i],x+12+i*98,y+237,94,43,i==commandTab,()->commandTab=j);}
        separator(x+12,y+290,w-24);float z=y+302;
        if(commandTab==0){
            tag("TYRE PACE",x+15,z);for(int i=0;i<5;i++){int j=i;float xx=x+13+i*77;rect(xx,z+25,73,51,a.pace==i?ACCENT:CARD);txt(tiny,PACE[i],xx+36.5f,z+45,a.pace==i?BG:WHITE,0);click(xx,z+25,73,51,()->a.pace=j);}
            tag("FUEL USE",x+15,z+87);for(int i=0;i<3;i++){int j=i;btn(FUEL[i],x+13+i*130,z+111,125,48,a.fuelMode==i,()->a.fuelMode=j);}
            tag("ELECTRIC ENERGY",x+15,z+174);for(int i=0;i<3;i++){int j=i;btn(ENERGY[i],x+13+i*130,z+198,125,48,a.energyMode==i,()->a.energyMode=j);}
            txt(small,"Tyre temp "+Math.round(a.temp)+"°C    Driver confidence "+Math.round(a.confidence*100)+"%",x+15,z+267,GRAY,-1);
            btn("PIT OPTIONS",x+13,z+297,383,45,a.pit==1,()->commandTab=2);
        }else if(commandTab==1){
            tag("OVERTAKE AGGRESSION",x+15,z);for(int i=0;i<3;i++){int j=i;btn(new String[]{"LOW","NORMAL","HIGH"}[i],x+13+i*130,z+25,125,49,a.attackMode==i,()->a.attackMode=j);}
            tag("DEFENDING",x+15,z+87);for(int i=0;i<3;i++){int j=i;btn(new String[]{"RARE","NORMAL","HARD"}[i],x+13+i*130,z+111,125,49,a.defendMode==i,()->a.defendMode=j);}
            tag("CAR MANAGEMENT",x+15,z+177);btn(a.avoidKerbs?"KERBS: AVOID":"KERBS: NORMAL",x+13,z+201,383,49,a.avoidKerbs,()->a.avoidKerbs=!a.avoidKerbs);
            btn(a.cleanAir?"CLEAN AIR: ON":"CLEAN AIR: OFF",x+13,z+257,383,49,a.cleanAir,()->a.cleanAir=!a.cleanAir);
            txt(tiny,"Conservative commands reduce tyre load but may cost pace.",x+15,z+319,GRAY,-1);
        }else if(commandTab==2){
            tag("TYRE COMPOUND",x+15,z);
            for(int i=0;i<5;i++){int j=i;float xx=x+13+i*77;rect(xx,z+26,73,57,a.nextTyre==i?tc[i]:CARD);outline(xx,z+26,73,57,tc[i]);txt(bold,RaceSim.TYRE_LETTERS[i],xx+36.5f,z+32,a.nextTyre==i?BG:tc[i],0);txt(tiny,a.tyreStock[i]+" SETS",xx+36.5f,z+61,a.nextTyre==i?BG:GRAY,0);click(xx,z+26,73,57,()->{if(a.pit<2&&a.tyreStock[j]>0){a.nextTyre=j;weekend.drivers[a.id-6].autoBox=false;}});}
            labelValue("Current compound",RaceSim.TYRES[a.tyre],x+15,z+97,380,WHITE);labelValue("Next compound",RaceSim.TYRES[a.nextTyre],x+15,z+125,380,tc[a.nextTyre]);labelValue("Estimated total loss",f(race.pitLoss())+"s",x+15,z+153,380,WHITE);labelValue("Estimated rejoin","P"+rejoin(a),x+15,z+181,380,ACCENT);
            String b=a.pit==1?"CANCEL PIT CALL":a.pit>=2?"PIT STOP IN PROGRESS":"BOX THIS LAP";primary(b,x+13,z+221,383,55,()->{weekend.drivers[a.id-6].autoBox=false;race.callPit(a.id);});
            btn("EDIT STRATEGY",x+13,z+284,383,49,false,()->{tab=1;preDriver=a.id-6;});
        }else{
            for(int i=0;i<2;i++){final int id=6+i;RaceSim.Car b=race.cars[id];float yy=z+i*167;
                mark(id/2,x+13,yy+3,28);txt(bold,RaceSim.NAMES[id],x+51,yy+1,WHITE,-1);txt(small,"P"+race.rank(id)+"  /  "+Math.round(b.wear)+"%",x+w-15,yy+9,tc[b.tyre],1);
                txt(tiny,"PACE",x+14,yy+39,GRAY,-1);
                for(int j=0;j<5;j++){final int k=j;btn(new String[]{"-2","-1","0","+1","+2"}[j],x+77+j*64,yy+34,60,34,b.pace==j,()->b.pace=k);}
                txt(tiny,"FUEL",x+14,yy+80,GRAY,-1);
                for(int j=0;j<3;j++){final int k=j;btn(new String[]{"SAVE","BAL","PUSH"}[j],x+77+j*106,yy+75,101,34,b.fuelMode==j,()->b.fuelMode=k);}
                txt(tiny,"ERS",x+14,yy+121,GRAY,-1);
                for(int j=0;j<3;j++){final int k=j;btn(new String[]{"CHG","BAL","BOOST"}[j],x+77+j*106,yy+116,101,34,b.energyMode==j,()->b.energyMode=k);}
            }
        }
    }
    private void timing(){
        float x=236,y=92,w=1343;rect(x,y,w,687,PANEL);tag("LIVE TIMING / FULL RACE FIELD",x+21,y+18);txt(big,"Classification & sector analysis",x+21,y+44,WHITE,-1);
        btn("P1–11",x+w-220,y+28,93,43,timingPage==0,()->timingPage=0);btn("P12–22",x+w-116,y+28,102,43,timingPage==1,()->timingPage=1);
        float[] xx={x+26,x+92,x+268,x+372,x+470,x+606,x+741,x+846,x+951,x+1053,x+1190};String[] head={"POS","DRIVER","GAP","INT","LAST LAP","BEST LAP","SECTOR 1","SECTOR 2","SECTOR 3","TYRE","STOPS"};
        for(int i=0;i<head.length;i++)tag(head[i],xx[i],y+106);
        float[] fastest={Float.MAX_VALUE,Float.MAX_VALUE,Float.MAX_VALUE};float best=Float.MAX_VALUE;
        for(RaceSim.Car a:race.cars){if(a.best>0)best=Math.min(best,a.best);for(int s=0;s<3;s++)if(a.sectors[s]>0)fastest[s]=Math.min(fastest[s],a.sectors[s]);}
        for(int n=0;n<11;n++){int r=timingPage*11+n,id=race.order[r];RaceSim.Car a=race.cars[id];float yy=y+141+n*44;rect(x+16,yy,w-32,40,RaceSim.player(id)?c("1d424a"):n%2==0?CARD:PANEL);rect(x+16,yy,4,40,team[id/2]);
            String[] vals={""+(r+1),RaceSim.NAMES[id],r==0?"LEAD":gap(a.gapLeader),r==0?"—":gap(a.interval),time(a.last),time(a.best),a.sectors[0]>0?f(a.sectors[0]):"—",a.sectors[1]>0?f(a.sectors[1]):"—",a.sectors[2]>0?f(a.sectors[2]):"—",RaceSim.TYRE_LETTERS[a.tyre]+"   "+Math.round(a.wear)+"%",""+a.stops};
            for(int j=0;j<vals.length;j++){Color col=j==9?tc[a.tyre]:j==5&&a.best==best?ACCENT:j>=6&&j<=8&&a.sectors[j-6]==fastest[j-6]?ACCENT:WHITE;txt(body,vals[j],xx[j],yy+10,col,-1);}
            click(x+16,yy,w-32,40,()->{cameraDriver=id;tab=0;});
        }
        txt(small,"Tap a row to watch that car   •   Cyan: quickest recorded lap or sector",x+24,y+646,GRAY,-1);
    }
    private void director(){
        float x=236,y=92,w=1343;rect(x,y,w,687,PANEL);tag("RACE DIRECTOR / LIVE EVENT LOG",x+23,y+18);txt(big,"Race control & engineer intelligence",x+23,y+44,WHITE,-1);
        rect(x+w-300,y+23,276,57,flagColor());txt(bold,race.control.label(),x+w-162,y+38,BG,0);
        float left=x+22,top=y+110;rect(left,top,800,550,CARD);tag("SESSION EVENTS   •   "+race.control.events.size()+" RECORDS",left+16,top+14);btn(allEvents?"ALL EVENTS":"KEY EVENTS",left+638,top+6,150,35,allEvents,()->allEvents=!allEvents);
        int shown=0;for(int i=race.control.events.size()-1;i>=0&&shown<11;i--){
            RaceControl.Event e=race.control.events.get(i);if(!allEvents&&e.type.equals("LEAD"))continue;float yy=top+51+shown*44;shown++;
            Color col=e.type.equals("VSC")||e.type.equals("YELLOW")?YELLOW:e.type.equals("WEATHER")?BLUE:e.type.equals("GREEN")?GREEN:e.type.startsWith("PIT")?ORANGE:GRAY;
            rect(left+10,yy,780,40,shown%2==0?PANEL:CARD);rect(left+10,yy,3,40,col);
            txt(small,"L"+e.lap,left+22,yy+10,WHITE,-1);txt(tiny,elapsed(e.time),left+71,yy+13,GRAY,-1);txt(tiny,e.type,left+136,yy+13,col,-1);
            fit(body,small,e.text,left+231,yy+8,548,WHITE);
            if(e.car>=0)click(left+10,yy,780,40,()->{cameraDriver=e.car;tab=0;if(RaceSim.player(e.car))controlDriver=e.car;});
        }
        float r=x+834;rect(r,top,487,218,CARD);tag("WEATHER OUTLOOK / ESTIMATE",r+15,top+15);
        labelValue("Track water",Math.round(race.wetness*100)+"%",r+15,top+49,454,BLUE);
        labelValue("Track temp",Math.round(race.trackTemp)+"°C",r+15,top+79,454,WHITE);
        int bins=12;float gx=r+15,gy=top+119,bw=454f/bins;for(int i=0;i<bins;i++){
            float ll=race.laps*(i+.5f)/bins;float wet=weather?RaceSim.clamp((ll-race.weatherETA)*.55f,0,.85f)*RaceSim.clamp((race.laps*.8f-ll)*.7f,0,1):0;
            rect(gx+i*bw,gy,bw-3,42,LINE);rect(gx+i*bw,gy+42-42*wet,bw-3,42*wet,BLUE);
            if((i%3)==0)txt(tiny,"L"+Math.max(1,(int)(ll+.5f)),gx+i*bw+2,gy+50,GRAY,-1);
        }
        float now=gx+454*RaceSim.clamp(race.leaderLap()/race.laps,0,1);rect(now,gy-6,2,54,WHITE);txt(tiny,"WHITE LINE = CURRENT LAP",gx,top+193,GRAY,-1);
        rect(r,top+229,487,321,CARD);tag("TEAM ENGINEER / DECISION SUPPORT",r+15,top+245);
        for(int i=0;i<2;i++){int id=6+i;RaceSim.Car a=race.cars[id];float yy=top+279+i*108;
            rect(r+12,yy,463,101,PANEL);mark(id/2,r+23,yy+9,25);txt(bold,RaceSim.NAMES[id],r+59,yy+8,WHITE,-1);
            txt(small,"P"+race.rank(id)+"  •  "+Math.round(a.condition)+"% CAR",r+463,yy+14,GRAY,1);
            fit(body,small,advice(a),r+23,yy+43,444,ACCENT);
            txt(tiny,"PIT: P"+rejoin(a)+"  /  TYRE LIFE: "+f(race.estimatedLife(a))+" LAPS",r+23,yy+76,GRAY,-1);
            click(r+12,yy,463,101,()->{controlDriver=cameraDriver=id;commandTab=2;tab=0;});
        }
    }
    private void telemetry(){
        float x=236,y=92,w=1343;rect(x,y,w,687,PANEL);tag("RACE ENGINEERING / TELEMETRY",x+22,y+18);txt(big,"Driver performance analysis",x+22,y+45,WHITE,-1);driverSwitch(x+22,y+93,w-44,preDriver,i->preDriver=i);
        RaceSim.Car a=race.cars[6+preDriver];float top=y+151;rect(x+22,top,401,104,CARD);metric("CURRENT TYRE",Math.round(a.wear)+"%",x+40,top+14,180,tc[a.tyre]);metric("TEMP",Math.round(a.temp)+"°C",x+235,top+14,160,WHITE);
        rect(x+434,top,433,104,CARD);metric("FUEL REMAINING",f(a.fuel)+"kg",x+451,top+14,215,WHITE);metric("BATTERY",Math.round(a.energy)+"%",x+681,top+14,170,ACCENT);
        rect(x+878,top,443,104,CARD);metric("PERSONAL BEST",time(a.best),x+895,top+14,210,WHITE);metric("CONFIDENCE",Math.round(a.confidence*100)+"%",x+1137,top+14,170,ACCENT);
        graph(a,"LAP TIMES",a.lapTimes,x+22,y+270,640,190,BLUE, false);
        graph(a,"TYRE CONDITION %",a.lapWear,x+674,y+270,647,190,tc[a.tyre],true);
        graph(a,"FUEL REMAINING KG",a.lapFuel,x+22,y+473,1299,185,GREEN,false);
    }
    private void graph(RaceSim.Car a,String title,float[] data,float x,float y,float w,float h,Color col,boolean percent){
        rect(x,y,w,h,CARD);tag(title,x+15,y+14);int n=Math.min(a.lap,99);
        float min=percent?0:Float.MAX_VALUE,max=percent?100:-Float.MAX_VALUE;
        for(int i=1;i<=n;i++){min=Math.min(min,data[i]);max=Math.max(max,data[i]);}
        if(n<2){txt(body,"Waiting for completed laps",x+w/2,y+h/2,GRAY,0);return;}
        if(max-min<.1f)max=min+.1f;float gx=x+65,gy=y+46,gw=w-87,gh=h-70;for(int i=0;i<4;i++){float yy=gy+gh*i/3;line(gx,yy,gx+gw,yy,1,LINE);txt(tiny,f(max-(max-min)*i/3),gx-9,yy-6,GRAY,1);}
        float prevX=0,prevY=0;for(int i=1;i<=n;i++){float xx=gx+gw*(i-1)/(n-1),yy=gy+gh*(1-(data[i]-min)/(max-min));if(i>1)line(prevX,prevY,xx,yy,3,col);rect(xx-2,yy-2,4,4,col);prevX=xx;prevY=yy;}
        txt(tiny,"L1",gx,gy+gh+6,GRAY,0);txt(tiny,"L"+n,gx+gw,gy+gh+6,GRAY,0);
    }
    private void chooseTeam(int id){
        if(id!=teamChoice){teamChoice=id;RaceSim.selectTeam(id);for(int i=0;i<11;i++)team[i]=c(RaceSim.COLORS[i]);if(renderer!=null){renderer.dispose();renderer=null;}prepare();prefs.putInteger("teamChoice",id).flush();}
        teamPicker=false;
    }
    private void teamOverlay(){
        hits.clear();rect(0,0,W,H,new Color(0,0,0,.84f));float x=194,y=70,w=1212,h=663;
        rect(x,y,w,h,PANEL);rect(x,y,w,5,ACCENT);tag("2026 OPENING-SEASON ROSTER",x+25,y+20);txt(hero,"Choose your race team",x+25,y+46,WHITE,-1);
        btn("CLOSE",x+w-128,y+21,103,42,false,()->teamPicker=false);
        for(int i=0;i<11;i++){int id=i;float xx=x+25+(i%2)*587,yy=y+121+(i/2)*77;Color t=c(RaceSim.ROSTER_COLORS[i]);
            rect(xx,yy,575,69,i==teamChoice?c("29434a"):CARD);rect(xx,yy,5,69,t);outline(xx,yy,575,69,i==teamChoice?ACCENT:LINE);
            txt(bold,RaceSim.ROSTER_TEAMS[i],xx+17,yy+7,WHITE,-1);txt(small,RaceSim.ROSTER_CODES[i],xx+552,yy+12,t,1);
            txt(small,"#"+RaceSim.ROSTER_NUMBERS[i*2]+"  "+RaceSim.ROSTER_DRIVERS[i*2]+"     /     #"+RaceSim.ROSTER_NUMBERS[i*2+1]+"  "+RaceSim.ROSTER_DRIVERS[i*2+1],xx+17,yy+40,GRAY,-1);
            click(xx,yy,575,69,()->chooseTeam(id));
        }
        txt(small,"Simulation only. Names and numbers are factual roster data; no licensed team artwork.",x+25,y+626,GRAY,-1);
    }
    private void saveSettings(){prefs.putInteger("quality",quality).putInteger("frameCap",frameCap).putInteger("renderScale",renderScale).putBoolean("adaptive",adaptive).putBoolean("showFPS",showFPS).putBoolean("autoPause",autoPause).flush();}
    private void settingsOverlay(){
        hits.clear();rect(0,0,W,H,new Color(0,0,0,.78f));float x=251,y=88,w=1098,h=624;rect(x,y,w,h,PANEL);rect(x,y,w,5,ACCENT);
        tag("PREFERENCES / LOCAL DEVICE",x+27,y+22);txt(hero,"Game settings",x+27,y+49,WHITE,-1);btn("CLOSE",x+w-140,y+25,113,45,false,()->settings=false);
        float a=x+30,b=x+420;separator(a,y+135,w-60);
        tag("GRAPHICS PRESET",a,y+157);txt(small,"Track detail and near-car model complexity",a,y+185,GRAY,-1);
        for(int i=0;i<3;i++){int j=i;btn(QUAL[i],b+i*207,y+151,197,48,quality==i,()->{quality=j;saveSettings();});}
        separator(a,y+218,w-60);tag("FRAME RATE TARGET",a,y+238);txt(small,"Target only; depends on device & temperature",a,y+267,GRAY,-1);
        for(int i=0;i<2;i++){int n=i==0?30:60;btn(n+" FPS",b+i*207,y+231,197,48,frameCap==n,()->{frameCap=n;Gdx.graphics.setForegroundFPS(n);saveSettings();});}
        separator(a,y+298,w-60);tag("3D RENDER SCALE",a,y+321);txt(small,"Interface remains full-resolution",a,y+349,GRAY,-1);
        for(int i=0;i<3;i++){int n=new int[]{70,85,100}[i];btn(n+"%",b+i*207,y+311,197,48,renderScale==n,()->{renderScale=n;actualScale=n;saveSettings();});}
        separator(a,y+379,w-60);tag("PERFORMANCE",a,y+397);txt(small,"Adaptive scale lowers 3D load under pressure",a,y+427,GRAY,-1);
        btn(adaptive?"ADAPTIVE: ON":"ADAPTIVE: OFF",b,y+392,295,48,adaptive,()->{adaptive=!adaptive;actualScale=renderScale;saveSettings();});
        btn(showFPS?"FPS HUD: ON":"FPS HUD: OFF",b+311,y+392,295,48,showFPS,()->{showFPS=!showFPS;saveSettings();});
        separator(a,y+461,w-60);tag("RACE ASSIST",a,y+481);txt(small,"Pause when an auto strategy calls for a pit stop",a,y+510,GRAY,-1);
        btn(autoPause?"PAUSE ON BOX: ON":"PAUSE ON BOX: OFF",b,y+472,606,48,autoPause,()->{autoPause=!autoPause;saveSettings();});
        primary("APPLY & RETURN",x+w-289,y+h-71,261,47,()->{saveSettings();settings=false;});
        txt(small,"Graphics settings take effect immediately.",a,y+h-51,GRAY,-1);
    }
    private void leaveOverlay(){hits.clear();rect(0,0,W,H,new Color(0,0,0,.78f));rect(491,262,618,276,PANEL);rect(491,262,618,5,ORANGE);txt(big,"Leave this session?",519,293,WHITE,-1);txt(body,race.complete?"Results were saved locally.":"The current race will end and progress will be lost.",519,349,GRAY,-1);btn("RESUME",519,454,265,55,true,()->confirmLeave=false);btn("LEAVE",807,454,273,55,false,()->{confirmLeave=false;screen=0;speed=0;homeTab=0;prepare();});}
    @Override public boolean touchDown(int x,int y,int pointer,int button){if(loading)return true;float xx=x*W/(float)Gdx.graphics.getWidth(),yy=y*H/(float)Gdx.graphics.getHeight();for(int i=hits.size-1;i>=0;i--){Hit h=hits.get(i);if(xx>=h.x&&xx<h.x+h.w&&yy>=h.y&&yy<h.y+h.h){h.action.run();return true;}}return false;}
    @Override public boolean keyDown(int key){if(key==Input.Keys.BACK||key==Input.Keys.ESCAPE){if(teamPicker)teamPicker=false;else if(settings)settings=false;else if(confirmLeave)confirmLeave=false;else if(screen==1){speed=0;confirmLeave=true;}else if(homeTab>0)homeTab--;else Gdx.app.exit();return true;}if(screen==1&&key==Input.Keys.SPACE){speed=speed==0?1:0;return true;}return false;}
    @Override public boolean keyUp(int k){return false;}@Override public boolean keyTyped(char c){return false;}@Override public boolean touchUp(int x,int y,int ptr,int btn){return false;}@Override public boolean touchCancelled(int x,int y,int ptr,int btn){return false;}@Override public boolean touchDragged(int x,int y,int ptr){return false;}@Override public boolean mouseMoved(int x,int y){return false;}@Override public boolean scrolled(float x,float y){return false;}
    @Override public void pause(){speed=0;saveSettings();}
    @Override public void dispose(){if(worldFbo!=null)worldFbo.dispose();if(renderer!=null)renderer.dispose();batch.dispose();pixel.dispose();tiny.dispose();small.dispose();body.dispose();bold.dispose();big.dispose();hero.dispose();}
}
