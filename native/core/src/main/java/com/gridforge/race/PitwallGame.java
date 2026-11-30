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
    private static final int W=1600,H=800,VX=0,VY=78,VW=1600,VH=454;
    private static final Color BG=c("111317"),PANEL=c("1b1f25"),CARD=c("292e36"),LINE=c("3d454f"),WHITE=c("f5f5f4"),GRAY=c("b4bdc7"),DIM=c("81909d"),ACCENT=c("ff9c43"),ORANGE=c("ffad65"),GREEN=c("55d9b2"),YELLOW=c("f7c759"),RED=c("f26671"),BLUE=c("72a9f8");
    private static final Color OVER=new Color(.055f,.065f,.08f,.88f),GLASS=new Color(.035f,.045f,.055f,.92f);
    private final int[] driverMode={0,0};private boolean hideRaceHud=false;
    private static Color c(String s){return Color.valueOf(s);}
    private final boolean preview;private SpriteBatch batch;private Texture pixel;private BitmapFont tiny,small,body,bold,big,hero;private final GlyphLayout glyph=new GlyphLayout();
    private final Array<Hit> hits=new Array<>();private final Matrix4 projection=new Matrix4().setToOrtho2D(0,0,W,H);
    private final Color[] tc=new Color[5],team=new Color[11];private JsonValue calendar;private FileHandle root;
    private RaceRenderer renderer;private Track track;private RaceSim race;private Weekend weekend;private Career career;private GaragePreview garage;private Track officeTrack;private int officeTrackIndex=-1;private boolean headquarters=true,careerRace=false,results=false;private int officeTab=0,careerRaceRound=0;private int renderedCamera=-1,renderedDriver=-1,renderedQuality=-1;private float renderedTime=-1;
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
        savedPoints=prefs.getInteger("points",0);savedRaces=prefs.getInteger("races",0);career=Career.decode(teamChoice,calendar.size,preview?"":prefs.getString("career-"+teamChoice,""));
        Gdx.graphics.setForegroundFPS(frameCap);Gdx.input.setInputProcessor(this);Gdx.input.setCatchKey(Input.Keys.BACK,true);
        if(preview){course=5;quality=2;format=0;adaptive=false;actualScale=100;}
        prepare();
    }
    private BitmapFont font(FreeTypeFontGenerator gen,int size){FreeTypeFontGenerator.FreeTypeFontParameter p=new FreeTypeFontGenerator.FreeTypeFontParameter();p.size=size;p.minFilter=Texture.TextureFilter.Linear;p.magFilter=Texture.TextureFilter.Linear;p.characters=FreeTypeFontGenerator.DEFAULT_CHARS+"°•–—×";return gen.generateFont(p);}
    private int laps(){int n=calendar.get(course).getInt("laps");return format==0?Math.min(12,n):format==1?n:Math.max(15,n/2);}
    private void prepare(){track=new Track(root,calendar.get(course).getString("key"));weekend=new Weekend(track,laps(),weather);if(careerRace&&career!=null){for(int i=0;i<2;i++){weekend.drivers[i].setupBonus=career.setupGain(i);weekend.drivers[i].performanceBonus=career.paceGain();}}}
    private void chooseCourse(int n){if(careerRace||course==n)return;course=n;prepare();prefs.putInteger("course",course).flush();}
    private void changeFormat(int n){format=n;prepare();}
    private void start(){
        loading=true;Gdx.app.postRunnable(()->{
            if(renderer==null)renderer=new RaceRenderer();renderer.load(track);
            race=new RaceSim(track,weekend.laps,weekend.drivers[0].compound[0],weekend.drivers[1].compound[0],weather,27+course+(careerRace?career.year*31+career.round*11:0));weekend.apply(race);if(careerRace){careerRaceRound=career.round;for(RaceSim.Car a:race.cars){int source=RaceSim.TEAM_SOURCE[a.id/2];if(RaceSim.player(a.id)){a.quality+=career.paceGain();a.pitCrewFactor=1-.055f*(career.facilities[2]-1);a.coolingBonus=career.parts[3]*1.5f;}else a.quality+=career.rivalGain(source);}}
            screen=1;tab=0;speed=0;cameraDriver=controlDriver=6;camera=1;commandTab=0;driverMode[0]=driverMode[1]=0;hideRaceHud=false;timingPage=0;accumulator=0;recorded=false;results=false;renderedTime=-1;loading=false;settings=false;pausedOnBox=false;
        });
    }
    @Override public void render(){
        float measured=Gdx.graphics.getDeltaTime(),dt=Math.min(.2f,measured);clock+=dt;fps=MathUtils.lerp(fps,1/Math.max(.001f,measured),.04f);
        if(screen==1&&race!=null){
            if(speed>0&&!race.complete&&!settings&&!confirmLeave){accumulator+=dt*SPEEDS[speed];int ticks=0;while(accumulator>=.1f&&ticks++<40){weekend.update(race);race.tick(.1f);accumulator-=.1f;
                if(autoPause&&!pausedOnBox&&(race.cars[6].pit==1||race.cars[7].pit==1)){pausedOnBox=true;speed=0;accumulator=0;break;}}
            }
            if(race.cars[6].pit!=1&&race.cars[7].pit!=1)pausedOnBox=false;
            if(race.complete&&!recorded){if(!preview){for(int i:new int[]{6,7})if(race.rank(i)<=10)savedPoints+=Career.POINTS[race.rank(i)-1];savedRaces++;prefs.putInteger("points",savedPoints).putInteger("races",savedRaces).flush();}if(careerRace){int[] order=new int[22];boolean[] classified=new boolean[22];for(int i=0;i<22;i++){int id=race.order[i];int source=RaceSim.TEAM_SOURCE[id/2]*2+id%2;order[i]=source;classified[source]=race.cars[id].finish>0;}if(career.record(careerRaceRound,order,classified))saveCareer();}recorded=true;speed=0;results=true;}
        }
        if(screen==1&&tab==0&&!settings&&!confirmLeave&&renderer!=null){
            if(adaptive){scaleClock+=dt;if(scaleClock>3){scaleClock=0;if(fps<frameCap*.82f)actualScale=Math.max(55,actualScale-10);else if(fps>frameCap*.97f)actualScale=Math.min(renderScale,actualScale+5);}}else actualScale=renderScale;
            int targetW=Math.max(320,(int)(Gdx.graphics.getBackBufferWidth()*VW/(float)W*actualScale/100f)),targetH=Math.max(160,(int)(Gdx.graphics.getBackBufferHeight()*VH/(float)H*actualScale/100f));
            if(worldFbo==null||targetW!=fboWidth||targetH!=fboHeight){renderedTime=-1;if(worldFbo!=null)worldFbo.dispose();worldFbo=new FrameBuffer(Pixmap.Format.RGBA8888,targetW,targetH,true);fboWidth=targetW;fboHeight=targetH;worldFbo.getColorBufferTexture().setFilter(Texture.TextureFilter.Linear,Texture.TextureFilter.Linear);}
            if(speed!=0||renderedTime!=race.time||renderedCamera!=camera||renderedDriver!=cameraDriver||renderedQuality!=quality){worldFbo.begin();Gdx.gl.glDepthMask(true);renderer.render(race,cameraDriver,camera,quality,speed==0?1:MathUtils.clamp(accumulator/.1f,0,1),0,0,fboWidth,fboHeight,dt);worldFbo.end();renderedTime=race.time;renderedCamera=camera;renderedDriver=cameraDriver;renderedQuality=quality;}
        }
        if(screen==0&&headquarters&&officeTab==0){if(garage==null)garage=new GaragePreview();garage.render(teamChoice);}
        Gdx.gl.glViewport(0,0,Gdx.graphics.getBackBufferWidth(),Gdx.graphics.getBackBufferHeight());Gdx.gl.glDepthMask(true);Gdx.gl.glClearColor(BG.r,BG.g,BG.b,1);Gdx.gl.glClear(GL20.GL_COLOR_BUFFER_BIT|GL20.GL_DEPTH_BUFFER_BIT);
        Gdx.gl.glDisable(GL20.GL_DEPTH_TEST);Gdx.gl.glDisable(GL20.GL_CULL_FACE);batch.setProjectionMatrix(projection);batch.begin();hits.clear();
        if(screen==0){if(headquarters)office();else home();}else{raceScreen();if(results)resultOverlay();}
        if(settings)settingsOverlay();if(confirmLeave)leaveOverlay();if(teamPicker)teamOverlay();
        if(loading){hits.clear();rect(0,0,W,H,OVER);txt(hero,"PREPARING THE GRID",800,340,WHITE,0);txt(body,"Loading circuit and 2026 car rigs",800,410,GRAY,0);}
        batch.end();if(preview)previewFrame();
    }
    private void previewFrame(){
        previewFrames++;
        if(previewStep==0&&previewFrames>18){capture("native-hq.png");officeTab=1;previewStep=30;previewFrames=0;}
        else if(previewStep==30&&previewFrames>8){capture("native-development.png");previewTap(914,346);if(career.job!=0)throw new IllegalStateException("Career design interaction not bound");officeTab=2;previewStep=31;previewFrames=0;}
        else if(previewStep==31&&previewFrames>8){capture("native-personnel.png");officeTab=3;previewStep=32;previewFrames=0;}
        else if(previewStep==32&&previewFrames>8){capture("native-finance.png");officeTab=4;previewStep=33;previewFrames=0;}
        else if(previewStep==33&&previewFrames>8){capture("native-standings.png");headquarters=false;previewStep=34;previewFrames=0;}
        else if(previewStep==34&&previewFrames>8){capture("native-home.png");teamPicker=true;previewStep=20;previewFrames=0;}
        else if(previewStep==20&&previewFrames>8){capture("native-team.png");teamPicker=false;homeTab=1;weekend.practice();previewStep=1;previewFrames=0;}
        else if(previewStep==1&&previewFrames>8){capture("native-setup.png");homeTab=2;weekend.qualify();previewStep=2;previewFrames=0;}
        else if(previewStep==2&&previewFrames>8){capture("native-qualifying.png");homeTab=3;previewStep=3;previewFrames=0;}
        else if(previewStep==3&&previewFrames>8){capture("native-preparation.png");settings=true;previewStep=4;previewFrames=0;}
        else if(previewStep==4&&previewFrames>8){capture("native-settings.png");settings=false;previewStep=5;previewFrames=0;start();}
        else if(previewStep==5&&screen==1&&previewFrames>25){for(int i=0;i<10000&&race.cars[6].lap<3;i++){weekend.update(race);race.tick(.1f);}previewStep=6;previewFrames=0;}
        else if(previewStep==6&&previewFrames>25){capture("native-race.png");previewTap(316,702);if(race.cars[6].pace!=4)throw new IllegalStateException("Left driver pace UI not bound");previewTap(1530,702);if(race.cars[7].energyMode!=2)throw new IllegalStateException("Right driver energy UI not bound");previewTap(201,637);previewTap(1115,637);if(driverMode[0]!=1||driverMode[1]!=2)throw new IllegalStateException("Independent driver menus not bound");previewStep=7;previewFrames=0;}
        else if(previewStep==7&&previewFrames>5){capture("native-tactics.png");driverMode[0]=driverMode[1]=0;tab=1;previewStep=8;previewFrames=0;}
        else if(previewStep==8&&previewFrames>8){capture("native-strategy.png");tab=2;previewStep=9;previewFrames=0;}
        else if(previewStep==9&&previewFrames>8){capture("native-timing.png");tab=3;previewStep=10;previewFrames=0;}
        else if(previewStep==10&&previewFrames>8){capture("native-telemetry.png");tab=4;previewStep=11;previewFrames=0;}
        else if(previewStep==11&&previewFrames>8){capture("native-director.png");tab=0;driverMode[0]=driverMode[1]=0;previewStep=12;previewFrames=0;}
        else if(previewStep==12&&previewFrames>18){capture("native-dual.png");hideRaceHud=true;camera=0;previewStep=13;previewFrames=0;}
        else if(previewStep==13&&previewFrames>18){capture("native-cinematic.png");for(int i=0;i<50000&&!race.complete;i++){weekend.update(race);race.tick(.1f);}if(!race.complete)throw new IllegalStateException("Preview race did not finish");previewStep=14;previewFrames=0;}
        else if(previewStep==14&&previewFrames>8){if(!results)throw new IllegalStateException("Results did not open");capture("native-results.png");previewTap(1180,690);if(screen!=0||!headquarters)throw new IllegalStateException("Results return failed");Gdx.app.exit();}
    }
    private void previewTap(int x,int y){touchDown(Math.round(x*Gdx.graphics.getWidth()/(float)W),Math.round(y*Gdx.graphics.getHeight()/(float)H),0,0);}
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
        if(a.fault>0)return "Power fault: reduce pace / pit";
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

    private void saveCareer(){if(!preview)prefs.putString("career-"+teamChoice,career.encode()).flush();}
    private void enterWeekend(boolean official){
        careerRace=official;if(official){if(career.seasonComplete()){career.nextSeason();saveCareer();}course=career.round;format=1;}
        headquarters=false;homeTab=0;prepare();
    }
    private String money(double n){return String.format(Locale.ROOT,"%.1f M",n);}
    private void office(){
        rect(0,0,W,H,BG);rect(0,0,W,86,c("171b21"));rect(0,84,W,2,LINE);
        rect(20,16,6,49,team[3]);txt(big,"GRIDFORGE",36,12,WHITE,-1);txt(tiny,"TEAM PRINCIPAL  /  HEADQUARTERS",39,54,GRAY,-1);
        txt(bold,"SEASON "+career.year,385,19,WHITE,-1);txt(small,"ROUND "+Math.min(career.round+1,career.rounds)+" OF "+career.rounds,385,52,GRAY,-1);
        txt(tiny,"AVAILABLE FUNDS",1124,17,GRAY,-1);txt(big,money(career.balance),1124,33,GREEN,-1);
        btn("SETTINGS",1413,19,166,47,false,()->settings=true);
        rect(20,102,258,675,PANEL);rect(20,102,258,4,team[3]);
        mark(3,35,125,44);fit(bold,body,RaceSim.TEAM_NAMES[3],91,123,174,WHITE);txt(tiny,"TEAM OPERATIONS",91,154,GRAY,-1);
        String[] names={"Overview","Engineering","Personnel","Finance","Championship"};
        String[] desc={"Your next race","Parts & facilities","Drivers & staff","Budget & partners","Season standings"};
        for(int i=0;i<5;i++){final int n=i;float y=191+i*82;rect(32,y,234,72,officeTab==i?c("313942"):BG);if(officeTab==i)rect(32,y,4,72,team[3]);txt(bold,names[i],47,y+12,officeTab==i?WHITE:GRAY,-1);txt(tiny,desc[i],47,y+45,GRAY,-1);click(32,y,234,72,()->officeTab=n);}
        separator(36,613,226);btn("CHANGE TEAM",36,633,226,49,false,()->teamPicker=true);
        btn("QUICK RACE",36,701,226,52,false,()->enterWeekend(false));
        rect(293,102,1286,675,PANEL);rect(293,102,1286,4,team[3]);
        if(officeTab==0)officeOverview();else if(officeTab==1)officeEngineering();else if(officeTab==2)officePersonnel();else if(officeTab==3)officeFinance();else officeStandings();
    }
    private void officeHeading(String tag,String heading,String sub){
        tag(tag,319,122);txt(hero,heading,316,150,WHITE,-1);txt(body,sub,321,216,GRAY,-1);
    }
    private void officeOverview(){
        officeHeading("SEASON OPERATIONS","Team headquarters","Plan your programme before the next Grand Prix.");
        int next=Math.min(career.round,calendar.size-1);JsonValue event=calendar.get(next);
        rect(318,257,711,328,BG);rect(318,257,711,4,team[3]);tag("YOUR 2026 RACE CAR",341,277);fit(big,bold,RaceSim.TEAM_NAMES[3].toUpperCase(Locale.ROOT),341,305,659,WHITE);
        if(garage!=null){Texture t=garage.image();batch.setColor(Color.WHITE);batch.draw(t,335,H-345-218,677,218,0,0,t.getWidth(),t.getHeight(),false,true);}
        rect(334,548,679,2,team[3]);txt(tiny,"CAR PROGRAMME  /  "+(career.job<0?"NO ACTIVE PROJECT":Career.PARTS[career.job].toUpperCase(Locale.ROOT)),341,560,GRAY,-1);
        rect(1043,257,510,328,CARD);tag("NEXT EVENT",1065,278);fit(big,bold,event.getString("location").toUpperCase(Locale.ROOT)+" GP",1065,306,466,WHITE);
        if(officeTrack==null||officeTrackIndex!=next){officeTrack=new Track(root,event.getString("key"));officeTrackIndex=next;}Track nextTrack=officeTrack;drawMap(nextTrack,null,1074,363,215,154);
        txt(small,"DISTANCE",1321,368,GRAY,-1);txt(bold,f(nextTrack.length/1000)+" KM",1321,393,WHITE,-1);txt(small,"RACE LAPS",1321,447,GRAY,-1);txt(bold,event.getInt("laps")+"",1321,472,WHITE,-1);
        separator(1066,527,465);txt(small,"CONSTRUCTORS",1066,546,GRAY,-1);txt(bold,(career.round==0?"—":"P"+career.constructorRank(teamChoice))+"  /  "+career.constructorPoints(teamChoice)+" PTS",1529,539,GREEN,1);
        rect(318,601,1235,87,CARD);txt(tiny,"TEAM BRIEFING",338,613,team[3],-1);fit(body,small,career.news,338,640,1190,WHITE);
        primary(career.seasonComplete()?"BEGIN NEXT SEASON":"CONTINUE TO RACE WEEKEND",1101,707,452,53,()->enterWeekend(true));
    }
    private void officeEngineering(){
        officeHeading("TECHNICAL DEPARTMENT","Car development","Upgrade components over the season. Projects use your annual spending allowance.");
        rect(318,258,760,425,BG);tag("DEVELOPMENT PROJECTS",338,274);
        for(int i=0;i<4;i++){final int n=i;float y=308+i*89;rect(334,y,727,79,CARD);txt(bold,Career.PARTS[i],350,y+7,WHITE,-1);txt(tiny,"SPEC "+(career.parts[i]+1)+"   /   "+(career.job==i?"DUE ROUND "+(career.due+1):"COST "+money(career.cost(i))),351,y+39,career.job==i?GREEN:GRAY,-1);bar(350,y+63,280,career.parts[i]/5f,team[3]);
            btn(career.job==i?"IN DESIGN":career.parts[i]>=5?"MAX SPEC":"COMMISSION",795,y+15,242,46,career.job==i,()->{if(career.design(n))saveCareer();});}
        rect(1091,258,462,425,BG);tag("FACILITIES",1110,274);for(int i=0;i<3;i++){final int n=i;float y=308+i*116;rect(1107,y,430,106,CARD);txt(bold,Career.FACILITIES[i],1121,y+7,WHITE,-1);txt(small,"LEVEL "+career.facilities[i]+"   /   "+money(career.facilityCost(i)),1122,y+39,GRAY,-1);btn("UPGRADE",1328,y+59,194,38,false,()->{if(career.upgrade(n))saveCareer();});}
        rect(318,698,1235,58,CARD);fit(small,tiny,career.news,338,716,1188,WHITE);
    }
    private void officePersonnel(){
        officeHeading("PEOPLE & PERFORMANCE","Driver development","Invest in race engineers, driver coaching and motivation.");
        for(int i=0;i<2;i++){final int n=i;float x=318+i*623;rect(x,260,610,322,CARD);rect(x,260,610,4,team[3]);mark(3,x+21,284,48);
            txt(big,RaceSim.NAMES[6+i],x+82,276,WHITE,-1);txt(small,"RACE DRIVER  /  #"+RaceSim.NUMBERS[6+i],x+83,325,GRAY,-1);
            metric("MORALE",career.morale[i]+"%",x+22,375,220,career.morale[i]>=70?GREEN:ORANGE);metric("COACHING","LV "+career.training[i],x+305,375,240,WHITE);
            bar(x+22,456,566,career.morale[i]/100f,GREEN);btn("COACH DRIVER  /  1.5 M",x+22,510,566,49,false,()->{if(career.coach(n))saveCareer();});}
        rect(318,598,1235,158,BG);tag("ENGINEERING STAFF",339,617);txt(big,"Engineering group  /  LV "+career.staff,339,645,WHITE,-1);txt(small,"Benefits: faster setup confidence development.",339,702,GRAY,-1);
        primary("RECRUIT   "+money(2+career.staff*1.5),1150,660,381,53,()->{if(career.hire())saveCareer();});
    }
    private void officeFinance(){
        officeHeading("COMMERCIAL OPERATIONS","Finances & sponsors","Balance short-term performance with long-term investment.");
        String[] names={"CASH BALANCE","SPENT / ANNUAL CAP","LAST EVENT REVENUE"};String[] vals={money(career.balance),money(career.spent)+" / 95 M",money(career.lastIncome)};
        for(int i=0;i<3;i++){float x=318+i*415;rect(x,257,405,131,CARD);metric(names[i],vals[i],x+19,276,360,i==0?GREEN:WHITE);}
        tag("SEASON PARTNER OFFERS",320,412);
        for(int i=1;i<4;i++){final int n=i;float x=318+(i-1)*415;rect(x,446,405,247,CARD);rect(x,446,405,4,i==career.sponsor?GREEN:LINE);txt(bold,Career.SPONSORS[i],x+16,465,WHITE,-1);txt(big,"+"+new int[]{0,2,3,5}[i]+" M / EVENT",x+16,511,GREEN,-1);txt(small,i==3?"2 M penalty below 12 points":"Guaranteed per-race contribution",x+16,567,GRAY,-1);
            btn(career.sponsor==i?"SIGNED":career.round>0||career.sponsor!=0?"UNAVAILABLE":"SIGN DEAL",x+16,629,373,46,career.sponsor==i,()->{if(career.sign(n))saveCareer();});}
        fit(small,tiny,career.news,320,722,1232,GRAY);
    }
    private void officeStandings(){
        officeHeading("SEASON CLASSIFICATION","Championship standings","Scores and finishing positions accumulate after every career Grand Prix.");
        rect(318,257,569,499,BG);tag("CONSTRUCTORS",337,276);tag("PTS",855,276);
        int[] teams=career.constructorOrder();for(int i=0;i<11;i++){int id=teams[i];float y=305+i*39;rect(330,y,545,35,id==teamChoice?c("2b4146"):CARD);rect(330,y,4,35,c(RaceSim.ROSTER_COLORS[id]));txt(body,""+(i+1),345,y+6,WHITE,-1);fit(body,small,RaceSim.ROSTER_TEAMS[id],392,y+6,360,WHITE);txt(bold,""+career.constructorPoints(id),860,y+4,WHITE,1);}
        rect(899,257,654,499,BG);tag("DRIVERS",917,276);tag("PTS",1211,276);tag("DRIVERS",1231,276);tag("PTS",1530,276);
        int[] drivers=career.driverOrder();for(int i=0;i<22;i++){int id=drivers[i];float x=911+(i/11)*315,y=305+(i%11)*39;rect(x,y,308,35,id/2==teamChoice?c("2b4146"):CARD);rect(x,y,3,35,c(RaceSim.ROSTER_COLORS[id/2]));txt(small,""+(i+1),x+10,y+9,GRAY,-1);fit(body,small,RaceSim.ROSTER_DRIVERS[id],x+45,y+6,205,WHITE);txt(body,""+career.driverPoints[id],x+293,y+6,WHITE,1);}
    }
    private void resultOverlay(){
        hits.clear();rect(0,0,W,H,new Color(0,0,0,.88f));rect(190,55,1220,690,PANEL);rect(190,55,1220,5,GREEN);
        tag("GRAND PRIX  /  FINAL CLASSIFICATION",216,80);txt(hero,"Race results",214,105,WHITE,-1);
        btn("CLOSE",1281,83,105,42,false,()->results=false);
        int points=0;for(int i=0;i<2;i++){int id=6+i,rank=race.rank(id);if(rank<=10)points+=Career.POINTS[rank-1];float x=216+i*590;rect(x,184,578,103,CARD);rect(x,184,5,103,team[3]);txt(big,"P"+rank,x+19,203,WHITE,-1);txt(bold,RaceSim.NAMES[id],x+112,200,WHITE,-1);txt(small,"BEST "+time(race.cars[id].best)+"   /   "+race.cars[id].stops+" STOPS",x+113,238,GRAY,-1);}
        for(int i=0;i<22;i++){int id=race.order[i];float x=216+(i/11)*590,y=301+(i%11)*31;rect(x,y,578,28,RaceSim.player(id)?c("2b4146"):CARD);rect(x,y,3,28,team[id/2]);txt(small,""+(i+1),x+11,y+5,WHITE,-1);txt(small,RaceSim.NAMES[id],x+61,y+5,WHITE,-1);txt(small,RaceSim.TEAMS[id/2],x+269,y+5,GRAY,-1);txt(small,time(race.cars[id].finish),x+557,y+5,WHITE,1);}
        txt(bold,points+" TEAM POINTS",216,666,GREEN,-1);if(careerRace)txt(small,"Career saved. Next round is ready.",216,696,GRAY,-1);
        primary("RETURN TO HEADQUARTERS",1010,663,373,54,()->{results=false;screen=0;headquarters=true;officeTab=0;careerRace=false;prepare();});
    }
    private void home(){
        rect(0,0,W,H,BG);rect(0,0,W,78,BG);rect(0,76,W,2,LINE);
        rect(15,13,7,42,ACCENT);txt(big,"GRIDFORGE",31,8,WHITE,-1);txt(tiny,"PITWALL  /  FORMULA RACING",34,51,GRAY,-1);
        txt(bold,careerRace?"SEASON "+career.year:"SINGLE EVENT",312,15,WHITE,-1);txt(small,careerRace?"CAREER / RACE WEEKEND":"EXHIBITION / RACE WEEKEND",314,45,GRAY,-1);
        for(int i=0;i<4;i++){float xx=680+i*158;rect(xx,21,143,7,i<=homeTab?ACCENT:LINE);txt(tiny,new String[]{"EVENT","SETUP","QUALIFY","RACE PLAN"}[i],xx,38,i==homeTab?ACCENT:GRAY,-1);}
        btn("SETTINGS",1410,18,166,46,false,()->settings=true);
        rect(20,96,260,683,PANEL);rect(20,96,260,4,ACCENT);tag("RACE WEEKEND",37,114);
        String[] descriptions={"Choose event","Practice & balance","Set the grid","Plan the race"};
        for(int i=0;i<4;i++){int j=i;float y=151+i*88;rect(30,y,240,78,homeTab==i?c("473221"):CARD);if(homeTab==i)rect(30,y,5,78,ACCENT);txt(big,String.format(Locale.ROOT,"%02d",i+1),42,y+7,homeTab==i?ACCENT:DIM,-1);txt(bold,PREP[i],92,y+10,WHITE,-1);txt(tiny,descriptions[i],92,y+45,GRAY,-1);click(30,y,240,78,()->homeTab=j);}
        separator(38,513,222);tag("YOUR TEAM",37,528);rect(36,550,228,37,CARD);rect(36,550,4,37,team[3]);mark(3,47,557,23);fit(bold,small,RaceSim.TEAM_NAMES[3],80,556,160,WHITE);txt(body,">",253,557,ACCENT,1);click(36,550,228,37,()->{if(!careerRace)teamPicker=true;});txt(body,RaceSim.NAMES[6],37,596,WHITE,-1);txt(body,RaceSim.NAMES[7],37,625,WHITE,-1);tag("SEASON RESULTS",37,655);txt(big,savedPoints+" PTS",37,678,ACCENT,-1);btn("RETURN TO HQ",36,725,228,42,false,()->{headquarters=true;officeTab=0;});
        if(homeTab==0)calendarScreen();else if(homeTab==1)setupScreen();else if(homeTab==2)qualifyingScreen();else planScreen(false);
    }
    private void calendarScreen(){
        rect(294,96,1285,683,PANEL);tag("ROUND "+String.format(Locale.ROOT,"%02d",course+1)+" / "+calendar.size,320,117);
        fit(hero,big,track.name,320,146,1115,WHITE);txt(body,track.location.toUpperCase(Locale.ROOT)+"  •  "+track.country.toUpperCase(Locale.ROOT),322,213,GRAY,-1);
        rect(321,247,493,265,BG);outline(321,247,493,265,LINE);rect(321,247,493,4,ACCENT);tag("CIRCUIT PROFILE",337,264);drawMap(track,null,348,299,440,187);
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
        compareStints(x+24,y+147,w-48,126,live);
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
    private void compareStints(float x,float y,float w,float h,boolean live){
        rect(x,y,w,h,CARD);rect(x,y,w,3,ORANGE);tag("STRATEGY COMPARISON",x+13,y+10);
        if(weekend.weather)txt(tiny,"RAIN WINDOW",x+w-162,y+11,BLUE,-1);
        float gx=x+151,gw=w-323,gy=y+35;
        if(weekend.weather){float sx=gx+gw*weekend.forecastLap/weekend.laps,ew=Math.min(gw*.42f,gx+gw-sx);rect(sx,gy-7,ew,5,BLUE);}
        for(int d=0;d<2;d++){
            Weekend.Driver a=weekend.drivers[d];float yy=gy+d*36;
            rect(x+10,yy-1,137,30,d==preDriver?c("513722"):PANEL);if(d==preDriver)rect(x+10,yy,3,29,ACCENT);
            txt(body,driverCode(d+6),x+18,yy+4,WHITE,-1);txt(tiny,"#"+RaceSim.NUMBERS[d+6],x+130,yy+9,GRAY,1);
            int nn=weekend.laps;
            for(int j=0;j<=a.stops;j++){
                int start=a.boxLap[j],end=j==a.stops?nn:a.boxLap[j+1];float sx=gx+gw*start/nn,sw=gw*(end-start)/nn;
                rect(sx,yy,sw-3,27,tc[a.compound[j]]);
                if(sw>68)txt(small,RaceSim.TYRES[a.compound[j]],sx+sw/2,yy+5,BG,0);
                else if(sw>25)txt(tiny,RaceSim.TYRE_LETTERS[a.compound[j]],sx+sw/2,yy+7,BG,0);
                if(j>0)rect(sx-1,yy,2,27,WHITE);
            }
            if(live){float xx=gx+gw*RaceSim.clamp(race.cars[d+6].d/track.length/nn,0,1);rect(xx-1,yy-1,3,29,WHITE);}
            txt(small,time(weekend.projectedTime(d)),x+w-13,yy+4,WHITE,1);click(x+10,yy-2,w-20,30,()->preDriver=a==weekend.drivers[0]?0:1);
        }
        for(int n=0;n<=weekend.laps;n+=Math.max(1,weekend.laps/12)){float xx=gx+gw*n/weekend.laps;rect(xx,gy+66,1,4,GRAY);txt(tiny,"L"+n,xx,gy+71,GRAY,0);}
        txt(tiny,"EST. TIME",x+w-13,gy+71,GRAY,1);
    }
    private void raceScreen(){
        if(tab==0)worldImage();
        rect(0,0,W,78,BG);rect(0,76,W,2,LINE);
        rect(15,13,7,42,ACCENT);txt(big,"PITWALL",31,8,WHITE,-1);txt(tiny,"GRIDFORGE  /  LIVE",34,51,GRAY,-1);
        int lap=Math.min(race.laps,Math.max(1,(int)race.leaderLap()+1));
        float x=218;rect(x,13,3,48,team[3]);fit(bold,body,track.location.toUpperCase(Locale.ROOT)+" GRAND PRIX",x+14,10,345,WHITE);
        txt(body,"LAP "+lap+" / "+race.laps,x+14,42,WHITE,-1);txt(small,elapsed(race.time),x+182,46,GRAY,-1);
        String[] nav={"LIVE","STRATEGY","TIMING","TELEMETRY","DIRECTOR"};
        for(int i=0;i<nav.length;i++){int j=i;float xx=590+i*108;rect(xx,14,104,49,tab==i?CARD:BG);if(tab==i){rect(xx,60,104,3,ACCENT);rect(xx,14,3,49,ACCENT);}txt(small,nav[i],xx+52,31,tab==i?ACCENT:WHITE,0);click(xx,14,104,51,()->{tab=j;if(j==1||j==3)preDriver=controlDriver-6;});}
        btn("SETTINGS",1136,15,130,46,false,()->{speed=0;settings=true;});
        btn(race.complete?"RESULT":"EXIT",1272,15,78,46,false,()->{speed=0;if(race.complete)results=true;else confirmLeave=true;});
        pill(race.complete?"FINISHED":speed==0?"PAUSED":"LIVE",1361,23,102,race.complete?WHITE:speed==0?YELLOW:GREEN);
        if(showFPS)txt(small,Math.round(fps)+" FPS",1582,18,GRAY,1);
        txt(tiny,QUAL[quality]+" / "+actualScale+"%",1582,45,GRAY,1);
        if(tab==0){raceView();if(!hideRaceHud){hudTower();hudIntel();}driverDeck();}
        else{tower();if(tab==1)planScreen(true);else if(tab==2)timing();else if(tab==3)telemetry();else director();}
        rect(0,783,W,17,race.complete?WHITE:flagColor());txt(tiny,race.complete?"CHEQUERED FLAG  /  SESSION COMPLETE":race.control.label()+"  •  "+race.radio,18,785,BG,-1);click(0,783,W,17,()->tab=4);
    }
    private void worldImage(){
        if(worldFbo!=null){Texture t=worldFbo.getColorBufferTexture();batch.setColor(Color.WHITE);batch.draw(t,VX,H-VY-VH,VW,VH,0,0,t.getWidth(),t.getHeight(),false,true);}else rect(VX,VY,VW,VH,BG);
    }
    private String driverCode(int id){String n=RaceSim.NAMES[id].substring(RaceSim.NAMES[id].lastIndexOf(" ")+1).toUpperCase(Locale.ROOT);return n.substring(0,Math.min(n.length(),3));}
    private String timingValue(RaceSim.Car car,int pos){
        return car.finish>0?"FIN":car.pit>=2?"PIT":timingMetric==0?(pos==0?"LEADER":gap(car.gapLeader)):timingMetric==1?(pos==0?"—":gap(car.interval)):timingMetric==2?Math.round(car.wear)+"%":car.best>0?f(car.best):"—";
    }
    private void hudTower(){
        float x=14,y=89,w=239;rect(x,y,w,427,GLASS);rect(x,y,4,427,WHITE);txt(bold,"TIMING",x+11,y+8,WHITE,-1);
        btn(new String[]{"GAP","INT","TYRE","BEST"}[timingMetric],x+160,y+6,72,34,false,()->timingMetric=(timingMetric+1)%4);
        txt(tiny,"POS",x+11,y+49,GRAY,-1);txt(tiny,"DRIVER",x+69,y+49,GRAY,-1);txt(tiny,"TYRE",x+148,y+49,GRAY,-1);txt(tiny,"DATA",x+w-11,y+49,GRAY,1);
        for(int i=0;i<11;i++){
            int rank=timingPage*11+i,id=race.order[rank];RaceSim.Car a=race.cars[id];float yy=y+69+i*29;
            rect(x+6,yy,w-12,27,id==cameraDriver?c("684027"):RaceSim.player(id)?c("24443e"):i%2==0?c("292d32"):c("1b2025"));
            rect(x+6,yy,4,27,team[id/2]);txt(body,""+(rank+1),x+14,yy+2,WHITE,-1);
            mark(id/2,x+50,yy+3,21);txt(body,driverCode(id),x+77,yy+2,WHITE,-1);tyre(a.tyre,x+146,yy+3,21);
            txt(small,timingValue(a,rank),x+w-12,yy+5,a.pit>=2?ORANGE:WHITE,1);
            click(x+6,yy,w-12,27,()->{cameraDriver=id;if(RaceSim.player(id))controlDriver=id;});
        }
        btn(timingPage==0?"P1–11  /  NEXT":"P12–22  /  BACK",x+8,y+391,w-16,29,false,()->timingPage=1-timingPage);
    }
    private void hudIntel(){
        float x=1324,y=89,w=262;rect(x,y,w,427,GLASS);rect(x+w-4,y,4,427,WHITE);
        tag("TRACK STATUS",x+13,y+9);txt(bold,race.complete?"FINISHED":race.control.label(),x+13,y+28,flagColor(),-1);
        drawMap(track,race,x+19,y+67,w-38,137);
        separator(x+12,y+212,w-24);
        txt(small,"TRACK",x+13,y+225,GRAY,-1);txt(bold,Math.round(race.trackTemp)+"°C",x+w-14,y+221,WHITE,1);
        txt(small,"SURFACE",x+13,y+254,GRAY,-1);txt(bold,race.wetness>.18?"WET":"DRY",x+w-14,y+250,race.wetness>.18?BLUE:WHITE,1);
        bar(x+13,y+283,w-26,race.wetness,BLUE);txt(tiny,weather?"Rain risk L"+Math.round(race.weatherETA):"No rain forecast",x+13,y+296,weather?BLUE:GRAY,-1);
        separator(x+12,y+320,w-24);
        RaceSim.Car a=race.cars[controlDriver];txt(small,"PIT LOSS",x+13,y+332,GRAY,-1);txt(bold,f(race.pitLoss())+"s",x+w-14,y+326,ORANGE,1);
        txt(small,"PIT REJOIN",x+13,y+365,GRAY,-1);txt(bold,"P"+rejoin(a),x+w-14,y+359,WHITE,1);
        btn("RACE DIRECTOR",x+12,y+387,w-24,32,false,()->tab=4);
    }
    private void raceView(){
        RaceSim.Car a=race.cars[cameraDriver];
        float bx=hideRaceHud?16:268,by=91;
        rect(bx,by,282,62,GLASS);rect(bx,by,5,62,team[a.id/2]);
        txt(tiny,"ON CAMERA  /  #"+RaceSim.NUMBERS[a.id],bx+14,by+8,GRAY,-1);
        txt(bold,RaceSim.NAMES[a.id],bx+14,by+28,WHITE,-1);
        txt(big,"P"+race.rank(a.id),bx+267,by+15,WHITE,1);
        float cx=hideRaceHud?1001:808;
        rect(cx-7,by-1,hideRaceHud?580:500,47,GLASS);
        String[] names={"CHASE","TV","ONBOARD","AERIAL"};for(int i=0;i<4;i++){int j=i;btn(names[i],cx+i*98,by+5,94,34,camera==i,()->camera=j);}
        btn(hideRaceHud?"SHOW HUD":"HIDE",cx+392,by+5,hideRaceHud?166:94,34,hideRaceHud,()->hideRaceHud=!hideRaceHud);
        if(race.control.flag!=RaceControl.GREEN){rect(630,by+61,340,38,YELLOW);txt(bold,race.control.label(),800,by+67,BG,0);}
        float ly=417;rect(bx,ly,246,91,GLASS);rect(bx,ly,5,91,team[a.id/2]);
        txt(hero,""+Math.round(a.speed*3.6f),bx+13,ly+4,WHITE,-1);txt(small,"KM/H",bx+117,ly+31,GRAY,-1);
        txt(small,"S"+(a.sector+1)+"   /   "+time(a.last),bx+14,ly+64,GRAY,-1);
        if(a.straight||a.boost){rect(bx+177,ly+14,57,34,a.boost?ORANGE:GREEN);txt(tiny,a.boost?"BOOST":"AERO",bx+205,ly+24,BG,0);}
        float tx=553,ty=470;rect(tx,ty,494,48,GLASS);
        for(int i=0;i<SPEEDS.length;i++){int j=i;btn(i==0?"PAUSE":SPEEDS[i]+"×",tx+5+i*81,ty+5,77,38,speed==i,()->speed=j);}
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
    private void drawMap(Track t,RaceSim sim,float x,float y,float w,float h){
        float minX=Float.MAX_VALUE,maxX=-minX,minZ=minX,maxZ=-minX;
        for(Vector3 p:t.path){minX=Math.min(minX,p.x);maxX=Math.max(maxX,p.x);minZ=Math.min(minZ,p.z);maxZ=Math.max(maxZ,p.z);}
        float scale=Math.min(w/(maxX-minX),h/(maxZ-minZ))*.94f,ox=x+(w-(maxX-minX)*scale)/2,oy=y+(h-(maxZ-minZ)*scale)/2;
        for(int i=0;i<t.n;i+=3){Vector3 a=t.path[i],b=t.path[(i+3)%t.n];Color sector=i<t.n/3?GRAY:i<2*t.n/3?c("899fba"):c("637b99");line(ox+(a.x-minX)*scale,oy+(a.z-minZ)*scale,ox+(b.x-minX)*scale,oy+(b.z-minZ)*scale,3.2f,sector);}
        Vector3 start=t.path[0];rect(ox+(start.x-minX)*scale-3,oy+(start.z-minZ)*scale-3,6,6,WHITE);
        if(sim!=null){Vector3 out=new Vector3();for(RaceSim.Car car:sim.cars){t.point(car.d,out);float px=ox+(out.x-minX)*scale,py=oy+(out.z-minZ)*scale,sz=RaceSim.player(car.id)?9:4.5f;rect(px-sz/2,py-sz/2,sz,sz,team[car.id/2]);if(car.id==cameraDriver)outline(px-sz/2-2,py-sz/2-2,sz+4,sz+4,WHITE);}}
    }
    private int rejoin(RaceSim.Car a){float d=a.d-race.pitLoss()*Math.max(45,a.speed);int r=1;for(RaceSim.Car car:race.cars)if(car.id!=a.id&&car.d>d)r++;return r;}
    private void commandButton(String label,float x,float y,float w,float h,boolean active,Color tone,Runnable action){
        rect(x,y,w,h,active?tone:CARD);if(!active){outline(x,y,w,h,LINE);rect(x+3,y+h-4,w-6,2,tone);}
        txt(w<66?tiny:small,label,x+w/2,y+(h-(w<66?13:16))/2,active?BG:WHITE,0);click(x,y,w,h,action);
    }
    private void driverDeck(){
        rect(0,532,W,251,BG);rect(0,532,W,2,LINE);
        for(int i=0;i<2;i++)driverCard(i,12+i*792,541,784,234);
    }
    private void driverCard(int slot,float x,float y,float w,float h){
        final int id=6+slot;RaceSim.Car a=race.cars[id];
        Color tint=team[id/2];boolean selected=controlDriver==id;rect(x,y,w,h,PANEL);
        outline(x,y,w,h,selected?ACCENT:LINE);rect(x,y,w,3,tint);rect(x+1,y+3,77,72,selected?c("503a2b"):CARD);
        txt(big,"P"+race.rank(id),x+39,y+13,WHITE,0);txt(tiny,"#"+RaceSim.NUMBERS[id],x+39,y+51,GRAY,0);
        mark(id/2,x+90,y+14,31);fit(bold,body,RaceSim.NAMES[id],x+131,y+12,190,WHITE);
        txt(tiny,RaceSim.TEAM_NAMES[id/2].toUpperCase(Locale.ROOT),x+131,y+43,GRAY,-1);
        float[] mp={x+335,x+483,x+631};
        String[] labs={"TYRE LIFE","FUEL DELTA","ERS CHARGE"};String[] vals={Math.round(a.wear)+"%",(race.fuelDelta(a)>=0?"+":"")+f(race.fuelDelta(a))+" LAP",Math.round(a.energy)+"%"};
        float[] vs={a.wear/100,a.fuel/Math.max(1,a.startFuel),a.energy/100};Color[] tones={tc[a.tyre],race.fuelDelta(a)<0?RED:GREEN,BLUE};
        for(int j=0;j<3;j++){
            rect(mp[j],y+8,139,61,CARD);txt(tiny,labs[j],mp[j]+9,y+14,GRAY,-1);txt(bold,vals[j],mp[j]+9,y+30,WHITE,-1);
            bar(mp[j]+9,y+58,121,vs[j],tones[j]);
        }
        tyre(a.tyre,x+440,y+30,27);
        click(x+1,y+3,w-2,72,()->{controlDriver=id;cameraDriver=id;});
        String[] modes={"PACE","TACTICS","PIT STOP"};
        for(int j=0;j<3;j++){final int k=j;btn(modes[j],x+12+j*121,y+79,116,35,driverMode[slot]==j,()->{driverMode[slot]=k;controlDriver=id;});}
        btn("RACE PLAN",x+381,y+79,137,35,false,()->{tab=1;preDriver=slot;controlDriver=id;});
        btn(cameraDriver==id?"ON CAMERA":"FOLLOW",x+529,y+79,128,35,cameraDriver==id,()->{cameraDriver=id;controlDriver=id;});
        String state=a.finish>0?"FINISHED":a.pit>=2?"IN PIT":a.pit==1?"BOX CALL":a.boost?"BOOST":a.straight?"AERO":"RACING";
        rect(x+669,y+79,103,35,a.pit>0?ORANGE:a.finish>0?WHITE:GLASS);txt(tiny,state,x+720.5f,y+90,a.pit>0||a.finish>0?BG:GREEN,0);
        separator(x+12,y+120,w-24);
        if(driverMode[slot]==0){
            txt(tiny,"TYRE PACE",x+15,y+128,GRAY,-1);txt(tiny,"FUEL",x+354,y+128,GRAY,-1);txt(tiny,"ELECTRIC ENERGY",x+552,y+128,GRAY,-1);
            String[] pace={"SAVE","LIGHT","NORM","PUSH","MAX"};Color[] pc={BLUE,GREEN,WHITE,ORANGE,RED};
            for(int j=0;j<5;j++){final int k=j;commandButton(pace[j],x+15+j*65,y+147,61,44,a.pace==j,pc[j],()->a.pace=k);}
            for(int j=0;j<3;j++){final int k=j;commandButton(new String[]{"SAVE","BAL","PUSH"}[j],x+354+j*64,y+147,60,44,a.fuelMode==j,new Color[]{GREEN,WHITE,ORANGE}[j],()->a.fuelMode=k);}
            for(int j=0;j<3;j++){final int k=j;commandButton(new String[]{"CHG","BAL","GO"}[j],x+552+j*73,y+147,69,44,a.energyMode==j,new Color[]{BLUE,WHITE,GREEN}[j],()->a.energyMode=k);}
            txt(tiny,"TEMP "+Math.round(a.temp)+"°C   •   CONFIDENCE "+Math.round(a.confidence*100)+"%   •   CAR "+Math.round(a.condition)+"%",x+15,y+207,GRAY,-1);
            txt(tiny,advice(a),x+w-12,y+207,ORANGE,1);
        }else if(driverMode[slot]==1){
            txt(tiny,"OVERTAKE",x+15,y+128,GRAY,-1);txt(tiny,"DEFENCE",x+275,y+128,GRAY,-1);txt(tiny,"CAR CARE",x+530,y+128,GRAY,-1);
            for(int j=0;j<3;j++){final int k=j;commandButton(new String[]{"LOW","NORM","HIGH"}[j],x+15+j*83,y+147,79,44,a.attackMode==j,new Color[]{BLUE,WHITE,ORANGE}[j],()->a.attackMode=k);}
            for(int j=0;j<3;j++){final int k=j;commandButton(new String[]{"RARE","NORM","HARD"}[j],x+275+j*83,y+147,79,44,a.defendMode==j,new Color[]{BLUE,WHITE,ORANGE}[j],()->a.defendMode=k);}
            commandButton(a.avoidKerbs?"AVOID KERBS":"KERBS",x+530,y+147,118,44,a.avoidKerbs,GREEN,()->a.avoidKerbs=!a.avoidKerbs);
            commandButton(a.cleanAir?"CLEAN AIR ON":"CLEAN AIR",x+654,y+147,118,44,a.cleanAir,GREEN,()->a.cleanAir=!a.cleanAir);
            txt(tiny,"Conservative instructions reduce tyre load; aggression can increase wear.",x+15,y+207,GRAY,-1);
        }else{
            txt(tiny,"NEXT COMPOUND / AVAILABLE SETS",x+15,y+128,GRAY,-1);
            for(int j=0;j<5;j++){final int k=j;float bx=x+15+j*65;rect(bx,y+147,61,44,a.nextTyre==j?tc[j]:CARD);outline(bx,y+147,61,44,tc[j]);txt(body,RaceSim.TYRE_LETTERS[j],bx+14,y+152,a.nextTyre==j?BG:tc[j],-1);txt(tiny,"×"+a.tyreStock[j],bx+54,y+173,a.nextTyre==j?BG:GRAY,1);
                click(bx,y+147,61,44,()->{if(a.pit<2&&a.tyreStock[k]>0){a.nextTyre=k;weekend.drivers[slot].autoBox=false;}});}
            txt(tiny,"EST. LOSS",x+352,y+128,GRAY,-1);txt(bold,f(race.pitLoss())+"s",x+352,y+155,ORANGE,-1);
            txt(tiny,"REJOIN",x+469,y+128,GRAY,-1);txt(bold,"P"+rejoin(a),x+469,y+155,WHITE,-1);
            String call=a.pit==1?"CANCEL BOX":a.pit>=2?"PIT ACTIVE":"BOX THIS LAP";
            commandButton(call,x+574,y+147,198,44,a.pit>0,ORANGE,()->{if(a.pit<2){weekend.drivers[slot].autoBox=false;race.callPit(a.id);}});
            txt(tiny,"CURRENT: "+RaceSim.TYRES[a.tyre]+"   •   NEXT: "+RaceSim.TYRES[a.nextTyre],x+15,y+207,GRAY,-1);
            txt(tiny,weekend.drivers[slot].autoBox?"AUTO BOX ENABLED":"MANUAL PIT CONTROL",x+w-12,y+207,ORANGE,1);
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
        if(id!=teamChoice){teamChoice=id;careerRace=false;career=Career.decode(teamChoice,calendar.size,preview?"":prefs.getString("career-"+teamChoice,""));RaceSim.selectTeam(id);for(int i=0;i<11;i++)team[i]=c(RaceSim.COLORS[i]);if(renderer!=null){renderer.dispose();renderer=null;}prepare();prefs.putInteger("teamChoice",id).flush();}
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
    private void leaveOverlay(){hits.clear();rect(0,0,W,H,new Color(0,0,0,.78f));rect(491,262,618,276,PANEL);rect(491,262,618,5,ORANGE);txt(big,"Leave this session?",519,293,WHITE,-1);txt(body,race.complete?"Results were saved locally.":"The current race will end and progress will be lost.",519,349,GRAY,-1);btn("RESUME",519,454,265,55,true,()->confirmLeave=false);btn("LEAVE",807,454,273,55,false,()->{confirmLeave=false;screen=0;speed=0;homeTab=0;headquarters=true;officeTab=0;careerRace=false;prepare();});}
    @Override public boolean touchDown(int x,int y,int pointer,int button){if(loading)return true;float xx=x*W/(float)Gdx.graphics.getWidth(),yy=y*H/(float)Gdx.graphics.getHeight();for(int i=hits.size-1;i>=0;i--){Hit h=hits.get(i);if(xx>=h.x&&xx<h.x+h.w&&yy>=h.y&&yy<h.y+h.h){h.action.run();return true;}}return false;}
    @Override public boolean keyDown(int key){if(key==Input.Keys.BACK||key==Input.Keys.ESCAPE){if(teamPicker)teamPicker=false;else if(settings)settings=false;else if(confirmLeave)confirmLeave=false;else if(screen==1){speed=0;if(results)results=false;else if(race.complete)results=true;else confirmLeave=true;}else if(!headquarters){headquarters=true;officeTab=0;}else if(officeTab>0)officeTab=0;else Gdx.app.exit();return true;}if(screen==1&&key==Input.Keys.SPACE){speed=speed==0?1:0;return true;}return false;}
    @Override public boolean keyUp(int k){return false;}@Override public boolean keyTyped(char c){return false;}@Override public boolean touchUp(int x,int y,int ptr,int btn){return false;}@Override public boolean touchCancelled(int x,int y,int ptr,int btn){return false;}@Override public boolean touchDragged(int x,int y,int ptr){return false;}@Override public boolean mouseMoved(int x,int y){return false;}@Override public boolean scrolled(float x,float y){return false;}
    @Override public void pause(){speed=0;saveSettings();}
    @Override public void resume(){renderedTime=-1;if(garage!=null)garage.invalidate();}
    @Override public void dispose(){if(worldFbo!=null)worldFbo.dispose();if(garage!=null)garage.dispose();if(renderer!=null)renderer.dispose();batch.dispose();pixel.dispose();tiny.dispose();small.dispose();body.dispose();bold.dispose();big.dispose();hero.dispose();}
}
