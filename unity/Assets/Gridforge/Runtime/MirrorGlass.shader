Shader "Gridforge/Mirror Glass" {
 Properties { _LiveReflection("Rear camera texture",2D)="gray"{} _LiveWeight("Live rear image",Range(0,1))=0 }
 SubShader {Tags {"RenderType"="Opaque" "Queue"="Geometry"} Cull Off
 Pass {
 CGPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #include "UnityCG.cginc"
 sampler2D _LiveReflection;float _LiveWeight;float4 _RearForward,_RearRight;
 struct app {float4 vertex:POSITION;float3 normal:NORMAL;};
 struct vary {float4 pos:SV_POSITION;float3 wp:TEXCOORD0;float3 wn:TEXCOORD1;};
 vary vert(app v){vary o;o.pos=UnityObjectToClipPos(v.vertex);o.wp=mul(unity_ObjectToWorld,v.vertex).xyz;o.wn=UnityObjectToWorldNormal(v.normal);return o;}
 fixed4 frag(vary i):SV_Target{
  float3 n=normalize(i.wn);float3 view=normalize(_WorldSpaceCameraPos-i.wp);if(dot(n,view)<0)n=-n;
  float3 r=reflect(-view,n);
  float h=smoothstep(-.16,.32,r.y);float3 env=lerp(float3(.22,.25,.29),float3(.63,.75,.86),h);
  env+=.17*pow(max(0,dot(r,normalize(float3(.5,.8,.25)))),16);
  float z=max(.25,dot(r,_RearForward.xyz));float2 uv=float2(.5+dot(r,_RearRight.xyz)/(z*2.1),.5+r.y/(z*1.35));
  float mask=step(.01,uv.x)*step(uv.x,.99)*step(.01,uv.y)*step(uv.y,.99)*step(.2,dot(r,_RearForward.xyz));
  float3 live=tex2D(_LiveReflection,saturate(uv)).rgb;
  return fixed4(lerp(env,live,.84*mask*_LiveWeight)*.92+.035,1);
 }
 ENDCG
 }
 }
}
