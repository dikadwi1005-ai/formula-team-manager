using System;
using Gridforge.Core;
using UnityEngine;
using UnityEngine.UI;
namespace Gridforge.UnityApp {
public sealed partial class Pitwall {
    bool themedPage;
    Sprite panelSprite,f1CardSprite,f1ChamferSprite,f1PillSprite,f1TyreRingSprite,f1GradTopSprite,f1GradLeftSprite,f1RoundedSprite,f1DotSprite;
    Sprite f1LightGridSprite,f1CyanGridSprite,f1MenuSplitSprite,f1DarkGridSprite,f1DonutSprite;
    Texture2D panelTexture,f1CardTex,f1ChamferTex,f1PillTex,f1TyreRingTex,f1GradTopTex,f1GradLeftTex,f1RoundedTex,f1DotTex;
    Texture2D f1LightGridTex,f1CyanGridTex,f1MenuSplitTex,f1DarkGridTex,f1DonutTex;
    GaragePreview garagePreview;
    StudioShowcase studioShowcase;
    AudioSource menuBgmSource;
    AudioClip menuBgmClip;
    void EnsureMenuMusic(){
        if(!menuBgmClip)menuBgmClip=Resources.Load<AudioClip>("Gridforge/Audio/menu_bgm");
        if(!menuBgmClip)return;
        if(!menuBgmSource){
            var go=new GameObject("Gridforge Menu BGM");
            go.transform.SetParent(transform,false);
            menuBgmSource=go.AddComponent<AudioSource>();
            menuBgmSource.clip=menuBgmClip;
            menuBgmSource.loop=true;
            menuBgmSource.playOnAwake=false;
            menuBgmSource.spatialBlend=0f;
            menuBgmSource.volume=.52f;
        }
        menuBgmSource.mute=PlayerPrefs.GetInt("sound",1)==0;
        if(!menuBgmSource.isPlaying)menuBgmSource.Play();
    }
    void StopMenuMusic(){
        if(menuBgmSource&&menuBgmSource.isPlaying)menuBgmSource.Stop();
    }

    // ── AUTHENTIC F1 MANAGER 24 DESIGN TOKENS (Matched 1:1 to 70 reference screenshots) ──
    static readonly Color F1LightBg=new Color(.84f,.86f,.89f,1f);
    static readonly Color F1LightInk=new Color(.11f,.13f,.18f,1f);
    static readonly Color F1CardDark=new Color(.114f,.125f,.176f,.96f);
    static readonly Color F1CardRow=new Color(.155f,.169f,.235f,.96f);
    static readonly Color F1CardBorder=new Color(.29f,.32f,.42f,.86f);
    static readonly Color F1ActiveWhite=new Color(.955f,.965f,.980f,1f);
    static readonly Color F1ActiveInk=new Color(.10f,.115f,.165f,1f);
    static readonly Color F1RibbonTeal=new Color(.095f,.235f,.275f,.97f);
    static readonly Color F1RibbonCyan=new Color(.06f,.86f,.82f,1f);
    static readonly Color F1RibbonCrimson=new Color(.42f,.075f,.135f,.97f);
    static readonly Color F1Purple=new Color(.68f,.34f,.96f,1f);
    static readonly Color F1Magenta=new Color(.88f,.18f,.54f,1f);
    static readonly Color F1YellowFlag=new Color(.94f,.83f,.04f,1f);

    void EndGaragePreview(){if(garagePreview){garagePreview.gameObject.SetActive(false);Destroy(garagePreview.gameObject);garagePreview=null;}}
    void EndStudioShowcase(){if(studioShowcase){studioShowcase.gameObject.SetActive(false);Destroy(studioShowcase.gameObject);studioShowcase=null;}}
    StudioShowcase EnsureStudioShowcase(){
        if(!studioShowcase){
            studioShowcase=new GameObject("Live 3D Studio Showcase").AddComponent<StudioShowcase>();
            studioShowcase.EnsureBuilt();
        }
        return studioShowcase;
    }

