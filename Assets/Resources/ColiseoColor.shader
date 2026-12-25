Shader "Shera/ColiseoColor" {
 SubShader {
 Tags {"RenderPipeline"="UniversalPipeline" "RenderType"="Opaque"}
 Pass {
 Cull Off
 HLSLPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #pragma multi_compile_instancing
 #pragma multi_compile_fog
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
 struct A {float4 p:POSITION; float3 n:NORMAL; half4 col:COLOR; UNITY_VERTEX_INPUT_INSTANCE_ID};
 struct V {float4 p:SV_POSITION; half3 col:COLOR; half fog:TEXCOORD0;};
 V vert(A a){UNITY_SETUP_INSTANCE_ID(a);V o; o.p=TransformObjectToHClip(a.p.xyz); half3 n=TransformObjectToWorldNormal(a.n); Light sun=GetMainLight();o.col=a.col.rgb*(max(SampleSH(n),half3(.30,.27,.24))+sun.color*(.15+.85*saturate(dot(n,sun.direction))));o.fog=ComputeFogFactor(o.p.z);return o;}
 half4 frag(V i):SV_Target{return half4(MixFog(i.col,i.fog),1);}
 ENDHLSL
 }
 }
}

