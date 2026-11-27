Shader "VFX/Electric Blast/Channel"
{
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent" }
        Pass
        {
            Tags { "LightMode"="SRPDefaultUnlit" }
            Cull Off
            ZWrite Off
            Blend One OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
            float4 _StrikeShape;
            half4 _ElectricColor;
            float _StrikeAge;
            float _Contact;
            CBUFFER_END

            struct Attributes {
                float3 p:POSITION;
                float3 tangent:NORMAL;
                float2 strip:TEXCOORD0; // signed width, path arrival fraction
                float2 channel:TEXCOORD1; // width multiplier, bolt ID (4 surface, 5 flash)
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };
            struct Varyings {
                float4 position:SV_POSITION;
                float4 data:TEXCOORD0;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings Vert(Attributes v)
            {
                UNITY_SETUP_INSTANCE_ID(v);
                Varyings o;
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                float id=v.channel.y, u=v.strip.y;
                float3 p=v.p;
                float3 scale=id<3.5 ? float3(_StrikeShape.x,_StrikeShape.y,_StrikeShape.x)
                                     : float3(_Contact,1,_Contact);
                if (id<3.5) {
                    // Small displacement only during the return stroke; both endpoints stay pinned.
                    float jitter=(4*u*(1-u))*sin(51*u+id)*sin((_StrikeAge-.14)*93);
                    p.x += .012*jitter*smoothstep(.14,.16,_StrikeAge);
                }
                if(id<4.5) p*=scale;
                float3 ws=TransformObjectToWorld(p);
                if(id<4.5) {
                    float3 axis=TransformObjectToWorldDir(v.tangent*scale,false);
                    float3 side=cross(axis,GetWorldSpaceNormalizeViewDir(ws));
                    if(dot(side,side)<1e-8) side=cross(axis,UNITY_MATRIX_I_V[0].xyz);
                    side *= rsqrt(max(dot(side,side),1e-8));
                    float width=_StrikeShape.z*1.7*v.channel.x;
                    // Converge the luminous cross section into the exact contact point.
                    if(id<3.5) width*=saturate((1-u)*130);
                    ws+=side*(v.strip.x*width);
                }
                o.position=TransformWorldToHClip(ws);
                o.data=float4(v.strip,id,v.channel.x);
                return o;
            }

            half4 Frag(Varyings i):SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float edge=abs(i.data.x), u=i.data.y, id=i.data.z, t=_StrikeAge;
                float power;
                if(id<3.5) {
                    clip(_StrikeShape.w+.1-id);
                    float arrival=.06*u+id*.009;
                    clip(t-arrival);
                    float initial=1-.84*smoothstep(.115,.165,t);
                    float travel=saturate((t-.151)/.084);
                    float pulse=(1-smoothstep(.025,.19,abs(u-travel)))*smoothstep(.148,.16,t)*(1-smoothstep(.234,.266,t));
                    power=(initial+pulse*(id<.5?.60:.27))*(1-smoothstep(.255,.305,t));
                } else if(id<4.5) {
                    clip(t-(.06+.083*u));
                    power=.82*(1-smoothstep(.20+.035*u,.415+.035*u,t));
                } else {
                    power=smoothstep(.059,.066,t)*(1-.68*smoothstep(.083,.15,t))*(1-smoothstep(.22,.45,t));
                }
                float aa=min(.12,fwidth(edge));
                float core=1-smoothstep(.17-aa,.31+aa,edge);
                float halo=pow(saturate(1-edge),2);
                float opacity=saturate(power*(core+halo*.85));
                half3 rgb=lerp(_ElectricColor.rgb,half3(.91,.98,1),core);
                return half4(rgb*opacity,opacity);
            }
            ENDHLSL
        }
    }
}
