// Original procedural coat bound to static chassis geometry. No extra decals,
// UV dependencies, game textures, or world-space sliding at steering speed.
Shader "Gridforge/Season Livery" {
 Properties {
  _Color("Primary paint", Color)=(0.5,0.5,0.5,1)
  _SecondaryColor("Secondary paint", Color)=(0.08,0.09,0.1,1)
  _AccentColor("Accent paint", Color)=(0.9,0.9,0.9,1)
  _NumberColor("Race number", Color)=(1,1,1,1)
  _Metallic("Metallic", Range(0,1))=0.11
  _Glossiness("Coat smoothness", Range(0,1))=0.60
  _RaceNumber("Race number", Float)=0
  _RaceNumberAtlas("Number glyphs",2D)="black"{}
  _NumberTop("Fitted nose x/z and size",Vector)=(0,0,0,0)
  _NumberHeight("Fitted nose height",Vector)=(0,0,0,0)
  _CarShape("Half width, half length, ground", Vector)=(0.95,2.75,0,0)
  _PaintLayout("Edge, sweep, curve, stripe", Vector)=(0.5,-0.25,0.06,0.05)
  _PaintExtra("Spine and tail", Vector)=(0.04,0.2,0,0)
 }
 SubShader {
  Tags { "RenderType"="Opaque" "Queue"="Geometry" }
  LOD 250
  CGPROGRAM
  #pragma surface surf Standard fullforwardshadows vertex:vert addshadow
  #pragma target 3.0
  #include "UnityCG.cginc"
  fixed4 _Color,_SecondaryColor,_AccentColor,_NumberColor;
  half _Metallic,_Glossiness;float _RaceNumber;
  float4 _CarShape,_PaintLayout,_PaintExtra,_NumberTop,_NumberHeight;
  sampler2D _RaceNumberAtlas;
  float4x4 _PaintToCar;
  struct Input { float3 chassisPosition; float3 chassisNormal; };
  void vert(inout appdata_full v,out Input o) {
    UNITY_INITIALIZE_OUTPUT(Input,o);
    o.chassisPosition=mul(_PaintToCar,v.vertex).xyz;
    o.chassisNormal=mul((float3x3)_PaintToCar,v.normal);
  }
  void surf(Input i,inout SurfaceOutputStandard o) {
    float3 p=i.chassisPosition;
    float3 n=normalize(i.chassisNormal);
    float x=p.x/max(.1,_CarShape.x),a=abs(x);
    float z=saturate(.5+.5*p.z/max(.1,_CarShape.y));
    float edge=clamp(_PaintLayout.x+_PaintLayout.y*(z-.5)+_PaintLayout.z*sin(z*3.14159265),.20,.82);
    float side=max(smoothstep(edge-.018,edge+.018,a),1-smoothstep(_PaintExtra.y-.025,_PaintExtra.y+.025,z));
    float stripe=(1-smoothstep(_PaintLayout.w*.5,_PaintLayout.w*.5+.016,abs(a-edge)))*smoothstep(_PaintExtra.y-.02,_PaintExtra.y+.04,z);
    float spine=_PaintExtra.x>0?(1-smoothstep(_PaintExtra.x,_PaintExtra.x+.015,a))*smoothstep(.30,.34,z)*(1-smoothstep(.88,.92,z)):0;
    fixed3 paint=lerp(lerp(_Color.rgb,_SecondaryColor.rgb,side),_AccentColor.rgb,max(stripe,spine));
    // A geometry-tested, continuous patch on the exposed nose. The print
    // is inside the opaque paint, never a coplanar decal or multi-sided box.
    float2 topUV=float2(.5-(x-_NumberTop.x)/max(.001,_NumberTop.z),
                       .5-(p.z/max(.1,_CarShape.y)-_NumberTop.y)/max(.001,_NumberTop.w));
    float height=(p.y-_CarShape.z)/max(.1,_CarShape.y);
    float mask=step(0,topUV.x)*step(topUV.x,1)*step(0,topUV.y)*step(topUV.y,1)*
      step(_NumberHeight.x,height)*step(height,_NumberHeight.y)*smoothstep(.2,.45,n.y)*step(1,_RaceNumber);
    float id=floor(clamp(_RaceNumber,0,99)+.5);
    float2 cell=float2(fmod(id,10),floor(id/10));
    float2 glyph=tex2D(_RaceNumberAtlas,(cell+clamp(topUV,.006,.994))*.1).rg*mask;
    fixed3 outline=dot(_NumberColor.rgb,fixed3(.299,.587,.114))>.5?fixed3(.018,.023,.03):fixed3(.96,.97,.98);
    paint=lerp(paint,outline,glyph.g);
    o.Albedo=lerp(paint,_NumberColor.rgb,glyph.r);
    o.Metallic=lerp(_Metallic,.03,glyph.g);
    o.Emission=paint*.035;
    o.Smoothness=lerp(_Glossiness,.48,glyph.g);
    o.Alpha=1;
  }
  ENDCG
 }
 FallBack "Standard"
}
