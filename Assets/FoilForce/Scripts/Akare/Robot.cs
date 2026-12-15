using UnityEngine;

namespace FoilForce
{
    /// <summary>
    /// Motståndarna. De kör exakt samma fysik som spelaren och styr med samma tre reglage.
    /// De kryssar och länsar i sicksack mot nästa märke och slår när de kan nå det på andra bogen.
    /// </summary>
    public class Robot
    {
        public float Skicklighet = 1f;     // 0,8–1: hur långt ner de vågar ta kiten
        public float StartX;               // var på linjen de siktar
        public float Marginal;             // hur sent de kommer till linjen (s)
        public bool Babord;                // rundar 2B i stället för 2S
        public float Bredd = 120f;         // hur långt ut åt sidorna de kör innan de slår

        const float Kryss = 47f, Lans = 134f;
        int sida = 1, punkt, forraMoment = -1;
        float senastSlag = -99f, fast, nara, stilla;
        bool pa, omtag;

        public void Nollstall() { sida = 1; punkt = 0; forraMoment = -1; senastSlag = -99f; pa = omtag = false; fast = nara = stilla = 0f; }

        public void Styr(Deltagare d, float tid, float dt)
        {
            var f = d.Fys;
            float vill;
            // Har en motståndare fastnat får den en knuff i gång
            if (f.FallTid > 0f) { stilla = 0f; f.Styr = f.KiteSida = f.Bom = 0f; return; }
            stilla = f.FartMs < 2.5f ? stilla + dt : Mathf.Max(0f, stilla - dt * 0.5f);
            if (stilla > 6f) { stilla = 0f; f.Placera(f.Pos, 90f * sida, 6f, Vind.Vid(f.Pos, tid)); }
            if (d.IMal) vill = 100f;                                  // seglar iväg efter mål
            else if (d.Moment == 0) vill = Forstart(f, tid);
            else
            {
                if (d.Moment != forraMoment) { forraMoment = d.Moment; punkt = 0; nara = 0f; omtag = false; }
                var m = Bana.Moment[d.Moment];
                var vag = Babord && m.vag2 != null ? m.vag2 : m.vag;
                Vector3 p = vag[punkt];
                if (Vector3.Distance(f.Pos, p) < 7f || (punkt + 1 < vag.Length && Forbi(f.Pos, p, vag[punkt + 1])))
                    punkt = (punkt + 1) % vag.Length;
                // Missade rundningen? Segla undan en bit och kom tillbaka i stället för att trassla vid bojen
                if (Vector3.Distance(f.Pos, m.mal) < 60f) nara += dt;
                if (nara > 22f) { omtag = true; nara = 0f; }
                if (omtag && Vector3.Distance(f.Pos, m.omtag) < 15f) { omtag = false; punkt = 0; nara = 0f; }
                vill = Mot(f, omtag ? m.omtag : vag[punkt], tid);
            }

            // För låg fart för att hålla höjd: fall av tills foilen bär
            if (f.FartMs < 5f) fast = 1.5f; else fast -= dt;
            if (fast > 0f && !d.IMal)
            {
                float b = Mathf.DeltaAngle(0f, vill);
                if (Mathf.Abs(b) < 75f) vill = 75f * Mathf.Sign(b);
                else if (Mathf.Abs(b) > 115f) vill = 115f * Mathf.Sign(b);
            }

            float fel = Mathf.DeltaAngle(f.Kurs, vill);
            f.Styr = Mathf.Clamp(fel / 18f - f.GirFart * 0.25f, -1f, 1f);
            // Kiten åt det håll man ska. Den leder genom slagen.
            float s = Mathf.Sign(Vector3.Dot(KiteFoilFysik.Rikt(vill), f.FonsterHoger));
            float hojd = f.FartMs < 5f ? 45f : Mathf.Lerp(44f, 60f, Skicklighet);
            f.KiteSida = Mathf.Clamp((s * hojd - f.Klocka) / 10f, -1f, 1f);
            // Lite bom för att komma upp på foilen, släpp om den stallar
            f.Bom = f.Stall ? -1f : f.FartMs < 4f ? 0.3f : 0f;
            // Slag och gipp: släpp på bommen och för över kiten först, sväng sedan
            if (s * f.Klocka < 5f) { f.Bom = -0.7f; if (f.FartMs > 5f && s * f.Klocka < -25f) f.Styr *= 0.25f; }
        }

        static bool Forbi(Vector3 pos, Vector3 p, Vector3 nasta)
        {
            Vector3 n = nasta - p, v = pos - p;
            return v.magnitude < 22f && Vector3.Dot(n, v) > 0f;
        }

        float Forstart(KiteFoilFysik f, float tid)
        {
            // Fram och tillbaka under linjen, sedan fart mot den så att man korsar när skottet går
            Vector3 p = new Vector3(StartX, 0f, 3f);
            float dz = p.z - f.Pos.z;
            float kvar = -tid + Marginal;
            if (tid > 0f && dz < -2f) omtag = true;
            if (omtag) { if (f.Pos.z < -35f) omtag = false; else return f.Pos.x > 0f ? 215f : 145f; }
            if (dz < -2f) return 180f + (f.Pos.x > 0f ? 45f : -45f);       // för tidig: ner igen
            if (!pa && kvar < dz / 7.2f + 2f) { pa = true; sida = f.Pos.x < StartX ? 1 : -1; }
            if (pa)
            {
                if (tid < 0f && dz / Mathf.Max(3f, f.Fart.z) < kvar - 1.5f) return 75f * sida;   // för snabb: fall av
                return Mot(f, p, tid);
            }
            if (f.Pos.x > StartX + 35f) sida = -1; else if (f.Pos.x < StartX - 35f) sida = 1;
            float v = f.Pos.z > -55f ? 108f : f.Pos.z < -85f ? 65f : 88f;
            return v * sida;
        }

        /// <summary>Kursen mot p: rakt dit om det går, annars i sicksack.</summary>
        float Mot(KiteFoilFysik f, Vector3 p, float tid)
        {
            Vector3 d = p - f.Pos;
            Vector3 w = Vind.Vid(f.Pos, tid);
            float fran = Mathf.Atan2(-w.x, -w.z) * Mathf.Rad2Deg;               // därifrån vinden kommer
            float b = Mathf.DeltaAngle(fran, Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg);
            float ab = Mathf.Abs(b);
            float grans = ab < 90f ? Kryss : Lans;
            if (ab > Kryss && ab < Lans) { sida = b >= 0f ? 1 : -1; return fran + b; }

            float avst = d.magnitude;
            bool far = tid - senastSlag > (avst > 60f ? 6f : 2.5f);
            // På andra bogen kan man nå punkten, eller så har man kört för långt ut
            float andra = -sida * b;
            bool naPa = ab < 90f ? andra > Kryss - 3f : andra > 0f && andra < Lans + 3f && avst < 90f;
            bool ute = avst > 100f && f.Pos.x * sida > Bredd;
            if (far && (naPa || ute)) { sida = -sida; senastSlag = tid; }
            return fran + grans * sida;
        }
    }
}
