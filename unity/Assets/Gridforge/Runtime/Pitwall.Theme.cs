using Gridforge.Core;
using UnityEngine;
using UnityEngine.UI;
namespace Gridforge.UnityApp {
public sealed partial class Pitwall {
    bool themedPage;
    Sprite panelSprite,f1CardSprite,f1ChamferSprite,f1PillSprite,f1TyreRingSprite,f1GradTopSprite,f1GradLeftSprite,f1RoundedSprite,f1DotSprite;
    Texture2D panelTexture,f1CardTex,f1ChamferTex,f1PillTex,f1TyreRingTex,f1GradTopTex,f1GradLeftTex,f1RoundedTex,f1DotTex;
    GaragePreview garagePreview;

    void EndGaragePreview(){if(garagePreview){garagePreview.gameObject.SetActive(false);Destroy(garagePreview.gameObject);garagePreview=null;}}

    void EnsureTheme(){
        if(!menuFont){menuFont=Resources.Load<Font>("Gridforge/Barlow-Medium");menuBold=Resources.Load<Font>("Gridforge/Barlow-SemiBold");}
        if(!timingItalic)timingItalic=Resources.Load<Font>("Gridforge/Barlow-BoldItalic");
        if(panelSprite)return;

        // 1. Sleek F1 Manager 24 Card Sprite (9-sliced 64x64: subtle vertical sheen + micro-chamfered corners + luminous top hairline)
        const int sz=64;
        f1CardTex=new Texture2D(sz,sz,TextureFormat.RGBA32,false){name="F1M24 Card",wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Bilinear};
        var px=new Color[sz*sz];
        for(int y=0;y<sz;y++)for(int x=0;x<sz;x++){
            int cx=Mathf.Min(x,sz-1-x),cy=Mathf.Min(y,sz-1-y);
            float cut=(cx+cy)-4.0f;
            float a=Mathf.Clamp01(cut+.5f);
            float border=(cx<2||cy<2||cut<1.6f)?1f:0f;
            float topRim=(y>=sz-2)?0.22f:0f;
            float grad=Mathf.Lerp(0.86f,1.12f,y/(sz-1f));
            float lum=Mathf.Clamp01(grad+border*0.14f+topRim);
            px[y*sz+x]=new Color(lum,lum,lum,a);
        }
        f1CardTex.SetPixels(px);f1CardTex.Apply(false,true);
        f1CardSprite=Sprite.Create(f1CardTex,new UnityEngine.Rect(0,0,sz,sz),new Vector2(.5f,.5f),100,0,SpriteMeshType.FullRect,new Vector4(10,10,10,10));
        panelSprite=f1CardSprite;panelTexture=f1CardTex;

        // 1B. Smooth Rounded-Corner F1M24 HUD Panel Sprite (9-sliced 64x64, clean 10px corner radius + 1.5px crisp rim, matching Image 1 & 2!)
        f1RoundedTex=new Texture2D(sz,sz,TextureFormat.RGBA32,false){name="F1M24 Rounded HUD",wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Bilinear};
        var rpx=new Color[sz*sz];
        float rad=10f,hsz=(sz-1)*.5f;
        for(int y=0;y<sz;y++)for(int x=0;x<sz;x++){
            float qx=Mathf.Max(Mathf.Abs(x-hsz)-(hsz-rad),0f);
            float qy=Mathf.Max(Mathf.Abs(y-hsz)-(hsz-rad),0f);
            float dist=Mathf.Sqrt(qx*qx+qy*qy)-rad;
            float a=1f-Mathf.Clamp01(dist+.6f);
            float rim=(dist>-2.0f&&dist<=0.2f)?0.22f:0f;
            float lum=Mathf.Clamp01(0.96f+rim);
            rpx[y*sz+x]=new Color(lum,lum,lum,a);
        }
        f1RoundedTex.SetPixels(rpx);f1RoundedTex.Apply(false,true);
        f1RoundedSprite=Sprite.Create(f1RoundedTex,new UnityEngine.Rect(0,0,sz,sz),new Vector2(.5f,.5f),100,0,SpriteMeshType.FullRect,new Vector4(14,14,14,14));

        // 1C. Crisp Anti-Aliased Solid Circle Sprite (for F1M24 Pace/Fuel dots & status badges!)
        f1DotTex=new Texture2D(sz,sz,TextureFormat.RGBA32,false){name="F1M24 Solid Circle",wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Bilinear};
        var dpx=new Color[sz*sz];
        for(int y=0;y<sz;y++)for(int x=0;x<sz;x++){
            float r=Mathf.Sqrt((x-hsz)*(x-hsz)+(y-hsz)*(y-hsz));
            float a=1f-Mathf.Clamp01(r-28.5f);
            dpx[y*sz+x]=new Color(1f,1f,1f,a);
        }
        f1DotTex.SetPixels(dpx);f1DotTex.Apply(false,true);
        f1DotSprite=Sprite.Create(f1DotTex,new UnityEngine.Rect(0,0,sz,sz),new Vector2(.5f,.5f),100);

        // 2. Signature F1 Manager 24 Beveled / Angled Button Sprite (asymmetric 10px 45-degree F1 corner cut on top-right & bottom-left)
        f1ChamferTex=new Texture2D(sz,sz,TextureFormat.RGBA32,false){name="F1M24 Chamfer Button",wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Bilinear};
        var bpx=new Color[sz*sz];
        for(int y=0;y<sz;y++)for(int x=0;x<sz;x++){
            float dTR=((sz-1-x)+(sz-1-y))-10.0f;
            float dBL=(x+y)-10.0f;
            float dTL=(x+(sz-1-y))-3.0f;
            float dBR=((sz-1-x)+y)-3.0f;
            float d=Mathf.Min(Mathf.Min(dTR,dBL),Mathf.Min(dTL,dBR));
            float a=Mathf.Clamp01(d+.6f);
            float edge=(x<2||x>=sz-2||y<2||y>=sz-2||d<1.8f)?0.18f:0f;
            float sheen=Mathf.Lerp(0.84f,1.16f,y/(sz-1f));
            float lum=Mathf.Clamp01(sheen+edge);
            bpx[y*sz+x]=new Color(lum,lum,lum,a);
        }
        f1ChamferTex.SetPixels(bpx);f1ChamferTex.Apply(false,true);
        f1ChamferSprite=Sprite.Create(f1ChamferTex,new UnityEngine.Rect(0,0,sz,sz),new Vector2(.5f,.5f),100,0,SpriteMeshType.FullRect,new Vector4(14,14,14,14));

        // 3. Smooth Pill Capsule Sprite (tags, speed pills, badges)
        f1PillTex=new Texture2D(sz,sz,TextureFormat.RGBA32,false){name="F1M24 Pill",wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Bilinear};
        var ppx=new Color[sz*sz];
        for(int y=0;y<sz;y++)for(int x=0;x<sz;x++){
            float dx=Mathf.Max(Mathf.Abs(x-(sz-1)*.5f)-(sz*.5f-14),0);
            float dy=Mathf.Max(Mathf.Abs(y-(sz-1)*.5f)-(sz*.5f-14),0);
            float dist=Mathf.Sqrt(dx*dx+dy*dy)-13f;
            float a=1f-Mathf.Clamp01(dist+.5f);
            float grad=Mathf.Lerp(0.88f,1.08f,y/(sz-1f));
            ppx[y*sz+x]=new Color(grad,grad,grad,a);
        }
        f1PillTex.SetPixels(ppx);f1PillTex.Apply(false,true);
        f1PillSprite=Sprite.Create(f1PillTex,new UnityEngine.Rect(0,0,sz,sz),new Vector2(.5f,.5f),100,0,SpriteMeshType.FullRect,new Vector4(16,16,16,16));

        // 4. Official Pirelli Circular Tyre Ring Sprite (vivid tintable outer ring + dark carbon center)
        f1TyreRingTex=new Texture2D(sz,sz,TextureFormat.RGBA32,false){name="Pirelli Tyre Ring",wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Bilinear};
        var tpx=new Color[sz*sz];
        float half=(sz-1)*.5f;
        for(int y=0;y<sz;y++)for(int x=0;x<sz;x++){
            float r=Mathf.Sqrt((x-half)*(x-half)+(y-half)*(y-half));
            float outerA=1f-Mathf.Clamp01(r-29.5f);
            float ringMix=Mathf.Clamp01(r-20.0f);
            float c=Mathf.Lerp(0.08f,1.0f,ringMix);
            float innerAlpha=Mathf.Lerp(0.92f,1.0f,ringMix);
            tpx[y*sz+x]=new Color(c,c,c,outerA*innerAlpha);
        }
        f1TyreRingTex.SetPixels(tpx);f1TyreRingTex.Apply(false,true);
        f1TyreRingSprite=Sprite.Create(f1TyreRingTex,new UnityEngine.Rect(0,0,sz,sz),new Vector2(.5f,.5f),100);

        // 5. Smooth Vertical & Horizontal Gradient Scrims
        f1GradTopTex=new Texture2D(4,64,TextureFormat.RGBA32,false){name="F1M24 Grad V",wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Bilinear};
        var vpx=new Color[4*64];
        for(int y=0;y<64;y++){
            float a=Mathf.Pow(y/63f,1.35f);
            for(int x=0;x<4;x++)vpx[y*4+x]=new Color(1f,1f,1f,a);
        }
        f1GradTopTex.SetPixels(vpx);f1GradTopTex.Apply(false,true);
        f1GradTopSprite=Sprite.Create(f1GradTopTex,new UnityEngine.Rect(0,0,4,64),new Vector2(.5f,.5f),100);

        f1GradLeftTex=new Texture2D(64,4,TextureFormat.RGBA32,false){name="F1M24 Grad H",wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Bilinear};
        var hpx=new Color[64*4];
        for(int y=0;y<4;y++)for(int x=0;x<64;x++){
            float a=Mathf.Pow(1f-x/63f,1.4f);
            hpx[y*64+x]=new Color(1f,1f,1f,a);
        }
        f1GradLeftTex.SetPixels(hpx);f1GradLeftTex.Apply(false,true);
        f1GradLeftSprite=Sprite.Create(f1GradLeftTex,new UnityEngine.Rect(0,0,64,4),new Vector2(.5f,.5f),100);
    }

