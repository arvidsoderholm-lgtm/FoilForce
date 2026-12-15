using System.Collections.Generic;
using UnityEngine;

namespace FoilForce
{
    /// <summary>
    /// Ritar en åkare från ett Lage: foilkite (smal skära med celler), fyra linor och bom, åkaren som lutar ut mot draget,
    /// brädan, masten och vingarna. Samma kod ritar körningen och reprisen.
    /// </summary>
    public class AkarModell
    {
        public struct Farger { public Color kite, kite2, kant, brada, vast, hjalm; }
        static Farger F(int k, int k2, int kant, int b, int v, int h) => new Farger
        { kite = Bygge.Farg(k), kite2 = Bygge.Farg(k2), kant = Bygge.Farg(kant), brada = Bygge.Farg(b), vast = Bygge.Farg(v), hjalm = Bygge.Farg(h) };

        /// <summary>Färgerna är hämtade ur referensbildernas startfält.</summary>
        public static readonly Farger[] Paletter =
        {
            F(0x2FA3C4, 0xF2F4F5, 0xF39A3D, 0x14676B, 0xF5D21F, 0xE9E34B),   // turkos med orange kant
            F(0xC9E534, 0xF4F7F2, 0x1C6E7A, 0xD8402B, 0x1F6FB5, 0xF4F4F4),   // lime och vitt
            F(0x8E3FA0, 0xA65AB6, 0x5B2470, 0x7B3B8C, 0x22252B, 0xE24A5A),   // lila
            F(0xF26A1B, 0xFF8A3A, 0x23262C, 0x2B2F36, 0xF3F3F3, 0x55C2C9),   // orange
            F(0x2A2C38, 0x3A3D4C, 0xF0F0F0, 0xE8702A, 0x2C7FC0, 0xF07F2E),   // svart
            F(0x58B4E6, 0x7CC8EF, 0x20567F, 0x3FA05A, 0xF07FA5, 0xF7F7F7),   // ljusblå
        };

        const float TippX = 4.35f, TippY = -2.7f, TippZ = -0.95f;

        public static readonly Color BomRod = Bygge.Farg(0xE5352B), BomBla = Bygge.Farg(0x2277E8);

        public readonly Transform Rot;
        readonly Transform kite, brada, bom, huvud, skugga;
        readonly Transform[] lem = new Transform[10];
        readonly LineRenderer[] lina = new LineRenderer[4];
        readonly LineRenderer svans;
        readonly Vector3[] svansP = new Vector3[40];

        public AkarModell(Transform foralder, Farger f, string namn)
        {
            Rot = new GameObject(namn).transform; Rot.SetParent(foralder, false);
            kite = Bygge.Objekt(KiteMesh(f), Rot).transform;
            brada = BradaMesh(f).Objekt("Bräda och foil", Rot).transform;

            var bb = new Bygge();
            bb.Lada(Vector3.zero, new Vector3(0.52f, 0.035f, 0.035f), Bygge.Farg(0x1D1F24));
            // Sett från åkaren är +x vänster: röd vänster, blå höger
            bb.Lada(new Vector3(0.25f, 0f, 0f), new Vector3(0.15f, 0.05f, 0.05f), BomRod);
            bb.Lada(new Vector3(-0.25f, 0f, 0f), new Vector3(0.15f, 0.05f, 0.05f), BomBla);
            bom = bb.Objekt("Bom", Rot).transform;

            Color hud = Bygge.Farg(0xC98B63), shorts = Bygge.Farg(0x1B1D22), sele = Bygge.Farg(0x3A3E47);
            lem[0] = Del("Bål", f.vast, 0.40f, 0.24f, 0.8f); lem[1] = Del("Sele", sele, 0.36f, 0.26f, 1f);
            for (int s = 0; s < 2; s++)
            {
                lem[2 + s * 4] = Del("Lår", shorts, 0.17f, 0.18f, 0.8f);
                lem[3 + s * 4] = Del("Underben", hud, 0.12f, 0.13f, 0.7f);
                lem[4 + s * 4] = Del("Överarm", f.vast, 0.11f, 0.11f, 0.85f);
                lem[5 + s * 4] = Del("Underarm", hud, 0.085f, 0.085f, 0.8f);
            }
            var h = new Bygge();
            h.Svarv(Vector3.zero, new[] { new Vector2(0.07f, -0.14f), new Vector2(0.095f, -0.08f), new Vector2(0.1f, 0.01f) }, 8, hud);
            h.Svarv(Vector3.zero, new[] { new Vector2(0.125f, 0f), new Vector2(0.135f, 0.05f), new Vector2(0.1f, 0.12f), new Vector2(0.02f, 0.15f) }, 8, f.hjalm);
            h.Lada(new Vector3(0f, -0.02f, 0.09f), new Vector3(0.15f, 0.045f, 0.04f), Bygge.Farg(0x16181C));
            huvud = h.Objekt("Huvud", Rot).transform;

            for (int i = 0; i < 4; i++) lina[i] = Linje("Lina", i < 2 ? new Color(0.95f, 0.95f, 0.95f, 0.9f) : i == 2 ? BomRod : BomBla, 2);
            svans = Linje("Kölvatten", Color.white, svansP.Length);
            svans.alignment = LineAlignment.TransformZ;
            svans.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            svans.sharedMaterial = Bygge.Material("SparVatten");
            svans.startWidth = 0.14f; svans.endWidth = 1.1f;

            var sk = new Bygge();
            var ring = Bygge.Cirkel(Vector3.zero, 1f, 12);
            for (int i = 0; i < 12; i++) sk.Tri(Vector3.zero, ring[i], ring[(i + 1) % 12], new Color(0f, 0.08f, 0.14f, 0.35f), Vector3.down);
            var go = sk.Objekt("Skugga", Rot); go.GetComponent<MeshRenderer>().sharedMaterial = Bygge.Material("SparVatten"); go.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; go.GetComponent<MeshFilter>().sharedMesh.bounds = new Bounds(Vector3.zero, Vector3.one * 8f);
            skugga = go.transform;
        }

