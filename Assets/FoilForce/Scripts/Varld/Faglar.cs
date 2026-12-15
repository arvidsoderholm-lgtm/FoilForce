using System.Collections.Generic;
using UnityEngine;

namespace FoilForce
{
    public enum FagelArt { Svan, Gas, Havsorn }

    /// <summary>
    /// Svanar och gäss som ligger på vattnet och lyfter när någon kommer för nära, och en havsörn som kretsar över ön.
    /// Beteendet och modellerna kommer från Speedo Mopeedo. Här räknas flockarna i spelets fasta steg och sparas i inspelningen
    /// som alla andra, så att fåglarna är med i reprisen.
    /// </summary>
    public class Faglar
    {
        class Fagel { public FagelArt art; public Vector3 pos, fart, plats; public float kurs, bank, fas, flax = 1f; public bool flyger; public FagelModell modell; public Lage forra, nu; }
        class Flock { public readonly List<Fagel> f = new List<Fagel>(); public Vector3 mal; public int lage; public float timer, plask; }   // 0 ligger, 1 lyfter, 2 flyger, 3 landar

        readonly List<Flock> flockar = new List<Flock>(); readonly List<Fagel> alla = new List<Fagel>(); System.Random slump = new System.Random(7);
        readonly Fagel orn;
        public int Antal => alla.Count;
        /// <summary>Litet plask när en fågel trampar upp från vattnet eller landar (plats, styrka).</summary>
        public System.Action<Vector3, float> Plask;

        static readonly Vector3[] Start = { new Vector3(-75f, 0f, 235f), new Vector3(95f, 0f, 325f), new Vector3(-125f, 0f, 75f), new Vector3(70f, 0f, 190f), new Vector3(120f, 0f, 455f), new Vector3(-55f, 0f, 415f) };
        static readonly int[] Storlek = { 2, 7, 5, 2, 5, 6 };

        float R(float a, float b) => a + (b - a) * (float)slump.NextDouble();

        public Faglar(Transform foralder)
        {
            var rot = new GameObject("Fåglar").transform; rot.SetParent(foralder, false);
            for (int i = 0; i < Start.Length; i++)
            {
                var fl = new Flock(); flockar.Add(fl);
                for (int k = 0; k < Storlek[i]; k++) { var f = Ny(Storlek[i] == 2 ? FagelArt.Svan : FagelArt.Gas, rot); fl.f.Add(f); }
            }
            orn = Ny(FagelArt.Havsorn, rot);
        }

        Fagel Ny(FagelArt a, Transform rot) { var f = new Fagel { art = a, modell = new FagelModell(a, rot) }; alla.Add(f); return f; }

        public void Nollstall()
        {
            slump = new System.Random(7);
            for (int i = 0; i < flockar.Count; i++) Lagg(flockar[i], Start[i]);
            orn.flyger = true; orn.pos = new Vector3(-345f, 48f, 190f); orn.fart = Vector3.right * 9f;
            foreach (var f in alla) f.forra = f.nu = Las(f);
        }

        void Lagg(Flock fl, Vector3 p)
        {
            fl.lage = 0; fl.mal = p;
            for (int i = 0; i < fl.f.Count; i++)
            {
                var f = fl.f[i]; float v = i * 2.4f; f.plats = new Vector3(Mathf.Cos(v), 0f, Mathf.Sin(v)) * (0.9f + 0.75f * i * 0.8f);
                f.pos = p + f.plats; f.kurs = R(0f, 360f); f.fart = Vector3.zero; f.bank = 0f; f.flyger = false; f.fas = R(0f, 6f);
            }
        }

        static Lage Las(Fagel f) => new Lage { pos = f.pos, fartV = f.fart, kurs = f.kurs, krang = f.bank, hojd = f.flax, styr = f.fas, stall = f.flyger };
        public Lage Nu(int i, float k) => Lage.Blanda(alla[i].forra, alla[i].nu, k);
        public Lage Nu(int i) => alla[i].nu;
        public void Visa(int i, Lage l) => alla[i].modell.Visa(l);

