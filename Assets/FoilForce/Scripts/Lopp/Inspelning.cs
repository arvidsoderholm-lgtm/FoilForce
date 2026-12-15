using System.Collections.Generic;
using UnityEngine;

namespace FoilForce
{
    /// <summary>De senaste 90 sekunderna av alla åkare och båtar. Kölvattnet ritas också härifrån.</summary>
    public class Inspelning
    {
        public const int Hz = 25; public const float Sekunder = 90f;
        const int Kap = (int)(Hz * Sekunder) + 2;
        readonly Lage[][] data; readonly float[] tid = new float[Kap];
        int nyast = -1, antal;
        public struct Markor { public string namn; public float tid; }
        public readonly List<Markor> Markorer = new List<Markor>();

        public Inspelning(int aktorer) { data = new Lage[aktorer][]; for (int i = 0; i < aktorer; i++) data[i] = new Lage[Kap]; }

        public void Rensa() { nyast = -1; antal = 0; Markorer.Clear(); }
        public float TMax => antal > 0 ? tid[nyast % Kap] : 0f;
        public float TMin => antal > 0 ? tid[(nyast - antal + 1) % Kap] : 0f;
        public float Langd => TMax - TMin;

        public void Spela(float t, System.Func<int, Lage> las)
        {
            nyast++; if (antal < Kap) antal++;
            int s = nyast % Kap; tid[s] = t;
            for (int i = 0; i < data.Length; i++) data[i][s] = las(i);
            while (Markorer.Count > 0 && Markorer[0].tid < TMin) Markorer.RemoveAt(0);
        }

        public void Markera(string namn, float t) { Markorer.Add(new Markor { namn = namn, tid = t }); }

        public Lage Vid(int aktor, float t)
        {
            if (antal == 0) return default;
            float steg = Mathf.Clamp((TMax - t) * Hz, 0f, antal - 1);
            int hel = Mathf.FloorToInt(steg); float k = steg - hel;
            int a = nyast - hel, b = Mathf.Max(nyast - antal + 1, a - 1);
            return Lage.Blanda(data[aktor][a % Kap], data[aktor][b % Kap], k);
        }

        /// <summary>Spåret efter åkaren, nyast först. Bara där hen har haft fart.</summary>
        public void Spar(int aktor, float t, Vector3 nu, List<Vector3> ut, int n)
        {
            ut.Clear(); ut.Add(nu);
            Vector3 forra = nu;
            for (int i = 1; i < n; i++)
            {
                float u = t - i * 0.12f;
                if (u < TMin) break;
                var l = Vid(aktor, u);
                if ((l.pos - forra).sqrMagnitude > 16f || l.fartV.sqrMagnitude < 2f) break;
                ut.Add(l.pos); forra = l.pos;
            }
        }
    }
}
