using UnityEngine;

namespace FoilForce
{
    /// <summary>
    /// Fysiken för en kitefoilare.
    ///
    /// KITEN är en vinge på ett snöre. Lyftkraft och motstånd räknas fram ur den vind kiten själv känner och dess
    /// anfallsvinkel. Bommen ändrar anfallsvinkeln:
    ///   släppt    liten vinkel: mindre drag, kiten flyger fram mot fönsterkanten (accelererar framåt)
    ///   trim      bästa drivkraft
    ///   indragen  stor vinkel: mer drag en stund, sedan stallar vingen och faller bakåt (backstall)
    /// Draget i linorna är det enda som driver åkaren.
    ///
    /// FOILEN bär vikten när farten räcker, håller emot i sidled (därför går det att kryssa) och bromsar med farten i kvadrat.
    /// Farten är alltså inget som sätts, den är resultatet av kitens läge, vinkeln mot vinden och hur länge man hållit kursen.
    ///
    /// Ren matematik utan scen: spelaren, motståndarna och testerna kör samma kod.
    /// </summary>
    public class KiteFoilFysik
    {
        // ---- inmatning
        public float Styr;        // -1 vänster … 1 höger (foilen)
        public float KiteSida;    // -1 … 1, flyttar kiten åt vänster/höger sett mot kiten
        public float Bom;         // -1 släppt … 1 indragen

        // ---- kiten
        public const float Linor = 16f;
        const float KiteMassa = 6f, MaxDrag = 1900f, Rho = 1.2f;
        const float ClLut = 4f, AlfaStall = 16.5f * Mathf.Deg2Rad;
        const float KlockaMax = 76f, KlockaFart = 105f;

        /// <summary>0 = hård verklighet, 1 = kiten kan aldrig bromsa i ett slag.</summary>
        public static float Forlatande = 0.7f;

        /// <summary>Kitens verksamma yta. Man väljer större kite i svag vind och mindre i hård, precis som på riktigt.</summary>
        public static float Yta => 10f * Mathf.Clamp(14f / Mathf.Max(4f, Vind.Knop), 0.75f, 1.8f);

        // ---- åkaren och foilen
        const float Massa = 92f, G = 9.81f;
        const float Harness = 1.5f;   // selens höjd över vattnet när man flyger

        // ---- tillstånd
        public Vector3 Pos, Fart;
        public float Kurs, GirFart, Hojd, Krang;
        public Vector3 KiteRikt = Vector3.up, KiteFart, KiteNos = Vector3.forward;
        public float BomNu, StyrNu;
        /// <summary>Dit kiten är på väg i vindfönstret: 0 = rakt upp (klockan 12), + = åt höger sett mot kiten, grader.</summary>
        public float Klocka;
        public bool Stall, KiteIVattnet;
        /// <summary>0–1. Byggs upp när man håller kursen: foilen kommer i balans och bromsar mindre.</summary>
        public float Flyt;
        public float Drag { get; private set; }
        public float Alfa { get; private set; }
        public Vector3 SkenbarVind { get; private set; }
        public float Framdrift { get; private set; }
        float ivattnet;

        public float FartMs => new Vector2(Fart.x, Fart.z).magnitude;
        public float FartKnop => FartMs * Vind.MsTillKnop;
        public static Vector3 Rikt(float grader) { float r = grader * Mathf.Deg2Rad; return new Vector3(Mathf.Sin(r), 0f, Mathf.Cos(r)); }
        /// <summary>Höger i vindfönstret, sett mot kiten.</summary>
        public Vector3 FonsterHoger
        {
            get { var w = new Vector3(SkenbarVind.x, 0f, SkenbarVind.z); if (w.sqrMagnitude < 0.01f) w = -Vector3.forward; return Vector3.Cross(Vector3.up, w.normalized); }
        }