        LineRenderer Linje(string namn, Color c, int n)
        {
            var g = new GameObject(namn); g.transform.SetParent(Rot, false);
            var l = g.AddComponent<LineRenderer>();
            l.sharedMaterial = Bygge.Material("Spar"); l.useWorldSpace = true; l.positionCount = n;
            l.startColor = l.endColor = c; l.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; l.receiveShadows = false;
            return l;
        }

        /// <summary>En kroppsdel: sexkantig kon, 1 m lång längs y.</summary>
        Transform Del(string namn, Color c, float bredd, float djup, float smal)
        {
            var b = new Bygge(); var r = new List<Vector3[]>();
            foreach (var y in new[] { -0.5f, 0.5f })
            {
                float k = y < 0f ? smal : 1f;
                var q = new Vector3[6];
                for (int i = 0; i < 6; i++) { float a = i * Mathf.PI / 3f; q[i] = new Vector3(Mathf.Cos(a) * bredd * 0.5f * k, y, Mathf.Sin(a) * djup * 0.55f * k); }
                r.Add(q);
            }
            b.Ringar(r, new[] { c });
            return b.Objekt(namn, Rot).transform;
        }

        // ---------------------------------------------------------------- modellerna

        static Mesh KiteMesh(Farger f)
        {
            var b = new Bygge();
            const int N = 26;
            const float halv = 63f * Mathf.Deg2Rad;
            float R = TippX / Mathf.Sin(halv);
            // Vingprofil: (z längs kordan 0 = framkant … 1 = bakkant, tjocklek)
            var prof = new[] { new Vector2(0f, 0f), new Vector2(0.06f, 0.06f), new Vector2(0.3f, 0.095f), new Vector2(0.65f, 0.055f), new Vector2(1f, 0.004f),
                               new Vector2(0.65f, -0.012f), new Vector2(0.3f, -0.03f), new Vector2(0.06f, -0.03f) };
            var ringar = new List<Vector3[]>();
            for (int i = 0; i <= N; i++)
            {
                float s = -1f + 2f * i / N, v = s * halv;
                float korda = 1.75f * Mathf.Sqrt(1f - 0.93f * s * s);
                Vector3 mitt = new Vector3(Mathf.Sin(v) * R, (Mathf.Cos(v) - 1f) * R, 0f), ut = new Vector3(Mathf.Sin(v), Mathf.Cos(v), 0f);
                float fram = 0.65f + TippZ * Mathf.Abs(s * s * s) - 0.25f * s * s;      // framkanten sveper bakåt mot tipparna
                var r = new Vector3[prof.Length];
                for (int j = 0; j < prof.Length; j++) r[j] = mitt + ut * (prof[j].y * korda) + Vector3.forward * (fram - prof[j].x * korda);
                ringar.Add(r);
            }
            for (int i = 0; i < N; i++)
            {
                float s = Mathf.Abs(-1f + 2f * (i + 0.5f) / N);
                float cell = i % 2 == 0 ? 1f : 0.9f;                                     // varannan cell lite mörkare
                Color kropp = (s > 0.8f ? f.kant : s > 0.34f && s < 0.52f ? f.kite2 : f.kite);
                Vector3 m = Vector3.zero;
                foreach (var q in ringar[i]) m += q; foreach (var q in ringar[i + 1]) m += q; m /= prof.Length * 2f;
                for (int j = 0; j < prof.Length; j++)
                {
                    int k = (j + 1) % prof.Length;
                    Color c = j == 0 || j == prof.Length - 1 ? f.kant : kropp;
                    c = new Color(c.r * cell, c.g * cell, c.b * cell, 1f);
                    b.Fyr(ringar[i][j], ringar[i][k], ringar[i + 1][k], ringar[i + 1][j], c, m);
                }
            }
            return b.Klar("Kite");
        }

