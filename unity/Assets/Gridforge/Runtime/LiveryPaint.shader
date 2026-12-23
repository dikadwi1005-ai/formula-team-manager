// Original procedural motorsport livery coat bound to static chassis geometry.
// Includes carbon-fiber weave contrast on dark secondary bodywork, multi-zone
// nose/sidepod racing slashes, clearcoat metallic contrast, and fitted nose numbers.
Shader "Gridforge/Season Livery" {
 Properties {
  _Color("Primary paint", Color)=(0.5,0.5,0.5,1)
  _SecondaryColor("Secondary paint", Color)=(0.08,0.09,0.1,1)
  _AccentColor("Accent paint", Color)=(0.9,0.9,0.9,1)
  _NumberColor("Race number", Color)=(1,1,1,1)
  _Metallic("Metallic", Range(0,1))=0.22
  _Glossiness("Coat smoothness", Range(0,1))=0.72
  _RaceNumber("Race number", Float)=0
  _RaceNumberAtlas("Number glyphs",2D)="black"{}
  _NumberTop("Fitted nose x/z and size",Vector)=(0,0,0,0)
  _NumberHeight("Fitted nose height",Vector)=(0,0,0,0)
  _CarShape("Half width, half length, ground", Vector)=(0.95,2.75,0,0)
  _PaintLayout("Edge, sweep, curve, stripe", Vector)=(0.5,-0.25,0.06,0.05)
  _PaintExtra("Spine, tail, nose band, side slash", Vector)=(0.04,0.2,0.84,0.46)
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
    float hNorm=saturate((p.y-_CarShape.z)/max(.2,_CarShape.x));

    // Primary / Secondary boundary + crisp flowing pinstripe
    float edge=clamp(_PaintLayout.x+_PaintLayout.y*(z-.5)+_PaintLayout.z*sin(z*3.14159265),.20,.82);
    float side=max(smoothstep(edge-.014,edge+.014,a),1-smoothstep(_PaintExtra.y-.022,_PaintExtra.y+.022,z));
    // Lower floor / undercut exposed carbon band
    float lowerCarbon=(1-smoothstep(.12,.22,hNorm))*smoothstep(.16,.30,a);
    side=max(side,lowerCarbon*.85);

    float stripe=(1-smoothstep(_PaintLayout.w*.5,_PaintLayout.w*.5+.012,abs(a-edge)))*smoothstep(_PaintExtra.y-.02,_PaintExtra.y+.04,z);
    float spine=_PaintExtra.x>0?(1-smoothstep(_PaintExtra.x,_PaintExtra.x+.012,a))*smoothstep(.26,.31,z)*(1-smoothstep(.88,.92,z)):0;

    // Nose-tip racing chevron/band (forward of nose race number)
    float noseZ=_PaintExtra.z>0.1?_PaintExtra.z:0.86;
    float noseBand=(1-smoothstep(.022,.034,abs(z-noseZ-a*.08)))*(1-smoothstep(.22,.28,a))*smoothstep(.25,.45,n.y);

    // Sidepod diagonal racing slash along flanks
    float slashZ=_PaintExtra.w>0.1?_PaintExtra.w:0.46;
    float slashLine=abs((z-slashZ)-(hNorm-.35)*.45);
    float sideSlash=(1-smoothstep(.016,.028,slashLine))*smoothstep(.35,.55,abs(n.x))*smoothstep(.26,.40,a)*smoothstep(.18,.28,hNorm);

    // Subtle procedural carbon-fiber diagonal weave on dark secondary zones
    float weave=sin((p.x+p.z)*135.0)*sin((p.x-p.z)*135.0);
    fixed3 secCol=_SecondaryColor.rgb*(1.0+weave*.065);

    float accentMask=max(max(stripe,spine),max(noseBand,sideSlash));
    fixed3 basePaint=lerp(_Color.rgb,secCol,side);
    fixed3 paint=lerp(basePaint,_AccentColor.rgb,accentMask);

    // Geometry-tested continuous nose race number print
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
    // Glossy metallic clearcoat on primary/accent paint, satin carbon on dark secondary bodywork
    half zoneMetal=lerp(lerp(_Metallic,.08,side),_Metallic+.12,accentMask);
    half zoneSmooth=lerp(lerp(_Glossiness,.42,side),_Glossiness+.08,accentMask);
    o.Metallic=lerp(zoneMetal,.04,glyph.g);
    o.Smoothness=lerp(zoneSmooth,.50,glyph.g);
    o.Emission=paint*.04;
    o.Alpha=1;
  }
  ENDCG
 }
 FallBack "Standard"
}
