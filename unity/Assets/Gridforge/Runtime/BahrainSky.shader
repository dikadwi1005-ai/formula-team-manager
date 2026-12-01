Shader "Gridforge/Bahrain Sky" {
    Properties {
        _Horizon ("Horizon", Color) = (0.61,0.58,0.54,1)
        _Zenith ("Zenith", Color) = (0.12,0.28,0.48,1)
        _Ground ("Ground", Color) = (0.33,0.25,0.18,1)
        _Night ("Night", Range(0,1)) = 1
        _Wet ("Cloud cover", Range(0,1)) = 0
    }
    SubShader {
        Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" }
        Cull Off ZWrite Off
        Pass {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            float4 _Horizon, _Zenith, _Ground;
            float _Night, _Wet;
            struct appdata { float4 vertex : POSITION; };
            struct v2f { float4 pos : SV_POSITION; float3 ray : TEXCOORD0; };
            v2f vert(appdata v) { v2f o; o.pos=UnityObjectToClipPos(v.vertex); o.ray=v.vertex.xyz; return o; }
            float hash(float2 p){float3 q=frac(p.xyx*.1031);q+=dot(q,q.yzx+33.33);return frac((q.x+q.y)*q.z);}
            float noise(float2 p){
                float2 i=floor(p),f=frac(p);f=f*f*(3-2*f);
                return lerp(lerp(hash(i),hash(i+float2(1,0)),f.x),lerp(hash(i+float2(0,1)),hash(i+1),f.x),f.y);
            }
            float4 frag(v2f i) : SV_Target {
                float3 ray=normalize(i.ray);
                float y=ray.y;
                float up=pow(saturate(y),.72);
                float3 color=lerp(lerp(_Horizon.rgb,_Ground.rgb,saturate(-y*3)),_Zenith.rgb,up);
                float2 dome=ray.xz/(max(.13,y)+.36);
                float cloud=noise(dome*float2(3.4,7.0))+noise(dome*float2(8,15))*.38;
                float cloudMask=smoothstep(.68,1.08,cloud)*smoothstep(.025,.18,y)*(1-smoothstep(.7,.98,y));
                float glow=pow(saturate(1-max(0,y)*2.4),3.5)*(.60+.40*noise(ray.xz*5.3));
                color+=_Night*glow*float3(.026,.035,.048)*step(0,y);
                color+=cloudMask*lerp(float3(.085,.090,.10),float3(.022,.030,.046),_Night)*lerp(.45,1.25,_Wet);
                // Sparse, small stars in clear higher sky; no bright oversized sky dots.
                float2 starUV=float2(atan2(ray.z,ray.x)*140,asin(clamp(y,-1,1))*180);
                float2 cell=floor(starUV);float density=hash(cell);
                float2 offset=float2(hash(cell+14.7),hash(cell+37.2))*.65+.175;
                float star=(1-smoothstep(.045,.15,length(frac(starUV)-offset)))*step(.987,density);
                color+=star*_Night*(1-_Wet)*smoothstep(.22,.58,y)*(1-cloudMask)*float3(.12,.16,.23);
                return float4(color,1);
            }
            ENDCG
        }
    }
    Fallback Off
}