        public void Placera(Vector3 pos, float kurs, float fart, Vector3 vind)
        {
            Pos = pos; Kurs = kurs; Fart = Rikt(kurs) * fart; GirFart = 0f; Hojd = fart > 5f ? 0.6f : 0f; Krang = 0f; Flyt = 0f;
            SkenbarVind = vind - Fart;
            NyKite();
        }

        /// <summary>Kiten upp i luften på rätt sida för kursen.</summary>
        void NyKite()
        {
            Vector3 h = FonsterHoger, w = new Vector3(SkenbarVind.x, 0f, SkenbarVind.z).normalized;
            float sida = Vector3.Dot(Rikt(Kurs), h) >= 0f ? 1f : -1f;
            Klocka = 30f * sida;
            KiteRikt = (Vector3.up * 0.85f + h * (0.45f * sida) + w * 0.3f).normalized;
            KiteNos = Vector3.Cross(KiteRikt, Vector3.Cross(h * sida, KiteRikt)).normalized;
            KiteFart = Fart; BomNu = 0f; Stall = false; KiteIVattnet = false; ivattnet = 0f;
        }

        public void Steg(float dt, Vector3 vind)
        {
            int n = Mathf.Max(1, Mathf.CeilToInt(dt / 0.0025f));
            float h = dt / n;
            for (int i = 0; i < n; i++) Delsteg(h, vind);
        }

        void Delsteg(float dt, Vector3 vind)
        {
            SkenbarVind = vind - Fart;
            BomNu = Mathf.MoveTowards(BomNu, Mathf.Clamp(Bom, -1f, 1f), dt * 4f);
            StyrNu = Mathf.Lerp(StyrNu, Mathf.Clamp(KiteSida, -1f, 1f), 1f - Mathf.Exp(-12f * dt));
            Vector3 drag = Kiten(dt, vind);
            // Drar kiten bakåt (mitt i ett slag) ger åkaren efter i armar och höft i stället för att bromsas tvärt
            float bak = Vector3.Dot(drag, Rikt(Kurs));
            if (bak < 0f) drag -= Rikt(Kurs) * (bak * Forlatande);
            Foilen(dt, drag);
        }

        // ---------------------------------------------------------------- kiten

