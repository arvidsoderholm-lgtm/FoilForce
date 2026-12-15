Shader "FoilForce/Himmel"
{
    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Background" }
        Cull Off ZWrite Off Fog { Mode Off }
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            struct v2f { float4 pos : SV_POSITION; fixed4 farg : COLOR; };
            v2f vert (appdata_full v)
            {
                v2f o; o.pos = UnityObjectToClipPos(v.vertex); o.farg = v.color;
                #ifndef UNITY_COLORSPACE_GAMMA
                o.farg.rgb = GammaToLinearSpace(v.color.rgb);
                #endif
                return o;
            }
            fixed4 frag (v2f i) : SV_Target { return i.farg; }
            ENDCG
        }
    }
}
