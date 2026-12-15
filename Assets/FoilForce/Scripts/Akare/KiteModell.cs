using System.Collections.Generic;
using UnityEngine;

namespace FoilForce
{
    /// <summary>Ritar en KiteForm: duken ur Blendermodellen (Resources/Kite) och stallinorna från varje sektion till de fyra linorna.</summary>
    public class KiteModell
    {
        public readonly KiteForm Form; public readonly Transform Rot;
        readonly Mesh duk, stall; readonly int[] adress; readonly Vector3[] v;
        readonly List<Vector3> lp = new List<Vector3>(); readonly List<Color> lf = new List<Color>(); readonly List<int> li = new List<int>();

        public KiteModell(Transform foralder, string modell = "Kite_Race11")
        {
            Rot = new GameObject("Kite").transform; Rot.SetParent(foralder, false);
            var kalla = Resources.Load<GameObject>("Kite/" + modell).GetComponentInChildren<MeshFilter>(true).sharedMesh;
            duk = Object.Instantiate(kalla); duk.name = "Duk"; duk.MarkDynamic(); v = duk.vertices;
            Form = new KiteForm(KiteForm.LasAdresser(v, duk.uv, out adress));
            Bygge.Objekt(duk, Rot);
            stall = new Mesh { name = "Stallinor" }; stall.MarkDynamic(); var g = Bygge.Objekt(stall, foralder); var r = g.GetComponent<MeshRenderer>();
            r.sharedMaterial = Bygge.Material("Spar"); r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        /// <summary>bomV, bomH = bommens ändar i världen (åkarens vänster och höger), framlina = där framlinorna börjar.</summary>
        public void Rita(Vector3 bomV, Vector3 bomH, Vector3 framlina, float golv)
        {
            Form.Rakna();
            for (int i = 0; i < v.Length; i++) v[i] = Form.P[adress[i]];
            duk.vertices = v; duk.RecalculateNormals(); duk.RecalculateBounds();

            lp.Clear(); lf.Clear(); li.Clear();
            Vector3 mitt = Rot.TransformPoint((Form.Faste(6, 12) + Form.Faste(6, 10)) * 0.5f), hit = (framlina - mitt).normalized, sida = Rot.right;
            var fram = new Color(0.93f, 0.93f, 0.93f, 0.85f); var tunn = new Color(0.25f, 0.28f, 0.32f, 0.55f);
            for (int t = -1; t <= 1; t += 2)
            {
                Vector3 kF = mitt + hit * 2.5f + sida * (0.85f * t), kB = mitt + hit * 2.1f + sida * (1.35f * t); kF.y = Mathf.Max(kF.y, golv); kB.y = Mathf.Max(kB.y, golv);
                float vik = 0f;
                for (int k = 0; k <= 6; k++)
                {
                    int i = 6 + t * k; if (k > 0) vik += Form.Vik[i];
                    float slak = Mathf.Clamp01((1f - Form.Tryck[i]) * 0.5f + vik / 120f);
                    if (k < 6) Lina(Form.Faste(i, 12), kF, slak, tunn, golv);
                    Lina(Form.Faste(i, 10), k < 5 ? kF : kB, slak, tunn, golv);
                    if (k >= 3) Lina(Form.Faste(i, 8), kB, slak, tunn, golv);
                }
                Rak(kF, framlina, fram); Rak(kB, t > 0 ? bomV : bomH, t > 0 ? AkarModell.BomRod : AkarModell.BomBla);
            }
            stall.Clear(); stall.SetVertices(lp); stall.SetColors(lf); stall.SetIndices(li, MeshTopology.Lines, 0); stall.bounds = new Bounds(Vector3.zero, Vector3.one * 4000f);
        }

        void Punkt(Vector3 p, Color c) { li.Add(lp.Count); lp.Add(p); lf.Add(c); }
        void Rak(Vector3 a, Vector3 b, Color c) { Punkt(a, c); Punkt(b, c); }
        void Lina(Vector3 lokal, Vector3 b, float slak, Color c, float golv)
        {
            Vector3 a = Rot.TransformPoint(lokal), f = a; float hang = slak * 0.45f;
            int n = slak > 0.05f ? 6 : 1;
            for (int i = 1; i <= n; i++)
            {
                float x = i / (float)n; Vector3 p = Vector3.Lerp(a, b, x); p.y = Mathf.Max(golv, p.y - hang * 4f * x * (1f - x)); Punkt(f, c); Punkt(p, c); f = p;
            }
        }
    }
}
