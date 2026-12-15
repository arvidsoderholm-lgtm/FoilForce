using System.Collections.Generic;
using UnityEngine;

namespace FoilForce
{
    /// <summary>En linje som ska korsas åt ett visst håll.</summary>
    public struct Linje
    {
        public Vector3 a, b, hall;
        public Linje(Vector3 a, Vector3 b, Vector3 hall) { this.a = a; this.b = b; this.hall = hall; }
        public Vector3 Mitt => (a + b) * 0.5f;

        /// <summary>1 = korsad åt rätt håll mellan p och q, -1 = åt fel håll, 0 = inte korsad.</summary>
        public int Korsad(Vector3 p, Vector3 q)
        {
            float rx = q.x - p.x, rz = q.z - p.z, sx = b.x - a.x, sz = b.z - a.z;
            float n = rx * sz - rz * sx;
            if (Mathf.Abs(n) < 1e-7f) return 0;
            float t = ((a.x - p.x) * sz - (a.z - p.z) * sx) / n, u = ((a.x - p.x) * rz - (a.z - p.z) * rx) / n;
            if (t <= 0f || t > 1f || u < 0f || u > 1f) return 0;
            return rx * hall.x + rz * hall.z > 0f ? 1 : -1;
        }
    }

    /// <summary>En del av banan: en eller flera linjer (räcker att korsa en) och vad som står i bild.</summary>
    public class Moment
    {
        public string text;
        public Linje[] linjer;
        public Vector3 mal;                 // dit pilen pekar
        public bool aterga;                 // passerar man gaten bakvägen får man göra om den
        public Vector3 omtag;                // hit seglar motståndarna för ett nytt försök
        public Vector3[] vag, vag2;         // motståndarnas väg (vag2 = andra bojen i gaten)
    }

    /// <summary>
    /// Banan efter skissen. Vinden kommer uppifrån (norr, +z).
    ///
    ///                    (1, 3)              rundas moturs
    ///
    ///                 (2S)   (2B)            gaten: ner emellan, runt någon av dem
    ///             (5)------------[startbåt]  startlinjen
    ///                                 |      mållinjen
    ///                               (mål)
    ///
    /// Start → 1 → gaten, runt 2S eller 2B → 3 (samma märke som 1) → gaten (4) → runt 5 → mål.
    /// </summary>
    public static class Bana
    {
        public static readonly Vector3 M1 = new Vector3(0f, 0f, 520f);
        public static readonly Vector3 S2 = new Vector3(-30f, 0f, 100f), B2 = new Vector3(30f, 0f, 100f);
        public static readonly Vector3 M5 = new Vector3(-80f, 0f, 0f), Startbat = new Vector3(80f, 0f, 0f);
        public static readonly Vector3 Malboj = new Vector3(84f, 0f, -90f);
        public const float BojRadie = 1.3f, BatRadie = 5f;

        /// <summary>Alla bojar: plats och skala. Används av modellerna, krockarna och kameran.</summary>
        public static readonly Vector3[] Bojar = { M1, S2, B2, M5, Malboj };
        public static float BojSkala(int i) => i == 0 ? 1.25f : 1f;

        public static readonly Linje Start = new Linje(M5, Startbat, Vector3.forward);
        public static readonly Linje Mal = new Linje(Startbat, Malboj, Vector3.right);
        public static readonly List<Moment> Moment = Bygg();

        static Vector3 V(float x, float z) => new Vector3(x, 0f, z);

        static List<Moment> Bygg()
        {
            var runda1 = new Linje(M1, M1 + V(0f, 250f), Vector3.left);
            var gate = new Linje(S2, B2, Vector3.back);
            var ut = new[] { new Linje(S2, S2 + V(-300f, 0f), Vector3.forward), new Linje(B2, B2 + V(300f, 0f), Vector3.forward) };
            var vag1 = new[] { M1 + V(15f, 9f), M1 + V(-2f, 14f), M1 + V(-18f, 4f) };
            var vagGate = new[] { V(-8f, 112f), V(-12f, 90f) };
            return new List<Moment>
            {
                new Moment { text = "ÖVER STARTLINJEN", linjer = new[] { Start }, mal = V(0f, 0f), omtag = V(0f, -60f), vag = new[] { V(0f, 8f) } },
                new Moment { text = "KRYSSA UPP – RUNDA MÄRKE 1", linjer = new[] { runda1 }, mal = M1, omtag = M1 + V(60f, -50f), vag = vag1 },
                new Moment { text = "NER GENOM GATEN", linjer = new[] { gate }, mal = V(0f, 100f), omtag = V(0f, 160f), vag = vagGate, vag2 = new[] { V(8f, 112f), V(12f, 90f) } },
                new Moment { text = "RUNDA 2S ELLER 2B", linjer = ut, mal = V(0f, 100f), omtag = V(0f, 60f), aterga = true,
                             vag = new[] { S2 + V(-2f, -11f), S2 + V(-14f, 4f) }, vag2 = new[] { B2 + V(2f, -11f), B2 + V(14f, 4f) } },
                new Moment { text = "KRYSSA UPP – RUNDA MÄRKE 3", linjer = new[] { runda1 }, mal = M1, omtag = M1 + V(60f, -50f), vag = vag1 },
                new Moment { text = "NER GENOM GATEN (4)", linjer = new[] { gate }, mal = V(0f, 100f), omtag = V(0f, 160f), vag = new[] { V(-12f, 112f), V(-20f, 85f) } },
                new Moment { text = "RUNDA 5", linjer = new[] { new Linje(M5, M5 + V(-250f, 0f), Vector3.back) }, mal = M5, omtag = M5 + V(-30f, 60f), vag = new[] { M5 + V(-10f, 6f), M5 + V(-9f, -6f) } },
                new Moment { text = "RUNDA 5", linjer = new[] { new Linje(M5, M5 + V(0f, -250f), Vector3.right) }, mal = M5, omtag = M5 + V(-40f, -25f), vag = new[] { M5 + V(-2f, -14f), M5 + V(12f, -18f) } },
                new Moment { text = "IN I MÅL", linjer = new[] { Mal }, mal = V(82f, -45f), omtag = V(20f, -40f), vag = new[] { V(95f, -42f) } },
            };
        }
    }
}
