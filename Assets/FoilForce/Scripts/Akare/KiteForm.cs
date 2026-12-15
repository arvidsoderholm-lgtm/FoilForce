using System.Collections.Generic;
using UnityEngine;

namespace FoilForce
{
    /// <summary>
    /// Kitens form: 13 sektioner (0 = höger tipp, 6 = mitten, 12 = vänster tipp, sett från åkaren) med var sitt lufttryck, och sex leder per sida som kan vika sig.
    /// Grundformen kommer från Blender (Kite_Race11). Varje sprygels läge räknas från mitten och utåt, så en vikt led tar med sig allt utanför.
    /// Ren matematik utan scen. Axlar: x = åkarens vänster, y = bort från linorna, z = framkanten.
    /// </summary>
    public class KiteForm
    {
        public const int Sektioner = 13, Stationer = 131, Punkter = 15, Mitt = 65;

        // --- läget som ritas
        /// <summary>Tryck per sektion, 0 = tomt tyg, 1 = fullt.</summary>
        public readonly float[] Tryck = new float[Sektioner];
        /// <summary>Vikning i grader per sektion: hur mycket sektionen är vikt inåt mot linorna jämfört med grannen närmare mitten. Mitten används inte.</summary>
        public readonly float[] Vik = new float[Sektioner];
        /// <summary>0 = ligger på rygg på marken med framkanten i lä, 1 = står upp och flyger.</summary>
        public float Resning = 1f;
        /// <summary>Nollpunktens höjd över marken. Tyget går aldrig under marken.</summary>
        public float Hojd = 100f;
        public float Tid, Vind = 1f;

        public readonly Vector3[] P = new Vector3[Stationer * Punkter];

        // --- grundformen, uttryckt i steg från sprygel till sprygel
        readonly Vector3[] lok = new Vector3[Stationer * Punkter];       // (andel av kordan bakåt, höjd, mittlinjens höjd)
        readonly float[] korda = new float[Stationer];
        readonly Quaternion[] q0 = new Quaternion[Stationer], steg = new Quaternion[Stationer];
        readonly Vector3[] p0 = new Vector3[Stationer], flytt = new Vector3[Stationer];
        readonly Quaternion[] q = new Quaternion[Stationer]; readonly Vector3[] p = new Vector3[Stationer];
        readonly float pivot;

        static Quaternion Inv(Quaternion a) => new Quaternion(-a.x, -a.y, -a.z, a.w);

        public KiteForm(Vector3[] vila)
        {
            for (int i = 0; i < Sektioner; i++) Tryck[i] = 1f;
            for (int i = 0; i < Stationer; i++)
            {
                Vector3 le = vila[i * Punkter], te = vila[i * Punkter + 8], f = le - te; korda[i] = f.magnitude; f = f.normalized;
                Vector3 a = vila[Mathf.Max(0, i - 1) * Punkter + 8], b = vila[Mathf.Min(Stationer - 1, i + 1) * Punkter + 8], h = b - a;
                q0[i] = Quaternion.LookRotation(f, Vector3.Cross(f, h)); p0[i] = te;
                Vector3 r = q0[i] * Vector3.right, u = q0[i] * Vector3.up;
                for (int j = 0; j < Punkter; j++) { Vector3 d = vila[i * Punkter + j] - te; lok[i * Punkter + j] = new Vector3(Vector3.Dot(d, f), Vector3.Dot(d, u), Vector3.Dot(d, r)); }
            }
            for (int i = Mitt; i < Stationer - 1; i++) Steg(i, i + 1);
            for (int i = Mitt; i > 0; i--) Steg(i, i - 1);
            pivot = vila[Mitt * Punkter + 8].z;
        }

        void Steg(int a, int b) { var inv = Inv(q0[a]); steg[b] = inv * q0[b]; flytt[b] = inv * (p0[b] - p0[a]); }

        /// <summary>Läser grundformen ur Blendermodellen. Adressen (sprygel, punkt) ligger i UV.</summary>
        public static Vector3[] LasAdresser(Vector3[] v, Vector2[] uv, out int[] adress)
        {
            var r = new Vector3[Stationer * Punkter]; adress = new int[v.Length];
            for (int i = 0; i < v.Length; i++) { int s = Mathf.Clamp((int)(uv[i].x * 256f), 0, Stationer - 1), j = Mathf.Clamp((int)(uv[i].y * 256f), 0, Punkter - 1); adress[i] = s * Punkter + j; r[adress[i]] = v[i]; }
            return r;
        }

        static float Mjuk(float a, float b, float x) { x = Mathf.Clamp01((x - a) / (b - a)); return x * x * (3f - 2f * x); }

