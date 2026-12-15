// Vågorna, himlen och ljuset. Delas av vattnet, himlen, kölvattnet och hjälplinjerna.
// Våghöjden räknas exakt likadant i Hav.cs, så att bojar, båtar och åkare följer ytan.
float4 _VagA[4];      // riktning x, riktning z, vågtal, vinkelhastighet
float4 _VagB[4];      // amplitud, spetsighet, -, -
float4 _HavData;      // summa amplitud, skum 0-1, vind m/s, tid
float4 _SolRikt;      // mot solen, w = styrka
float4 _SolFarg;
float4 _HimTopp, _HimHor, _MolnFarg, _MolnSkugga;
float4 _HimData;      // moln 0-1, stjärnor 0-1, solglöd, molnfart
float4 _VattenDjup, _VattenGrund, _VattenAbs, _SkumFarg;

float HavGrupp (float2 p, float t) { return 0.78 + 0.22 * sin(p.x * 0.023 + p.y * 0.031 + t * 0.13) * sin(p.x * 0.017 - p.y * 0.012 + 1.3); }

float VagHojd (float2 p, float t)
{
    float h = 0.0;
    for (int i = 0; i < 4; i++)
    {
        float4 a = _VagA[i]; float4 b = _VagB[i];
        float th = (a.x * p.x + a.y * p.y) * a.z - a.w * t;
        h += b.x * (cos(th) + b.y * cos(2.0 * th));
    }
    return h * HavGrupp(p, t);
}

float slump (float2 p) { float3 q = frac(float3(p.x, p.y, p.x) * 0.1031); q += dot(q, q.yzx + 33.33); return frac((q.x + q.y) * q.z); }
float brus (float2 p)
{
    float2 g = floor(p), f = frac(p); f = f * f * (3.0 - 2.0 * f);
    return lerp(lerp(slump(g), slump(g + float2(1.0, 0.0)), f.x), lerp(slump(g + float2(0.0, 1.0)), slump(g + float2(1.0, 1.0)), f.x), f.y);
}
float brus3 (float2 p) { return brus(p) * 0.55 + brus(p * 2.13 + 7.7) * 0.3 + brus(p * 4.31 + 3.1) * 0.15; }

// Himlens färg åt ett håll. Samma funktion målar himlen och speglas i vattnet.
float3 Himmelsfarg (float3 d, float disk)
{
    float y = max(d.y, 0.0);
    float3 c = lerp(_HimHor.rgb, _HimTopp.rgb, pow(saturate(y * 1.25), 0.55));
    float s = saturate(dot(d, _SolRikt.xyz));
    c += _SolFarg.rgb * _HimData.z * (0.35 * pow(s, 8.0) + 0.5 * pow(s, 64.0));
    // Stjärnor
    if (_HimData.y > 0.01)
    {
        float2 q = d.xz / (0.35 + y) * 46.0; float2 g = floor(q); float h = slump(g);
        float2 m = frac(q) - 0.5 - (float2(slump(g + 3.1), slump(g + 8.7)) - 0.5) * 0.7;
        c += _HimData.y * step(0.93, h) * smoothstep(0.09, 0.0, length(m)) * saturate(y * 4.0);
    }
    // Moln: platta bankar i två toner som driver med vinden
    float2 u = d.xz / (y + 0.12) * 0.55 + float2(0.0, _HavData.w * 0.004 * _HimData.w);
    float n = brus3(u * 1.6 + 4.0);
    float gr = lerp(0.78, 0.10, _HimData.x * _HimData.x * 0.6 + _HimData.x * 0.4);
    float m1 = smoothstep(gr, gr + 0.10, n) * smoothstep(0.015, 0.16, y);
    float m2 = smoothstep(max(gr + 0.10, 0.40), max(gr + 0.22, 0.62), brus3(u * 1.6 + 4.0 + float2(0.06, 0.1)));
    float3 moln = lerp(_MolnFarg.rgb, _MolnSkugga.rgb, m2) + _SolFarg.rgb * 0.25 * pow(s, 6.0) * _HimData.z;
    c = lerp(c, moln, m1 * 0.92);
    float diskm = smoothstep(0.99945, 0.9997, dot(d, _SolRikt.xyz)) * (1.0 - m1) * disk;
    c += _SolFarg.rgb * diskm * 3.0 * _SolRikt.w;
    return c;
}