    void EnsureTheme(){
        if(!menuFont){menuFont=Resources.Load<Font>("Gridforge/Barlow-Medium");menuBold=Resources.Load<Font>("Gridforge/Barlow-SemiBold");}
        if(!timingItalic)timingItalic=Resources.Load<Font>("Gridforge/Barlow-BoldItalic");
        if(panelSprite)return;

        const int sz=64;
        // 1. Sleek F1 Manager 24 Card Sprite (9-sliced 64x64)
        f1CardTex=new Texture2D(sz,sz,TextureFormat.RGBA32,false){name="F1M24 Card",wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Bilinear};
        var px=new Color[sz*sz];
        for(int y=0;y<sz;y++)for(int x=0;x<sz;x++){
            int cx=Mathf.Min(x,sz-1-x),cy=Mathf.Min(y,sz-1-y);
            float cut=(cx+cy)-4.0f;
            float a=Mathf.Clamp01(cut+.5f);
            float border=(cx<2||cy<2||cut<1.6f)?1f:0f;
            float topRim=(y>=sz-2)?0.20f:0f;
            float grad=Mathf.Lerp(0.90f,1.08f,y/(sz-1f));
            float lum=Mathf.Clamp01(grad+border*0.14f+topRim);
            px[y*sz+x]=new Color(lum,lum,lum,a);
        }
        f1CardTex.SetPixels(px);f1CardTex.Apply(false,true);
        f1CardSprite=Sprite.Create(f1CardTex,new UnityEngine.Rect(0,0,sz,sz),new Vector2(.5f,.5f),100,0,SpriteMeshType.FullRect,new Vector4(10,10,10,10));
        panelSprite=f1CardSprite;panelTexture=f1CardTex;

        // 1B. Smooth Rounded-Corner F1M24 Panel Sprite (9-sliced 64x64, 10px radius)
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

        // 1C. Crisp Anti-Aliased Solid Circle Sprite
        f1DotTex=new Texture2D(sz,sz,TextureFormat.RGBA32,false){name="F1M24 Solid Circle",wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Bilinear};
        var dpx=new Color[sz*sz];
        for(int y=0;y<sz;y++)for(int x=0;x<sz;x++){
            float r=Mathf.Sqrt((x-hsz)*(x-hsz)+(y-hsz)*(y-hsz));
            float a=1f-Mathf.Clamp01(r-28.5f);
            dpx[y*sz+x]=new Color(1f,1f,1f,a);
        }
        f1DotTex.SetPixels(dpx);f1DotTex.Apply(false,true);
        f1DotSprite=Sprite.Create(f1DotTex,new UnityEngine.Rect(0,0,sz,sz),new Vector2(.5f,.5f),100);

        // 1D. Crisp Thin Anti-Aliased Donut Ring Sprite (Mentality Hub / Finances / Sponsor Funding)
        f1DonutTex=new Texture2D(128,128,TextureFormat.RGBA32,false){name="F1M24 Donut Ring",wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Bilinear};
        var dnpx=new Color[128*128];
        float dHalf=63.5f;
        for(int y=0;y<128;y++)for(int x=0;x<128;x++){
            float r=Mathf.Sqrt((x-dHalf)*(x-dHalf)+(y-dHalf)*(y-dHalf));
            float outer=1f-Mathf.Clamp01(r-60f);
            float inner=Mathf.Clamp01(r-47f);
            dnpx[y*128+x]=new Color(1f,1f,1f,outer*inner);
        }
        f1DonutTex.SetPixels(dnpx);f1DonutTex.Apply(false,true);
        f1DonutSprite=Sprite.Create(f1DonutTex,new UnityEngine.Rect(0,0,128,128),new Vector2(.5f,.5f),100);

        // 2. Signature F1 Manager 24 Beveled / Angled Button Sprite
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
            float sheen=Mathf.Lerp(0.86f,1.14f,y/(sz-1f));
            float lum=Mathf.Clamp01(sheen+edge);
            bpx[y*sz+x]=new Color(lum,lum,lum,a);
        }
        f1ChamferTex.SetPixels(bpx);f1ChamferTex.Apply(false,true);
        f1ChamferSprite=Sprite.Create(f1ChamferTex,new UnityEngine.Rect(0,0,sz,sz),new Vector2(.5f,.5f),100,0,SpriteMeshType.FullRect,new Vector4(14,14,14,14));