        static Bygge BradaMesh(Farger f)
        {
            var b = new Bygge();
            Color svart = Bygge.Farg(0x17191E), kol = Bygge.Farg(0x23262D), vit = Bygge.Farg(0xF2F2F0);
            // Brädan: kort, bred, rundad nos och tvär akter. Halv bredd längs z.
            var kont = new[] { new Vector2(-0.72f, 0.15f), new Vector2(-0.66f, 0.2f), new Vector2(-0.35f, 0.245f), new Vector2(0.1f, 0.25f), new Vector2(0.45f, 0.205f), new Vector2(0.65f, 0.13f), new Vector2(0.75f, 0.03f) };
            var r = new List<Vector3[]>();
            foreach (var k in kont)
            {
                float upp = k.x > 0.3f ? (k.x - 0.3f) * 0.12f : 0f, tj = k.x > 0.6f ? 0.05f : 0.085f;
                r.Add(new[] { new Vector3(-k.y, tj + upp, k.x), new Vector3(k.y, tj + upp, k.x), new Vector3(k.y * 1.02f, tj * 0.4f + upp, k.x), new Vector3(k.y * 0.8f, upp, k.x), new Vector3(-k.y * 0.8f, upp, k.x), new Vector3(-k.y * 1.02f, tj * 0.4f + upp, k.x) });
            }
            b.Ringar(r, new[] { f.brada });
            b.Lada(new Vector3(0f, 0.09f, -0.1f), new Vector3(0.37f, 0.014f, 0.95f), svart);      // halkskydd
            b.Lada(new Vector3(0f, 0.1f, 0.44f), new Vector3(0.05f, 0.012f, 0.2f), vit);          // rand mot nosen
            b.Lada(new Vector3(0f, 0.16f, 0.3f), new Vector3(0.17f, 0.02f, 0.07f), f.kant);       // fotstropp fram
            b.Lada(new Vector3(-0.085f, 0.13f, 0.3f), new Vector3(0.02f, 0.07f, 0.07f), f.kant);
            b.Lada(new Vector3(0.085f, 0.13f, 0.3f), new Vector3(0.02f, 0.07f, 0.07f), f.kant);
            // Masten: smal droppe
            Vector3[] Snitt(float y, float l, float tj, float z) => new[] { new Vector3(0f, y, z + l * 0.5f), new Vector3(tj, y, z + l * 0.1f), new Vector3(0f, y, z - l * 0.5f), new Vector3(-tj, y, z - l * 0.1f) };
            b.Ringar(new List<Vector3[]> { Snitt(0.01f, 0.17f, 0.013f, -0.2f), Snitt(-1f, 0.13f, 0.009f, -0.2f) }, new[] { kol });
            b.Lada(new Vector3(0f, -1f, -0.28f), new Vector3(0.028f, 0.028f, 0.75f), kol);
            Vinge(b, new Vector3(0f, -1f, 0.02f), 0.48f, 0.13f, 0.06f, kol);
            Vinge(b, new Vector3(0f, -0.99f, -0.62f), 0.2f, 0.06f, 0.02f, kol);
            return b;
        }

