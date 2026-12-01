using UnityEngine;
using UnityEngine.UI;
namespace Gridforge.UnityApp {
public sealed partial class Pitwall {
    bool themedPage;Sprite panelSprite;Texture2D panelTexture;GaragePreview garagePreview;
    void EndGaragePreview(){if(garagePreview){garagePreview.gameObject.SetActive(false);Destroy(garagePreview.gameObject);garagePreview=null;}}
    void EnsureTheme(){
        if(!menuFont){menuFont=Resources.Load<Font>("Gridforge/Barlow-Medium");menuBold=Resources.Load<Font>("Gridforge/Barlow-SemiBold");}
        if(panelSprite)return;
        int size=64;panelTexture=new Texture2D(size,size,TextureFormat.RGBA32,false){name="Original glass panel",wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Bilinear};
        var pixels=new Color[size*size];for(int y=0;y<size;y++)for(int x=0;x<size;x++){
            float dx=Mathf.Max(Mathf.Abs(x-(size-1)*.5f)-(size*.5f-9),0),dy=Mathf.Max(Mathf.Abs(y-(size-1)*.5f)-(size*.5f-9),0);
            float d=Mathf.Sqrt(dx*dx+dy*dy)-8;float a=1-Mathf.Clamp01(d+.5f),edge=Mathf.Clamp01(d+2.2f)*a;
            float shade=Mathf.Lerp(.81f,1.0f,y/(size-1f));pixels[y*size+x]=new Color(shade+edge*.22f,shade+edge*.22f,shade+edge*.22f,a);
        }
        panelTexture.SetPixels(pixels);panelTexture.Apply(false,true);panelSprite=Sprite.Create(panelTexture,new UnityEngine.Rect(0,0,size,size),new Vector2(.5f,.5f),100,0,SpriteMeshType.FullRect,new Vector4(12,12,12,12));
    }
    void Skin(Image image){if(!themedPage||!panelSprite)return;image.sprite=panelSprite;image.type=Image.Type.Sliced;}
    void ThemedBackdrop(){
        var photo=Resources.Load<Texture2D>("Gridforge/title-garage-069");
        if(photo){var rt=Rect(screen,"Cinematic glass backdrop",0,0,W,H);var r=rt.gameObject.AddComponent<RawImage>();r.texture=photo;r.color=new Color(.28f,.33f,.39f,1);r.raycastTarget=false;}
        var shade=Rect(screen,"Dark overlay",0,0,W,H).gameObject.AddComponent<Image>();shade.color=new Color(.018f,.026f,.039f,.66f);shade.raycastTarget=false;
    }
    void AttachGaragePreview(){
        if(!garagePreview){garagePreview=new GameObject("Two stationary setup bay cameras").AddComponent<GaragePreview>();garagePreview.Build(roster,weekend);}
        for(int i=0;i<2;i++){
            garagePreview.Refresh(i,weekend.drivers[i].compound[0]);
            float x=24+i*786;
            var rt=Rect(screen,"Driver "+i+" live pit box",x+406,244,346,264);var img=rt.gameObject.AddComponent<RawImage>();img.texture=garagePreview.View(i);img.raycastTarget=false;
            Label(screen,"PIT BOX  /  CAR "+roster.slotDriver(roster.playerSlot(i)).number,x+406,510,346,31,17,Muted,TextAnchor.MiddleCenter);
        }
    }
}
}
