// Original procedural coat bound to static chassis geometry. No extra decals,
// UV dependencies, game textures, or world-space sliding at steering speed.
Shader "Gridforge/Season Livery" {
 Properties {
  _Color("Primary paint", Color)=(0.5,0.5,0.5,1)
  _SecondaryColor("Secondary paint", Color)=(0.08,0.09,0.1,1)
  _AccentColor("Accent paint", Color)=(0.9,0.9,0.9,1)
  _NumberColor("Race number", Color)=(1,1,1,1)
  _Metallic("Metallic", Range(0,1))=0.38
  _Glossiness("Coat smoothness", Range(0,1))=0.64
  _RaceNumber("Race number", Float)=0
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
  float4 _CarShape,_PaintLayout,_PaintExtra;
  float4x4 _PaintToCar;
  struct Input { float3 chassisPosition; float3 chassisNormal; };
  void vert(inout appdata_full v,out Input o) {
    UNITY_INITIALIZE_OUTPUT(Input,o);
    o.chassisPosition=mul(_PaintToCar,v.vertex).xyz;
    o.chassisNormal=mul((float3x3)_PaintToCar,v.normal);
  }
  float box(float2 p,float2 c,float2 r) {
    float2 d=abs(p-c)-r;
    return 1-smoothstep(-.012,.012,max(d.x,d.y));
  }
  // Original angular seven-bar numerals, lean only in the stencil plane.
  float digit(float2 p,float n) {
    p.x-=.16*(p.y-.5);
    float a=box(p,float2(.5,.89),float2(.27,.055));
    float b=box(p,float2(.79,.70),float2(.055,.16));
    float c=box(p,float2(.79,.27),float2(.055,.16));
    float d=box(p,float2(.5,.10),float2(.27,.055));
    float e=box(p,float2(.21,.27),float2(.055,.16));
    float f=box(p,float2(.21,.70),float2(.055,.16));
    float g=box(p,float2(.5,.495),float2(.27,.055));
    float segTop=(n!=1&&n!=4)?a:0;
    float segUpperR=(n!=5&&n!=6)?b:0;
    float segLowerR=n!=2?c:0;
    float segBottom=(n!=1&&n!=4&&n!=7)?d:0;
    float segLowerL=(n==0||n==2||n==6||n==8)?e:0;
    float segUpperL=(n!=1&&n!=2&&n!=3&&n!=7)?f:0;
    float segMiddle=(n!=0&&n!=1&&n!=7)?g:0;
    return max(max(max(segTop,segUpperR),max(segLowerR,segBottom)),max(max(segLowerL,segUpperL),segMiddle));
  }
  float number(float2 uv) {
    if(_RaceNumber<1||uv.x<0||uv.x>1||uv.y<0||uv.y>1)return 0;
    float tens=floor(_RaceNumber/10);float ones=_RaceNumber-tens*10;
    if(tens<1)return digit(float2((uv.x-.22)/.56,uv.y),ones);
    return uv.x<.5?digit(float2(uv.x*2,uv.y),tens):digit(float2((uv.x-.5)*2,uv.y),ones);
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
    // The top print is on the nose; the side print is mirrored by viewing side.
    // Both are applied inside the coat shader, so neither can float or detach.
    float2 topUV=float2(x/.28+.5,(z-.68)/.085+.5);
    float up=smoothstep(.45,.75,n.y);
    float top=number(topUV)*up;
    float sideU=(z-.48)/.12+.5;if(x>0)sideU=1-sideU;
    float2 sideUV=float2(sideU,(p.y-_CarShape.z-.58)/.25+.5);
    float flank=smoothstep(.38,.72,abs(n.x))*smoothstep(.28,.50,a);
    float sidePrint=number(sideUV)*flank;
    // A painted contrast panel keeps the number legible across stripes.
    float panel=_RaceNumber>0?max(box(topUV,float2(.5,.5),float2(.50,.51))*up,box(sideUV,float2(.5,.5),float2(.50,.51))*flank):0;
    fixed3 panelColor=dot(_NumberColor.rgb,fixed3(.299,.587,.114))>.5?fixed3(.035,.047,.060):fixed3(.88,.9,.92);
    paint=lerp(paint,panelColor,panel);
    float ink=max(top,sidePrint);
    o.Albedo=lerp(paint,_NumberColor.rgb,ink);
    o.Metallic=lerp(_Metallic,.04,max(panel,ink));
    o.Smoothness=lerp(_Glossiness,.5,max(panel,ink));
    o.Alpha=1;
  }
  ENDCG
 }
 FallBack "Standard"
}
