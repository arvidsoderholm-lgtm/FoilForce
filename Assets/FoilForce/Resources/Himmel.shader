Shader "FoilForce/Himmel"
{
    // Himlen: övergång, sol, glöd, moln som driver och stjärnor. Samma funktion speglas i vattnet.
    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Background" }
        Cull Off ZWrite Off Fog { Mode Off }
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"
            #include "Hav.cginc"
            struct v2f { float4 pos : SV_POSITION; float3 d : TEXCOORD0; };
            v2f vert (appdata_base v) { v2f o; o.pos = UnityObjectToClipPos(v.vertex); o.d = mul((float3x3)unity_ObjectToWorld, v.vertex.xyz); return o; }
            float4 frag (v2f i) : SV_Target { return float4(Himmelsfarg(normalize(i.d), 1.0), 1); }
            ENDCG
        }
    }
}