// Hur kantigt vattnet ser ut: 0 = helt mjukt, 1 = lågpolytrianglar. Våghöjden påverkas inte.
static const float KANTIGHET = 0.0;

// Lutningen hos mjukt brus. Femtegradskurvan gör att även lutningen är mjuk, så att rutnätet inte syns i speglingen.
float2 Bruslutning (float2 p)
{
    float2 g = floor(p), f = frac(p);
    float2 u = f * f * f * (f * (f * 6.0 - 15.0) + 10.0), du = 30.0 * f * f * (f * (f - 2.0) + 1.0);
    float a = slump(g), b = slump(g + float2(1.0, 0.0)), c = slump(g + float2(0.0, 1.0)), d = slump(g + float2(1.0, 1.0));
    return du * float2(lerp(b - a, d - c, u.y), lerp(c - a, d - b, u.x));
}
// Små krusningar i tre storlekar som driver med vinden (mot -z). De minsta tonas bort först så att vattnet inte flimrar långt bort.
float2 Krusning (float2 p, float t, float d)
{
    float2 q = float2(p.x * 0.8 + p.y * 0.6, p.y * 0.8 - p.x * 0.6);           // vriden, så att lagren inte ligger i samma rutnät
    float2 g2 = Bruslutning(q * 1.5 + t * float2(0.54, 0.72) + 17.3);
    float2 l = 1.3 * Bruslutning(p * 0.65 + float2(0.0, t * 0.45)) * saturate(1.2 - d / 220.0);
    l += 0.9 * float2(g2.x * 0.8 - g2.y * 0.6, g2.x * 0.6 + g2.y * 0.8) * saturate(1.2 - d / 110.0);
    l += 0.6 * Bruslutning(p * 3.1 + float2(t * 0.3, t * 1.3) + 5.9) * saturate(1.2 - d / 45.0);
    return l;
}

// Hörnen i den triangel av ett fast rutnät som p ligger i: ger platta lågpolyytor som sitter fast i världen
float3 Trekantsnormal (float2 p, float s, float t, float rug)
{
    float2 q = p / s; q.x += q.y * 0.5; float2 g = floor(q), f = frac(q);
    float upp = step(1.0, f.x + f.y);
    float2 a = g + upp, b = g + float2(1.0, 0.0), c = g + float2(0.0, 1.0);
    float2 pa = float2((a.x - a.y * 0.5) * s, a.y * s), pb = float2((b.x - b.y * 0.5) * s, b.y * s), pc = float2((c.x - c.y * 0.5) * s, c.y * s);
    float ha = VagHojd(pa, t) + rug * sin(slump(a) * 40.0 + t * (1.4 + slump(a + 5.0)));
    float hb = VagHojd(pb, t) + rug * sin(slump(b) * 40.0 + t * (1.4 + slump(b + 5.0)));
    float hc = VagHojd(pc, t) + rug * sin(slump(c) * 40.0 + t * (1.4 + slump(c + 5.0)));
    float3 n = cross(float3(pc.x - pa.x, hc - ha, pc.y - pa.y), float3(pb.x - pa.x, hb - ha, pb.y - pa.y));
    n = normalize(n); return n.y < 0.0 ? -n : n;
}
float3 Mjuknormal (float2 p, float t, float e)
{
    return normalize(float3(VagHojd(p - float2(e, 0.0), t) - VagHojd(p + float2(e, 0.0), t), 2.0 * e, VagHojd(p - float2(0.0, e), t) - VagHojd(p + float2(0.0, e), t)));
}