        Vector3 Kiten(float dt, Vector3 vind)
        {
            if (KiteIVattnet)
            {
                // Vattenstart: kiten ligger i vattnet en stund och lyfter sedan igen
                ivattnet += dt; Drag = 0f; Framdrift = 0f;
                KiteFart = Fart;
                if (ivattnet > 2.5f) NyKite();
                return Vector3.zero;
            }

            Vector3 r = KiteRikt;
            Vector3 w = new Vector3(SkenbarVind.x, 0f, SkenbarVind.z).normalized, hoger = FonsterHoger;

            // Styrningen: tummen flyttar målpunkten på fönsterkanten, kiten vrider nosen dit
            Klocka = Mathf.Clamp(Klocka + KiteSida * KlockaFart * dt, -KlockaMax, KlockaMax);
            float k = Klocka * Mathf.Deg2Rad;
            Vector3 mal = Vector3.up * Mathf.Cos(k) + hoger * Mathf.Sin(k) - w * 0.15f;
            Vector3 nosMal = (mal - r * Vector3.Dot(mal, r));
            Vector3 nos = (KiteNos - r * Vector3.Dot(KiteNos, r)).normalized;
            Vector3 va = vind * 1.06f - KiteFart;
            float v = va.magnitude;
            if (nosMal.sqrMagnitude > 1e-6f)
            {
                nosMal = nosMal.normalized;
                float fel = Mathf.Atan2(Vector3.Dot(Vector3.Cross(nos, nosMal), r), Vector3.Dot(nos, nosMal));
                float max = Mathf.Min(3.2f, 0.16f * v);             // en långsam kite svänger trögt
                float gir = Mathf.Clamp(fel * 7f, -max, max) * dt;
                nos = (nos * Mathf.Cos(gir) + Vector3.Cross(r, nos) * Mathf.Sin(gir)).normalized;
            }
            KiteNos = nos;
            Vector3 sida = Vector3.Cross(r, nos);

            // Anfallsvinkeln: hur luften möter vingen plus vad bommen lägger till
            float fi = Mathf.Atan2(Vector3.Dot(va, r), -Vector3.Dot(va, nos));
            float trim = (BomNu < 0f ? Mathf.Lerp(5f, -0.5f, -BomNu) : Mathf.Lerp(5f, 15f, BomNu)) * Mathf.Deg2Rad;
            float a = fi + trim;
            // Utan drag i baklinorna vrider vingen själv ner nosen och kan inte stalla: då skjuter den fram ur fönstret.
            // Därför kommer man ur en backstall genom att släppa bommen.
            if (BomNu < 0.35f) { a = Mathf.Min(a, 14.5f * Mathf.Deg2Rad); Stall = false; }
            // Flyger kiten förbi fönsterkanten håller frontlinorna den uppe så att den inte slår ihop
            bool framfor = a < 0.03f;
            if (framfor) a = 0.03f;
            Alfa = a * Mathf.Rad2Deg;
            if (!Stall && a > AlfaStall + 0.05f) Stall = true;
            else if (Stall && a < AlfaStall - 0.07f) Stall = false;

            float cl, cd;
            if (a < AlfaStall) cl = Mathf.Max(-0.2f, ClLut * a);
            else cl = Mathf.Lerp(ClLut * AlfaStall, 0.75f, Mathf.Clamp01((a - AlfaStall) / 0.2f));
            if (a > 0.9f) cl = Mathf.Lerp(0.75f, 0.3f, Mathf.Clamp01((a - 0.9f) / 0.8f));
            cd = 0.025f + 0.09f * cl * cl;
            if (a > AlfaStall) cd += Mathf.Lerp(0f, 0.85f, Mathf.Clamp01((a - AlfaStall) / 0.7f));
            if (Stall && BomNu > 0.1f) { cl *= 0.8f; cd += 0.22f; }      // strömningen har släppt tills man släpper ut bommen

            if (framfor) cd += 0.12f;
            Vector3 F = Vector3.zero;
            if (v > 0.1f)
            {
                float q = 0.5f * Rho * v * v * Yta;
                // Mer än så här orkar ingen hålla: bommen glider ut och vingen tar mindre vind
                float kraft = q * Mathf.Abs(cl);
                if (kraft > MaxDrag) cl *= MaxDrag / kraft;
                Vector3 vn = va / v;
                Vector3 lyft = Vector3.Cross(vn, sida);
                if (lyft.sqrMagnitude > 1e-6f) lyft = lyft.normalized;
                if (Vector3.Dot(lyft, r) < 0f && Vector3.Dot(lyft, nos) < 0f) lyft = -lyft;
                F = lyft * (q * cl) + vn * (q * cd) + sida * (q * 0.9f * Vector3.Dot(vn, sida));
            }
            F += Vector3.down * (KiteMassa * 0.6f * G);

            float ut = Vector3.Dot(F, r);
            Vector3 rel = KiteFart - Fart;
            Vector3 acc = (F - r * ut) / KiteMassa;
            rel += acc * dt;
            rel -= r * Vector3.Dot(rel, r);
            Vector3 nyR = (r + rel * (dt / Linor)).normalized;
            rel -= nyR * Vector3.Dot(rel, nyR);
            KiteRikt = nyR;
            KiteFart = Fart + rel;
            Drag = Mathf.Max(0f, ut + KiteMassa * rel.sqrMagnitude / Linor);

            if (KiteRikt.y * Linor + Harness < 0.8f) { KiteIVattnet = true; ivattnet = 0f; }
            return nyR * Drag;
        }

        // ---------------------------------------------------------------- brädan och foilen

