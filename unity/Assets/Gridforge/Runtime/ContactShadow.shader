Shader "Gridforge/Contact Shadow" {
 Properties { _Strength("Strength",Range(0,1))=.55 }
 SubShader {Tags {"Queue"="Transparent-15" "RenderType"="Transparent" "IgnoreProjector"="True"} Cull Off ZWrite Off ZTest LEqual Blend SrcAlpha OneMinusSrcAlpha
 Pass {
 CGPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #include "UnityCG.cginc"
 float _Strength;
 struct app {float4 vertex:POSITION;float2 uv:TEXCOORD0;float4 color:COLOR;};
 struct vary {float4 pos:SV_POSITION;float2 uv:TEXCOORD0;float4 color:COLOR;};
 vary vert(app v){vary o;o.pos=UnityObjectToClipPos(v.vertex);o.uv=v.uv;o.color=v.color;return o;}
 fixed4 frag(vary i):SV_Target{float r=length(i.uv*2-1);float a=(1-smoothstep(.22,1,r))*_Strength*i.color.a;return fixed4(.018,.022,.028,a);}
 ENDCG
 }
 }
}
