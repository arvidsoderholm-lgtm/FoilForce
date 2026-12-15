using UnityEngine;

namespace FoilForce
{
    /// <summary>Havsbotten med sandbankar och sjögräs, och öar med klippor, träd och stugor. Höjden är en funktion av platsen,
    /// så fysiken kan fråga hur djupt det är. Hela farvattnet runt banan är djupt nog för foilen.</summary>
    public static class Botten
    {
        /// <summary>Grundare än så här tar masten i.</summary>
        public const float Grund = -1.15f;

        struct O { public float x, z, r, h; public O(float x, float z, float r, float h) { this.x = x; this.z = z; this.r = r; this.h = h; } }
        static readonly O[] Oar =
        {
            new O(-345f, 250f, 95f, 15f), new O(-450f, 520f, 135f, 27f), new O(350f, 110f, 80f, 11f), new O(440f, 420f, 145f, 30f),
            new O(-320f, -170f, 70f, 8f), new O(190f, 800f, 115f, 19f), new O(-120f, 920f, 165f, 29f), new O(340f, -290f, 110f, 14f), new O(-40f, -380f, 85f, 9f),
        };
        // Sandbankar man ser genom vattnet vid banan (x, z, radie, höjning)
        static readonly Vector4[] Bankar = { new Vector4(-60f, 40f, 55f, 2.2f), new Vector4(95f, 210f, 70f, 2.6f), new Vector4(-110f, 330f, 75f, 2.5f), new Vector4(40f, 470f, 60f, 2.3f), new Vector4(60f, -70f, 50f, 2f) };

        static float Slump(int x, int z) { float s = Mathf.Sin(x * 127.1f + z * 311.7f) * 43758.547f; return s - Mathf.Floor(s); }
        static float Brus(float x, float z)
        {
            int a = Mathf.FloorToInt(x), b = Mathf.FloorToInt(z); float f = x - a, g = z - b; f = f * f * (3f - 2f * f); g = g * g * (3f - 2f * g);
            return Mathf.Lerp(Mathf.Lerp(Slump(a, b), Slump(a + 1, b), f), Mathf.Lerp(Slump(a, b + 1), Slump(a + 1, b + 1), f), g);
        }

        public static float Hojd(float x, float z)
        {
            float bort = Mathf.Max(Mathf.Abs(x) - 260f, Mathf.Max(z - 640f, -190f - z)), y = -5.4f + 2f * Brus(x * 0.011f, z * 0.011f) + 0.7f * Brus(x * 0.05f, z * 0.05f) - Mathf.Clamp(bort, 0f, 500f) * 0.016f;
            foreach (var b in Bankar) { float dx = x - b.x, dz = z - b.y; y += b.w * Mathf.Exp(-(dx * dx + dz * dz) / (b.z * b.z)); }
            y = Mathf.Min(y, -1.75f);                                     // banan ska gå att köra
            foreach (var o in Oar)
            {
                float dx = x - o.x, dz = z - o.z, av = Mathf.Sqrt(dx * dx + dz * dz); if (av > o.r * 3.2f) continue;
                float e = 1f - av / (o.r * (0.75f + 0.5f * Brus(x * 0.02f + o.x, z * 0.02f + o.z)));
                float h = e < 0f ? e * o.r * 0.09f : o.h * (1f - (1f - e) * (1f - e)) * (0.7f + 0.6f * Brus(x * 0.045f, z * 0.045f + o.x)) + 0.25f;
                y = Mathf.Max(y, h);
            }
            return y;
        }
        public static float Hojd(Vector3 p) => Hojd(p.x, p.z);

        static Color F(int rgb) => Bygge.Farg(rgb);

