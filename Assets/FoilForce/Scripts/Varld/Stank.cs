using UnityEngine;

namespace FoilForce
{
    /// <summary>
    /// Allt vatten i luften: stänk från foilmasten, plask när någon ramlar, skum som blåser av vågtopparna, regn och snö.
    /// Varje droppe räknas fram ur tiden och inspelningen. Därför stannar stänket i pausen och går rätt i slow motion och bakåt.
    /// </summary>
    public class Stank
    {
        readonly Dynamisk luft, yta;
        Vector3 kam; float tid; Color skum;

        public Stank(Transform foralder) { luft = new Dynamisk("Stänk", foralder, "Spar"); yta = new Dynamisk("Skumringar", foralder, "SparVatten"); }

        static float S(int i, int k) { float s = Mathf.Sin(i * 12.9898f + k * 78.233f) * 43758.547f; return s - Mathf.Floor(s); }

        /// <summary>En droppe: liten fyrkant mot kameran, utdragen i fartens riktning.</summary>
        void Droppe(Vector3 p, Vector3 fart, float stl, float alfa)
        {
            if (alfa < 0.02f) return;
            Vector3 t = kam - p; float av = t.magnitude; if (av < 0.4f) return;
            alfa *= Mathf.Clamp01((av - 0.4f) / 1.2f); stl = Mathf.Max(stl, av * 0.0009f);
            float v = fart.magnitude; Vector3 d = v > 0.1f ? fart / v : Vector3.up, s = Vector3.Cross(d, t).normalized * stl; d *= stl * (1f + Mathf.Min(v * 0.13f, 2.2f));
            var c = new Color(skum.r, skum.g, skum.b, alfa); luft.Tri(p + d, p + s, p - s, c); luft.Tri(p - d, p + s, p - s, c);
        }

        public void Uppdatera(Inspelning ins, int akare, int folj, Vector3 kamera, Vector3 runt, float t)
        {
            kam = kamera; tid = t; skum = Stamning.Skum; luft.Borja(); yta.Borja();
            for (int i = 0; i < akare; i++) Foil(ins, i, i == folj);
            foreach (var h in ins.Handelser) Plask(h);
            Flygskum(runt); Nederbord(kamera);
            luft.Klar(); yta.Klar();
        }

        // ---------------------------------------------------------------- foilen

        void Foil(Inspelning ins, int nr, bool nara)
        {
            float av = Vector3.Distance(kam, ins.Vid(nr, tid).pos); if (av > 110f) return;
            float ds = nara || av < 25f ? 0.007f : 0.02f, liv = 0.75f; int n0 = Mathf.FloorToInt(tid / ds), antal = Mathf.CeilToInt(liv / ds);
            Vector3 vind = Vind.Vid(runtNoll, tid);
            for (int k = 0; k < antal; k++)
            {
                int id = n0 - k; float fodd = id * ds, alder = tid - fodd; if (alder < 0f || alder > liv || fodd < ins.TMin) continue;
                var l = ins.Vid(nr, fodd); float v = l.fartV.magnitude; if (v < 3.5f || l.fall > 0.2f) continue;
                int f = id + nr * 7919; float vy = Hav.Hojd(l.pos, fodd);
                bool skrov = l.klar < 0.02f;                                      // brädan ligger i eller slår i en vågtopp
                float kraft = skrov ? Mathf.Clamp01((v - 2f) / 7f) : Mathf.Clamp01((v - 5f) / 12f) * 0.75f;
                if (S(f, 1) > 0.25f + kraft) continue;
                Vector3 fram = KiteFoilFysik.Rikt(l.kurs), hog = new Vector3(fram.z, 0f, -fram.x); float sida = S(f, 2) < 0.5f ? -1f : 1f, r = S(f, 3), r2 = S(f, 4);
                // Masten skär ytan och kastar upp två smala plymer. Ligger brädan i vattnet stänker hela skrovet.
                Vector3 p0 = new Vector3(l.pos.x, vy, l.pos.z) + fram * (skrov ? 0.5f - 1f * r2 : -0.2f) + hog * (sida * (skrov ? 0.2f : 0.03f));
                Vector3 u = fram * (v * (0.18f + 0.22f * r)) + hog * (sida * (0.5f + 2.3f * r2) * (skrov ? 1.3f : 0.75f)) + Vector3.up * ((1f + 2.8f * r) * (0.35f + kraft));
                Flyg(p0, u, vind, alder, liv * (0.5f + 0.5f * S(f, 5)), 0.010f + 0.022f * S(f, 6) + 0.02f * kraft, 0.85f);
            }
        }
        static readonly Vector3 runtNoll = Vector3.zero;

