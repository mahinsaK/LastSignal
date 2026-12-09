Shader "LastSignal/CoastalWater"
{
    Properties { _BaseColor("Ocean", Color) = (0.03,0.24,0.28,1) }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" }
        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            struct Attributes { float4 positionOS:POSITION; };
            struct Varyings { float4 positionCS:SV_POSITION; float3 world:TEXCOORD0; float fog:TEXCOORD1; };
            CBUFFER_START(UnityPerMaterial)
            float4 _BaseColor;
            CBUFFER_END
            Varyings vert(Attributes i)
            {
                Varyings o;o.world=TransformObjectToWorld(i.positionOS.xyz);o.positionCS=TransformWorldToHClip(o.world);
                o.fog=ComputeFogFactor(o.positionCS.z);return o;
            }
            half4 frag(Varyings i):SV_Target
            {
                float wave=sin(i.world.x*.6+i.world.z*.8+_Time.y*.7)*sin(i.world.z*1.2-_Time.y*.5);
                float nearShore=saturate((i.world.z+110)/40);
                half3 color=lerp(_BaseColor.rgb,half3(.13,.53,.49),nearShore);
                color+=wave*.025;
                float ripple=pow(saturate(sin(i.world.z*2+sin(i.world.x*.3)+_Time.y)*.5+.5),24);
                color+=half3(.10,.15,.12)*ripple*nearShore;
                return half4(MixFog(color,i.fog),1);
            }
            ENDHLSL
        }
    }
}
