Shader "FoilForce/Vatten"
{
    // Havet: vågor, genomskinligt med botten, spegling, solblänk och skum. Räknas i Hav.cginc.
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent-100" "IgnoreProjector"="True" }
        Cull Off ZWrite On Blend One OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #pragma multi_compile_fog
            #include "UnityCG.cginc"
            #include "Hav.cginc"
            UNITY_DECLARE_DEPTH_TEXTURE(_CameraDepthTexture);
            sampler2D _Spegel; float _HarSpegel;
            struct v2f { float4 pos : SV_POSITION; float3 v : TEXCOORD0; float4 skarm : TEXCOORD1; float oga : TEXCOORD2; UNITY_FOG_COORDS(3) };
            v2f vert (appdata_base v)
            {
                v2f o; float3 w = mul(unity_ObjectToWorld, v.vertex).xyz;
                float d = length(w.xz - _WorldSpaceCameraPos.xz);
                w.y = VagHojd(w.xz, _HavData.w) * saturate(1.5 - d / 500.0);
                o.v = w; o.pos = mul(UNITY_MATRIX_VP, float4(w, 1)); o.skarm = ComputeScreenPos(o.pos);
                o.oga = -mul(UNITY_MATRIX_V, float4(w, 1)).z;
                UNITY_TRANSFER_FOG(o, o.pos); return o;
            }
            float4 frag (v2f i) : SV_Target
            {
                float2 uv = i.skarm.xy / i.skarm.w;
                float bak = LinearEyeDepth(SAMPLE_DEPTH_TEXTURE(_CameraDepthTexture, uv));
                float3 tv = _WorldSpaceCameraPos - i.v; float d = length(tv);
                float stig = max(0.0, bak - i.oga) * d / max(i.oga, 0.01);     // sträckan i vattnet längs blicken
                float djup = stig * saturate(tv.y / max(d, 0.01));
                float3 ng = Mjuknormal(i.v.xz, _HavData.w, 0.6);
                float4 sp = tex2D(_Spegel, saturate(uv + float2(ng.x, ng.z) * float2(0.10, 0.16)));
                float3 n; float4 c = Vattenfarg(i.v, _WorldSpaceCameraPos, stig, djup, float4(sp.rgb, 1), _HarSpegel * saturate(1.2 - d / 700.0), n);
                // Dis: lägg dimfärgen på den del vattnet täcker, botten är redan disig
                fixed4 ut = fixed4(c.rgb / max(c.a, 0.01), 1);
                UNITY_APPLY_FOG(i.fogCoord, ut);
                return float4(ut.rgb * c.a, c.a);
            }
            ENDCG
        }
    }
}
