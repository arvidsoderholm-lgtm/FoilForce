Shader "FoilForce/Lagpoly"
{
    // Platta ytor med färg i hörnen. Tar emot och kastar skugga. Under vattenytan dansar solljuset på botten.
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        Cull Off
        CGPROGRAM
        #pragma surface surf Lambert vertex:vert fullforwardshadows addshadow
        #pragma target 3.0
        #include "Hav.cginc"
        struct Input { float4 farg; float3 worldPos; };
        // Färgerna är valda i sRGB. Räknas om när projektet kör Linear.
        void vert (inout appdata_full v, out Input o)
        {
            UNITY_INITIALIZE_OUTPUT(Input, o);
            o.farg = v.color;
            #ifndef UNITY_COLORSPACE_GAMMA
            o.farg.rgb = GammaToLinearSpace(v.color.rgb);
            #endif
        }
        void surf (Input IN, inout SurfaceOutput o)
        {
            float3 p = IN.worldPos; float3 c = IN.farg.rgb;
            if (p.y < -0.25)
            {
                float t = _HavData.w;
                float a = abs(sin(p.x * 1.7 + 3.0 * brus(p.xz * 0.6 + t * 0.35)) * sin(p.z * 1.7 + 3.0 * brus(p.zx * 0.55 - t * 0.28)));
                o.Emission = c * a * a * a * 0.9 * _SolRikt.w * _SolFarg.rgb * saturate(1.0 + p.y * 0.11);
            }
            o.Albedo = c; o.Alpha = 1;
        }
        ENDCG
    }
    FallBack "VertexLit"
}
