Shader "Gridforge/Tyre Sidewall" {
 Properties {
   _Color("Compound",Color)=(1,1,1,1)
   _MainTex("Independent print",2D)="white"{}
   _Blur("Exposure",Range(0,1))=0
   _Radius("Local tyre radius",Float)=.35
   _OuterSign("Outward axle sign",Float)=1
 }
 SubShader {
   Tags {"RenderType"="Opaque" "Queue"="Geometry"}
   LOD 200
   CGPROGRAM
   #pragma surface surf Standard vertex:vert fullforwardshadows addshadow
   #pragma target 3.0
   #include "UnityCG.cginc"
   fixed4 _Color;sampler2D _MainTex;float _Blur,_Radius,_OuterSign;
   float4x4 _WheelLocal;
   struct Input{float3 wheelPos;float3 wheelNormal;};
   void vert(inout appdata_full v,out Input o){
      UNITY_INITIALIZE_OUTPUT(Input,o);
      o.wheelPos=mul(_WheelLocal,v.vertex).xyz;
      o.wheelNormal=mul((float3x3)_WheelLocal,v.normal);
   }
   void surf(Input i,inout SurfaceOutputStandard o){
      float r=length(i.wheelPos.yz)/max(.1,_Radius);
      float facing=smoothstep(.12,.45,normalize(i.wheelNormal).x*_OuterSign);
      float outward=step(0,i.wheelPos.x*_OuterSign);
      float azimuth=frac(atan2(i.wheelPos.z,i.wheelPos.y)*.159154943*_OuterSign+1);
      float shoulder=(r-.85)/.115;
      float band=smoothstep(.784,.789,r)*(1-smoothstep(.826,.831,r));
      float textMask=smoothstep(0,.018,shoulder)*(1-smoothstep(.982,1,shoulder));
      float a=tex2D(_MainTex,float2(azimuth,saturate(shoulder))).a;
      float b=.12*smoothstep(.08,.30,shoulder)*(1-smoothstep(.70,.92,shoulder));
      float ink=max(band,lerp(a,b,_Blur)*textMask)*facing*outward;
      fixed3 rubber=fixed3(.025,.027,.03);
      o.Albedo=lerp(rubber,_Color.rgb,ink);
      o.Smoothness=lerp(.29,.38,ink);
      o.Metallic=0;o.Alpha=1;
   }
   ENDCG
 }
 FallBack "Standard"
}
