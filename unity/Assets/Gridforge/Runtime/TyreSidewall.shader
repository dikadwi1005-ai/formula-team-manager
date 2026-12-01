Shader "Gridforge/Tyre Sidewall" {
 Properties { _Color("Compound",Color)=(1,1,1,1) _MainTex("Independent print",2D)="white"{} _Blur("Exposure",Range(0,1))=0 }
 SubShader { Tags {"Queue"="Transparent-9" "RenderType"="Transparent"} Cull Off ZWrite Off ZTest LEqual Blend SrcAlpha OneMinusSrcAlpha Offset -1,-1
 Pass {
 CGPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #pragma multi_compile_fog
 #include "UnityCG.cginc"
 fixed4 _Color;sampler2D _MainTex;float _Blur;
 struct app{float4 vertex:POSITION;float2 uv:TEXCOORD0;float3 normal:NORMAL;};
 struct v{float4 pos:SV_POSITION;float2 uv:TEXCOORD0;float shade:TEXCOORD1;float side:TEXCOORD2;UNITY_FOG_COORDS(3)};
 v vert(app i){v o;o.pos=UnityObjectToClipPos(i.vertex);o.uv=i.uv;o.side=sign(i.vertex.x);float3 n=UnityObjectToWorldNormal(i.normal);o.shade=.70+.30*abs(n.y*.7+n.z*.3);UNITY_TRANSFER_FOG(o,o.pos);return o;}
 fixed4 frag(v i):SV_Target{
   float radius=length(i.uv);
   float azimuth=frac(atan2(i.uv.y,i.uv.x)*.159154943*i.side+1);
   float shoulder=(radius-.85)/.115;
   float band=smoothstep(.784,.789,radius)*(1-smoothstep(.826,.831,radius));
   float textMask=smoothstep(0,.018,shoulder)*(1-smoothstep(.982,1,shoulder));
   float a=tex2D(_MainTex,float2(azimuth,saturate(shoulder))).a;
   float b=.12*smoothstep(.08,.30,shoulder)*(1-smoothstep(.70,.92,shoulder));
   a=max(band,lerp(a,b,_Blur)*textMask)*.96;
   clip(a-.005);
   fixed4 c=fixed4(_Color.rgb*i.shade,a);UNITY_APPLY_FOG(i.fogCoord,c);return c;
 }
 ENDCG
 }
 }
 Fallback Off
}
