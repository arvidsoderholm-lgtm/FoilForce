Shader "FoilForce/Spar"
{
    // Linor, kölvatten och skuggor: färg i hörnen med genomskinlighet, inget ljus.
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Cull Off ZWrite Off Blend SrcAlpha OneMinusSrcAlpha Offset -1, -1
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #include "UnityCG.cginc"
            struct v2f { float4 pos : SV_POSITION; fixed4 farg : COLOR; UNITY_FOG_COORDS(0) };
            v2f vert (appdata_full v)
            {
                v2f o; o.pos = UnityObjectToClipPos(v.vertex); o.farg = v.color;
                #ifndef UNITY_COLORSPACE_GAMMA
                o.farg.rgb = GammaToLinearSpace(v.color.rgb);
                #endif
                UNITY_TRANSFER_FOG(o, o.pos);
                return o;
            }
            fixed4 frag (v2f i) : SV_Target { fixed4 c = i.farg; UNITY_APPLY_FOG(i.fogCoord, c); return c; }
            ENDCG
        }
    }
}
