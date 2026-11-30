package com.gridforge.race;

import com.badlogic.gdx.Gdx;
import com.badlogic.gdx.graphics.*;
import com.badlogic.gdx.graphics.glutils.FrameBuffer;
import com.badlogic.gdx.graphics.g3d.Material;
import com.badlogic.gdx.math.*;
import com.badlogic.gdx.math.collision.BoundingBox;
import net.mgsx.gltf.loaders.glb.GLBLoader;
import net.mgsx.gltf.scene3d.attributes.*;
import net.mgsx.gltf.scene3d.lights.DirectionalLightEx;
import net.mgsx.gltf.scene3d.scene.*;
import net.mgsx.gltf.scene3d.utils.IBLBuilder;

/** Cached, genuine 3-D team car portrait. The dashboard does not redraw it each frame. */
public final class GaragePreview {
    private final SceneAsset asset;
    private final SceneManager manager=new SceneManager();
    private final PerspectiveCamera camera=new PerspectiveCamera(21,740,245);
    private final Texture lut;
    private final Cubemap diffuse,specular;
    private final FrameBuffer buffer=new FrameBuffer(Pixmap.Format.RGBA8888,740,245,true);
    private final Scene car;
    private String last;
    public GaragePreview(){
        DirectionalLightEx light=new DirectionalLightEx();light.direction.set(-.6f,-.72f,.33f).nor();light.color.set(1.35f,1.28f,1.16f,1);manager.environment.add(light);
        IBLBuilder ibl=IBLBuilder.createOutdoor(light);diffuse=ibl.buildIrradianceMap(32);specular=ibl.buildRadianceMap(7);ibl.dispose();
        lut=new Texture(Gdx.files.classpath("net/mgsx/gltf/shaders/brdfLUT.png"));
        manager.environment.set(new PBRTextureAttribute(PBRTextureAttribute.BRDFLUTTexture,lut));manager.environment.set(PBRCubemapAttribute.createSpecularEnv(specular));manager.environment.set(PBRCubemapAttribute.createDiffuseEnv(diffuse));manager.setAmbientLight(.85f);
        asset=new GLBLoader().load(Gdx.files.internal("native/rb22_active.glb"));car=new Scene(asset.scene);manager.addScene(car);
        BoundingBox bounds=car.modelInstance.calculateBoundingBox(new BoundingBox());Vector3 centre=bounds.getCenter(new Vector3());float span=Math.max(bounds.getWidth(),bounds.getDepth());
        camera.position.set(centre).add(span*.71f,span*.26f,span*.90f);camera.lookAt(centre);camera.near=.05f;camera.far=60;camera.update();manager.setCamera(camera);
        buffer.getColorBufferTexture().setFilter(Texture.TextureFilter.Linear,Texture.TextureFilter.Linear);
    }
    public void render(int team){render(RaceSim.ROSTER_COLORS[team]);}
    public void render(String teamColor){
        if(teamColor.equals(last))return;last=teamColor;Color color=Color.valueOf(teamColor);
        for(Material m:car.modelInstance.materials)if(m.id!=null&&m.id.toLowerCase(java.util.Locale.ROOT).contains("paint_primary"))m.set(PBRColorAttribute.createBaseColorFactor(color));
        buffer.begin();Gdx.gl.glDepthMask(true);Gdx.gl.glEnable(GL20.GL_DEPTH_TEST);Gdx.gl.glClearColor(.06f,.074f,.09f,1);Gdx.gl.glClear(GL20.GL_COLOR_BUFFER_BIT|GL20.GL_DEPTH_BUFFER_BIT);manager.update(0);manager.render();buffer.end();
    }
    public void invalidate(){last=null;}
    public Texture image(){return buffer.getColorBufferTexture();}
    public void dispose(){manager.dispose();asset.dispose();lut.dispose();diffuse.dispose();specular.dispose();buffer.dispose();}
}
