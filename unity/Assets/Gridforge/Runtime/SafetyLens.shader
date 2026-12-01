Shader "Gridforge/Safety Lens" {
 Properties { _Color ("Lens tint", Color)=(1,0,0,1) _Level ("Light level",Range(0,1))=0 }
 SubShader {
 Tags { "RenderType"="Opaque" "Queue"="Geometry+1" }
 Cull Off ZWrite On Offset -1,-1
 Pass {
 CGPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #pragma multi_compile_fog
 #include "UnityCG.cginc"
 fixed4 _Color; float _Level;
 struct app {float4 vertex:POSITION; float3 normal:NORMAL;};
 struct v2f {float4 pos:SV_POSITION;float facing:TEXCOORD0;UNITY_FOG_COORDS(1)};
 v2f vert(app v){v2f o;o.pos=UnityObjectToClipPos(v.vertex);o.facing=0.7+0.3*abs(UnityObjectToWorldNormal(v.normal).z);UNITY_TRANSFER_FOG(o,o.pos);return o;}
 fixed4 frag(v2f i):SV_Target {fixed4 c=fixed4(_Color.rgb*(.075+_Level*2.2)*i.facing,1);UNITY_APPLY_FOG(i.fogCoord,c);return c;}
 ENDCG
 }
 }
 Fallback Off
}
