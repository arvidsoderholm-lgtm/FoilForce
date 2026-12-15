using System.Collections.Generic;
using UnityEngine;

namespace FoilForce
{
    /// <summary>
    /// Räknar ut vart spelaren bör köra: vägen till nästa märke (med ett slag eller en gipp om det behövs), bästa kursen just nu,
    /// var kiten bör stå och en kort uppmaning. Hjälplinjerna och Hud ritar resultatet.
    /// Vinklarna är uppmätta i fysiken: snabbast mot vinden vid 47°, snabbast med vinden vid 131°.
    /// </summary>
    public class Vagvisning
    {
        public const float Kryss = 47f, KryssMin = 41f, KryssMax = 54f, Lans = 131f, LansMin = 123f, LansMax = 140f;
        const float Farled = 185f;
        public const float KiteBast = 66f, KiteSlack = 11f;

        public float FranVind { get; private set; }          // därifrån vinden kommer, grader
        public float Kurs { get; private set; }              // kursen man bör hålla
        public float KiteMal { get; private set; }           // kitens bästa läge i fönstret
        public bool Slag { get; private set; }               // dags att slå eller gippa
        public bool KursOk { get; private set; }
        public bool KiteOk { get; private set; }
        public bool Vanta { get; private set; }              // före start: för tidigt att gå mot linjen
        public string Rad { get; private set; } = "";
        public bool RadBra { get; private set; }
        /// <summary>Vägen framåt: spelaren, vändpunkten och rundningen.</summary>
        public readonly List<Vector3> Vag = new List<Vector3>();

        bool trog, fartForst;
        int moment = -1, punkt, sida = 1; Vector3[] val;

        public void Nollstall() { moment = -1; sida = 1; Slag = false; }

        public void Uppdatera(Deltagare d, float tid)
        {
            var f = d.Fys; Vag.Clear(); Slag = Vanta = false;
            if (d.IMal) { Rad = ""; KursOk = KiteOk = true; return; }
            Vector3 w = Vind.Vid(f.Pos, tid);
            FranVind = Mathf.Atan2(-w.x, -w.z) * Mathf.Rad2Deg;
            float twa = Mathf.DeltaAngle(FranVind, f.Kurs);
            if (Mathf.Abs(twa) > 12f && Mathf.Abs(twa) < 168f) sida = twa > 0f ? 1 : -1;      // vilken bog man ligger på

            Vector3 mal = Mal(d, tid);
            Vag.Add(f.Pos);
            Kurs = Rutt(f, mal);
            Vag.Add(mal);
            if (d.Moment > 0) for (int i = punkt + 1; i < val.Length; i++) Vag.Add(val[i]);

            // För lite fart för att kryssa eller länsa: få upp den i halvvind först
            trog = f.FartMs < (trog ? 6.5f : 4f);
            float kt = Mathf.DeltaAngle(FranVind, Kurs);
            if (trog && (Mathf.Abs(kt) < 72f || Mathf.Abs(kt) > 108f || Mathf.Sign(kt) != sida)) { Kurs = FranVind + sida * (Mathf.Abs(kt) < 90f ? 74f : 104f); fartForst = true; } else fartForst = false;

            Slag = Mathf.Sign(Mathf.DeltaAngle(FranVind, Kurs)) != sida;
            float fel = Mathf.DeltaAngle(f.Kurs, Kurs);
            KursOk = Mathf.Abs(fel) < 8f;
            // Kiten ska stå på den sida man är på väg åt
            KiteMal = KiteBast * Mathf.Sign(Vector3.Dot(KiteFoilFysik.Rikt(Kurs), f.FonsterHoger));
            float kfel = KiteMal - f.Klocka;
            KiteOk = Mathf.Abs(kfel) < KiteSlack;
            Uppmaning(d, tid, Mathf.Abs(twa), fel, kfel);
        }