        static Color Farg(float h, float lut, float x, float z, Arstid a)
        {
            float b = Brus(x * 0.09f, z * 0.09f), k = 0.92f + 0.16f * Slump((int)(x * 3f), (int)(z * 3f)); Color c;
            if (h < -0.2f)
            {
                bool gras = Brus(x * 0.035f + 40f, z * 0.035f) > 0.64f && h < -2.2f;            // ängar av sjögräs
                c = gras ? Color.Lerp(F(0x4E6A3E), F(0x62774A), b) : Color.Lerp(F(0xD9C596), F(0xC4AC7C), b);
                if (!gras && b > 0.83f) c = F(0x8B8878);                                          // sten
            }
            else if (h < 0.9f) c = a == Arstid.Vinter && h > 0.45f ? F(0xE3E8EC) : Color.Lerp(F(0xC9B48A), F(0xA39A88), b);   // strand
            else if (lut < 0.80f || b > 0.80f) c = a == Arstid.Vinter && lut > 0.72f ? F(0xD6DDE3) : Color.Lerp(F(0x9A9389), F(0xB09D90), b);   // klippa
            else c = a == Arstid.Vinter ? Color.Lerp(F(0xF1F5F8), F(0xDCE5EC), b) : a == Arstid.Host ? Color.Lerp(F(0xA08A4A), F(0x7F7A42), b) : a == Arstid.Var ? Color.Lerp(F(0x8FAE56), F(0x79994C), b) : Color.Lerp(F(0x6E9A4B), F(0x5C8743), b);
            return new Color(c.r * k, c.g * k, c.b * k, 1f);
        }

        /// <summary>Bygger botten och öarna i årstidens färger.</summary>
        public static GameObject Bygg(Transform foralder, Arstid a)
        {
            var b = new Bygge(); const float S = 12.5f; const int X = 136, Z = 148; float x0 = -X * S * 0.5f, z0 = 260f - Z * S * 0.5f;
            var h = new float[X + 1, Z + 1];
            for (int i = 0; i <= X; i++) for (int j = 0; j <= Z; j++) h[i, j] = Hojd(x0 + i * S, z0 + j * S);
            for (int i = 0; i < X; i++)
                for (int j = 0; j < Z; j++)
                {
                    Vector3 P(int u, int v) => new Vector3(x0 + u * S, h[u, v], z0 + v * S);
                    void T(Vector3 p, Vector3 q, Vector3 r)
                    {
                        Vector3 m = (p + q + r) / 3f; float lut = Mathf.Abs(Vector3.Cross(q - p, r - p).normalized.y);
                        b.Tri(p, q, r, Farg(m.y, lut, m.x, m.z, a), m + Vector3.down * 50f);
                    }
                    if (((i + j) & 1) == 0) { T(P(i, j), P(i + 1, j), P(i + 1, j + 1)); T(P(i, j), P(i + 1, j + 1), P(i, j + 1)); }
                    else { T(P(i, j), P(i + 1, j), P(i, j + 1)); T(P(i + 1, j), P(i + 1, j + 1), P(i, j + 1)); }
                }
            var rot = new GameObject("Botten och öar"); rot.transform.SetParent(foralder, false);
            var mark = b.Objekt("Botten", rot.transform); mark.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            Vaxter(a).Objekt("Träd och stugor", rot.transform);
            return rot;
        }

        static Bygge Vaxter(Arstid a)
        {
            var b = new Bygge(); int nr = 0;
            foreach (var o in Oar)
            {
                int n = (int)(o.r * 0.42f), hus = 0;
                for (int i = 0; i < n; i++)
                {
                    nr++; float v = Slump(nr, 3) * 6.283f, r = Mathf.Sqrt(Slump(nr, 7)) * o.r * 0.95f, x = o.x + Mathf.Cos(v) * r, z = o.z + Mathf.Sin(v) * r, y = Hojd(x, z), s = 0.75f + 0.7f * Slump(nr, 11);
                    // Höjden på den plattade marken (hörnen ligger glest), sänkt så att stammen inte svävar
                    if (y < 1.6f) continue; var p = new Vector3(x, y - 0.9f, z);
                    if (hus < 2 && y < 5f && Slump(nr, 5) < 0.14f) { hus++; Stuga(b, p + Vector3.up * 0.5f, a); continue; }
                    if (Slump(nr, 13) < 0.62f) Gran(b, p, 6.5f * s, a); else Bjork(b, p, 5.5f * s, a, Slump(nr, 17));
                }
            }
            return b;
        }