        // 3. Smooth Pill Capsule Sprite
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

        // 4. Official Pirelli Circular Tyre Ring Sprite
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

        // 6. Signature F1M24 Light Architectural Silver-Grid Backdrop (384x168 matches 2600x1140 full-bleed -> 1:1 square cells!)
        const int gw=384,gh=168;
        f1LightGridTex=new Texture2D(gw,gh,TextureFormat.RGBA32,false){name="F1M24 Light Grid",wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Bilinear};
        var lpx=new Color[gw*gh];
        for(int y=0;y<gh;y++)for(int x=0;x<gw;x++){
            float fx=x/(float)(gw-1),fy=y/(float)(gh-1);
            float baseL=Mathf.Lerp(.89f,.76f,fy)+Mathf.Lerp(.04f,-.04f,fx);
            bool major=(x%24==0)||(y%24==0);
            bool minor=(x%6==0&&y%6==0);
            float line=major?-.055f:minor?-.025f:0f;
            float diag=Mathf.Abs((fx*1.4f+fy*.9f)-1.55f)<.07f?0.035f:0f;
            float r=Mathf.Clamp01(baseL+line+diag-.01f);
            float g=Mathf.Clamp01(baseL+line+diag);
            float b=Mathf.Clamp01(baseL+line+diag+.025f);
            lpx[y*gw+x]=new Color(r,g,b,1f);
        }
        f1LightGridTex.SetPixels(lpx);f1LightGridTex.Apply(false,true);
        f1LightGridSprite=Sprite.Create(f1LightGridTex,new UnityEngine.Rect(0,0,gw,gh),new Vector2(.5f,.5f),100);

        // 7. Signature F1M24 Create-A-Team Dark-Navy -> Cyan-Teal Grid Backdrop
        f1CyanGridTex=new Texture2D(gw,gh,TextureFormat.RGBA32,false){name="F1M24 Cyan Grid",wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Bilinear};
        var cpx=new Color[gw*gh];
        for(int y=0;y<gh;y++)for(int x=0;x<gw;x++){
            float fx=x/(float)(gw-1),fy=y/(float)(gh-1);
            float mix=Mathf.Pow(Mathf.Clamp01((fx-.22f)/.72f),1.35f);
            Color dark=new Color(.086f,.094f,.145f,1f);
            Color cyan=new Color(.055f,.475f,.545f,1f);
            Color c=Color.Lerp(dark,cyan,mix*(.82f+.18f*(1f-fy)));
            if(x%16==0||y%16==0){c.r+=.028f*mix+.008f;c.g+=.045f*mix+.010f;c.b+=.052f*mix+.014f;}
            cpx[y*gw+x]=c;
        }
        f1CyanGridTex.SetPixels(cpx);f1CyanGridTex.Apply(false,true);
        f1CyanGridSprite=Sprite.Create(f1CyanGridTex,new UnityEngine.Rect(0,0,gw,gh),new Vector2(.5f,.5f),100);

        // 8. Signature F1M24 Main Menu Split Backdrop (Architectural Silver-Grey Left -> Pure Black Right, exact Batch 1 image.png!)
        f1MenuSplitTex=new Texture2D(gw,gh,TextureFormat.RGBA32,false){name="F1M24 Menu Split",wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Bilinear};
        var mpx=new Color[gw*gh];
        for(int y=0;y<gh;y++)for(int x=0;x<gw;x++){
            float fx=x/(float)(gw-1),fy=y/(float)(gh-1);
            float t=Mathf.Clamp01((fx-.29f)/.21f);
            t=t*t*(3f-2f*t);
            float sil=Mathf.Lerp(.82f,.68f,fy);
            if(x%24==0||y%24==0)sil-=.04f;
            Color leftCol=new Color(sil-.01f,sil,sil+.015f,1f);
            Color rightCol=new Color(.018f,.020f,.028f,1f);
            mpx[y*gw+x]=Color.Lerp(leftCol,rightCol,t);
        }
        f1MenuSplitTex.SetPixels(mpx);f1MenuSplitTex.Apply(false,true);
        f1MenuSplitSprite=Sprite.Create(f1MenuSplitTex,new UnityEngine.Rect(0,0,gw,gh),new Vector2(.5f,.5f),100);

