package com.gridforge.race;

import com.badlogic.gdx.Gdx;
import com.gridforge.race.data.SeasonRoster;
import com.gridforge.race.sim.GridGeometry;
import com.badlogic.gdx.graphics.*;
import com.badlogic.gdx.graphics.g3d.*;
import com.badlogic.gdx.graphics.g3d.attributes.*;
import com.badlogic.gdx.graphics.g3d.environment.DirectionalLight;
import com.badlogic.gdx.graphics.g3d.model.Node;
import com.badlogic.gdx.graphics.g3d.utils.*;
import com.badlogic.gdx.math.*;
import com.badlogic.gdx.math.collision.BoundingBox;
import com.badlogic.gdx.utils.*;
import net.mgsx.gltf.loaders.glb.GLBLoader;
import net.mgsx.gltf.scene3d.attributes.*;
import net.mgsx.gltf.scene3d.lights.DirectionalLightEx;
import net.mgsx.gltf.scene3d.scene.*;
import net.mgsx.gltf.scene3d.utils.IBLBuilder;

public final class RaceRenderer implements Disposable {
    private static final long ATTR=VertexAttributes.Usage.Position|VertexAttributes.Usage.Normal|VertexAttributes.Usage.TextureCoordinates;
    private final PerspectiveCamera camera=new PerspectiveCamera(51,1000,500);
    private final ModelBatch worldBatch=new ModelBatch();
    private final Environment worldLight=new Environment();
    private final SceneManager scenes=new SceneManager();
    private final SceneAsset activeModel,detailModel;
    private final SeasonRoster roster;
    private final Scene[] active,detailed,shown;
    private final Array<Chunk> chunks=new Array<>();
    private final Texture asphalt,grass,lut,shadowTexture;
    private final Cubemap environment,diffuse,specular;
    private final SceneSkybox skybox;
    private final Model shadowModel;
    private final java.util.IdentityHashMap<ModelBuilder,Array<Surface>> pending=new java.util.IdentityHashMap<>();
    private static final class Surface {final String name; final Material mat; final MeshBuilder builder=new MeshBuilder(); Surface(String n,Material m){name=n;mat=m;builder.begin(ATTR,GL20.GL_TRIANGLES);}}
    private final ModelInstance[] shadows;
    private final Quaternion spinRotation=new Quaternion();
    private final Material road,curbR,curbW,shoulder,barrier,house,roof,window,tree,branch,water,paint,grassGround,sand,gravel,urban,rubber,railTop,steel,garageDoor,trim,signal;
    private final Vector3 focus=new Vector3(),target=new Vector3(),pos=new Vector3(),tmp=new Vector3(),tmp2=new Vector3();
    private Track track;
    private boolean resetCamera=true;
    private int lastCamera=-1,lastCar=-1;
    private static final String[] WHEELS={"wheel_FL","wheel_FR","wheel_RL","wheel_RR"};
    private static final class Chunk {Model model;ModelInstance instance;BoundingBox bounds;Chunk(Model m){model=m;instance=new ModelInstance(m);bounds=instance.calculateBoundingBox(new BoundingBox());}}