        /// <summary>Trycket vid en sprygel: jämn övergång mellan sektionerna.</summary>
        public float TryckVid(int s)
        {
            float x = Mathf.Clamp((s - 5) / 10f, 0f, Sektioner - 1f); int a = Mathf.Min((int)x, Sektioner - 2);
            return Mathf.Lerp(Tryck[a], Tryck[a + 1], x - a);
        }

        /// <summary>Hur långt sprygeln har rest sig. Mitten går först, tipparna sist.</summary>
        float Rest(int s) { float ut = Mathf.Abs(s - Mitt) / (float)Mitt; return Mjuk(0f, 1f, Mathf.Clamp01(Resning * 1.75f - 0.75f * ut)); }

        public void Rakna()
        {
            float tipp = Rest(0);                                                              // så länge tipparna ligger kvar på marken hålls bågen platt
            q[Mitt] = Quaternion.identity * q0[Mitt]; p[Mitt] = p0[Mitt];
            for (int sida = -1; sida <= 1; sida += 2)
                for (int n = 1; n <= Mitt; n++)
                {
                    int s = Mitt + sida * n, f = s - sida; float t = TryckVid(s);
                    // Bågen: på marken ligger tyget nästan platt. I luften drar linorna den rund även när den är halvtom
                    Quaternion d = Quaternion.Lerp(Quaternion.identity, steg[s], Mathf.Lerp(0.06f, 1f, tipp));
                    // Leden ligger på gränsen mellan två sektioner och är utspridd på två celler
                    int fran = n - 5, led = fran >= -2 ? (fran + 2) / 10 + 1 : 0; float v = 0f;
                    if (led >= 1 && led <= 6) { int k = fran - (led - 1) * 10; if (k >= -2 && k <= 2) v = Vik[6 + sida * led] * (k == 0 ? 0.3f : k == -1 || k == 1 ? 0.225f : 0.125f) * tipp; }
                    if (v != 0f) d = d * Quaternion.AngleAxis(-sida * v, new Vector3(0.26f * sida, 0f, 1f));
                    p[s] = p[f] + q[f] * (flytt[s] * Mathf.Lerp(0.955f, 1f, t)); q[s] = q[f] * d;
                }

            for (int s = 0; s < Stationer; s++)
            {
                float t = TryckVid(s), c = korda[s], tj = Mathf.Lerp(0.07f, 1f, Mjuk(0.02f, 0.8f, t)), los = (1f - Mjuk(0.15f, 0.85f, t)), arg = s * 0.83f;
                float a = (1f - Rest(s)) * Mathf.PI * 0.5f, ca = Mathf.Sin(a), sa = Mathf.Cos(a);
                for (int j = 0; j < Punkter; j++)
                {
                    Vector3 l = lok[s * Punkter + j]; float x = 1f - l.x / c;                       // 0 = framkant, 1 = bakkant
                    float m = Mittlinje(x) * c, h = m * Mathf.Lerp(0.5f, 1f, t) + (l.y - m) * tj;
                    // Löst tyg: veck som ligger stilla och vågor som vandrar bakåt med vinden. En full kite fladdrar bara allra längst bak
                    h += c * (los * (0.016f * Mathf.Sin(arg * 1.9f + x * 4f) + Vind * 0.055f * (0.25f + x) * Mathf.Sin(7f * x - 13f * Tid + arg * 0.35f)) + Vind * 0.004f * x * x * x * Mathf.Sin(9f * x - 24f * Tid + arg));
                    float z = l.x - c * los * 0.05f * (1f - x) * (1f + Mathf.Sin(arg * 1.3f));         // nosen sjunker in när luften saknas
                    Vector3 w = p[s] + q[s] * new Vector3(l.z, h, z);
                    // På marken: vrid runt bakkanten. Liggande pekar framkanten bort från åkaren, rest pekar den uppåt
                    float H = -w.y, zz = w.z - pivot; float H2 = H * ca + zz * sa, z2 = zz * ca - H * sa;
                    if (H2 + Hojd < 0.015f) H2 = 0.015f - Hojd + 0.02f * Mathf.Abs(h) / c;
                    P[s * Punkter + j] = new Vector3(w.x, -H2, pivot + z2);
                }
            }
        }

        static float Mittlinje(float x) => 0.145f * x * (1f - x) * (1.25f - 0.5f * x) ;

        /// <summary>Punkt på undersidan mitt i en sektion, för bromslinorna. del: 0 = framkant, 1 = bakkant.</summary>
        public Vector3 Faste(int sektion, int punkt) => P[(5 + sektion * 10) * Punkter + punkt];
    }

