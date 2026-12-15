Shader "FoilForce/SparVatten"
{
    // Som Spar, men ytorna ligger på vågorna: kölvatten, skumringar, skuggor och hjälplinjer på vattnet.
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Cull Off ZWrite Off Blend SrcAlpha OneMinusSrcAlpha Offset -2, -2
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #pragma multi_compile_fog
            #include "UnityCG.cginc"
            #include "Hav.cginc"
            struct v2f { float4 pos : SV_POSITION; fixed4 farg : COLOR; UNITY_FOG_COORDS(0) };
            v2f vert (appdata_full v)
            {
                v2f o; float3 w = mul(unity_ObjectToWorld, v.vertex).xyz;
                float d = length(w.xz - _WorldSpaceCameraPos.xz);
                w.y += VagHojd(w.xz, _HavData.w) * saturate(1.5 - d / 500.0) + d * 0.002;
                o.pos = mul(UNITY_MATRIX_VP, float4(w, 1)); o.farg = v.color;
                #ifndef UNITY_COLORSPACE_GAMMA
                o.farg.rgb = GammaToLinearSpace(v.color.rgb);
                #endif
                UNITY_TRANSFER_FOG(o, o.pos); return o;
            }
            fixed4 frag (v2f i) : SV_Target { fixed4 c = i.farg; UNITY_APPLY_FOG(i.fogCoord, c); return c; }
            ENDCG
        }
    }
}
