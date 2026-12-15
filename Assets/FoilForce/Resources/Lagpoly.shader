Shader "FoilForce/Lagpoly"
{
    // Platta ytor med färg i hörnen. Tar emot och kastar skugga.
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        Cull Off
        CGPROGRAM
        #pragma surface surf Lambert vertex:vert fullforwardshadows addshadow
        #pragma target 3.0
        struct Input { float4 farg; };
        // Färgerna är valda i sRGB. Räknas om när projektet kör Linear.
        void vert (inout appdata_full v, out Input o)
        {
            UNITY_INITIALIZE_OUTPUT(Input, o);
            o.farg = v.color;
            #ifndef UNITY_COLORSPACE_GAMMA
            o.farg.rgb = GammaToLinearSpace(v.color.rgb);
            #endif
        }
        void surf (Input IN, inout SurfaceOutput o) { o.Albedo = IN.farg.rgb; o.Alpha = 1; }
        ENDCG
    }
    FallBack "VertexLit"
}