        static void Gran(Bygge b, Vector3 p, float h, Arstid a)
        {
            Color g = F(0x2F5238), g2 = a == Arstid.Vinter ? F(0xDCE6EA) : F(0x3C6243);
            b.Svarv(p, new[] { new Vector2(0.16f * h * 0.2f, 0f), new Vector2(0.15f * h * 0.2f, h * 0.2f) }, 5, F(0x5C4433));
            for (int i = 0; i < 3; i++) { float y = h * (0.16f + 0.24f * i), r = h * (0.25f - 0.06f * i); b.Svarv(p + Vector3.up * y, new[] { new Vector2(r, 0f), new Vector2(r * 0.45f, h * 0.21f), new Vector2(0.02f, h * 0.36f) }, 6, g, i % 2 == 0 ? g2 : g); }
        }

        static void Bjork(Bygge b, Vector3 p, float h, Arstid a, float k)
        {
            b.Svarv(p, new[] { new Vector2(0.11f, 0f), new Vector2(0.07f, h * 0.8f) }, 5, F(0xE6E2D8));
            Color c = a == Arstid.Vinter ? F(0xC9C6C4) : a == Arstid.Host ? Color.Lerp(F(0xE2A52E), F(0xC9602B), k) : a == Arstid.Var ? F(0xA5C95B) : F(0x6FA548); float r = h * (a == Arstid.Vinter ? 0.12f : 0.26f);
            b.Svarv(p + Vector3.up * (h * 0.38f), new[] { new Vector2(r * 0.4f, 0f), new Vector2(r, h * 0.2f), new Vector2(r * 0.85f, h * 0.42f), new Vector2(0.05f, h * 0.64f) }, 6, c, c, Color.Lerp(c, Color.white, 0.12f));
        }

        static void Stuga(Bygge b, Vector3 p, Arstid a)
        {
            Color rod = F(0x8E2F24), vit = F(0xF0EDE4), tak = a == Arstid.Vinter ? F(0xEEF3F6) : F(0x3B3F45);
            b.Lada(p + new Vector3(0f, 1.5f, 0f), new Vector3(6f, 3.6f, 4.4f), rod);
            for (int i = 0; i < 4; i++) b.Lada(p + new Vector3(i % 2 == 0 ? -3f : 3f, 1.5f, i < 2 ? -2.2f : 2.2f), new Vector3(0.22f, 3.6f, 0.22f), vit);
            Vector3 m = p + Vector3.up * 3f, u1 = p + new Vector3(-3.4f, 3.2f, -2.7f), u2 = p + new Vector3(3.4f, 3.2f, -2.7f), n1 = p + new Vector3(-3.4f, 5.3f, 0f), n2 = p + new Vector3(3.4f, 5.3f, 0f), v1 = p + new Vector3(-3.4f, 3.2f, 2.7f), v2 = p + new Vector3(3.4f, 3.2f, 2.7f);
            b.Fyr(u1, u2, n2, n1, tak, m); b.Fyr(v1, v2, n2, n1, tak, m); b.Tri(u1, v1, n1, rod, m); b.Tri(u2, v2, n2, rod, m);
            foreach (int s in new[] { -1, 1 }) { b.Lada(p + new Vector3(-1.5f, 1.7f, 2.22f * s), new Vector3(0.9f, 1.1f, 0.06f), vit); b.Lada(p + new Vector3(1.5f, 1.7f, 2.22f * s), new Vector3(0.9f, 1.1f, 0.06f), vit); }
            b.Lada(p + new Vector3(1.4f, 5f, 0.7f), new Vector3(0.6f, 1.4f, 0.6f), F(0x7A5648));
        }
    }
}