        // ---------------------------------------------------------------- ett fast steg

        public void Steg(float dt, float tid, List<Vector3> skramsel)
        {
            foreach (var fl in flockar) Steg(fl, dt, tid, skramsel);
            // Örnen kretsar på uppvinden över ön
            float a = tid * 0.085f; Vector3 m = new Vector3(-345f + Mathf.Cos(a) * 75f, 46f + 7f * Mathf.Sin(tid * 0.11f), 250f + Mathf.Sin(a) * 75f);
            Flyg(orn, (m - orn.pos) * 0.5f + orn.fart.normalized * 6f, dt, 1.2f); orn.flax = Mathf.MoveTowards(orn.flax, Mathf.Sin(tid * 0.35f) > 0.75f ? 0.8f : 0f, dt); orn.bank = Mathf.Lerp(orn.bank, 18f, dt);
            orn.fas += dt * 1.6f * 6.283f * Mathf.Lerp(0.6f, 1f, orn.flax);
            foreach (var f in alla) { f.forra = f.nu; f.nu = Las(f); }
        }

        void Steg(Flock fl, float dt, float tid, List<Vector3> skramsel)
        {
            Vector3 c = Vector3.zero; foreach (var f in fl.f) c += f.pos; c /= fl.f.Count;
            if (fl.lage == 0)
            {
                for (int i = 0; i < fl.f.Count; i++)
                {
                    // Glider sakta omkring kring sin plats
                    var f = fl.f[i]; float v = tid * 0.11f + i * 1.9f; Vector3 vill = fl.mal + f.plats + new Vector3(Mathf.Cos(v), 0f, Mathf.Sin(v * 0.8f)) * 1.3f - f.pos; vill.y = 0f;
                    f.fart = Vector3.Lerp(f.fart, Vector3.ClampMagnitude(vill * 0.4f, 0.4f), dt); f.fart.y = 0f; f.pos += f.fart * dt; f.pos.y = Hav.Hojd(f.pos, tid);
                    if (f.fart.sqrMagnitude > 0.003f) f.kurs = Mathf.LerpAngle(f.kurs, Mathf.Atan2(f.fart.x, f.fart.z) * Mathf.Rad2Deg, dt * 0.9f);
                }
                foreach (var s in skramsel) { Vector3 d = c - s; d.y = 0f; if (d.sqrMagnitude < 26f * 26f) { Skram(fl, c, d); break; } }
                return;
            }
            fl.timer -= dt; bool lyfter = fl.lage == 1, landar = fl.lage == 3; float marsch = fl.f[0].art == FagelArt.Svan ? 14f : 15f;
            Vector3 dir = fl.mal - c; Vector3 platt = new Vector3(dir.x, 0f, dir.z); float kvar = platt.magnitude; platt = kvar > 0.1f ? platt / kvar : Vector3.forward; Vector3 hog = new Vector3(platt.z, 0f, -platt.x);
            fl.plask -= dt;
            for (int i = 0; i < fl.f.Count; i++)
            {
                var f = fl.f[i]; float vy = Hav.Hojd(f.pos, tid);
                if (lyfter && fl.timer > 3f - i * 0.12f) continue;                                // de lyfter en i taget
                // V-formation: ledaren först, sedan varannan åt varje håll
                int rad = (i + 1) / 2; float sida = i == 0 ? 0f : i % 2 == 1 ? -1f : 1f; Vector3 slot = fl.f[0].pos + hog * (sida * rad * 1.9f) - platt * (rad * 1.7f);
                f.flyger = true; Vector3 vill = platt * marsch;
                if (lyfter) vill.y = fl.timer > 1.7f ? 0.35f : 3.4f;                              // springer på ytan först, stiger sedan
                else if (landar) { float ner = Mathf.Max(0f, f.pos.y - vy); vill = (fl.mal + f.plats - f.pos); vill.y = 0f; vill = vill.normalized * Mathf.Clamp(vill.magnitude * 0.55f, 1.5f, marsch) + Vector3.down * Mathf.Clamp(ner * 0.75f, 0.5f, 3.4f); }
                else vill.y = Mathf.Clamp((fl.mal.y - f.pos.y) * 0.5f, -2f, 3f);
                if (i > 0 && fl.lage == 2) vill += (slot - f.pos) * 0.7f;
                Flyg(f, vill, dt, landar ? 1.8f : 2.2f); f.flax = Mathf.MoveTowards(f.flax, landar && f.pos.y - vy > 1.2f ? 0.1f : f.fart.y > 0.4f || Mathf.Sin(tid * 0.9f + i * 1.7f) > -0.45f ? 1f : 0.15f, dt * 2f);
                f.fas += dt * (f.art == FagelArt.Svan ? 2.3f : 3.2f) * 6.283f * Mathf.Lerp(0.6f, 1f, f.flax);
                if (f.pos.y < vy + 0.12f)
                {
                    f.pos.y = vy + 0.12f;
                    if (fl.plask <= 0f && Plask != null) { Plask(f.pos, 0.12f); fl.plask = 0.22f; }
                    if (landar && (fl.mal + f.plats - f.pos).sqrMagnitude < 30f) { f.flyger = false; f.fart *= 1f - 2.5f * dt; f.bank = 0f; f.pos.y = vy; }
                }
            }
            if (lyfter && fl.timer <= 0f) { fl.lage = 2; }
            else if (fl.lage == 2 && kvar < 30f)
            {
                // Runt en gång till om någon är i närheten, annars ner på en ny plats
                Vector3 ny = NyPlats(skramsel); if (fl.timer < 0f && kvar < 30f) { fl.lage = 3; fl.mal = ny; fl.timer = 60f; } else fl.mal = ny + Vector3.up * R(14f, 24f);
            }
            else if (landar && (fl.f.TrueForAll(f => !f.flyger) || fl.timer < 0f)) { fl.lage = 0; foreach (var f in fl.f) f.flyger = false; }
        }

