Shader "Custom/MobileToon"
{
    Properties
    {
        _Color ("Main Color", Color) = (1, 1, 1, 1)
        _MainTex ("Base (RGB) Trans (A)", 2D) = "white" {}
        _ShadowColor ("Shadow Tint", Color) = (0.68, 0.68, 0.78, 1)
        _RampThreshold ("Cel Threshold", Range(0.0, 1.0)) = 0.45
        _RampSmooth ("Cel Smoothness", Range(0.001, 0.5)) = 0.05
        _Cutoff ("Alpha Cutoff", Range(0.0, 1.0)) = 0.5
    }

    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" }
        LOD 200
        Cull Off

        CGPROGRAM
        // Lightweight Lambert-based custom cel-shading optimized for Vulkan & OpenGL ES 3.2
        #pragma surface surf MobileCelShading noforwardadd halfasview interpolateview
        #pragma target 3.0

        sampler2D _MainTex;
        fixed4 _Color;
        fixed4 _ShadowColor;
        half _RampThreshold;
        half _RampSmooth;

        struct Input
        {
            float2 uv_MainTex;
        };

        inline fixed4 LightingMobileCelShading(SurfaceOutput s, half3 lightDir, half atten)
        {
            half NdotL = dot(s.Normal, lightDir) * 0.5 + 0.5;
            half celStep = smoothstep(_RampThreshold - _RampSmooth, _RampThreshold + _RampSmooth, NdotL * atten);

            fixed3 litColor = s.Albedo * _LightColor0.rgb;
            fixed3 shadeColor = s.Albedo * _ShadowColor.rgb * _LightColor0.rgb;

            fixed4 c;
            c.rgb = lerp(shadeColor, litColor, celStep);
            c.a = s.Alpha;
            return c;
        }

        void surf(Input IN, inout SurfaceOutput o)
        {
            fixed4 tex = tex2D(_MainTex, IN.uv_MainTex) * _Color;
            o.Albedo = tex.rgb;
            o.Alpha = tex.a;
        }
        ENDCG
    }

    Fallback "Mobile/Diffuse"
}
