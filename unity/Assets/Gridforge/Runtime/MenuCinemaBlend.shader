Shader "Gridforge/Title Film Composite" {
    Properties { _MainTex("Cinematic photograph",2D)="black"{} _StudioTex("Live studio",2D)="black"{} _Crop("Photo crop",Vector)=(1,1,0,0) _Mix("Live studio weight",Range(0,1))=0 }
    SubShader {
        Cull Off ZWrite Off ZTest Always
        Pass {
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex,_StudioTex;float4 _Crop;float _Mix;
            fixed4 frag(v2f_img i):SV_Target {
                float2 uv=i.uv*_Crop.xy+_Crop.zw;
                fixed3 still=tex2D(_MainTex,uv).rgb;
                fixed3 studio=tex2D(_StudioTex,i.uv).rgb;
                return fixed4(lerp(still,studio,smoothstep(0,1,_Mix)),1);
            }
            ENDCG
        }
    }
}
