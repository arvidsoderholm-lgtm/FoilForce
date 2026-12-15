using UnityEngine;

namespace FoilForce
{
    /// <summary>
    /// Kameravinklarna. De räknas ur ett Lage, så de fungerar likadant när man kör och i reprisen.
    ///   BAKOM          nära och vid: blicken ligger mellan färdriktningen och kiten, och vinkeln vidgas tills båda syns
    ///   FÖRSTA PERSON  ur åkarens ögon
    ///   ÖVERSIKT       snett uppifrån bakifrån, som drönaren i Speedo Mopeedo
    /// </summary>
    public class Kameror
    {
        public static readonly string[] Namn = { "BAKOM", "FÖRSTA PERSON", "ÖVERSIKT", "SIDAN", "FRAMIFRÅN", "KITEN", "BOJEN", "FRI" };
        public const int AntalKor = 3, Fri = 7;

        /// <summary>Tiden i bilden, för vågorna.</summary>
        public float Tid;
        public Vector3 Pos; public Quaternion Rot = Quaternion.identity; public float Fov = 60f;
        public float FriYaw, FriPitch = 14f, FriAvst = 11f, Zoom = 1f;
        float az, azV, pitch, pitchV, fovV, yaw, yawV; bool init; int forra = -1;
        Vector3 bojPos;

        public void Klipp() { init = false; }

        static float Az(Vector3 v) => Mathf.Atan2(v.x, v.z) * Mathf.Rad2Deg;
        static float Elev(Vector3 v) => Mathf.Atan2(v.y, new Vector2(v.x, v.z).magnitude) * Mathf.Rad2Deg;

        /// <param name="aspekt">skärmens bredd/höjd</param>
        public void Uppdatera(Lage l, int vinkel, float aspekt, float dt)
        {
            if (vinkel != forra) { init = false; forra = vinkel; }
            dt = Mathf.Max(dt, 0.0001f);      // SmoothDamp blir ogiltig när tiden står still
            float fart = l.fartV.magnitude;
            float kurs = fart > 2f ? Az(l.fartV) : l.kurs;
            Vector3 k = l.kite - l.pos;
            float kAz = Mathf.DeltaAngle(kurs, Az(k));
            if (!init) { yaw = kurs; yawV = 0f; }
            yaw = Mathf.SmoothDampAngle(yaw, kurs, ref yawV, vinkel == 2 ? 0.8f : 0.3f, 1000f, dt);

            switch (vinkel)
            {
                case 0: Bakom(l, kurs, kAz, aspekt, dt); break;
                case 1:
                {
                    AkarModell.Kropp(l, out var q, out _, out _, out var huvud, out _);
                    // Blicken framåt, dragen åt kiten. Lutningen syns men dämpad.
                    float malAz = kurs + Mathf.Clamp(kAz * 0.38f, -42f, 42f), malP = Mathf.Clamp(Elev(k) * 0.28f, 0f, 22f);
                    Folj(malAz, malP, 0.3f, dt);
                    Rot = Quaternion.Euler(-pitch, az, -l.krang * 0.3f); Pos = huvud + Rot * Vector3.forward * 0.1f; Fov = Mathf.Min(92f, 86f * Zoom);
                    break;
                }
                case 2:
                {
                    Vector3 r = KiteFoilFysik.Rikt(yaw);
                    float ut = (17f + 5f * Mathf.Clamp01(fart / 15f)) * Zoom;
                    Vector3 sikt = l.pos + r * 4f + new Vector3(k.x, 0f, k.z) * 0.22f + Vector3.up * 3.5f;
                    Satt(l.pos - r * ut + Vector3.up * (ut * 0.62f), sikt, 58f);
                    break;
                }
                case 3: Satt(l.pos + KiteFoilFysik.Rikt(yaw + (kAz > 0f ? -90f : 90f)) * (9f * Zoom) + Vector3.up * 1.7f, l.pos + Vector3.up * 2.8f + new Vector3(k.x, 0f, k.z) * 0.06f, 62f); break;
                case 4: Satt(l.pos + KiteFoilFysik.Rikt(yaw + (kAz > 0f ? -18f : 18f)) * (8.5f * Zoom) + Vector3.up * 1.2f, l.pos + Vector3.up * 2.4f, 66f); break;
                case 5: Satt(l.kite + k.normalized * (4.5f * Zoom) + Vector3.up * 2f, l.pos + Vector3.up, 68f); break;
                case 6:
                {
                    // Fotografen ligger i vattnet en bit fram och väntar tills åkaren passerat
                    if (!init || Vector3.Distance(bojPos, l.pos) > 60f * Zoom + 15f) bojPos = l.pos + KiteFoilFysik.Rikt(kurs) * 45f + KiteFoilFysik.Rikt(kurs + (kAz > 0f ? -90f : 90f)) * 7f + Vector3.up * 0.9f;
                    float a = Vector3.Distance(bojPos, l.pos);
                    Satt(bojPos, Vector3.Lerp(l.pos + Vector3.up * 2f, l.kite, 0.25f), Mathf.Clamp(1400f / Mathf.Max(a, 10f), 24f, 72f) * Mathf.Min(Zoom, 1.3f));
                    break;
                }
                default:
                {
                    Vector3 sikt = l.pos + Vector3.up * Mathf.Lerp(1.5f, 4f, FriAvst / 40f);
                    Vector3 ut = Quaternion.Euler(FriPitch, FriYaw, 0f) * Vector3.back * FriAvst;
                    Vector3 p = sikt + ut; p.y = Mathf.Max(0.5f, p.y);
                    Satt(p, sikt, 60f);
                    break;
                }
            }
            // Aldrig under vågorna
            Pos.y = Mathf.Max(Pos.y, Hav.Hojd(Pos, Tid) + 0.4f);
            Undvik(vinkel == 1);
            init = true;
        }