// Färg (rgb) och hur mycket av botten som skyms (a). stig = sträckan ljuset går i vattnet, djup = lodrätt djup.
float4 Vattenfarg (float3 pos, float3 kam, float stig, float djup, float4 spegel, float harSpegel, out float3 n)
{
    float t = _HavData.w; float3 tv = kam - pos; float d = length(tv); float3 v = tv / max(d, 0.001);
    float nara = saturate(1.0 - d / 170.0);
    float rug = 0.02 + 0.0035 * _HavData.z;
    float3 n2 = Mjuknormal(pos.xz, t, 0.8 + d * 0.02);
    float2 kr = Krusning(pos.xz, t, d) * rug;
    n = normalize(n2 - float3(kr.x, 0.0, kr.y));
    if (KANTIGHET > 0.0)
    {
        float3 n1 = d < 260.0 ? Trekantsnormal(pos.xz, 1.55, t, rug) : float3(0.0, 1.0, 0.0);
        n = normalize(lerp(n, n1, KANTIGHET * saturate(1.15 - d / 220.0)));
    }
    n = normalize(lerp(n, float3(0.0, 1.0, 0.0), saturate(d / 1400.0) * 0.8));

    float nv = saturate(dot(n, v)); float fres = 0.025 + 0.975 * pow(1.0 - max(nv, 0.04), 5.0); fres = min(fres, 0.85);
    float3 r = reflect(-v, n); r.y = abs(r.y) + 0.02; r = normalize(r);
    float3 refl = Himmelsfarg(r, 0.0);
    refl = lerp(refl, spegel.rgb, harSpegel * spegel.a);

    // Ljuset i vattnet: grunt och vågtoppar är ljusare
    float h = VagHojd(pos.xz, t) / max(_HavData.x, 0.05);
    float3 T = exp(-stig * _VattenAbs.rgb);
    float3 kropp = lerp(_VattenDjup.rgb, _VattenGrund.rgb, saturate(exp(-djup * 0.22) * 0.75 + 0.18 * saturate(h) + 0.12 * (n.y - 0.9) * 10.0 * 0.5));
    float sol = saturate(dot(n, _SolRikt.xyz)); kropp *= 0.82 + 0.36 * sol;
    float Tm = dot(T, float3(0.25, 0.4, 0.35));
    float a = 1.0 - Tm * (1.0 - fres);
    float3 c = kropp * (1.0 - T) * (1.0 - fres) + refl * fres;

    // Solblänk
    float sp = saturate(dot(r, _SolRikt.xyz)); c += _SolFarg.rgb * _SolRikt.w * (pow(sp, 420.0) * 2.2 + pow(sp, 60.0) * 0.16) * (1.0 - _HimData.x * 0.85);

    // Skum på vågtopparna: mer ju mer det blåser, utdraget i vindens riktning
    float2 q = float2(pos.x * 0.85, pos.z * 0.32 + t * 0.4);
    float bn = brus3(q * 1.6) * 0.6 + brus(pos.xz * 4.6 + float2(0.0, t * 1.2)) * 0.4;
    float topp = smoothstep(lerp(1.10, 0.42, _HavData.y), lerp(1.35, 1.10, _HavData.y), h + (bn - 0.5) * 0.9);
    float skum = topp * smoothstep(0.40, 0.58, bn) * saturate(_HavData.y * 3.0);
    // Långa skumstrimmor i hård vind
    float strim = smoothstep(0.66, 0.80, brus(float2(pos.x * 0.8, pos.z * 0.045 + t * 0.06))) * smoothstep(0.45, 0.65, bn) * saturate(_HavData.y * 2.0 - 0.9) * 0.45;
    // Skum mot stränder, bojar och skrov
    float kant = smoothstep(0.55, 0.0, djup + (bn - 0.5) * 0.5) * 0.85;
    float f = saturate(max(max(skum, strim), kant)) * saturate(1.3 - d / 900.0);
    c = lerp(c, _SkumFarg.rgb * (0.8 + 0.3 * sol), f); a = lerp(a, 1.0, f);
    return float4(c, a);
}