        static void Vinge(Bygge b, Vector3 c, float halv, float korda, float ned, Color farg)
        {
            var r = new List<Vector3[]>();
            for (int i = -3; i <= 3; i++)
            {
                float s = i / 3f, k = korda * (1f - 0.7f * s * s), x = s * halv, y = -ned * s * s, z = -0.09f * s * s;
                r.Add(new[] { c + new Vector3(x, y, z + k * 0.5f), c + new Vector3(x, y + k * 0.09f, z), c + new Vector3(x, y, z - k * 0.5f), c + new Vector3(x, y - k * 0.03f, z) });
            }
            b.Ringar(r, new[] { farg });
        }

        // ---------------------------------------------------------------- varje bildruta

        static Quaternion Vrid(Vector3 fram, Vector3 upp)
        {
            fram -= upp * Vector3.Dot(fram, upp);
            if (fram.sqrMagnitude < 1e-6f) fram = Vector3.Cross(upp, Vector3.right);
            return Quaternion.LookRotation(fram, upp);
        }

        static void Lem(Transform t, Vector3 a, Vector3 b, Vector3 fram)
        {
            Vector3 d = b - a; float l = Mathf.Max(0.01f, d.magnitude);
            t.position = (a + b) * 0.5f; t.rotation = Vrid(fram, d / l); t.localScale = new Vector3(1f, l, 1f);
        }

        /// <summary>Knä eller armbåge: benen har fasta längder, leden böjer åt hållet "ut".</summary>
        static Vector3 Led(Vector3 a, Vector3 b, float la, float lb, Vector3 ut)
        {
            Vector3 d = b - a; float l = Mathf.Clamp(d.magnitude, 0.05f, la + lb - 0.005f);
            Vector3 n = d.normalized; ut -= n * Vector3.Dot(ut, n); ut = ut.normalized;
            float x = (l * l + la * la - lb * lb) / (2f * l);
            return a + n * x + ut * Mathf.Sqrt(Mathf.Max(0f, la * la - x * x));
        }

        /// <summary>Selens plats, och ögonen för kameran i första person.</summary>
        public static void Kropp(Lage l, out Quaternion q, out Vector3 hoft, out Vector3 axel, out Vector3 huvud, out Vector3 motKiten)
        {
            q = Quaternion.Euler(0f, l.kurs, 0f) * Quaternion.Euler(0f, 0f, -l.krang);
            Vector3 ph = l.kite - l.pos; ph.y = 0f; ph = ph.sqrMagnitude > 0.01f ? ph.normalized : Vector3.forward;
            float luta = Mathf.Clamp01(Mathf.Abs(l.krang) / 48f);
            Vector3 upp = q * Vector3.up;
            // Kroppen ligger lugnare än brädan: benen böjs och sträcks när brädan följer vågen
            Vector3 dack = l.pos + upp * (l.hojd + 0.1f) + Vector3.up * Vagfoljning.Kropp(l.pump);
            hoft = dack + upp * (0.74f - 0.14f * luta) - ph * (0.12f + 0.3f * luta) - q * Vector3.forward * 0.06f;
            Vector3 rygg = (Vector3.up * (1f - 0.35f * luta) + upp * 0.3f - ph * (0.35f * luta)).normalized;
            axel = hoft + rygg * 0.5f;
            huvud = axel + (rygg + Vector3.up * 0.6f).normalized * 0.27f;
            if (l.fall > 0f)
            {
                // I vattnet bredvid brädan: kroppen flyter på rygg med huvudet och axlarna över ytan
                Vector3 b = l.pos - ph * 0.95f + Vector3.up * 0.02f, a = b - ph * 0.42f + Vector3.up * 0.14f;
                hoft = Vector3.Lerp(hoft, b, l.fall); axel = Vector3.Lerp(axel, a, l.fall); huvud = Vector3.Lerp(huvud, a - ph * 0.16f + Vector3.up * 0.22f, l.fall);
            }
            motKiten = ph;
        }