    /// <summary>
    /// Luften i kiten, i fasta steg. Intagen sitter i de sju mittsektionerna med backventil. Luften rinner vidare till grannen, så tipparna fylls sist.
    /// Lågt tryck gör lederna mjuka. Då viker sig tippen, och en vikt led stryper luften till det som är utanför.
    /// </summary>
    public class KiteLuft
    {
        public readonly float[] Tryck = new float[KiteForm.Sektioner], Vik = new float[KiteForm.Sektioner];
        readonly float[] stot = new float[KiteForm.Sektioner], ny = new float[KiteForm.Sektioner];
        static readonly float[] Intag = { 1f, 0.85f, 0.55f, 0.25f, 0f, 0f, 0f };
        /// <summary>Hur stor del av full vikning varje led får när sektionen är tom.</summary>
        static readonly float[] Ledvikt = { 0f, 0.04f, 0.10f, 0.22f, 0.40f, 0.55f, 0.60f };

        public float Medel { get { float s = 0f; foreach (var t in Tryck) s += t; return s / Tryck.Length; } }
        /// <summary>Hur stor del av ytan som bär, 0..1. Vikta och tomma sektioner räknas bort.</summary>
        public float Barande(int sida)
        {
            float s = 0f, v = 0f, n = 0f;
            for (int k = sida == 0 ? -6 : 1; k <= 6; k++)
            {
                int i = 6 + (sida == 0 ? k : sida * k); v = 0f; int t = k < 0 ? -1 : 1;
                for (int m = 1; m <= Mathf.Abs(k); m++) v += Vik[6 + (sida == 0 ? t : sida) * m];
                s += Mathf.Clamp01(Mathf.Cos(Mathf.Min(v, 90f) * Mathf.Deg2Rad)) * Mathf.Clamp01((Tryck[i] - 0.15f) / 0.6f); n++;
            }
            return s / n;
        }

        public void Satt(float t) { for (int i = 0; i < Tryck.Length; i++) { Tryck[i] = t; Vik[i] = stot[i] = 0f; } }

        /// <summary>Viker in en tipp på en gång (by, tappad spänning). styrka 0..1, sida 1 = åkarens vänster, -1 = höger.</summary>
        public void Stot(int sida, float styrka)
        {
            for (int k = 3; k <= 6; k++) { int i = 6 + sida * k; stot[i] = Mathf.Max(stot[i], styrka); Tryck[i] *= 1f - 0.75f * styrka * (k - 2) / 4f; }
        }

        /// <summary>vindMs = vinden mot intagen, oppen 0..1 = hur väl intagen pekar mot vinden, spann 0..1 = hur spända linorna är.</summary>
        public void Steg(float dt, float vindMs, float oppen, float spann)
        {
            float q = Mathf.Clamp(vindMs * vindMs / 52f, 0f, 3f), max = Mathf.Clamp01(0.25f + q * 1.1f);     // svag vind ger aldrig en hård kite
            for (int i = 0; i < Tryck.Length; i++)
            {
                int k = Mathf.Abs(i - 6); float d = 0f;
                d += Intag[k] * oppen * Mathf.Sqrt(q) * 1.5f * Mathf.Max(0f, max - Tryck[i]);
                for (int g = -1; g <= 1; g += 2)
                {
                    int j = i + g; if (j < 0 || j >= Tryck.Length) continue;
                    int yttre = Mathf.Abs(j - 6) > k ? j : i;                                               // leden mellan dem hör till den yttre
                    d += 3.2f * (Tryck[j] - Tryck[i]) * Mathf.Clamp(1f - Vik[yttre] / 110f, 0.12f, 1f);
                }
                d -= 0.006f * Tryck[i]; ny[i] = Mathf.Clamp01(Tryck[i] + d * dt);
            }
            for (int i = 0; i < Tryck.Length; i++)
            {
                Tryck[i] = ny[i]; int k = Mathf.Abs(i - 6); if (k == 0) continue;
                stot[i] = Mathf.Max(0f, stot[i] - dt * (0.15f + 0.9f * spann * Tryck[i]));
                float mjuk = 1f - Mathf.Clamp01((Tryck[i] - 0.25f) / 0.5f); mjuk = mjuk * mjuk * (3f - 2f * mjuk);
                float mal = Ledvikt[k] * (95f * mjuk * (1.15f - 0.4f * spann) + 120f * stot[i]);
                Vik[i] = Mathf.MoveTowards(Vik[i], mal, dt * (mal > Vik[i] ? 190f : 60f + 110f * Tryck[i]));
            }
        }
    }
}