    public RaceRenderer(){this(RaceSim.legacyRoster());}
    public RaceRenderer(SeasonRoster roster){
        this.roster=roster;int n=roster.carCount();active=new Scene[n];detailed=new Scene[n];shown=new Scene[n];shadows=new ModelInstance[n];
        DirectionalLightEx light=new DirectionalLightEx();light.direction.set(-.55f,-.81f,.32f).nor();light.color.set(1.15f,1.10f,1.02f,1);scenes.environment.add(light);
        IBLBuilder ibl=IBLBuilder.createOutdoor(light);
        environment=ibl.buildEnvMap(128);diffuse=ibl.buildIrradianceMap(32);specular=ibl.buildRadianceMap(7);ibl.dispose();
        lut=new Texture(Gdx.files.classpath("net/mgsx/gltf/shaders/brdfLUT.png"));scenes.setAmbientLight(.72f);
        scenes.environment.set(new PBRTextureAttribute(PBRTextureAttribute.BRDFLUTTexture,lut));
        scenes.environment.set(PBRCubemapAttribute.createSpecularEnv(specular));scenes.environment.set(PBRCubemapAttribute.createDiffuseEnv(diffuse));
        skybox=new SceneSkybox(environment);scenes.setSkyBox(skybox);scenes.setCamera(camera);
        worldLight.set(new ColorAttribute(ColorAttribute.AmbientLight,.57f,.60f,.63f,1));
        worldLight.add(new DirectionalLight().set(.83f,.80f,.74f,-.55f,-.81f,.32f));
        asphalt=texture("surfaces/asphalt-color.jpg");grass=texture("surfaces/grass-color.jpg");
        road=material("c0c0bf");road.set(TextureAttribute.createDiffuse(asphalt));
        grassGround=material("9aa379");grassGround.set(TextureAttribute.createDiffuse(grass));
        sand=material("bdac8c");gravel=material("aba18d");urban=material("8c8b85");
        curbR=material("bc3429");curbW=material("ebeee3");shoulder=material("506662");barrier=material("9ba4a9");
        house=material("9f9b90");roof=material("5b666a");window=material("405660");tree=material("3e6543");branch=material("665540");water=material("557f91");paint=material("eff0ee");rubber=material("626568");rubber.set(TextureAttribute.createDiffuse(asphalt));railTop=material("a4adb2");steel=material("464e54");garageDoor=material("57616a");trim=material("53606a");signal=material("c34630");
        activeModel=new GLBLoader().load(Gdx.files.internal("native/f226_active.glb"));
        detailModel=new GLBLoader().load(Gdx.files.internal("native/rb22_active.glb"));
        for(int i=0;i<roster.carCount();i++){active[i]=new Scene(activeModel.scene);detailed[i]=new Scene(detailModel.scene);recolor(active[i],i);recolor(detailed[i],i);}
        Pixmap pix=new Pixmap(64,128,Pixmap.Format.RGBA8888);for(int y=0;y<128;y++)for(int x=0;x<64;x++){
            float dx=(x-31.5f)/32,dy=(y-63.5f)/64;float dist=Math.max(Math.abs(dx),Math.abs(dy));float a=(1-MathUtils.clamp((dist-.64f)/.35f,0,1))*.48f;
            pix.setColor(.025f,.029f,.03f,a);pix.drawPixel(x,y);
        }shadowTexture=new Texture(pix);pix.dispose();shadowTexture.setFilter(Texture.TextureFilter.Linear,Texture.TextureFilter.Linear);
        Material shadow=new Material(TextureAttribute.createDiffuse(shadowTexture),ColorAttribute.createDiffuse(Color.WHITE),new BlendingAttribute(GL20.GL_SRC_ALPHA,GL20.GL_ONE_MINUS_SRC_ALPHA,1f),new DepthTestAttribute(GL20.GL_LEQUAL,false));
        shadowModel=new ModelBuilder().createRect(-1.12f,0,-2.85f,-1.12f,0,2.85f,1.12f,0,2.85f,1.12f,0,-2.85f,0,1,0,shadow,ATTR);
        for(int i=0;i<roster.carCount();i++)shadows[i]=new ModelInstance(shadowModel);
    }
    private Texture texture(String path){Texture t=new Texture(Gdx.files.internal(path),true);t.setWrap(Texture.TextureWrap.Repeat,Texture.TextureWrap.Repeat);t.setFilter(Texture.TextureFilter.MipMapLinearLinear,Texture.TextureFilter.Linear);return t;}
    private Material material(String c){return new Material(ColorAttribute.createDiffuse(Color.valueOf(c)),new FloatAttribute(FloatAttribute.Shininess,5),IntAttribute.createCullFace(GL20.GL_NONE));}
    private void recolor(Scene s,int i){Color c=Color.valueOf(roster.slotTeam(i/2).color);for(Material m:s.modelInstance.materials){if(m.id!=null&&m.id.toLowerCase().contains("paint_primary"))m.set(PBRColorAttribute.createBaseColorFactor(c));}}
    private MeshPartBuilder part(ModelBuilder m,String name,Material mat){
        // ModelBuilder.part can reuse the same mutable MeshBuilder. Persist one
        // dedicated builder per surface so subsequent geometry cannot change materials.
        Surface s=new Surface(name,mat);pending.computeIfAbsent(m,k->new Array<>()).add(s);
        s.builder.part(name,GL20.GL_TRIANGLES);return s.builder;
    }
    private MeshPartBuilder.VertexInfo vertex(Vector3 p,Vector3 n,float u,float v){return new MeshPartBuilder.VertexInfo().setPos(p).setNor(n).setUV(u,v);}
    private void quad(MeshPartBuilder m,Vector3 a,Vector3 b,Vector3 c,Vector3 d,float scale){
        Vector3 normal=new Vector3(b).sub(a).crs(new Vector3(c).sub(a)).nor();
        if(normal.y<-.5f)normal.scl(-1);
        m.rect(vertex(a,normal,a.x/scale,a.z/scale),vertex(b,normal,b.x/scale,b.z/scale),vertex(c,normal,c.x/scale,c.z/scale),vertex(d,normal,d.x/scale,d.z/scale));
    }
    private Vector3 at(float d,float lane,float h){return track.lanePoint(d,lane,new Vector3()).add(0,h,0);}
    private void strip(MeshPartBuilder m,float a,float b,float left,float right,float h,boolean pit){
        float l0=left+(pit?track.pitOffset(a):0),r0=right+(pit?track.pitOffset(a):0),l1=left+(pit?track.pitOffset(b):0),r1=right+(pit?track.pitOffset(b):0);
        quad(m,at(a,l0,h),at(b,l1,h),at(b,r1,h),at(a,r0,h),5);
    }
    private void add(ModelBuilder m){
        Array<Surface> surfaces=pending.remove(m);boolean nonempty=false;
        if(surfaces!=null)for(Surface s:surfaces){Mesh mesh=s.builder.end();if(mesh.getNumIndices()>0){m.part(s.name,mesh,GL20.GL_TRIANGLES,s.mat);m.manage(mesh);nonempty=true;}else mesh.dispose();}
        Model model=m.end();if(nonempty)chunks.add(new Chunk(model));else model.dispose();
    }
    private float safeHeight(float x,float z){
        float h=track.height(x,z),best=28*28,roadY=h;
        for(Vector3 p:track.path){float dx=p.x-x,dz=p.z-z,dd=dx*dx+dz*dz;if(dd<best){best=dd;roadY=p.y;}}
        if(best<28*28){float f=1-MathUtils.clamp(((float)Math.sqrt(best)-track.width*.5f)/20,0,1);h=Math.min(h,MathUtils.lerp(h,roadY-.37f,f));}
        return h;
    }
    public void load(Track t){
        for(Chunk c:chunks)c.model.dispose();chunks.clear();track=t;resetCamera=true;
        // Even on long courses, each mesh fits 16-bit indices and is independently frustum culled.
        int tile=15;float[][] heights=new float[t.ny][t.nx];
        for(int y=0;y<t.ny;y++)for(int x=0;x<t.nx;x++)heights[y][x]=safeHeight(t.tx+x*t.step,-t.tz-y*t.step);
        for(int j=0;j<t.ny-1;j+=tile)for(int i=0;i<t.nx-1;i+=tile){
            ModelBuilder b=new ModelBuilder();b.begin();MeshPartBuilder[] parts={part(b,"grass",t.style.equals("desert")?sand:grassGround),part(b,"sand",sand),part(b,"gravel",gravel),part(b,"urban",urban)};
            for(int y=j;y<Math.min(t.ny-1,j+tile);y++)for(int x=i;x<Math.min(t.nx-1,i+tile);x++){
                float xx=t.tx+x*t.step,zz=-t.tz-y*t.step;int c=t.landAt(x,y);int type=c<=3?0:c==4?1:c==5?2:3;
                quad(parts[type],new Vector3(xx,heights[y][x],zz),new Vector3(xx+t.step,heights[y][x+1],zz),new Vector3(xx+t.step,heights[y+1][x+1],zz-t.step),new Vector3(xx,heights[y+1][x],zz-t.step),11);
            }add(b);
        }
        float minimum=100000;for(short h:t.elevations)minimum=Math.min(minimum,h*.1f);
        ModelBuilder base=new ModelBuilder();base.begin();MeshPartBuilder groundPlane=part(base,"horizon terrain",t.style.equals("desert")?sand:grassGround);
        quad(groundPlane,new Vector3(-4500,minimum-1,-4500),new Vector3(-4500,minimum-1,4500),new Vector3(4500,minimum-1,4500),new Vector3(4500,minimum-1,-4500),14);add(base);
        ModelBuilder mapped=new ModelBuilder();mapped.begin();MeshPartBuilder roads=part(mapped,"mapped surroundings",road);int rc=0;
        for(JsonValue r:t.roads){float[] a=r.asFloatArray();if(a.length<5)continue;float dx=a[3]-a[1],dz=a[2]-a[4],len=(float)Math.sqrt(dx*dx+dz*dz);if(len<.1f)continue;
            float sx=-dz/len*a[0]*.5f,sz=dx/len*a[0]*.5f;Vector3 p0=new Vector3(a[1]+sx,0,-a[2]+sz),p1=new Vector3(a[3]+sx,0,-a[4]+sz),p2=new Vector3(a[3]-sx,0,-a[4]-sz),p3=new Vector3(a[1]-sx,0,-a[2]-sz);
            for(Vector3 v:new Vector3[]{p0,p1,p2,p3})v.y=t.height(v.x,v.z)+.08f;quad(roads,p0,p1,p2,p3,5);
            if(++rc%160==0){add(mapped);mapped=new ModelBuilder();mapped.begin();roads=part(mapped,"mapped surroundings",road);}
        }add(mapped);
        float half=t.width*.5f,ds=t.length/t.n;
        for(int i=0;i<t.n;i+=38){
            ModelBuilder b=new ModelBuilder();b.begin();MeshPartBuilder asphaltPart=part(b,"track",road),r=part(b,"red",curbR),w=part(b,"white",curbW),run=part(b,"runoff",shoulder),fence=part(b,"guardrail",barrier),marks=part(b,"markings",paint),lineRubber=part(b,"racing surface",rubber),rails=part(b,"guardrail caps",railTop),posts=part(b,"barrier posts",steel);
            for(int k=i;k<Math.min(t.n,i+38);k++){
                float a=k*ds,e=(k+1)*ds;
                strip(asphaltPart,a,e,-half,half,.055f,false);
                float ideal=MathUtils.clamp(t.curvature[k]*150,-half*.6f,half*.6f),nextIdeal=MathUtils.clamp(t.curvature[(k+1)%t.n]*150,-half*.6f,half*.6f);float rw=.85f+Math.min(.45f,Math.abs(t.curvature[k])*80);quad(lineRubber,at(a,ideal-rw,.061f),at(e,nextIdeal-rw,.061f),at(e,nextIdeal+rw,.061f),at(a,ideal+rw,.061f),5);
                for(int sign:new int[]{-1,1}){
                    float h=half*sign;
                    float l=Math.min(h,h+sign*.75f),rr=Math.max(h,h+sign*.75f);
                    int pieces=Math.max(1,Math.round(ds/2.0f));for(int q=0;q<pieces;q++){float sa=MathUtils.lerp(a,e,q/(float)pieces),sb=MathUtils.lerp(a,e,(q+1)/(float)pieces);strip((q+k*pieces)%2==0?r:w,sa,sb,l,rr,.09f,false);}
                    strip(run,a,e,Math.min(h+sign*.75f,h+sign*3.9f),Math.max(h+sign*.75f,h+sign*3.9f),.035f,false);
                    strip(marks,a,e,Math.min(h-sign*.09f,h+sign*.09f),Math.max(h-sign*.09f,h+sign*.09f),.105f,false);
                    float edge=h+sign*(t.style.equals("urban")?4.1f:5.1f);
                    if(sign!=t.pitSide||track.wrap(a-t.pitEntry)>t.pitSpan){
                        Vector3 p0=at(a,edge,0),p1=at(e,edge,0);quad(fence,p0,p1,new Vector3(p1).add(0,.87f,0),new Vector3(p0).add(0,.87f,0),3);quad(rails,at(a,edge-sign*.13f,.87f),at(e,edge-sign*.13f,.87f),at(e,edge+sign*.15f,.87f),at(a,edge+sign*.15f,.87f),2);if(k%2==0){Vector3 q0=at(a-.14f,edge-sign*.18f,0),q1=at(a+.14f,edge-sign*.18f,0);quad(posts,q0,q1,new Vector3(q1).add(0,1.05f,0),new Vector3(q0).add(0,1.05f,0),2);}
                    }
                }
                if(t.wrap(a-t.pitEntry)<t.pitSpan)strip(asphaltPart,a,e,-2.45f,2.45f,.11f,true);
            }add(b);
        }
        ModelBuilder start=new ModelBuilder();start.begin();MeshPartBuilder grid=part(start,"grid",paint);
        for(int row=0;row<2;row++)for(int j=0;j<Math.round(t.width/.65f);j++)if((j+row)%2==0){float l=-half+t.width*j/Math.round(t.width/.65f);float rr=-half+t.width*(j+1)/Math.round(t.width/.65f);strip(grid,row*.55f,(row+1)*.55f,l,rr,.13f,false);}
        // Painted pit stall rectangles are part of the actual pit-side strip mesh.
        for(int i=0;i<roster.teamCount();i++){float d=t.pitEntry+GridGeometry.pitBox(roster.tuning,t.pitSpan,i,roster.teamCount());strip(grid,d-2,d-1.85f,-1.17f,1.17f,.16f,true);strip(grid,d-2,d+2.7f,-1.17f,-1.03f,.16f,true);strip(grid,d-2,d+2.7f,1.03f,1.17f,.16f,true);}
        for(int k=1;k<=3;k++){float d=-k*50;for(int j=0;j<k;j++)strip(grid,d+j*.6f,d+j*.6f+.25f,half-1,half-.2f,.13f,false);}
        for(int i=0;i<roster.carCount();i++){float d=GridGeometry.distance(roster.tuning,i),l=GridGeometry.lane(roster.tuning,i);strip(grid,d-2.8f,d-2.55f,l-1.25f,l+1.25f,.13f,false);strip(grid,d-2.8f,d+2.3f,l-1.22f,l-1.10f,.13f,false);strip(grid,d-2.8f,d+2.3f,l+1.10f,l+1.22f,.13f,false);}
        add(start);
        // Original track furniture: starting gantry, barrier boards and pit directional markers.
        ModelBuilder furniture=new ModelBuilder();furniture.begin();MeshPartBuilder gantry=part(furniture,"gantry steel",steel),gantryFace=part(furniture,"gantry fascia",trim),lights=part(furniture,"start signals",signal),boards=part(furniture,"braking boards",paint);
        float gd=-12;for(int sign:new int[]{-1,1}){float edge=sign*(half+3.1f);quad(gantry,at(gd-.35f,edge,0),at(gd+.35f,edge,0),at(gd+.35f,edge,7.4f),at(gd-.35f,edge,7.4f),2);quad(gantry,at(gd,edge-.32f,0),at(gd,edge+.32f,0),at(gd,edge+.32f,7.4f),at(gd,edge-.32f,7.4f),2);}
        quad(gantryFace,at(gd,-half-3.5f,6.6f),at(gd,half+3.5f,6.6f),at(gd,half+3.5f,7.7f),at(gd,-half-3.5f,7.7f),2);
        for(int k=0;k<5;k++){float off=(k-2)*.74f;quad(lights,at(gd-.04f,off-.20f,6.82f),at(gd-.04f,off+.20f,6.82f),at(gd-.04f,off+.20f,7.16f),at(gd-.04f,off-.20f,7.16f),1);}
        for(int j=0;j<t.n;j++){if(t.speed[j]>55||t.speed[(j+t.n-1)%t.n]<78)continue;float corner=j*ds;for(int n=1;n<=3;n++){float d=corner-50*n,lane=half+3;quad(boards,at(d,lane-.52f,.85f),at(d,lane+.52f,.85f),at(d,lane+.52f,1.65f),at(d,lane-.52f,1.65f),1);}}add(furniture);
        // Mapped structures retain their actual footprint rather than a generic circuit background.
        ModelBuilder b=new ModelBuilder();b.begin();MeshPartBuilder walls=part(b,"facades",house),tops=part(b,"roof",roof),glass=part(b,"windows",window),sills=part(b,"facade trim",trim),doors=part(b,"ground level panels",garageDoor);int count=0;
        for(JsonValue row:t.buildings){float[] a=row.asFloatArray();if(a.length<8)continue;int pts=(a.length-2)/2;if(pts>160)continue;
            float cx=0,cz=0;float[] xy=new float[pts*2];for(int k=0;k<pts;k++){xy[2*k]=a[2+k*2];xy[2*k+1]=-a[3+k*2];cx+=xy[k*2];cz+=xy[k*2+1];}cx/=pts;cz/=pts;
            float bottom=t.height(cx,cz)-.3f,top=bottom+Math.max(2,a[0]);if(a[1]>0)top=bottom+Math.max(9,a[0]);
            for(int k=0;k<pts;k++){
                int next=(k+1)%pts;Vector3 p0=new Vector3(xy[k*2],bottom,xy[k*2+1]),p1=new Vector3(xy[next*2],bottom,xy[next*2+1]),p2=new Vector3(p1.x,top,p1.z),p3=new Vector3(p0.x,top,p0.z);
                quad(walls,p0,p1,p2,p3,7);
                if(p0.dst(p1)>5){float ht=top-bottom;Vector3 norm=new Vector3(p1).sub(p0).crs(Vector3.Y).nor();if(new Vector3(p0).add(p1).scl(.5f).sub(cx,p0.y,cz).dot(norm)<0)norm.scl(-1);norm.scl(.07f);
                    int panels=Math.min(18,Math.max(1,(int)(p0.dst(p1)/5f)));for(int panel=0;panel<panels;panel++){float f0=(panel+.13f)/panels,f1=(panel+.88f)/panels;Vector3 g0=new Vector3(p0).lerp(p1,f0).add(norm).add(0,.35f,0),g1=new Vector3(p0).lerp(p1,f1).add(norm).add(0,.35f,0);quad(doors,g0,g1,new Vector3(g1).add(0,Math.min(2.6f,ht-.5f),0),new Vector3(g0).add(0,Math.min(2.6f,ht-.5f),0),3);Vector3 s0=new Vector3(p0).lerp(p1,(panel+.02f)/panels).add(norm).add(0,3,0),s1=new Vector3(p0).lerp(p1,(panel+.08f)/panels).add(norm).add(0,3,0);if(ht>4)quad(sills,s0,s1,new Vector3(s1).add(0,ht-3.2f,0),new Vector3(s0).add(0,ht-3.2f,0),6);}
                    for(int floor=1;floor<Math.min(8,ht/3);floor++){Vector3 q0=new Vector3(p0).lerp(p1,.08f).add(norm).add(0,floor*2.9f,0),q1=new Vector3(p0).lerp(p1,.92f).add(norm).add(0,floor*2.9f,0);quad(glass,q0,q1,new Vector3(q1).add(0,1.1f,0),new Vector3(q0).add(0,1.1f,0),5);}
                }
            }
            ShortArray tri=new EarClippingTriangulator().computeTriangles(xy);
            for(int k=0;k<tri.size;k+=3){Vector3 p0=new Vector3(xy[tri.get(k)*2],top,xy[tri.get(k)*2+1]),p1=new Vector3(xy[tri.get(k+1)*2],top,xy[tri.get(k+1)*2+1]),p2=new Vector3(xy[tri.get(k+2)*2],top,xy[tri.get(k+2)*2+1]);tops.triangle(vertex(p0,Vector3.Y,0,0),vertex(p1,Vector3.Y,1,0),vertex(p2,Vector3.Y,0,1));}
            if(++count%12==0){add(b);b=new ModelBuilder();b.begin();walls=part(b,"facades",house);tops=part(b,"roof",roof);glass=part(b,"windows",window);sills=part(b,"facade trim",trim);doors=part(b,"ground level panels",garageDoor);}
        }add(b);
        // Instanced-looking geometry is batched by location, not one draw call per tree.
        java.util.Map<Long,Array<float[]>> groups=new java.util.HashMap<>();
        for(JsonValue tr:t.trees){float[] a=tr.asFloatArray();long key=(((long)Math.floor(a[0]/170))<<32)^((long)Math.floor(a[1]/170)&0xffffffffL);groups.computeIfAbsent(key,k->new Array<>()).add(a);}
        for(Array<float[]> group:groups.values()){
            ModelBuilder mb=new ModelBuilder();mb.begin();MeshPartBuilder leaves=part(mb,"canopy",tree),trunks=part(mb,"trunks",branch);
            for(float[] a:group){float x=a[0],z=-a[1],y=t.height(x,z),h=5+Math.abs(x*17%4);
                trunks.setVertexTransform(new Matrix4().setToTranslation(x,y+h*.24f,z));trunks.cylinder(.32f,h*.48f,.32f,5);
                leaves.setVertexTransform(new Matrix4().setToTranslation(x,y+h*.73f,z));if(a[2]==1)leaves.cone(h*.55f,h*.77f,h*.55f,7);else leaves.sphere(h*.68f,h*.72f,h*.64f,7,5);
            }add(mb);
        }
    }
    public void render(RaceSim race,int id,int cameraMode,int quality,float alpha,int x,int y,int w,int h,float dt){
        int screenW=Gdx.graphics.getBackBufferWidth(),screenH=Gdx.graphics.getBackBufferHeight();
        Gdx.gl.glEnable(GL20.GL_SCISSOR_TEST);Gdx.gl.glScissor(x,y,w,h);Gdx.gl.glViewport(x,y,w,h);Gdx.gl.glClearColor(.57f,.70f,.83f,1);Gdx.gl.glClear(GL20.GL_COLOR_BUFFER_BIT|GL20.GL_DEPTH_BUFFER_BIT);
        RaceSim.Car selected=race.cars[id];float d=MathUtils.lerp(selected.prevD,selected.d,alpha),l=MathUtils.lerp(selected.prevLane,selected.lane,alpha);
        track.lanePoint(d,l,target);float yaw=track.yaw(d)*MathUtils.degreesToRadians;
        float fx=MathUtils.sin(yaw),fz=MathUtils.cos(yaw);float dist=cameraMode==0?7.6f:cameraMode==1?23:cameraMode==2?1.1f:40;
        float height=cameraMode==0?2.65f:cameraMode==1?5.2f:cameraMode==2?1.05f:35;
        pos.set(target).add(-fx*dist+(cameraMode==1?fz*13:0),height,-fz*dist-(cameraMode==1?fx*13:0));
        focus.set(target).add(fx*(cameraMode==2?50:cameraMode==0?7:10),cameraMode==2?1.0f:0.6f,fz*(cameraMode==2?50:cameraMode==0?7:10));
        if(cameraMode==1){float anchor=(float)Math.floor((d+38)/78)*78;float side=(int)Math.floor(anchor/78)%2==0?1:-1;track.lanePoint(anchor,side*(track.width*.5f+2.8f),pos);pos.add(0,4.2f,0);focus.set(target).add(0,.6f,0);}
        if(resetCamera||id!=lastCar||cameraMode!=lastCamera||(cameraMode==1&&camera.position.dst2(pos)>50*50)){camera.position.set(pos);resetCamera=false;}else camera.position.lerp(pos,Math.min(1,dt*7.5f));
        lastCamera=cameraMode;lastCar=id;camera.viewportWidth=w;camera.viewportHeight=h;camera.fieldOfView=cameraMode==2?68:cameraMode==1?42:51;camera.near=.12f;camera.far=quality==0?650:quality==1?1050:1800;camera.up.set(Vector3.Y);camera.lookAt(focus);camera.update();
        Gdx.gl.glEnable(GL20.GL_DEPTH_TEST);
        // Wet asphalt darkens and the mapped world lights become cooler as rain accumulates.
        ColorAttribute roadTint=(ColorAttribute)road.get(ColorAttribute.Diffuse);roadTint.color.set(.75f-race.wetness*.27f,.75f-race.wetness*.25f,.75f-race.wetness*.20f,1);
        ColorAttribute ambientTint=(ColorAttribute)worldLight.get(ColorAttribute.AmbientLight);ambientTint.color.set(.57f-race.wetness*.17f,.60f-race.wetness*.14f,.63f-race.wetness*.1f,1);
        worldBatch.begin(camera);
        for(Chunk c:chunks)if(camera.frustum.boundsInFrustum(c.bounds))worldBatch.render(c.instance,worldLight);
        for(RaceSim.Car c:race.cars){float distAlong=MathUtils.lerp(c.prevD,c.d,alpha),ll=MathUtils.lerp(c.prevLane,c.lane,alpha);track.lanePoint(distAlong,ll,tmp);if(tmp.dst2(camera.position)>180*180)continue;shadows[c.id].transform.setToTranslation(tmp.x,tmp.y+.145f,tmp.z).rotate(Vector3.Y,track.yaw(distAlong));worldBatch.render(shadows[c.id],worldLight);}
        worldBatch.end();
        for(RaceSim.Car c:race.cars){
            float cd=MathUtils.lerp(c.prevD,c.d,alpha),cl=MathUtils.lerp(c.prevLane,c.lane,alpha);track.lanePoint(cd,cl,tmp);float range=tmp.dst(camera.position);
            boolean visible=range<(quality==0?90:quality==1?155:260)&&camera.frustum.sphereInFrustum(tmp,4);
            // Both animated models are used at near range; preserve the existing RB22 as a high-detail display model when not in straight mode.
            Scene s=visible?(quality>=1&&c.id==id?detailed[c.id]:active[c.id]):null;
            if(shown[c.id]!=s){if(shown[c.id]!=null)scenes.removeScene(shown[c.id]);shown[c.id]=s;if(s!=null)scenes.addScene(s);}
            if(s==null)continue;
            track.point(cd+3,tmp2);float tilt=(float)Math.atan2(tmp2.y-tmp.y,3)*MathUtils.radiansToDegrees;
            s.modelInstance.transform.setToTranslation(tmp.x,tmp.y+.095f,tmp.z).rotate(Vector3.Y,track.yaw(cd)).rotate(Vector3.X,-tilt);
            for(int k=0;k<4;k++){Node node=s.modelInstance.getNode(WHEELS[k]);if(node!=null){node.rotation.idt();if(k<2)node.rotation.setFromAxis(Vector3.Y,c.steer);node.rotation.mul(spinRotation.setFromAxis(Vector3.X,c.spin));}}
            Node front=s.modelInstance.getNode("front_flap"),rear=s.modelInstance.getNode("rear_flap");
            if(front!=null)front.rotation.setFromAxis(Vector3.X,-16*c.wing);if(rear!=null)rear.rotation.setFromAxis(Vector3.X,-31*c.wing);
            s.modelInstance.calculateTransforms();
        }
        scenes.update(dt);scenes.render();
        Gdx.gl.glDisable(GL20.GL_SCISSOR_TEST);Gdx.gl.glViewport(0,0,screenW,screenH);
    }
    public void dispose(){
        for(Chunk c:chunks)c.model.dispose();chunks.clear();worldBatch.dispose();scenes.dispose();activeModel.dispose();detailModel.dispose();skybox.dispose();environment.dispose();diffuse.dispose();specular.dispose();lut.dispose();asphalt.dispose();grass.dispose();shadowTexture.dispose();shadowModel.dispose();
    }
}