        void Uppmaning(Deltagare d, float tid, float twa, float fel, float kfel)
        {
            var f = d.Fys; RadBra = false;
            string hall = fel > 0f ? "HÖGER" : "VÄNSTER", khall = kfel > 0f ? "HÖGER" : "VÄNSTER";
            if (f.KiteIVattnet || f.FallTid > 0f) Rad = "";
            else if (f.Stall) Rad = "SLÄPP BOMMEN";
            else if (Slag) Rad = (twa < 90f ? "SLÅ NU" : "GIPPA NU") + $": KITEN ÅT {khall}, SVÄNG {hall}";
            else if (!KiteOk) Rad = $"KITEN ÅT {khall}";
            else if (twa < 36f && fel * sida > 0f) Rad = $"FÖR NÄRA VINDEN – FALL AV ÅT {hall}";
            else if (fartForst) Rad = KursOk ? "FÅ UPP FARTEN FÖRST" : $"FÅ UPP FARTEN: SVÄNG {hall}";
            else if (!KursOk) Rad = $"SVÄNG {hall}";
            else if (Vanta) Rad = "BRA – VÄNTA IN STARTEN";
            else { Rad = f.Flyt > 0.7f ? "FULL SEND!" : "BRA – HÅLL KURSEN, FARTEN BYGGS UPP"; RadBra = true; }
        }

        /// <summary>Punkten man ska till: linjen före start, annars nästa hörn i rundningen.</summary>
        Vector3 Mal(Deltagare d, float tid)
        {
            Vector3 p = d.Fys.Pos;
            if (d.Moment == 0)
            {
                moment = 0; float x = Mathf.Clamp(p.x, -62f, 60f);
                if (p.z > 0.5f) return new Vector3(x, 0f, -25f);
                // Hur lång tid tar det till linjen? Håll igen om det är för tidigt.
                float behov = -p.z / 7.5f + 3f;
                Vanta = -tid > behov + 4f;
                return new Vector3(x, 0f, 6f);
            }
            var m = Bana.Moment[d.Moment];
            if (moment != d.Moment)
            {
                moment = d.Moment; punkt = 0; val = m.vag;
                if (m.vag2 != null && Vector3.Distance(p, m.vag2[0]) < Vector3.Distance(p, m.vag[0])) val = m.vag2;
            }
            if (punkt + 1 < val.Length)
            {
                Vector3 v = p - val[punkt], n = val[punkt + 1] - val[punkt];
                if (v.magnitude < 9f || (v.magnitude < 24f && Vector3.Dot(v, n) > 0f)) punkt++;
            }
            else if (punkt > 0 && Vector3.Distance(p, val[punkt]) > 45f) punkt = 0;       // missade rundningen: börja om den
            return val[punkt];
        }

        /// <summary>Kursen mot målet. Ligger det för nära vinden (eller rakt i lä) blir det två ben med en vändpunkt.</summary>
        float Rutt(KiteFoilFysik f, Vector3 mal)
        {
            Vector3 d = mal - f.Pos; d.y = 0f;
            float b = Mathf.DeltaAngle(FranVind, Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg), ab = Mathf.Abs(b);
            if (ab >= Kryss && ab <= Lans) return FranVind + b;
            float g = ab < Kryss ? Kryss : Lans;
            Vector3 u = KiteFoilFysik.Rikt(FranVind + g * sida), v = KiteFoilFysik.Rikt(FranVind - g * sida);
            float det = u.x * v.z - u.z * v.x;
            float a = (d.x * v.z - d.z * v.x) / det, c = (u.x * d.z - u.z * d.x) / det;      // d = a·u + c·v
            // Kort andra ben: sikta nästan rakt. Kort första ben: dags att vända.
            if (c < 12f) return FranVind + (g == Kryss ? Mathf.Max(ab, Kryss - 4f) : Mathf.Min(ab, Lans + 5f)) * sida;
            // Stanna i farvattnet: vänd innan man är vid öarna
            float x = f.Pos.x + u.x * a;
            if (Mathf.Abs(x) > Farled && x * u.x > 0f) a = Mathf.Max(0f, (Farled * Mathf.Sign(x) - f.Pos.x) / u.x);
            if (a < 6f + f.FartMs * 0.8f) return FranVind - g * sida;
            Vag.Add(f.Pos + u * a);
            return FranVind + g * sida;
        }
    }
}
