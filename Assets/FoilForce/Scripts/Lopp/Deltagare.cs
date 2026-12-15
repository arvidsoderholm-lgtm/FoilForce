using UnityEngine;

namespace FoilForce
{
    /// <summary>En åkare i racet: fysiken, var på banan den är och tiderna.</summary>
    public class Deltagare
    {
        public string Namn;
        public int Nr;
        public readonly KiteFoilFysik Fys = new KiteFoilFysik();
        public Robot Robot;                   // null för spelaren
        public int Moment;                    // index i Bana.Moment, Antal = i mål
        public float MalTid = -1f, StartTid, StartFart, ToppFart;
        public Lage Forra, Nu;
        public string Meddelande; public float MeddelandeTid = -99f;

        public bool IMal => MalTid >= 0f;
        public bool Startat => Moment > 0;

        public void Placera(Vector3 p, float kurs, float fart)
        {
            Fys.Placera(p, kurs, fart, Vind.Vid(p, 0f));
            Moment = 0; MalTid = -1f; StartTid = StartFart = ToppFart = 0f; MeddelandeTid = -99f;
            if (Robot != null) Robot.Nollstall();
            Forra = Nu = Fys.Las();
        }

        void Sag(string s, float tid) { Meddelande = s; MeddelandeTid = tid; }

        /// <summary>Ett fysiksteg. tid = racets klocka, startskottet går vid 0.</summary>
        public void Steg(float dt, float tid)
        {
            Vector3 fore = Fys.Pos;
            if (Robot != null) Robot.Styr(this, tid, dt);
            int fall = Fys.AntalFall;
            Fys.Steg(dt, Vind.Vid(Fys.Pos, tid), tid);
            Krockar(tid); Grund();
            if (Fys.AntalFall != fall && Robot == null && tid - MeddelandeTid > 0.5f) Sag("PLASK! DU ÄR STRAX UPPE IGEN", tid);
            ToppFart = Mathf.Max(ToppFart, Fys.FartKnop);
            Folj(fore, Fys.Pos, tid);
            Forra = Nu; Nu = Fys.Las();
        }

        void Folj(Vector3 p, Vector3 q, float tid)
        {
            if (Moment >= Bana.Moment.Count) return;
            if (Moment == 0)
            {
                int k = Bana.Start.Korsad(p, q);
                if (k == 1 && tid < 0f) Sag("FÖR TIDIGT – VÄND TILLBAKA", tid);
                if (k == 1 && tid >= 0f)
                {
                    StartTid = tid; StartFart = Fys.FartKnop; Moment = 1;
                    Sag($"START +{tid:0.0} s   {StartFart:0} knop", tid);
                }
                return;
            }
            var m = Bana.Moment[Moment];
            if (m.aterga && Bana.Moment[Moment - 1].linjer[0].Korsad(p, q) == -1) { Moment--; return; }
            foreach (var l in m.linjer)
                if (l.Korsad(p, q) == 1)
                {
                    Moment++;
                    if (Moment == Bana.Moment.Count) { MalTid = tid; Sag("I MÅL!", tid); }
                    return;
                }
        }

        void Krockar(float tid)
        {
            for (int i = 0; i < Bana.Bojar.Length; i++) Boj(Bana.Bojar[i], Bana.BojRadie * Bana.BojSkala(i), tid);
            Boj(Bana.Startbat, Bana.BatRadie, tid);
        }

        void Boj(Vector3 c, float r, float tid)
        {
            Vector3 d = Fys.Pos - c; d.y = 0f; r += 0.4f;
            if (d.sqrMagnitude >= r * r) return;
            Vector3 n = d.sqrMagnitude > 1e-4f ? d.normalized : Vector3.right;
            Fys.Pos = c + n * r;
            if (Vector3.Dot(Fys.Fart, n) >= 0f) return;
            if (-Vector3.Dot(Fys.Fart, n) > 4.5f) Fys.Ramla();
            Fys.Broms(0.45f);
            Fys.Fart = Fys.Fart - n * Vector3.Dot(Fys.Fart, n);
            if (Robot == null) Sag(r > 3f ? "KROCK MED STARTBÅTEN" : "BOJEN!", tid);
        }

        /// <summary>Öarna: masten tar i botten, man ramlar och driver ut på djupare vatten.</summary>
        void Grund()
        {
            // Den som ligger i vattnet driver tills det är djupt nog att åka igen
            if (Botten.Hojd(Fys.Pos) < (Fys.FallTid > 0f ? Botten.Grund - 1f : Botten.Grund)) return;
            var p = Fys.Pos; Vector3 ut = new Vector3(Botten.Hojd(p.x - 2f, p.z) - Botten.Hojd(p.x + 2f, p.z), 0f, Botten.Hojd(p.x, p.z - 2f) - Botten.Hojd(p.x, p.z + 2f));
            ut = ut.sqrMagnitude > 1e-6f ? ut.normalized : -p.normalized;
            if (Fys.FallTid <= 0f) Fys.Ramla();
            Fys.Kurs = Mathf.Atan2(ut.x, ut.z) * Mathf.Rad2Deg; Fys.Pos = p + ut * 0.15f; float inat = Vector3.Dot(Fys.Fart, ut); if (inat < 0f) Fys.Fart = Fys.Fart - ut * inat;
        }

        /// <summary>Större = längre fram i racet.</summary>
        public float Ordning()
        {
            if (IMal) return 1e6f - MalTid;
            return Moment * 1000f - Mathf.Min(990f, Vector3.Distance(Fys.Pos, Bana.Moment[Moment].mal));
        }
    }
}