        void Flyg(Vector3 p0, Vector3 u, Vector3 vind, float a, float liv, float stl, float alfa)
        {
            if (a > liv) return;
            Vector3 p = p0 + u * a + new Vector3(vind.x, 0f, vind.z) * (0.35f * a * a) + Vector3.down * (4.9f * a * a);
            if (p.y < Hav.Hojd(p, tid) - 0.02f) return;
            Droppe(p, u + Vector3.down * (9.8f * a) + vind * 0.3f, stl, alfa * Mathf.Clamp01((liv - a) / (liv * 0.5f)));
        }

        // ---------------------------------------------------------------- plask

        void Plask(Inspelning.Handelse h)
        {
            float a = tid - h.tid; if (a < 0f || a > 5f || (kam - h.pos).sqrMagnitude > 200f * 200f) return;
            int f0 = Mathf.RoundToInt(h.tid * 50f) * 131; float k = h.styrka, vy = Hav.Hojd(h.pos, h.tid); Vector3 vind = Vind.Vid(h.pos, tid), p0 = new Vector3(h.pos.x, vy, h.pos.z);
            int n = (int)(300f * k);
            if (a < 1.9f)
                for (int i = 0; i < n; i++)
                {
                    // Kronan går snett utåt, pelaren rakt upp strax efter
                    bool pelare = i % 4 == 0; float v = S(f0 + i, 1) * 6.283f, r = S(f0 + i, 2), sen = pelare ? 0.12f + 0.15f * r : 0.06f * r; if (a < sen) continue;
                    Vector3 ut = new Vector3(Mathf.Cos(v), 0f, Mathf.Sin(v));
                    Vector3 u = pelare ? ut * (0.6f * r) + Vector3.up * ((4f + 4.5f * S(f0 + i, 3)) * Mathf.Sqrt(k)) : ut * ((1.6f + 3.6f * r) * Mathf.Sqrt(k)) + Vector3.up * ((1.8f + 3.8f * S(f0 + i, 3)) * Mathf.Sqrt(k));
                    Flyg(p0 + ut * 0.35f * k, u + h.fart * 0.3f, vind, a - sen, 1.6f, (0.014f + 0.045f * S(f0 + i, 4) * S(f0 + i, 5)) * (0.6f + 0.4f * k), 0.95f);
                }
            // Skumringen som växer och löses upp på ytan
            float yt = Mathf.Clamp01(a * 6f) * Mathf.Clamp01((5f - a) / 3.5f) * 0.75f, r1 = (0.5f + 1.5f * Mathf.Sqrt(a)) * Mathf.Sqrt(k), r0 = r1 * Mathf.Clamp01(a * 0.28f);
            var c = new Color(skum.r, skum.g, skum.b, yt);
            for (int i = 0; i < 26; i++)
            {
                if (S(f0 + i, 8) < a * 0.16f) continue;
                float v0 = i * 2f * Mathf.PI / 26f, v1 = v0 + 2f * Mathf.PI / 26f, q = 0.8f + 0.4f * S(f0 + i, 9);
                Vector3 A = new Vector3(Mathf.Cos(v0), 0f, Mathf.Sin(v0)), B = new Vector3(Mathf.Cos(v1), 0f, Mathf.Sin(v1)), m = new Vector3(h.pos.x, 0.04f, h.pos.z) + vind * (0.03f * a);
                yta.Tri(m + A * r0, m + B * r0, m + B * (r1 * q), c); yta.Tri(m + A * r0, m + B * (r1 * q), m + A * (r1 * q), c);
            }
        }

        // ---------------------------------------------------------------- flygskummet

        /// <summary>I hård vind slits vågtopparna av: droppar föds på topparna och blåser iväg i lä.</summary>
        void Flygskum(Vector3 runt)
        {
            float styrka = Mathf.Clamp01((Vind.Knop - 15f) / 9f); if (styrka <= 0f) return;
            const float Ruta = 80f, Liv = 1.5f; int n = (int)(260f + 1100f * styrka);
            for (int i = 0; i < n; i++)
            {
                float q = (tid + 1000f) / Liv + S(i, 11); int varv = Mathf.FloorToInt(q); float a = (q - varv) * Liv, fodd = tid - a; int f = i * 31 + varv * 1009;
                float x = runt.x + Mathf.Repeat(S(f, 1) * Ruta - runt.x, Ruta) - Ruta * 0.5f, z = runt.z + Mathf.Repeat(S(f, 2) * Ruta - runt.z, Ruta) - Ruta * 0.5f;
                float y = Hav.Hojd(x, z, fodd); if (y < Hav.Amplitud * (0.80f - 0.25f * styrka)) continue;
                Vector3 vind = Vind.Vid(new Vector3(x, 0f, z), fodd); float r = S(f, 3);
                Vector3 p = new Vector3(x, y + 0.03f, z) + vind * (0.75f * a * (0.6f + 0.5f * r)) + Vector3.up * ((0.5f + 0.9f * S(f, 4)) * a - 0.75f * a * a);
                if (p.y < Hav.Hojd(p, tid)) continue;
                float kant = Mathf.Clamp01((Ruta * 0.5f - Mathf.Max(Mathf.Abs(x - runt.x), Mathf.Abs(z - runt.z))) / 12f);
                Droppe(p, vind, 0.012f + 0.028f * r, (0.35f + 0.4f * styrka) * kant * Mathf.Clamp01(a * 8f) * Mathf.Clamp01((Liv - a) / 0.8f));
            }
        }

