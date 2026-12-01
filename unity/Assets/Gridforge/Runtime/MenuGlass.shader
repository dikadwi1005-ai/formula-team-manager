Shader "Gridforge/Menu Glass" {
    Properties { _SceneTex("Live title texture",2D)="black"{} }
    SubShader {
        Tags { "Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" "CanUseSpriteAtlas"="False" }
        Cull Off Lighting Off ZWrite Off ZTest [unity_GUIZTestMode] Blend SrcAlpha OneMinusSrcAlpha
        Pass {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _SceneTex;float4 _SceneTex_TexelSize;
            struct app {float4 pos:POSITION;fixed4 color:COLOR;float2 uv:TEXCOORD0;float2 local:TEXCOORD1;float2 size:TEXCOORD2;};
            struct vary {float4 pos:SV_POSITION;fixed4 color:COLOR;float2 uv:TEXCOORD0;float2 local:TEXCOORD1;float2 size:TEXCOORD2;};
            vary vert(app v){vary o;o.pos=UnityObjectToClipPos(v.pos);o.color=v.color;o.uv=v.uv;o.local=v.local;o.size=v.size;return o;}
            fixed4 frag(vary i):SV_Target{
                float2 d=_SceneTex_TexelSize.xy*10.0;float2 u=i.uv;
                fixed3 scene=tex2D(_SceneTex,u).rgb*.28;
                scene+=(tex2D(_SceneTex,u+d*float2(1,0)).rgb+tex2D(_SceneTex,u+d*float2(-1,0)).rgb+tex2D(_SceneTex,u+d*float2(0,1)).rgb+tex2D(_SceneTex,u+d*float2(0,-1)).rgb)*.12;
                scene+=(tex2D(_SceneTex,u+d*float2(1,1)).rgb+tex2D(_SceneTex,u+d*float2(-1,-1)).rgb+tex2D(_SceneTex,u+d*float2(1,-1)).rgb+tex2D(_SceneTex,u+d*float2(-1,1)).rgb)*.06;
                float2 size=max(i.size,float2(1,1));float r=min(14,min(size.x,size.y)*.24);
                float2 q=abs((i.local-.5)*size)-(size*.5-r-1);
                float shape=length(max(q,0))+min(max(q.x,q.y),0)-r;
                float mask=1-smoothstep(-.65,.65,shape);
                float edge=smoothstep(-2.4,-.6,shape)*mask;
                fixed3 top=lerp(fixed3(.055,.073,.088),fixed3(.14,.16,.18),i.local.y);
                fixed3 tint=lerp(scene,top,.49)*i.color.rgb;
                tint=lerp(tint,fixed3(.78,.81,.85),edge*.50);
                return fixed4(tint,mask*.97*i.color.a);
            }
            ENDCG
        }
    }
}
