using System.Collections.Generic;
using UnityEngine;

namespace FoilForce
{
    /// <summary>
    /// Det som ritas i världen för att förstå vinden:
    ///   partiklar   driver med vinden, fler och ljusare i byarna (syns även i reprisen)
    ///   ringen      runt åkaren på vattnet: rött = för nära vinden, grönt = bästa kryss- och länsvinkel, blå pil = vinden, vit pil = din kurs
    ///   vägen       pilar på vattnet mot nästa märke, med ett slag eller en gipp där det behövs
    ///   vindfönstret  bågen som kiten rör sig längs, grön där den drar bäst, och en ring där den ska stå
    /// </summary>
    public class Hjalplinjer
    {
        public static bool Pa = true;

        const float R1 = 4.6f, R2 = 5.5f;
        static readonly Color Gron = new Color(0.25f, 1f, 0.45f, 0.75f), Rod = new Color(1f, 0.25f, 0.18f, 0.5f), Vit = new Color(1f, 1f, 1f, 0.16f), Gul = new Color(1f, 0.82f, 0.1f, 0.9f);

        readonly Transform ring, pilKurs, pilKursOk, pilMal;
        readonly GameObject rot;
        readonly LineRenderer bage, bageGron, kiteRing;
        readonly Dynamisk vag, partiklar;

        /// <summary>En mesh som byggs om varje bildruta.</summary>
        class Dynamisk
        {
            public readonly Mesh mesh = new Mesh(); public readonly GameObject go;
            readonly List<Vector3> p = new List<Vector3>(); readonly List<Color> f = new List<Color>(); readonly List<int> t = new List<int>();
            public Dynamisk(string namn, Transform foralder)
            {
                mesh.name = namn; mesh.MarkDynamic(); go = Bygge.Objekt(mesh, foralder); var r = go.GetComponent<MeshRenderer>();
                r.sharedMaterial = Bygge.Material("Spar"); r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            public void Borja() { p.Clear(); f.Clear(); t.Clear(); }
            public void Tri(Vector3 a, Vector3 b, Vector3 c, Color ca, Color cb, Color cc)
            { int n = p.Count; p.Add(a); p.Add(b); p.Add(c); f.Add(ca); f.Add(cb); f.Add(cc); t.Add(n); t.Add(n + 1); t.Add(n + 2); }
            public void Klar()
            {
                mesh.Clear(); mesh.SetVertices(p); mesh.SetColors(f); mesh.SetTriangles(t, 0);
                mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 8000f);
            }
        }

        public Hjalplinjer(Transform foralder)
        {
            partiklar = new Dynamisk("Vindpartiklar", foralder);
            rot = new GameObject("Hjälplinjer"); rot.transform.SetParent(foralder, false); var r = rot.transform;
            ring = Ring(r);
            pilKurs = Pil("Kurs", new Color(1f, 1f, 1f, 0.9f), r, 0.8f, 1.5f); pilKursOk = Pil("Kurs rätt", Gron, r, 0.95f, 1.8f); pilMal = Pil("Bästa kurs", Gul, r, 0.75f, -1.2f);
            vag = new Dynamisk("Vägen", r);
            bage = Linje("Vindfönster", r, 33, new Color(1f, 1f, 1f, 0.3f)); bageGron = Linje("Bästa kiteläge", r, 11, Gron); kiteRing = Linje("Kitemål", r, 25, Gul);
        }

        static Transform Platt(string namn, Transform foralder, Bygge b)
        {
            var g = b.Objekt(namn, foralder); var m = g.GetComponent<MeshRenderer>();
            m.sharedMaterial = Bygge.Material("Spar"); m.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; return g.transform;
        }

        static Vector3 P(float grader, float radie) => KiteFoilFysik.Rikt(grader) * radie;

        /// <summary>Byggd med vinden från +z. Vrids sedan med vinden.</summary>
        static Transform Ring(Transform foralder)
        {
            var b = new Bygge(); Vector3 under = Vector3.down * 5f;
            for (int g = -180; g < 180; g += 3)
            {
                float m = Mathf.Abs(g + 1.5f);
                Color c = m < 36f ? Rod : m > Vagvisning.KryssMin && m < Vagvisning.KryssMax || m > Vagvisning.LansMin && m < Vagvisning.LansMax ? Gron : Vit;
                float ut = c.a > 0.6f ? R2 + 0.25f : R2;
                b.Fyr(P(g, R1), P(g + 3, R1), P(g + 3, ut), P(g, ut), c, under);
            }
            // Vindpilen: utanför ringen i lovart, pekar in mot åkaren
            Color bla = new Color(0.55f, 0.9f, 1f, 0.95f);
            b.Fyr(new Vector3(-0.28f, 0f, 9.6f), new Vector3(0.28f, 0f, 9.6f), new Vector3(0.28f, 0f, 7.6f), new Vector3(-0.28f, 0f, 7.6f), bla, under);
            b.Tri(new Vector3(-0.85f, 0f, 7.7f), new Vector3(0.85f, 0f, 7.7f), new Vector3(0f, 0f, 6.1f), bla, under);
            return Platt("Vindring", foralder, b);
        }