        public void Visa(Lage l, Vector3 kamera, bool inifran, IList<Vector3> spar)
        {
            Kropp(l, out var q, out var hoft, out var axel, out var hjassa, out var ph);
            Vector3 upp = q * Vector3.up, fram = q * Vector3.forward;
            Vector3 dack = l.pos + upp * (l.hojd + 0.1f) + Vector3.up * l.pump;
            Quaternion qb = q * Quaternion.Euler(-l.nos, 0f, 0f);                    // brädan med nosen upp eller ner
            brada.position = dack - upp * 0.09f; brada.rotation = qb; Vector3 bradFram = qb * Vector3.forward;

            // Kiten
            Vector3 motK = (l.kite - hoft).normalized;
            kite.position = l.kite; kite.rotation = Vrid(l.kiteNos, motK);
            float fladd = l.stall ? 1f + 0.05f * Mathf.Sin(Time.unscaledTime * 31f) : 1f;
            kite.localScale = new Vector3(fladd, 1f, l.stall ? 0.94f : 1f);

            // Bommen: glider på linorna
            float drag = (l.bom + 1f) * 0.5f;
            Vector3 brost = Vector3.Lerp(hoft, axel, 0.6f);
            Vector3 bomP = brost + motK * Mathf.Lerp(0.6f, 0.36f, drag);
            Vector3 bomSida = kite.right;
            bom.position = bomP; bom.rotation = Vrid(Vector3.Cross(bomSida, motK), motK) * Quaternion.Euler(0f, 0f, l.styr * 26f);
            bomSida = bom.right;

            // Kroppen
            Vector3 sida = Vector3.Cross(Vector3.up, ph);
            if (Vector3.Dot(sida, bomSida) < 0f) bomSida = -bomSida;
            Lem(lem[0], Vector3.Lerp(hoft, axel, 0.12f), axel + (axel - hoft) * 0.08f, ph);
            Lem(lem[1], hoft - (axel - hoft) * 0.2f, Vector3.Lerp(hoft, axel, 0.3f), ph);
            for (int s = 0; s < 2; s++)
            {
                float t = s == 0 ? 1f : -1f;
                bool framme = Vector3.Dot(sida * t, fram) > 0f;
                Vector3 fot = dack + bradFram * (framme ? 0.3f : -0.4f) + upp * 0.04f;
                Vector3 hoftled = hoft + sida * (0.1f * t);
                Vector3 kna = Led(hoftled, fot, 0.45f, 0.47f, ph + Vector3.up * 0.4f + sida * (0.3f * t));
                Lem(lem[2 + s * 4], kna, hoftled, ph); Lem(lem[3 + s * 4], fot, kna, ph);
                Vector3 axelled = axel + sida * (0.2f * t), hand = bomP + bomSida * (0.15f * t);
                Vector3 armb = Led(axelled, hand, 0.3f, 0.28f, Vector3.down + sida * (0.6f * t));
                Lem(lem[4 + s * 4], armb, axelled, ph); Lem(lem[5 + s * 4], hand, armb, ph);
            }
            huvud.position = hjassa;
            Vector3 blick = (ph * 0.45f + fram); blick.y = 0.05f;
            huvud.rotation = Vrid(blick, (Vector3.up + upp * 0.3f).normalized);
            huvud.gameObject.SetActive(!inifran); lem[0].gameObject.SetActive(!inifran); lem[1].gameObject.SetActive(!inifran);

            // Linorna: två fram (från selen) och två bak (från bommens ändar)
            float av = Vector3.Distance(kamera, l.pos), bredd = Mathf.Clamp(av * 0.0016f, 0.004f, 0.1f);
            for (int i = 0; i < 4; i++)
            {
                float t = i % 2 == 0 ? 1f : -1f;
                Vector3 topp = kite.TransformPoint(i < 2 ? new Vector3(t * 2.6f, -0.85f, 0.35f) : new Vector3(t * TippX * 0.96f, TippY, TippZ + 0.1f));
                Vector3 bot = i < 2 ? bomP + motK * 0.05f : bom.TransformPoint(new Vector3(t * 0.28f, 0f, 0f));
                lina[i].SetPosition(0, bot); lina[i].SetPosition(1, topp);
                lina[i].startWidth = bredd; lina[i].endWidth = Mathf.Max(bredd, 0.025f);
            }

            skugga.position = new Vector3(l.pos.x, 0.03f, l.pos.z); skugga.rotation = Quaternion.Euler(0f, l.kurs, 0f); skugga.localScale = new Vector3(0.45f, 1f, 1f);

            int n = Mathf.Min(svansP.Length, spar != null ? spar.Count : 0);
            svans.enabled = n > 1; Color vs = Stamning.Skum; svans.startColor = new Color(vs.r, vs.g, vs.b, 0.75f); svans.endColor = new Color(vs.r, vs.g, vs.b, 0f);
            if (n > 1) { svans.positionCount = n; for (int i = 0; i < n; i++) svansP[i] = new Vector3(spar[i].x, 0.04f, spar[i].z); svans.SetPositions(svansP); }
        }
    }
}
