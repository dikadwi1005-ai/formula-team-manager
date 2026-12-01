Shader "Gridforge/Bahrain Sky" {
    Properties {
        _Horizon ("Horizon", Color) = (0.61,0.58,0.54,1)
        _Zenith ("Zenith", Color) = (0.12,0.28,0.48,1)
        _Ground ("Ground", Color) = (0.33,0.25,0.18,1)
    }
    SubShader {
        Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" }
        Cull Off ZWrite Off
        Pass {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            fixed4 _Horizon, _Zenith, _Ground;
            struct appdata { float4 vertex : POSITION; };
            struct v2f { float4 pos : SV_POSITION; float3 ray : TEXCOORD0; };
            v2f vert(appdata v) { v2f o; o.pos=UnityObjectToClipPos(v.vertex); o.ray=v.vertex.xyz; return o; }
            fixed4 frag(v2f i) : SV_Target {
                float y=normalize(i.ray).y;
                float up=saturate(y*1.8);
                return lerp(lerp(_Horizon,_Ground,saturate(-y*3)),_Zenith,up);
            }
            ENDCG
        }
    }
    Fallback Off
}