        // ---------------------------------------------------------------- regn och snö

        void Nederbord(Vector3 runt)
        {
            float s = Stamning.Nederbord; if (s <= 0f) return; bool sno = Stamning.Sno;
            float ruta = sno ? 26f : 30f, hojd = 14f, fall = sno ? 1.5f : 11f; int n = sno ? 900 : 800; Vector3 vind = new Vector3(0f, 0f, -Vind.Knop / Vind.MsTillKnop) * (sno ? 0.8f : 0.6f);
            Vector3 fart = vind + Vector3.down * fall, d = fart.normalized;
            for (int i = 0; i < n; i++)
            {
                float x = Mathf.Repeat(S(i, 1) * ruta - runt.x, ruta) - ruta * 0.5f, z = Mathf.Repeat(S(i, 2) * ruta + vind.z * (tid + 100f) - runt.z, ruta) - ruta * 0.5f;
                float y = Mathf.Repeat(S(i, 3) * hojd - fall * (0.85f + 0.3f * S(i, 4)) * (tid + 100f) - runt.y, hojd) - hojd * 0.5f;
                Vector3 p = runt + new Vector3(x, y, z); if (sno) p += new Vector3(Mathf.Sin(tid * 1.3f + i), 0f, Mathf.Cos(tid * 1.1f + i * 2f)) * 0.35f;
                if (p.y < Hav.Hojd(p, tid)) continue;
                float av = (p - kam).magnitude, kant = Mathf.Clamp01((av - 0.8f) / 1.5f) * Mathf.Clamp01((ruta * 0.5f - av) / 5f); if (kant < 0.02f) continue;
                if (sno) { Droppe(p, Vector3.zero, 0.018f + 0.02f * S(i, 5), 0.85f * kant); continue; }
                Vector3 b = Vector3.Cross(d, kam - p).normalized * Mathf.Max(0.006f, av * 0.0007f); var c = new Color(skum.r, skum.g, skum.b, 0.34f * kant); var c0 = new Color(c.r, c.g, c.b, 0f);
                luft.Tri(p + b, p - b, p - d * 0.75f, c, c, c0);
            }
        }
    }

    /// <summary>En mesh som byggs om varje bildruta, med färg i hörnen.</summary>
    public class Dynamisk
    {
        readonly Mesh mesh = new Mesh(); public readonly GameObject go;
        readonly System.Collections.Generic.List<Vector3> p = new System.Collections.Generic.List<Vector3>(); readonly System.Collections.Generic.List<Color> f = new System.Collections.Generic.List<Color>(); readonly System.Collections.Generic.List<int> t = new System.Collections.Generic.List<int>();
        public int Antal => t.Count / 3;
        public Dynamisk(string namn, Transform foralder, string shader)
        {
            mesh.name = namn; mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32; mesh.MarkDynamic(); go = Bygge.Objekt(mesh, foralder); var r = go.GetComponent<MeshRenderer>();
            r.sharedMaterial = Bygge.Material(shader); r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false;
        }
        public void Borja() { p.Clear(); f.Clear(); t.Clear(); }
        public void Tri(Vector3 a, Vector3 b, Vector3 c, Color k) => Tri(a, b, c, k, k, k);
        public void Tri(Vector3 a, Vector3 b, Vector3 c, Color ca, Color cb, Color cc)
        { int n = p.Count; p.Add(a); p.Add(b); p.Add(c); f.Add(ca); f.Add(cb); f.Add(cc); t.Add(n); t.Add(n + 1); t.Add(n + 2); }
        public void Klar()
        {
            mesh.Clear(); mesh.SetVertices(p); mesh.SetColors(f); mesh.SetTriangles(t, 0); mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 8000f);
        }
    }
}
