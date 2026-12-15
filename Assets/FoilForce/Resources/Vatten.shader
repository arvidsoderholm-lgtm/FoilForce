Shader "FoilForce/Vatten"
{
    // Plan vattenyta utan vågor. Trekanter i lågpolystil och ljusa vindstråk som driver med vinden (ger fartkänsla
    // och visar vindriktningen). Byts senare mot genomskinligt vatten med vågor och botten.
    Properties
    {
        _Djup ("Djupt", Color) = (0.03, 0.27, 0.44, 1)
        _Ljus ("Ljust", Color) = (0.11, 0.52, 0.66, 1)
        _Himmel ("Spegling", Color) = (0.66, 0.84, 0.92, 1)
        _Tid ("Tid", Float) = 0
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" }
        Cull Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #pragma multi_compile_fog
            #include "UnityCG.cginc"
            fixed4 _Djup, _Ljus, _Himmel; float _Tid;
            struct v2f { float4 pos : SV_POSITION; float3 v : TEXCOORD0; UNITY_FOG_COORDS(1) };
            v2f vert (appdata_base v)
            {
                v2f o; o.pos = UnityObjectToClipPos(v.vertex); o.v = mul(unity_ObjectToWorld, v.vertex).xyz;
                UNITY_TRANSFER_FOG(o, o.pos); return o;
            }
            float slump (float2 p) { p = frac(p * float2(0.1031, 0.1030)); p += dot(p, p.yx + 33.33); return frac((p.x + p.y) * p.x); }
            float brus (float2 p)
            {
                float2 g = floor(p), f = frac(p); f = f * f * (3 - 2 * f);
                return lerp(lerp(slump(g), slump(g + float2(1,0)), f.x), lerp(slump(g + float2(0,1)), slump(g + 1), f.x), f.y);
            }
            float trekant (float2 p, float s)
            {
                p /= s; p.x += p.y * 0.5; float2 g = floor(p), f = frac(p);
                float h = slump(g + step(1, f.x + f.y) * 57.3 + 400);
                return 0.5 + 0.5 * sin(_Tid * (0.5 + h) + h * 40);
            }
            fixed4 frag (v2f i) : SV_Target
            {
                float3 tillKam = _WorldSpaceCameraPos - i.v; float d = length(tillKam); float3 n = tillKam / max(d, 0.001);
                float2 p = i.v.xz;
                float nara = saturate(1 - d / 160), mellan = saturate(1 - d / 600);
                float yta = trekant(p, 3.1) * nara * 0.5 + trekant(p + 91, 11) * mellan * 0.5;
                // Vinden kommer från +z: stråken är långa i z-led och driver mot -z
                float2 q = float2(p.x * 0.35, (p.y + _Tid * 2.4) * 0.045);
                float strak = smoothstep(0.62, 0.86, brus(q) * 0.65 + brus(q * 2.7 + 9) * 0.35) * saturate(1 - d / 420);
                float krus = smoothstep(0.80, 0.93, brus(float2(p.x * 1.1, (p.y + _Tid * 1.5) * 2.6))) * nara;
                fixed3 c = lerp(_Djup.rgb, _Ljus.rgb, 0.25 + yta * 0.6);
                float fres = pow(1 - saturate(n.y), 4);
                c = lerp(c, _Himmel.rgb, fres * 0.7);
                c += strak * 0.10 + krus * 0.13;
                fixed4 ut = fixed4(c, 1);
                UNITY_APPLY_FOG(i.fogCoord, ut);
                return ut;
            }
            ENDCG
        }
    }
}