        void Foilen(float dt, Vector3 drag)
        {
            Vector3 fram = Rikt(Kurs), hog = new Vector3(fram.z, 0f, -fram.x);
            float vf = Vector3.Dot(Fart, fram), vs = Vector3.Dot(Fart, hog), v = Mathf.Abs(vf);

            // Vikten: kiten lyfter en del, foilen (eller brädan) bär resten
            float bar = Mathf.Max(0f, Massa * G - drag.y);

            // Upp på foilen när farten räcker, ner i vattnet när den inte gör det
            float malH = Mathf.Clamp01((v - 3.4f) / 2f) * 0.75f;
            Hojd = Mathf.MoveTowards(Hojd, malH, dt * (malH > Hojd ? 0.55f : 0.9f));
            float iVatten = Mathf.Clamp01(1f - Hojd / 0.3f);

            // Framåt
            Vector3 luft = SkenbarVind * (0.5f * Rho * 0.3f * SkenbarVind.magnitude);
            float q = 500f * Mathf.Max(v * v, 16f);
            float fs;   // sidokraften som foilen håller emot med
            {
                float tak = 700f + 26f * v * v;
                fs = -tak * (float)System.Math.Tanh(vs / (0.15f + 0.05f * v));
            }
            float flytM = 1.12f - 0.34f * Flyt;
            float dFoil = 500f * vf * v * 0.0024f * flytM;
            float dInd = 0.32f * (fs * fs + bar * bar) / q * Mathf.Sign(vf);
            float dSkrov = iVatten * (12f * Mathf.Clamp(vf, -1f, 1f) + 3f * vf * v) * (bar / (Massa * G));
            // Skarpa svängar kostar fart
            float dSvang = Mathf.Abs(GirFart) * v * 9f * Mathf.Sign(vf);
            Framdrift = Vector3.Dot(drag, fram);
            float ff = Framdrift + Vector3.Dot(luft, fram) - dFoil - dInd - dSkrov - dSvang;
            float fSida = Vector3.Dot(drag, hog) + Vector3.Dot(luft, hog) + fs;

            Fart += (fram * ff + hog * fSida) * (dt / Massa);
            Fart.y = 0f;
            Pos += Fart * dt; Pos.y = 0f;

            // Svängen: snabb i låg fart, vidare ju fortare det går
            float maxGir = Mathf.Min(0.35f + 0.22f * v, Mathf.Min(1.5f, 8.5f / Mathf.Max(v, 1f)));
            GirFart = Mathf.Lerp(GirFart, Mathf.Clamp(Styr, -1f, 1f) * maxGir, 1f - Mathf.Exp(-5f * dt));
            Kurs = Mathf.Repeat(Kurs + GirFart * Mathf.Rad2Deg * dt, 360f);

            // Farten byggs upp när man håller kursen
            float lugn = 1f - Mathf.Clamp01((Mathf.Abs(GirFart) - 0.04f) / 0.25f);
            if (Hojd > 0.3f && lugn > 0.5f) Flyt += (1f - Flyt) * dt / 12f * lugn;
            else Flyt = Mathf.Max(0f, Flyt - dt * (0.15f + 0.45f * (1f - lugn)));

            // Kroppen lutar ut mot draget och in i svängen
            float ute = -Mathf.Atan2(Vector3.Dot(drag, hog), Mathf.Max(350f, bar)) * Mathf.Rad2Deg * 0.75f;
            float malK = Mathf.Clamp(ute + GirFart * 14f, -48f, 48f);
            Krang = Mathf.Lerp(Krang, malK, 1f - Mathf.Exp(-5f * dt));
        }

        /// <summary>Får en smäll (boj eller båt).</summary>
        public void Broms(float faktor) { Fart *= faktor; Flyt = 0f; }

        public Lage Las() => new Lage
        {
            pos = Pos, fartV = Fart, kurs = Kurs, krang = Krang, hojd = Hojd,
            kite = KiteIVattnet ? Pos + Vector3.ProjectOnPlane(KiteRikt, Vector3.up).normalized * Linor + Vector3.up * 0.3f
                                : Pos + Vector3.up * (Hojd + 0.8f) + KiteRikt * Linor,
            kiteNos = KiteNos, bom = BomNu, styr = StyrNu, stall = Stall, drag = Drag,
        };
    }
}