    void Skin(Image image){
        if(!f1CardSprite)EnsureTheme();
        if(!f1CardSprite)return;
        image.sprite=f1CardSprite;image.type=Image.Type.Sliced;
    }
    void SkinRound(Image image){
        if(!f1RoundedSprite)EnsureTheme();
        if(!f1RoundedSprite)return;
        image.sprite=f1RoundedSprite;image.type=Image.Type.Sliced;
    }
    void SkinChamfer(Image image){
        if(!f1ChamferSprite)EnsureTheme();
        if(!f1ChamferSprite)return;
        image.sprite=f1ChamferSprite;image.type=Image.Type.Sliced;
    }
    void SkinPill(Image image){
        if(!f1PillSprite)EnsureTheme();
        if(!f1PillSprite)return;
        image.sprite=f1PillSprite;image.type=Image.Type.Sliced;
    }
    // Pins a true 1:1 square-pixel (w x h) HUD element directly to any edge/corner/center of the full-width safe area (ZERO stretch, ZERO floating gaps on 20:9/21:9 phones!)
    RectTransform HudEdgeRect(string name,float ax,float ay,float ox,float oy,float w,float h){
        var rt=new GameObject(name,typeof(RectTransform)).GetComponent<RectTransform>();
        rt.SetParent(screen,false);
        rt.anchorMin=rt.anchorMax=rt.pivot=new Vector2(ax,ay);
        rt.anchoredPosition=new Vector2(ox,oy);
        rt.sizeDelta=new Vector2(w,h);
        return rt;
    }
    // Pixel-exact local coordinate helpers inside any container of virtual size (pw, ph) -> ZERO squished circles or icons!
    RectTransform ChildRect(Transform parent,float pw,float ph,float x,float y,float w,float h,string name="Item"){
        var rt=new GameObject(name,typeof(RectTransform)).GetComponent<RectTransform>();
        rt.SetParent(parent,false);
        rt.anchorMin=new Vector2(x/pw,1f-(y+h)/ph);
        rt.anchorMax=new Vector2((x+w)/pw,1f-y/ph);
        rt.offsetMin=rt.offsetMax=Vector2.zero;
        return rt;
    }
    Image ChildBox(Transform parent,float pw,float ph,float x,float y,float w,float h,Color c,bool rounded=false,bool raycast=false){
        var rt=ChildRect(parent,pw,ph,x,y,w,h,"Box");
        var im=rt.gameObject.AddComponent<Image>();im.color=c;im.raycastTarget=raycast;
        if(rounded)SkinRound(im);
        return im;
    }
    Text ChildText(Transform parent,float pw,float ph,string val,float x,float y,float w,float h,int size,Color c,TextAnchor align=TextAnchor.MiddleLeft,bool bold=true){
        var rt=ChildRect(parent,pw,ph,x,y,w,h,"Text");
        var t=rt.gameObject.AddComponent<Text>();
        t.font=bold&&menuBold?menuBold:(menuFont?menuFont:font);
        t.text=val;t.fontSize=size;t.color=c;t.alignment=align;
        t.fontStyle=FontStyle.Normal;t.horizontalOverflow=HorizontalWrapMode.Overflow;t.verticalOverflow=VerticalWrapMode.Overflow;t.raycastTarget=false;
        return t;
    }
    MenuIconGraphic ChildIcon(Transform parent,float pw,float ph,string kind,float x,float y,float w,float h,Color c){
        var rt=ChildRect(parent,pw,ph,x,y,w,h,kind);
        var ic=rt.gameObject.AddComponent<MenuIconGraphic>();ic.Kind=kind;ic.color=c;ic.raycastTarget=false;
        return ic;
    }
    void CoverCropAspect(RawImage img,float targetAspect){
        if(!img||!img.texture||img.texture.height<=0||targetAspect<=.01f)return;
        float texAspect=(float)img.texture.width/img.texture.height;
        if(targetAspect>texAspect){
            float h=texAspect/targetAspect;
            img.uvRect=new UnityEngine.Rect(0f,(1f-h)*.5f,1f,h);
        }else{
            float w=targetAspect/texAspect;
            img.uvRect=new UnityEngine.Rect((1f-w)*.5f,0f,w,1f);
        }
    }
    void CoverCrop(RawImage img,float virtW,float virtH){
        CoverCropAspect(img,(virtW*Mathf.Max(.5f,safeAspectScale))/Mathf.Max(1f,virtH));
    }
    void MakeTyreBadge(Transform parent,float x,float y,float size,int compound,out Image ring,out Text letter,int fontSize=18){
        if(!f1TyreRingSprite)EnsureTheme();
        float sqW=size/Mathf.Max(1f,safeAspectScale);
        var rt=Rect(parent,"TyreRing",x+(size-sqW)*.5f,y,sqW,size);
        ring=rt.gameObject.AddComponent<Image>();
        ring.sprite=f1TyreRingSprite;ring.color=TyreTint(compound);ring.raycastTarget=false;
        letter=TimingText(rt,RaceSim.TYRE_LETTERS[Mathf.Clamp(compound,0,4)].ToString(),0,0,W,H,fontSize,TyreTint(compound),TextAnchor.MiddleCenter,true);
    }
    void ThemedBackdrop(){
        if(!f1GradLeftSprite)EnsureTheme();
        var photo=Resources.Load<Texture2D>("Gridforge/title-garage-069");
        if(photo){var rt=Rect(screen,"Cinematic glass backdrop",-160,-40,W+320,H+80);var r=rt.gameObject.AddComponent<RawImage>();r.texture=photo;r.color=new Color(.26f,.31f,.42f,1);r.raycastTarget=false;CoverCrop(r,W+320,H+80);}
        var shade=Rect(screen,"Dark overlay",-160,-40,W+320,H+80).gameObject.AddComponent<Image>();shade.color=new Color(.026f,.035f,.056f,.74f);shade.raycastTarget=false;
        var vig=Rect(screen,"Left vignette",-160,-40,1160,H+80).gameObject.AddComponent<Image>();vig.sprite=f1GradLeftSprite;vig.color=new Color(.020f,.028f,.046f,.72f);vig.raycastTarget=false;
    }
    void AttachGaragePreview(){
        if(!garagePreview){garagePreview=new GameObject("Two stationary setup bay cameras").AddComponent<GaragePreview>();garagePreview.Build(roster,weekend);}
        for(int i=0;i<2;i++){
            garagePreview.Refresh(i,weekend.drivers[i].compound[0]);
            float x=24+i*786;
            var rt=Rect(screen,"Driver "+i+" live pit box",x+406,242,346,250);var img=rt.gameObject.AddComponent<RawImage>();img.texture=garagePreview.View(i);img.raycastTarget=false;CoverCrop(img,346f,250f);
            HqText(screen,"GARAGE BAY  ·  CAR #"+roster.slotDriver(roster.playerSlot(i)).number,x+406,496,346,28,15,F1Sub,TextAnchor.MiddleCenter,true);
        }
    }
}
}