        /// <summary>Pilspets på ringen. Positiv längd pekar utåt, negativ inåt.</summary>
        static Transform Pil(string namn, Color c, Transform foralder, float bredd, float langd)
        {
            var b = new Bygge(); float bas = langd > 0f ? R2 + 0.1f : R2 + 1.6f;
            b.Tri(new Vector3(-bredd, 0f, bas), new Vector3(bredd, 0f, bas), new Vector3(0f, 0f, bas + langd), c, Vector3.down * 5f);
            return Platt(namn, foralder, b);
        }

        static LineRenderer Linje(string namn, Transform foralder, int n, Color c)
        {
            var g = new GameObject(namn); g.transform.SetParent(foralder, false); var l = g.AddComponent<LineRenderer>();
            l.sharedMaterial = Bygge.Material("Spar"); l.useWorldSpace = true; l.positionCount = n; l.startColor = l.endColor = c;
            l.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; l.receiveShadows = false; return l;
        }

        /// <param name="kor">falskt i reprisen: då ritas bara partiklarna</param>
        public void Uppdatera(Lage l, KiteFoilFysik f, Vagvisning v, Vector3 kamera, float tid, bool kor)
        {
            Partiklar(l.pos, kamera, tid);
            bool syns = Pa && kor;
            if (rot.activeSelf != syns) rot.SetActive(syns);
            if (!syns) return;

            Vector3 mitt = new Vector3(l.pos.x, 0.06f, l.pos.z);
            Satt(ring, mitt, v.FranVind); ring.gameObject.SetActive(true);
            Satt(pilKurs, mitt + Vector3.up * 0.03f, l.kurs); Satt(pilKursOk, mitt + Vector3.up * 0.03f, l.kurs); Satt(pilMal, mitt + Vector3.up * 0.02f, v.Kurs);
            pilKurs.gameObject.SetActive(!v.KursOk); pilKursOk.gameObject.SetActive(v.KursOk); pilMal.gameObject.SetActive(!v.KursOk);

            Vagen(v, mitt, tid);
            Fonster(l, f, v, kamera, tid);
        }

        static void Satt(Transform t, Vector3 p, float grader) { t.position = p; t.rotation = Quaternion.Euler(0f, grader, 0f); }

        void Vagen(Vagvisning v, Vector3 mitt, float tid)
        {
            vag.Borja();
            Color c = v.Vanta ? new Color(1f, 0.82f, 0.1f, 0.5f) : new Color(0.3f, 1f, 0.5f, 0.7f);
            float gatt = 0f, nasta = 11f + Mathf.Repeat(tid * 7f, 6f);
            for (int i = 0; i + 1 < v.Vag.Count && nasta < 230f; i++)
            {
                Vector3 a = i == 0 ? mitt : v.Vag[i], d = v.Vag[i + 1] - a; d.y = 0f; float l = d.magnitude; if (l < 0.5f) continue;
                d = d / l; Vector3 s = new Vector3(d.z, 0f, -d.x);
                for (; nasta < gatt + l && nasta < 230f; nasta += 6f)
                {
                    Vector3 p = a + d * (nasta - gatt); p.y = 0.08f;
                    float stl = 0.9f + nasta * 0.012f; Color k = c; k.a *= Mathf.Clamp01((230f - nasta) / 120f) * Mathf.Clamp01((nasta - 9f) / 4f);
                    Vector3 spets = p + d * (1.1f * stl), v1 = p - s * (1f * stl), v2 = p + s * (1f * stl), in1 = p - d * (0.1f * stl);
                    Vector3 b = d * (-0.75f * stl);
                    vag.Tri(spets, v1 + b * 0.3f, in1 + d * (0.45f * stl), k, k, k); vag.Tri(v1 + b * 0.3f, v1 + b, in1 + d * (0.45f * stl), k, k, k);
                    vag.Tri(spets, v2 + b * 0.3f, in1 + d * (0.45f * stl), k, k, k); vag.Tri(v2 + b * 0.3f, v2 + b, in1 + d * (0.45f * stl), k, k, k);
                }
                // Vändpunkten: en ring på vattnet där man ska slå eller gippa
                if (i == 0 && v.Vag.Count > 2 && v.Vag[1].y < 0.01f && l > 15f && gatt == 0f)
                    for (int j = 0; j < 20; j++)
                    {
                        Vector3 q0 = P(j * 18f, 1f), q1 = P(j * 18f + 18f, 1f), m = v.Vag[1] + Vector3.up * 0.09f;
                        vag.Tri(m + q0 * 3f, m + q1 * 3f, m + q0 * 3.7f, Gul, Gul, Gul); vag.Tri(m + q1 * 3f, m + q1 * 3.7f, m + q0 * 3.7f, Gul, Gul, Gul);
                    }
                gatt += l;
            }
            vag.Klar();
        }