        /// <summary>Något kameran inte får hamna inuti: en stående kapsel mellan a och b.</summary>
        public struct Hinder { public Vector3 a, b; public float radie, topp; }
        /// <summary>Bojar och båtar. Fylls i av Spel varje bildruta (följebåtarna rör sig).</summary>
        public readonly System.Collections.Generic.List<Hinder> HinderLista = new System.Collections.Generic.List<Hinder>();

        static Vector3 FranHinder(Hinder h, Vector3 p)
        {
            Vector3 ab = h.b - h.a, ap = p - h.a; ab.y = ap.y = 0f;
            float l = ab.sqrMagnitude, t = l > 0.001f ? Mathf.Clamp01(Vector3.Dot(ap, ab) / l) : 0f;
            return ap - ab * t;
        }

        /// <summary>
        /// Lyfter kameran mjukt över bojar och båtar innan den når dem, och tittar kvar på samma punkt. Höjden beror bara på
        /// avståndet, så den hoppar aldrig. I första person sitter kameran i huvudet: där knuffas den åt sidan i stället.
        /// </summary>
        void Undvik(bool forstaPerson)
        {
            const float Luft = 0.7f, Mjukt = 6f;
            Vector3 sikt = Pos + Rot * Vector3.forward * 9f; float y = Pos.y;
            foreach (var h in HinderLista)
            {
                Vector3 d = FranHinder(h, Pos); float av = d.magnitude, inre = h.radie + Luft, hog = h.topp + Luft;
                if (Pos.y > hog) continue;
                if (forstaPerson)
                {
                    if (av < inre) Pos += (av > 0.01f ? d / av : Vector3.right) * (inre - av);
                    continue;
                }
                float k = Mathf.Clamp01((inre + Mjukt - av) / Mjukt); k = k * k * (3f - 2f * k);
                y = Mathf.Max(y, Mathf.Lerp(Pos.y, hog, k));
            }
            if (forstaPerson || y <= Pos.y + 0.001f) return;
            Pos.y = y; Rot = Quaternion.LookRotation(sikt - Pos);
        }

        void Satt(Vector3 p, Vector3 mot, float fov) { Pos = p; Rot = Quaternion.LookRotation(mot - p); Fov = fov; }

        void Folj(float malAz, float malPitch, float tid, float dt)
        {
            if (!init) { az = malAz; pitch = malPitch; azV = pitchV = 0f; return; }
            az = Mathf.SmoothDampAngle(az, malAz, ref azV, tid, 1000f, dt);
            pitch = Mathf.SmoothDamp(pitch, malPitch, ref pitchV, tid, 1000f, dt);
        }

        void Bakom(Lage l, float kurs, float kAz, float aspekt, float dt)
        {
            // Mellan färdriktningen och kiten, lite mer åt färdriktningen. Följer mjukt när kiten flyttas eller man svänger.
            float malAz = kurs + Mathf.Clamp(kAz * 0.45f, -55f, 55f);
            float avst = 7f * Zoom;
            // Kitens två tippar, hela vingen ska få plats
            Vector3 ut = (l.kite - l.pos).normalized, spann = Vector3.Cross(ut, l.kiteNos).normalized * 4.3f, ner2 = ut * 2.4f;
            Vector3 tipp1 = l.kite + spann - ner2, tipp2 = l.kite - spann - ner2;
            Vector3 foten = l.pos + Vector3.up * l.hojd;
            float azNu = init ? Mathf.SmoothDampAngle(az, malAz, ref azV, 0.28f, 1000f, dt) : malAz;
            Vector3 p = foten - KiteFoilFysik.Rikt(azNu) * avst + Vector3.up * 2.3f;
            float ner = Elev(foten - p) - 4f;                                   // brädan i nederkant
            float upp = Mathf.Max(8f, Mathf.Max(Elev(l.kite - p), Mathf.Max(Elev(tipp1 - p), Elev(tipp2 - p))) + 4f);
            float malPitch = Mathf.Clamp((ner + upp) * 0.5f, -8f, 38f);
            Folj(malAz, malPitch, 0.28f, dt);

            Pos = foten - KiteFoilFysik.Rikt(az) * avst + Vector3.up * 2.3f;
            Rot = Quaternion.Euler(-pitch, az, 0f);
            // Så vid vinkel som behövs för att få med brädan, kiten och vart man är på väg
            float halv = Mathf.Max(28f, Mathf.Max(upp - pitch, pitch - ner));
            Matt(l.kite, 1.1f, aspekt, ref halv); Matt(tipp1, 1.06f, aspekt, ref halv); Matt(tipp2, 1.06f, aspekt, ref halv);
            Matt(foten + KiteFoilFysik.Rikt(kurs) * 60f, 1.06f, aspekt, ref halv);
            float mal = Mathf.Clamp(halv * 2f, 58f, 98f);
            Fov = init ? Mathf.SmoothDamp(Fov, mal, ref fovV, 0.18f, 1000f, dt) : mal;
        }

        void Matt(Vector3 punkt, float marginal, float aspekt, ref float halv)
        {
            Vector3 v = punkt - Pos, fram = Rot * Vector3.forward, hog = Rot * Vector3.right, upp = Rot * Vector3.up;
            float z = Mathf.Max(0.2f, Vector3.Dot(v, fram));
            float t = Mathf.Max(Mathf.Abs(Vector3.Dot(v, hog)) / z / aspekt, Mathf.Abs(Vector3.Dot(v, upp)) / z) * marginal;
            halv = Mathf.Max(halv, Mathf.Atan(t) * Mathf.Rad2Deg);
        }
    }
}