        // 9. Signature F1M24 Dark Slate Architectural Backdrop (Session Options — Exact Batch 4 image_11.png!)
        f1DarkGridTex=new Texture2D(gw,gh,TextureFormat.RGBA32,false){name="F1M24 Dark Grid",wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Bilinear};
        var dgx=new Color[gw*gh];
        for(int y=0;y<gh;y++)for(int x=0;x<gw;x++){
            float fx=x/(float)(gw-1),fy=y/(float)(gh-1);
            bool cornerBand=(fx*1.1f+fy*.7f<.55f)||(fx*1.1f+fy*.7f>1.32f);
            float baseR=cornerBand?.092f:.118f,baseG=cornerBand?.098f:.126f,baseB=cornerBand?.142f:.178f;
            bool dot=cornerBand&&(x%6==0&&y%6==0);
            if(dot){baseR+=.028f;baseG+=.030f;baseB+=.040f;}
            dgx[y*gw+x]=new Color(baseR,baseG,baseB,1f);
        }
        f1DarkGridTex.SetPixels(dgx);f1DarkGridTex.Apply(false,true);
        f1DarkGridSprite=Sprite.Create(f1DarkGridTex,new UnityEngine.Rect(0,0,gw,gh),new Vector2(.5f,.5f),100);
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
    // Pins a true 1:1 square-pixel (w x h) HUD element directly to any edge/corner/center of the full-width safe area
    RectTransform HudEdgeRect(string name,float ax,float ay,float ox,float oy,float w,float h){
        var rt=new GameObject(name,typeof(RectTransform)).GetComponent<RectTransform>();
        rt.SetParent(screen,false);
        rt.anchorMin=rt.anchorMax=rt.pivot=new Vector2(ax,ay);
        rt.anchoredPosition=new Vector2(ox,oy);
        rt.sizeDelta=new Vector2(w,h);
        return rt;
    }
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