        void Skram(Flock fl, Vector3 c, Vector3 bort)
        {
            bort = (Quaternion.Euler(0f, R(-40f, 40f), 0f) * (bort.sqrMagnitude > 0.1f ? bort.normalized : Vector3.forward));
            fl.lage = 1; fl.timer = 3.6f; fl.plask = 0f; fl.mal = c + bort * R(170f, 260f) + Vector3.up * R(14f, 24f);
            foreach (var f in fl.f) { f.fart = bort * 2f; f.flax = 1f; }
        }

        Vector3 NyPlats(List<Vector3> skramsel)
        {
            Vector3 bast = Start[0]; float basta = -1f;
            for (int i = 0; i < 12; i++)
            {
                var p = new Vector3(R(-190f, 190f), 0f, R(30f, 560f)); float nar = 999f;
                foreach (var s in skramsel) nar = Mathf.Min(nar, Vector3.Distance(s, p)); foreach (var b in Bana.Bojar) nar = Mathf.Min(nar, Vector3.Distance(b, p) * 2.5f);
                if (nar > basta) { basta = nar; bast = p; }
            }
            return bast;
        }

        static void Flyg(Fagel f, Vector3 vill, float dt, float trog)
        {
            f.fart = Vector3.Lerp(f.fart, vill, 1f - Mathf.Exp(-trog * dt)); f.pos += f.fart * dt;
            if (f.fart.x * f.fart.x + f.fart.z * f.fart.z < 0.2f) return;
            float k = Mathf.Atan2(f.fart.x, f.fart.z) * Mathf.Rad2Deg, d = Mathf.DeltaAngle(f.kurs, k); f.kurs += d * Mathf.Min(1f, dt * 4f); f.bank = Mathf.Lerp(f.bank, Mathf.Clamp(d * 1.6f, -38f, 38f), dt * 3f);
        }
    }

    /// <summary>Fågelmodellen: en pose med vingar och en som ligger på vattnet. Vingarna flaxar som i mopedspelet.</summary>
    public class FagelModell
    {
        readonly Transform rot; readonly GameObject flyger, ligger; readonly FagelArt art; readonly float sank;
        readonly Transform[] v = new Transform[4]; readonly Quaternion[] bas = new Quaternion[4];

