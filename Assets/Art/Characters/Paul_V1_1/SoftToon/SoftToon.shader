Shader "Characters/Soft Toon"
{
    Properties
    {
        _MainTex ("Base Color", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
        _Accent ("Blue Accent Lift", Range(0,2)) = 0
        [Normal] _BumpMap ("Normal Map", 2D) = "bump" {}
        _BumpScale ("Normal Strength", Range(0,1)) = 0.4
        _ShadeTint ("Shadow Tint", Color) = (0.70,0.78,0.96,1)
        _Threshold ("Light Threshold", Range(-0.5,0.8)) = 0.2
        _Feather ("Shadow Softness", Range(0.02,0.6)) = 0.16
        _Specular ("Highlight Strength", Range(0,1)) = 0.12
        _Rim ("Rim Strength", Range(0,1)) = 0.18
        _InkColor ("Outline Color", Color) = (0.14,0.16,0.23,1)
        _InkWidth ("Outline Width (pixels)", Range(0,3)) = 1
    }

    SubShader
    {
        Tags { "RenderType"="Opaque" }

        CGPROGRAM
        #pragma target 3.0
        #pragma surface surf SoftToon fullforwardshadows addshadow exclude_path:deferred exclude_path:prepass
        #include "UnityStandardUtils.cginc"
        #include "UnityStandardBRDF.cginc"

        sampler2D _MainTex, _BumpMap;
        half4 _Color, _ShadeTint;
        half _BumpScale, _Threshold, _Feather, _Specular, _Rim, _Accent;

        struct Input { float2 uv_MainTex; };

        void surf(Input IN, inout SurfaceOutput s)
        {
            half3 baseColor = tex2D(_MainTex, IN.uv_MainTex).rgb;
            // The irises and crest share the white fur's color map.
            half blue = smoothstep(0.56h, 0.85h, (baseColor.b - baseColor.r) / max(baseColor.b, 0.12h));
            s.Albedo = baseColor * _Color.rgb * (1 + _Accent * blue);
            s.Normal = UnpackScaleNormal(tex2D(_BumpMap, IN.uv_MainTex), _BumpScale);
            s.Alpha = 1;
        }

        half4 LightingSoftToon(SurfaceOutput s, half3 viewDir, UnityGI gi)
        {
            half3 n = normalize(s.Normal);
            half nl = dot(n, gi.light.dir);
            half nv = saturate(dot(n, viewDir));

            // Keep one readable shadow boundary. Fill lights should not layer more bands.
            #if defined(UNITY_PASS_FORWARDADD)
                half3 diffuse = saturate(nl) * 0.85h;
            #else
                half band = smoothstep(_Threshold - _Feather, _Threshold + _Feather, nl);
                half3 shade = _ShadeTint.rgb * (0.22h + 0.18h * saturate(nl + 0.3h));
                half3 diffuse = lerp(shade, 0.58h + 0.36h * saturate(nl), band);
            #endif

            half nh = saturate(dot(n, Unity_SafeNormalize(gi.light.dir + viewDir)));
            half highlight = smoothstep(0.93h, 0.995h, nh) * _Specular * saturate(nl * 3);
            half rim = smoothstep(0.52h, 1.0h, 1.0h - nv) * saturate(nl + 0.2h) * _Rim;
            half3 sheen = lerp(half3(0.14h, 0.16h, 0.24h), s.Albedo, 0.88h);
            half3 result = gi.light.color * (s.Albedo * diffuse + sheen * (highlight + rim));
            #ifdef UNITY_LIGHT_FUNCTION_APPLY_INDIRECT
                result += s.Albedo * gi.indirect.diffuse;
            #endif
            return half4(result, 1);
        }

        void LightingSoftToon_GI(SurfaceOutput s, UnityGIInput data, inout UnityGI gi)
        {
            gi = UnityGlobalIllumination(data, 1, s.Normal);
        }
        ENDCG

        Pass
        {
            Name "OUTLINE"
            Tags { "LightMode"="Always" }
            Cull Front
            ZWrite Off
            Offset 0, 1

            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #include "UnityCG.cginc"

            half4 _InkColor;
            float _InkWidth;

            struct v2f
            {
                float4 pos : SV_POSITION;
                UNITY_FOG_COORDS(0)
            };

            v2f vert(appdata_base v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                float3 normalVS = mul((float3x3)UNITY_MATRIX_V, UnityObjectToWorldNormal(v.normal));
                // Cap the extrusion at a small world-space distance on distant hair tips.
                float projection = abs(UNITY_MATRIX_P._m11);
                float width = min(_InkWidth * 2 * o.pos.w / _ScreenParams.y, 0.004 * projection);
                o.pos.xy += normalVS.xy * width * float2(_ScreenParams.y / _ScreenParams.x, _ProjectionParams.x);
                // Recess ink behind nearby surfaces without moving the contour on screen.
                float2 recessed = o.pos.zw - UNITY_MATRIX_P._m22_m32 * (5 * width / projection);
                o.pos.z = recessed.x * o.pos.w / recessed.y;
                UNITY_TRANSFER_FOG(o, o.pos);
                return o;
            }

            half4 frag(v2f i) : SV_Target
            {
                half4 color = _InkColor;
                UNITY_APPLY_FOG(i.fogCoord, color);
                return color;
            }
            ENDCG
        }
    }
    FallBack "Diffuse"
}