    // ── AUTHENTIC F1 MANAGER 24 SHARED BACKDROPS & LIVE 3D STUDIO SHOWROOM ──
    RawImage MountLiveStudio(
        StudioMode mode,string teamId,Color primary,Color secondary,Color accent,
        int num1,int num2,bool customPaint=false,int compound=0,int subView=0,
        bool topFrostedBar=false,bool leftSilverBlend=false,bool leftDarkBlend=false,string vehicleOverride=null){
        if(!f1LightGridSprite)EnsureTheme();
        var sc=EnsureStudioShowcase();
        try{sc.Configure(mode,teamId,primary,secondary,accent,num1,num2,customPaint,compound,subView,vehicleOverride);}
        catch(Exception ex){Debug.LogWarning("MountLiveStudio Configure error: "+ex.Message);}
        RawImage pr=null;
        float fullW=W+sideExtra*2f+40f, fullH=H+40f;
        if(sc.Texture){
            pr=Rect(screen,"Live3DStudio",-sideExtra-20f,-20f,fullW,fullH).gameObject.AddComponent<RawImage>();
            pr.texture=sc.Texture;pr.color=Color.white;pr.raycastTarget=false;
            CoverCrop(pr,fullW,fullH);
        }else{
            var photo=Resources.Load<Texture2D>("Gridforge/title-garage-069");
            if(photo){
                pr=Rect(screen,"Live3DStudioFallback",-sideExtra-20f,-20f,fullW,fullH).gameObject.AddComponent<RawImage>();
                pr.texture=photo;pr.color=new Color(.90f,.93f,.98f,1f);pr.raycastTarget=false;
                CoverCrop(pr,fullW,fullH);
            }
        }
        if(leftSilverBlend){
            var grid=Rect(screen,"LeftSilverGrid",-500,-120,1040,H+240).gameObject.AddComponent<Image>();
            grid.sprite=f1LightGridSprite;grid.color=Color.white;grid.raycastTarget=false;
            var fade=Rect(screen,"LeftSilverFade",320,-120,560,H+240).gameObject.AddComponent<Image>();
            fade.sprite=f1GradLeftSprite;fade.color=new Color(.84f,.86f,.89f,.98f);fade.raycastTarget=false;
        }
        if(leftDarkBlend){
            var darkBase=Rect(screen,"LeftDarkPanel",-500,-120,1040,H+240).gameObject.AddComponent<Image>();
            darkBase.color=new Color(.086f,.094f,.145f,.99f);darkBase.raycastTarget=false;
            var fade=Rect(screen,"LeftDarkFade",440,-120,440,H+240).gameObject.AddComponent<Image>();
            fade.sprite=f1GradLeftSprite;fade.color=new Color(.086f,.094f,.145f,.99f);fade.raycastTarget=false;
        }
        if(topFrostedBar){
            var topBar=Rect(screen,"Top Frosted Band",-500,-120,W+1000,206).gameObject.AddComponent<Image>();
            topBar.color=new Color(.86f,.88f,.92f,.84f);topBar.raycastTarget=false;
        }
        return pr;
    }
    void DrawDriverPortrait(Transform parent,float x,float y,float w,float h,string key,Color primary,Color secondary,Color accent,int driverSeed,bool wearCap=false){
        var sc=EnsureStudioShowcase();
        var tex=sc!=null?sc.GetDriverPortrait(key,primary,secondary,accent,driverSeed,wearCap):null;
        if(tex){
            var rt=Rect(parent,"DriverPortrait_"+key,x,y,w,h);
            var img=rt.gameObject.AddComponent<RawImage>();
            img.texture=tex;img.color=Color.white;img.raycastTarget=false;
            CoverCrop(img,w,h);
        }else{
            HqIcon(parent,"helmet",x,y,w,h,primary);
        }
    }
    void F1LightBackdrop(bool showStudioRight=false,int hqSubView=0){
        if(!f1LightGridSprite)EnsureTheme();
        if(showStudioRight&&roster!=null){
            var sel=roster.sourceTeam(team);
            Color tc=TeamTint(sel.color);
            MountLiveStudio(
                StudioMode.HqGarage,sel.id,tc,new Color(.10f,.12f,.16f,1f),Color.Lerp(tc,White,.28f),
                sel.drivers[0].number,sel.drivers[1].number,false,0,hqSubView,
                false,true,false);
            return;
        }
        var bg=Rect(screen,"F1M24 Light Architectural Grid",-500,-120,W+1000,H+240).gameObject.AddComponent<Image>();
        bg.sprite=f1LightGridSprite;bg.color=Color.white;bg.raycastTarget=false;
    }
    void F1StudioBackdrop(bool topFrostedBar=true){
        if(!f1LightGridSprite)EnsureTheme();
        var photo=Resources.Load<Texture2D>("Gridforge/title-garage-069");
        if(photo){
            var pr=Rect(screen,"F1M24 Full Studio Photo",-500,-120,W+1000,H+240).gameObject.AddComponent<RawImage>();
            pr.texture=photo;pr.color=new Color(.90f,.93f,.98f,1f);pr.raycastTarget=false;
            CoverCrop(pr,W+1000,H+240);
        }else{
            var bg=Rect(screen,"F1M24 Studio Fallback",-500,-120,W+1000,H+240).gameObject.AddComponent<Image>();
            bg.sprite=f1LightGridSprite;bg.color=Color.white;bg.raycastTarget=false;
        }
        var wash=Rect(screen,"Studio Subtle Wash",-500,-120,W+1000,H+240).gameObject.AddComponent<Image>();
        wash.color=new Color(.08f,.10f,.15f,.18f);wash.raycastTarget=false;
        if(topFrostedBar){
            var topBar=Rect(screen,"Top Frosted Band",-500,-120,W+1000,206).gameObject.AddComponent<Image>();
            topBar.color=new Color(.86f,.88f,.92f,.86f);topBar.raycastTarget=false;
        }
    }
    void F1CyanBackdrop(){
        if(!f1CyanGridSprite)EnsureTheme();
        var bg=Rect(screen,"F1M24 Cyan Blueprint Grid",-500,-120,W+1000,H+240).gameObject.AddComponent<Image>();
        bg.sprite=f1CyanGridSprite;bg.color=Color.white;bg.raycastTarget=false;
    }
    void F1DarkGridBackdrop(){
        if(!f1DarkGridSprite)EnsureTheme();
        var bg=Rect(screen,"F1M24 Dark Architectural Grid",-500,-120,W+1000,H+240).gameObject.AddComponent<Image>();
        bg.sprite=f1DarkGridSprite;bg.color=Color.white;bg.raycastTarget=false;
    }
    RectTransform F1DarkCard(float x,float y,float w,float h,bool whiteHighlight=false,Color? customFill=null,Action onClick=null){
        if(!f1RoundedSprite)EnsureTheme();
        var outer=Rect(screen,"F1CardOuter",x,y,w,h);
        var oIm=outer.gameObject.AddComponent<Image>();SkinRound(oIm);
        oIm.color=whiteHighlight?F1ActiveWhite:F1CardBorder;oIm.raycastTarget=onClick!=null;
        var inner=Rect(screen,"F1CardInner",x+(whiteHighlight?2.5f:1.5f),y+(whiteHighlight?2.5f:1.5f),w-(whiteHighlight?5f:3f),h-(whiteHighlight?5f:3f));
        var iIm=inner.gameObject.AddComponent<Image>();SkinRound(iIm);
        iIm.color=customFill??F1CardDark;iIm.raycastTarget=false;
        if(onClick!=null){
            var btn=outer.gameObject.AddComponent<Button>();btn.targetGraphic=oIm;
            var cols=btn.colors;cols.highlightedColor=new Color(1.12f,1.14f,1.20f,1f);cols.pressedColor=new Color(.82f,.85f,.90f,1f);btn.colors=cols;
            btn.onClick.AddListener(()=>onClick());
        }
        return outer;
    }
    void F1LightHeader(string title,string subTitle=null,Action backAction=null,bool darkMode=false){
        float edgeL=24f-sideExtra;
        float tx=edgeL+2f;
        if(backAction!=null){
            var back=Block(screen,edgeL,14,56,56,F1CardDark);SkinRound(back.GetComponent<Image>());
            var b=back.gameObject.AddComponent<Button>();b.targetGraphic=back.GetComponent<Image>();
            b.onClick.AddListener(()=>backAction());
            ChildText(back,56,56,"←",0,0,56,56,28,White,TextAnchor.MiddleCenter,true);
            tx=edgeL+68f;
        }
        HqText(screen,"//",tx,14,38,56,32,F1Red,TextAnchor.MiddleLeft,true);
        HqText(screen,title.ToUpperInvariant(),tx+38,14,620,56,30,darkMode?White:F1LightInk,TextAnchor.MiddleLeft,true);
        if(!string.IsNullOrEmpty(subTitle)){
            float titleW=Mathf.Min(430f,title.Length*19f+44f);
            HqText(screen,"/  "+subTitle.ToUpperInvariant(),tx+38+titleW,16,420,52,21,darkMode?F1Sub:new Color(.30f,.34f,.42f,1f),TextAnchor.MiddleLeft,true);
        }
    }
    void F1ActionRibbon(string title,string subtitle,Action onClick,bool crimson=false,bool blocked=false){
        float rw=460f,rh=84f;
        var r=HudEdgeRect("F1ActionRibbon",1f,1f,sideExtra,0f,rw,rh);
        Color bg=blocked?new Color(.24f,.26f,.32f,.94f):(crimson?F1RibbonCrimson:F1RibbonTeal);
        Color accent=blocked?F1Sub:(crimson?F1Red:F1RibbonCyan);
        var im=ChildBox(r,rw,rh,0,0,rw,rh,bg,false,onClick!=null&&!blocked);
        ChildBox(r,rw,rh,0,rh-4,rw,4,accent,false,false);
        ChildBox(r,rw,rh,rw-60,0,22,rh,new Color(accent.r,accent.g,accent.b,.34f),false,false);
        ChildBox(r,rw,rh,rw-28,0,15,rh,new Color(accent.r,accent.g,accent.b,.52f),false,false);
        ChildText(r,rw,rh,blocked?"⊘":"»",18,0,48,rh,36,accent,TextAnchor.MiddleCenter,true);
        ChildText(r,rw,rh,title,72,10,rw-116,36,26,blocked?F1Sub:White,TextAnchor.MiddleLeft,true);
        if(!string.IsNullOrEmpty(subtitle))
            ChildText(r,rw,rh,subtitle,72,46,rw-116,28,16,blocked?F1Sub:new Color(.84f,.90f,.96f,.94f),TextAnchor.MiddleLeft,false);
        if(onClick!=null&&!blocked){
            var btn=im.gameObject.AddComponent<Button>();btn.targetGraphic=im;
            var cols=btn.colors;cols.highlightedColor=new Color(1.16f,1.20f,1.24f,1f);cols.pressedColor=new Color(.78f,.82f,.86f,1f);btn.colors=cols;
            btn.onClick.AddListener(()=>onClick());
        }
    }
    void F1SubTabBar(string[] labels,int activeIdx,float x,float y,Action<int> onSelect){
        float cx=x;
        for(int i=0;i<labels.Length;i++){
            int idx=i;bool act=i==activeIdx;
            float tw=Mathf.Max(136f,labels[i].Length*13.8f+44f);
            var tab=Block(screen,cx,y,tw,48,act?F1ActiveWhite:F1CardDark);
            SkinRound(tab.GetComponent<Image>());
            var btn=tab.gameObject.AddComponent<Button>();btn.targetGraphic=tab.GetComponent<Image>();
            btn.onClick.AddListener(()=>onSelect(idx));
            ChildText(tab,tw,48,labels[i],0,0,tw,48,18,act?F1ActiveInk:White,TextAnchor.MiddleCenter,true);
            cx+=tw+10f;
        }
    }
    void F1DonutWidget(Transform parent,float x,float y,float size,Color primary,string centerText,Color? centerCol=null,int fontSize=24){
        if(!f1DonutSprite)EnsureTheme();
        var rt=Rect(parent,"F1Donut",x,y,size,size);
        var bg=rt.gameObject.AddComponent<Image>();bg.sprite=f1DonutSprite;bg.color=new Color(.24f,.27f,.35f,.85f);bg.raycastTarget=false;
        var fgRt=Rect(rt,"F1DonutFill",0,0,W,H);
        var fg=fgRt.gameObject.AddComponent<Image>();fg.sprite=f1DonutSprite;fg.color=primary;fg.raycastTarget=false;
        if(!string.IsNullOrEmpty(centerText))
            TimingText(rt,centerText,0,0,W,H,fontSize,centerCol??White,TextAnchor.MiddleCenter,true);
    }

    void ThemedBackdrop(){
        if(!f1GradLeftSprite)EnsureTheme();
        var photo=Resources.Load<Texture2D>("Gridforge/title-garage-069");
        if(photo){var rt=Rect(screen,"Cinematic glass backdrop",-500,-120,W+1000,H+240);var r=rt.gameObject.AddComponent<RawImage>();r.texture=photo;r.color=new Color(.26f,.31f,.42f,1);r.raycastTarget=false;CoverCrop(r,W+1000,H+240);}
        var shade=Rect(screen,"Dark overlay",-500,-120,W+1000,H+240).gameObject.AddComponent<Image>();shade.color=new Color(.026f,.035f,.056f,.74f);shade.raycastTarget=false;
        var vig=Rect(screen,"Left vignette",-500,-120,1500,H+240).gameObject.AddComponent<Image>();vig.sprite=f1GradLeftSprite;vig.color=new Color(.020f,.028f,.046f,.72f);vig.raycastTarget=false;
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