        public FagelModell(FagelArt a, Transform foralder)
        {
            art = a; rot = new GameObject(a.ToString()).transform; rot.SetParent(foralder, false);
            flyger = Ladda(a == FagelArt.Svan ? "Svan" : a == FagelArt.Gas ? "Gas" : "Havsorn"); ligger = a == FagelArt.Havsorn ? null : Ladda(a == FagelArt.Svan ? "SvanSimmande" : "GasStaende");
            if (flyger == null) flyger = Enkel(true); if (ligger == null && a != FagelArt.Havsorn) ligger = Enkel(false);
            sank = a == FagelArt.Gas ? 0.2f : 0f;                                                // gåsen står i modellen: benen under ytan
            string[] namn = { "Vinge V", "Vinge H", "Handvinge V", "Handvinge H" };
            foreach (var t in flyger.GetComponentsInChildren<Transform>(true))
                for (int i = 0; i < 4; i++) if (v[i] == null && t.name.StartsWith(namn[i])) { v[i] = t; bas[i] = t.localRotation; }
        }
        /// <summary>Hittades vingarna i modellen? (för kontrollen i editorn)</summary>
        public int Vingar { get { int n = 0; foreach (var t in v) if (t != null) n++; return n; } }

        GameObject Ladda(string namn)
        {
            var p = Resources.Load<GameObject>("Faglar/" + namn); if (p == null) return null;
            var g = Object.Instantiate(p, rot); g.name = namn; g.transform.localPosition = Vector3.zero; return g;
        }

        /// <summary>Reserv om modellen saknas.</summary>
        GameObject Enkel(bool vingar)
        {
            var b = new Bygge(); Color c = art == FagelArt.Svan ? Color.white : Bygge.Farg(0x7A6B58); b.Lada(new Vector3(0f, 0.12f, 0f), new Vector3(0.25f, 0.22f, 0.6f), c); b.Lada(new Vector3(0f, 0.4f, 0.35f), new Vector3(0.08f, 0.5f, 0.08f), c);
            var g = b.Objekt(vingar ? "Flyger" : "Ligger", rot); if (!vingar) return g;
            for (int s = -1; s <= 1; s += 2) { var w = new Bygge(); w.Lada(new Vector3(s * 0.5f, 0f, 0f), new Vector3(1f, 0.04f, 0.3f), c); var o = w.Objekt(s < 0 ? "Vinge V" : "Vinge H", g.transform); o.transform.localPosition = new Vector3(s * 0.1f, 0.2f, 0f); }
            return g;
        }

        public void Visa(Lage l)
        {
            bool f = l.stall || ligger == null; if (flyger.activeSelf != f) flyger.SetActive(f); if (ligger != null && ligger.activeSelf == f) ligger.SetActive(!f);
            float lut = f ? Mathf.Clamp(-l.fartV.y * 3.5f, -25f, 25f) : 0f;
            rot.position = l.pos + Vector3.down * (f ? 0f : sank); rot.rotation = Quaternion.Euler(lut, l.kurs, -l.krang);
            if (!f) return;
            float amp = art == FagelArt.Gas ? 42f : art == FagelArt.Svan ? 36f : 34f, a = Mathf.Sin(l.styr) * amp * l.hojd, upp = Mathf.Lerp(6f, 0f, l.hojd), hand = Mathf.Sin(l.styr - 0.8f) * amp * 0.6f * l.hojd;
            if (v[0] != null) v[0].localRotation = bas[0] * Quaternion.Euler(0f, 0f, -(a + upp)); if (v[1] != null) v[1].localRotation = bas[1] * Quaternion.Euler(0f, 0f, a + upp);
            if (v[2] != null) v[2].localRotation = bas[2] * Quaternion.Euler(0f, 0f, -hand); if (v[3] != null) v[3].localRotation = bas[3] * Quaternion.Euler(0f, 0f, hand);
        }
    }
}
