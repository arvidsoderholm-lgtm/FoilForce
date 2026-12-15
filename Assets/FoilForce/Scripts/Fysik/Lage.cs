using UnityEngine;

namespace FoilForce
{
    /// <summary>
    /// Allt som behövs för att rita en åkare (eller en båt) i ett ögonblick. Fysiken fyller i den, modellen ritar den
    /// och reprisen sparar den. Därför ser reprisen exakt ut som körningen.
    /// </summary>
    public struct Lage
    {
        public Vector3 pos;       // på vattenytan, under brädan
        public Vector3 fartV;     // m/s
        public float kurs;        // brädans nos, grader (0 = norr/+z, 90 = öster/+x)
        public float krang;       // grader, + = lutar åt höger
        public float hojd;        // brädans höjd över vattnet (m)
        public Vector3 kite;      // kitens plats
        public Vector3 kiteNos;   // åt vilket håll kitens framkant pekar
        public float bom;         // -1 = släppt, 0 = trim, 1 = helt indragen
        public float styr;        // bommens lutning: -1 vänster sida dragen … 1 höger
        public bool stall;        // kiten backstallar
        public float drag;        // dragkraft i linorna (N)
        public float fall;        // 0 = på brädan, 1 = ligger i vattnet
        public float pump;        // brädans höjd jämfört med åkarens lugna höjd (m), se Vagfoljning
        public float nos;         // brädans nos, grader, + = upp
        public float klar;        // brädans lägsta punkt över vågen (m)

        public static Lage Blanda(Lage a, Lage b, float k)
        {
            // Ett hopp (omstart, ny kite efter krasch) ska inte glida
            if ((a.pos - b.pos).sqrMagnitude > 25f) return k < 0.5f ? a : b;
            Lage l = b;
            l.pos = Vector3.Lerp(a.pos, b.pos, k);
            l.fartV = Vector3.Lerp(a.fartV, b.fartV, k);
            l.kurs = Mathf.LerpAngle(a.kurs, b.kurs, k);
            l.krang = Mathf.Lerp(a.krang, b.krang, k);
            l.hojd = Mathf.Lerp(a.hojd, b.hojd, k);
            l.kite = Vector3.Lerp(a.kite, b.kite, k);
            l.kiteNos = Vector3.Lerp(a.kiteNos, b.kiteNos, k);
            l.bom = Mathf.Lerp(a.bom, b.bom, k);
            l.styr = Mathf.Lerp(a.styr, b.styr, k);
            l.drag = Mathf.Lerp(a.drag, b.drag, k);
            l.fall = Mathf.Lerp(a.fall, b.fall, k);
            l.pump = Mathf.Lerp(a.pump, b.pump, k);
            l.nos = Mathf.Lerp(a.nos, b.nos, k);
            l.klar = Mathf.Lerp(a.klar, b.klar, k);
            return l;
        }
    }
}