        void Fonster(Lage l, KiteFoilFysik f, Vagvisning v, Vector3 kamera, float tid)
        {
            Vector3 bas = l.pos + Vector3.up * (l.hojd + 0.8f), h = f.FonsterHoger, w = Vector3.Cross(h, Vector3.up);
            Vector3 Plats(float klocka)
            {
                float k = klocka * Mathf.Deg2Rad;
                // Kiten står en aning bakom fönsterkanten (motståndet)
                return bas + (Vector3.up * Mathf.Cos(k) + h * Mathf.Sin(k) + w * 0.09f).normalized * KiteFoilFysik.Linor;
            }
            float tecken = Mathf.Sign(v.KiteMal), bredd = 0.09f;
            for (int i = 0; i < 33; i++) bage.SetPosition(i, Plats(-76f + i * 4.75f));
            for (int i = 0; i < 11; i++) bageGron.SetPosition(i, Plats(tecken * (Vagvisning.KiteBast - Vagvisning.KiteSlack + i * Vagvisning.KiteSlack * 0.2f)));
            bage.startWidth = bage.endWidth = bredd; bageGron.startWidth = bageGron.endWidth = 0.3f;
            // Ringen där kiten ska stå: gul tills den är på plats
            Vector3 m = Plats(v.KiteMal), n = (m - bas).normalized, a = Vector3.Cross(n, Vector3.up).normalized, b = Vector3.Cross(a, n);
            float r = 1.5f + (v.KiteOk ? 0f : 0.35f * Mathf.Sin(tid * 8f));
            for (int i = 0; i < 25; i++) { float q = i * Mathf.PI / 12f; kiteRing.SetPosition(i, m + (a * Mathf.Cos(q) + b * Mathf.Sin(q)) * r); }
            kiteRing.startColor = kiteRing.endColor = v.KiteOk ? Gron : Gul; kiteRing.startWidth = kiteRing.endWidth = v.KiteOk ? 0.14f : 0.26f;
        }

        // ---------------------------------------------------------------- vindpartiklarna

        const int Antal = 260; const float Ruta = 110f;
        static float Slump(int i, float k) => Mathf.Repeat(Mathf.Sin(i * 12.9898f + k * 78.233f) * 43758.5453f, 1f);

        /// <summary>Platsen räknas fram ur tiden, så partiklarna stannar i pausen och går rätt i slow motion och bakåt i reprisen.</summary>
        void Partiklar(Vector3 runt, Vector3 kamera, float tid)
        {
            partiklar.Borja(); float v = Vind.Knop / Vind.MsTillKnop;
            for (int i = 0; i < Antal; i++)
            {
                float fart = v * (0.85f + 0.3f * Slump(i, 3f));
                float x = runt.x + Mathf.Repeat(Slump(i, 1f) * Ruta - runt.x, Ruta) - Ruta * 0.5f, z = runt.z + Mathf.Repeat(Slump(i, 2f) * Ruta - fart * tid - runt.z, Ruta) - Ruta * 0.5f;
                float h = 0.35f + 13f * Slump(i, 4f) * Slump(i, 5f);
                Vector3 p = new Vector3(x + Mathf.Sin(tid * 0.9f + i) * 0.5f, h + Mathf.Sin(tid * 1.4f + i * 2f) * 0.2f, z), vind = Vind.Vid(p, tid);
                float styrka = vind.magnitude / v, by = Mathf.Clamp01((styrka - 0.95f) / 0.12f);
                Vector3 d = vind / Mathf.Max(0.1f, vind.magnitude), tillK = kamera - p; float av = tillK.magnitude;
                float kant = Mathf.Clamp01((Ruta * 0.5f - Mathf.Max(Mathf.Abs(x - runt.x), Mathf.Abs(z - runt.z))) / 14f);
                float alfa = (0.22f + 0.45f * by) * kant * Mathf.Clamp01((av - 2.5f) / 4f);
                if (alfa < 0.01f) continue;
                Vector3 s = Vector3.Cross(d, tillK).normalized * Mathf.Clamp(av * 0.0016f, 0.012f, 0.07f);
                float l = 1.1f + 1.7f * Slump(i, 6f) + by; var hel = new Color(1f, 1f, 1f, alfa); var tom = new Color(1f, 1f, 1f, 0f);
                // Droppform: ljus framtill, svansen tonar ut i lovart
                partiklar.Tri(p + s, p - s, p - d * l, hel, hel, tom); partiklar.Tri(p + s, p - s, p + d * 0.12f, hel, hel, hel);
            }
            partiklar.Klar();
        }
    }
}
