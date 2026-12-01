Shader "Gridforge/Tyre Band" {
 Properties { _Color ("Compound", Color) = (1,1,1,1) }
 SubShader {
  Tags { "RenderType"="Opaque" "Queue"="Geometry+1" }
  Cull Off ZWrite On Offset -1,-1
  Pass {
   CGPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #include "UnityCG.cginc"
   fixed4 _Color;
   struct a {float4 vertex:POSITION;float3 normal:NORMAL;};
   struct v {float4 pos:SV_POSITION;float shade:TEXCOORD0;UNITY_FOG_COORDS(1)};
   v vert(a i){v o;o.pos=UnityObjectToClipPos(i.vertex);float3 n=UnityObjectToWorldNormal(i.normal);o.shade=.68+.32*abs(n.y*.7+n.z*.3);UNITY_TRANSFER_FOG(o,o.pos);return o;}
   fixed4 frag(v i):SV_Target {fixed4 c=fixed4(_Color.rgb*i.shade,1);UNITY_APPLY_FOG(i.fogCoord,c);return c;}
   #pragma multi_compile_fog
   ENDCG
  }
 }
 Fallback Off
}
