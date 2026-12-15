using UnityEngine;

namespace FoilForce
{
    /// <summary>
    /// Åkaren följer vågorna med benen: trycker ner brädan i vågdalen och drar upp den lite över toppen. Reaktionen är olika
    /// snabb från våg till våg. Hinner hen inte slår brädan i toppen, knuffas uppåt och det stänker.
    /// Bara det man ser: farten, kursen och höjden i KiteFoilFysik påverkas inte.
    /// </summary>
    public class Vagfoljning
    {
        /// <summary>Hur mycket av vågen brädan följer, i dalen och över toppen (1 = exakt).</summary>
        public static float Dal = 1.1f, Topp = 0.7f;
        /// <summary>Hur hårt vattnet knuffar när brädan slår i (1 = normalt).</summary>
        public static float Knuff = 1f;
        /// <summary>Hur långt ner brädan sjunker när åkaren slarvar (m). Högre = fler smällar.</summary>
        public static float Lagt = 0.28f;
        const float Benstyrka = 9f, MaxAcc = 16f, MaxUtslag = 0.6f;

        /// <summary>Eget tal per åkare, så att de inte rör sig i takt.</summary>
        public float Fro;
        /// <summary>Brädans höjd jämfört med åkarens lugna höjd (m) och nosens vinkel (grader, + = upp).</summary>
        public float Pump { get; private set; }
        public float Nos { get; private set; }
        /// <summary>Brädans lägsta punkt över vågen (m). Under 0 = i vattnet.</summary>
        public float Klar { get; private set; } = 1f;
        /// <summary>Räknas upp vid varje smäll, så att spelet kan visa stänket.</summary>
        public int AntalSlag { get; private set; }
        public float SlagStyrka { get; private set; }
        float y, v, nosV, friTid, forraKlar = 1f, forraVag; bool ny = true;

        public void Nollstall() { ny = true; Pump = Nos = v = nosV = friTid = 0f; Klar = forraKlar = 1f; }

        /// <param name="vagyta">höjden som åkarens kropp följer</param>
        public void Steg(float dt, Vector3 pos, Vector3 fart, float kurs, float krang, float hojd, float vagyta, bool ramlat, float t)
        {
            float kr = krang * Mathf.Deg2Rad, c = Mathf.Cos(kr), s = Mathf.Sin(kr);
            Vector3 fram = KiteFoilFysik.Rikt(kurs), hog = new Vector3(fram.z, 0f, -fram.x), mitt = pos + hog * (s * hojd);
            float flyger = ramlat ? 0f : Mathf.Clamp01((hojd - 0.2f) / 0.3f);
            if (ny) { ny = false; y = vagyta; forraVag = Hav.Hojd(mitt, t); }

            // Åkaren ser vågen komma, men olika väl: ibland i god tid, ibland för sent
            float syn = 0.11f + 0.17f * Mathf.Sin(t * 1.13f + Fro * 2.4f) * Mathf.Sin(t * 0.47f + Fro * 5.1f + 1f);
            // Ibland ligger hen för lågt en stund, mer i sjögång: det är då topparna tar i brädan
            float lag = Mathf.Clamp01(Hav.Amplitud / 0.3f) * Lagt * Mathf.Clamp01(2.2f * Mathf.Sin(t * 0.61f + Fro * 3.7f) * Mathf.Sin(t * 0.83f + Fro * 1.9f + 2f) - 0.5f);
            float w = Hav.Hojd(mitt + fart * syn, t + syn), mal = Mathf.Lerp(vagyta, w * (w < 0f ? Dal : Topp) - lag, flyger);
            v += Mathf.Clamp((mal - y) * Benstyrka * Benstyrka - 1.8f * Benstyrka * v, -MaxAcc, MaxAcc) * dt;

            // Brädans kant i lä hänger lägst när den kränger. Nosen, mitten och aktern kan ta i.
            float b = y + (hojd + 0.01f) * c - 0.22f * Mathf.Abs(s), lagst = 9f, vag = 0f, var = 0f;
            for (int i = -1; i <= 1; i++)
            {
                float z = i * 0.6f, h = Hav.Hojd(mitt + fram * z, t), k = b + z * Mathf.Sin(Nos * Mathf.Deg2Rad) - h;
                if (k < lagst) { lagst = k; vag = h; var = z; }
            }
            float vagV = (Hav.Hojd(mitt, t) - forraVag) / dt; forraVag = Hav.Hojd(mitt, t);
            Klar = lagst;
            if (flyger > 0.5f && lagst < 0f)
            {
                float mot = Mathf.Max(0f, vagV - v), fm = new Vector2(fart.x, fart.z).magnitude;
                if (forraKlar >= 0f && friTid > 0.5f)
                {
                    // Själva smällen: upp med brädan, och nosen upp om det var den som tog i
                    SlagStyrka = Mathf.Clamp01(0.05f + mot * 0.35f + fm * 0.015f); AntalSlag++;
                    v += (0.35f + 0.55f * SlagStyrka) * Knuff; nosV += (var >= 0f ? 1f : -0.5f) * (35f + 60f * SlagStyrka) * Knuff; friTid = 0f;
                }
                v += (-lagst * 160f + mot * 6f) * dt;                 // vattnet bär så länge brädan ligger i
            }
            else friTid += dt;
            forraKlar = lagst;

            y += v * dt;
            float p = y - vagyta; if (Mathf.Abs(p) > MaxUtslag) { p = Mathf.Clamp(p, -MaxUtslag, MaxUtslag); y = vagyta + p; v *= 0.8f; }
            Pump = p;

            // Nosen pekar dit brädan är på väg
            float malNos = flyger * Mathf.Clamp(Mathf.Atan2(v * 1.2f, Mathf.Max(4f, new Vector2(fart.x, fart.z).magnitude)) * Mathf.Rad2Deg, -9f, 9f);
            nosV += ((malNos - Nos) * 190f - 20f * nosV) * dt; Nos = Mathf.Clamp(Nos + nosV * dt, -14f, 14f);
        }

        // ---------------------------------------------------------------- åkarens ben

        /// <summary>Hur mycket kroppen följer med brädan. Benen tar resten: de kan böjas mer än de kan sträckas.</summary>
        public static float Kropp(float pump)
        {
            float rum = pump < 0f ? 0.08f : 0.32f;
            return pump - Mathf.Sign(pump) * rum * (1f - Mathf.Exp(-Mathf.Abs(pump) / rum));
        }
    }
}
