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
 struct v{float4 pos:SV_POSITION;float2 uv:TEXCOORD0;float shade:TEXCOORD1;UNITY_FOG_COORDS(2)};
 v vert(app i){v o;o.pos=UnityObjectToClipPos(i.vertex);o.uv=i.uv;float3 n=UnityObjectToWorldNormal(i.normal);o.shade=.70+.30*abs(n.y*.7+n.z*.3);UNITY_TRANSFER_FOG(o,o.pos);return o;}
 fixed4 frag(v i):SV_Target{
   float a=tex2D(_MainTex,i.uv).a;
   // At speed the lettering becomes a faint continuous circumferential exposure,
   // not four separate shifted copies which strobe as the tyre rolls.
   float b=.12*smoothstep(.08,.30,i.uv.y)*(1-smoothstep(.70,.92,i.uv.y));
   a=lerp(a,b,_Blur)*.96;fixed4 c=fixed4(_Color.rgb*i.shade,a);UNITY_APPLY_FOG(i.fogCoord,c);return c;
 }
 ENDCG
 }
 }
 Fallback Off
}
