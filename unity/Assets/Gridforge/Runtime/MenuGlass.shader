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
            struct app {float4 pos:POSITION;fixed4 color:COLOR;float2 uv:TEXCOORD0;float2 local:TEXCOORD1;};
            struct vary {float4 pos:SV_POSITION;fixed4 color:COLOR;float2 uv:TEXCOORD0;float2 local:TEXCOORD1;};
            vary vert(app v){vary o;o.pos=UnityObjectToClipPos(v.pos);o.color=v.color;o.uv=v.uv;o.local=v.local;return o;}
            fixed4 frag(vary i):SV_Target{
                float2 d=_SceneTex_TexelSize.xy*4.0;float2 u=i.uv;
                fixed3 scene=tex2D(_SceneTex,u).rgb*.28;
                scene+=(tex2D(_SceneTex,u+d*float2(1,0)).rgb+tex2D(_SceneTex,u+d*float2(-1,0)).rgb+tex2D(_SceneTex,u+d*float2(0,1)).rgb+tex2D(_SceneTex,u+d*float2(0,-1)).rgb)*.12;
                scene+=(tex2D(_SceneTex,u+d*float2(1,1)).rgb+tex2D(_SceneTex,u+d*float2(-1,-1)).rgb+tex2D(_SceneTex,u+d*float2(1,-1)).rgb+tex2D(_SceneTex,u+d*float2(-1,1)).rgb)*.06;
                float2 q=abs(i.local-.5)-float2(.475,.44);float shape=length(max(q,0))+min(max(q.x,q.y),0)-.023;
                float mask=1-smoothstep(-.006,.005,shape);
                float edge=smoothstep(-.018,-.005,shape)*mask;
                fixed3 tint=lerp(scene,fixed3(.055,.07,.09),.64)*i.color.rgb;
                tint=lerp(tint,fixed3(.55,.61,.69),edge*.55);
                return fixed4(tint,mask*.96*i.color.a);
            }
            ENDCG
        }
    }
}
