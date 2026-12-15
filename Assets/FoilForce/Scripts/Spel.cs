using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace FoilForce
{
    /// <summary>
    /// Spelet: bygger världen, kör racet i fasta steg, ritar och byter mellan körning, paus, repris och resultat.
    /// Startar av sig självt när man trycker Spela, även i en tom scen.
    /// </summary>
    public class Spel : MonoBehaviour
    {
        public enum Lagen { Kor, Paus, Repris, Resultat }
        public const float Nedrakning = 40f;
        const float Steg = 0.02f;

        public Lagen Lag { get; private set; }
        public float Tid { get; private set; }                       // racets klocka, startskottet går vid 0
        public readonly List<Deltagare> Deltagare = new List<Deltagare>();
        public Deltagare Jag => Deltagare[0];
        public readonly Tummar Tummar = new Tummar();
        public readonly Kameror Kamera = new Kameror();
        public Inspelning Inspelning { get; private set; }
        public Repris Repris { get; private set; }
        public Camera Kam { get; private set; }
        public readonly Vagvisning Vag = new Vagvisning();
        /// <summary>Tummen åt höger svänger kiten åt vänster, för den som vill ha det så.</summary>
        public static bool KiteOmvand;
        public int Vinkel;

        Varld varld; Hud hud; Hjalplinjer hjalp; Faglar faglar;
        readonly List<Vector3> skramsel = new List<Vector3>(); readonly int[] antalFall = new int[6], antalSlag = new int[6];
        readonly List<AkarModell> modeller = new List<AkarModell>();
        readonly Lage[] rib = new Lage[2], ribForra = new Lage[2];
        readonly Lage[] ribRita = new Lage[2];
        readonly List<Vector3> spar = new List<Vector3>();
        float rest; int stegNr, forraMoment; bool forraStall, resultatVisat;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Starta()
        {
            if (FindAnyObjectByType<Spel>() == null && FindAnyObjectByType<KiteTest>() == null) new GameObject("Foil Force").AddComponent<Spel>();
        }

        void Awake()
        {
            Application.targetFrameRate = 60;
            Input.multiTouchEnabled = true;      // får inte anropas förrän i Awake
            QualitySettings.shadowDistance = 70f;
            Screen.sleepTimeout = SleepTimeout.NeverSleep;
            KiteOmvand = PlayerPrefs.GetInt("KiteOmvand", 0) == 1;
            Hjalplinjer.Pa = PlayerPrefs.GetInt("Hjalplinjer", 1) == 1;
            Tummar.Bytt = PlayerPrefs.GetInt("BytTummar", 0) == 1;
            Vind.Knop = PlayerPrefs.GetFloat("Vind", 14f);
            Stamning.Arstid = (Arstid)Mathf.Clamp(PlayerPrefs.GetInt("Arstid", 1), 0, 3); Stamning.Dygn = (Dygn)Mathf.Clamp(PlayerPrefs.GetInt("Dygn", 1), 0, 3); Stamning.Vader = (Vaderlek)Mathf.Clamp(PlayerPrefs.GetInt("Vader", 0), 0, 3);
            Hav.Spegling = PlayerPrefs.GetInt("Spegling", Application.isMobilePlatform ? 0 : 1) == 1;
            Vinkel = Mathf.Clamp(PlayerPrefs.GetInt("Vinkel", 0), 0, Kameror.AntalKor - 1);

            foreach (var l in FindObjectsByType<Light>()) l.enabled = false;      // scenens eget ljus
            Kam = Camera.main;
            if (Kam == null) { var g = new GameObject("Kamera"); g.tag = "MainCamera"; Kam = g.AddComponent<Camera>(); }
            if (FindAnyObjectByType<AudioListener>() == null) Kam.gameObject.AddComponent<AudioListener>();
            Kam.clearFlags = CameraClearFlags.SolidColor; Kam.backgroundColor = Varld.Horisont;
            Kam.nearClipPlane = 0.12f; Kam.farClipPlane = 3800f;
            Kam.depthTextureMode |= DepthTextureMode.Depth;      // vattnet behöver veta hur långt ner botten är

            varld = new Varld(transform); hjalp = new Hjalplinjer(transform); varld.SattStamning(Kam);
            faglar = new Faglar(transform); faglar.Plask = (p, k) => Inspelning.Plask(p, k, Vector3.zero, Tid);
            string[] namn = { "DU", "LOVA", "ELLIOT", "SIGNE", "MAX", "NOOR" };
            for (int i = 0; i < 6; i++)
            {
                var d = new Deltagare { Namn = namn[i], Nr = i }; d.Fys.Folj.Fro = i;
                if (i > 0) d.Robot = new Robot { StartX = -60f + i * 22f, Skicklighet = 0.62f + i * 0.07f, Marginal = 0.3f + (i * 3 % 5) * 0.6f, Babord = i % 2 == 0, Bredd = 70f + i * 18f };
                Deltagare.Add(d);
                modeller.Add(new AkarModell(transform, AkarModell.Paletter[i], namn[i]));
            }
            Inspelning = new Inspelning(Deltagare.Count + rib.Length + faglar.Antal);
            Repris = new Repris(this);
            hud = new Hud(this);
            OmStart();
        }

        public void OmStart()
        {
            Tid = -Nedrakning; rest = 0f; stegNr = 0; forraMoment = 0; forraStall = resultatVisat = false;
            for (int i = 0; i < Deltagare.Count; i++)
                Deltagare[i].Placera(i == 0 ? new Vector3(-45f, 0f, -55f) : new Vector3(-60f + i * 22f, 0f, -78f - 5f * (i % 2)), i % 2 == 0 ? 80f : -90f, 6f);
            rib[0] = new Lage { pos = new Vector3(-100f, 0f, -40f), kurs = 60f }; rib[1] = new Lage { pos = new Vector3(60f, 0f, -95f), kurs = 0f };
            ribForra[0] = rib[0]; ribForra[1] = rib[1];
            faglar.Nollstall(); for (int i = 0; i < Deltagare.Count; i++) { antalFall[i] = Deltagare[i].Fys.AntalFall; antalSlag[i] = Deltagare[i].Fys.Folj.AntalSlag; }
            Inspelning.Rensa(); Kamera.Klipp(); Vag.Nollstall(); Vag.Uppdatera(Jag, Tid); Lag = Lagen.Kor;
        }

        void Update()
        {
            float udt = Mathf.Min(Time.unscaledDeltaTime, 0.1f);
            Tummar.Las(Lag == Lagen.Kor || Lag == Lagen.Resultat);
            Tangenter();
            if (Lag == Lagen.Kor || Lag == Lagen.Resultat)
            {
                Styr();
                rest += udt;
                while (rest >= Steg) { rest -= Steg; EttSteg(); }
                if (Jag.IMal && !resultatVisat && Tid > Jag.MalTid + 3f) { resultatVisat = true; Lag = Lagen.Resultat; }
            }
            if (Lag == Lagen.Repris) Repris.Uppdatera(udt);
            Rita(udt);
        }

        void Tangenter()
        {
            if (Input.GetKeyDown(KeyCode.Escape))
            {
                if (Lag == Lagen.Repris) StangRepris(); else if (Lag == Lagen.Paus) Lag = Lagen.Kor; else if (Lag == Lagen.Kor) Lag = Lagen.Paus;
            }
            if (Input.GetKeyDown(KeyCode.P)) { if (Lag == Lagen.Repris) StangRepris(); else OppnaRepris(); }
            if (Lag == Lagen.Repris) return;
            if (Input.GetKeyDown(KeyCode.C)) BytKamera();
            if (Input.GetKeyDown(KeyCode.R)) OmStart();
            int ar = (int)Stamning.Arstid, dy = (int)Stamning.Dygn, va = (int)Stamning.Vader;
            if (Input.GetKeyDown(KeyCode.U)) SattVader((ar + 1) % 4, dy, va);
            if (Input.GetKeyDown(KeyCode.I)) SattVader(ar, (dy + 1) % 4, va);
            if (Input.GetKeyDown(KeyCode.O)) SattVader(ar, dy, (va + 1) % 4);
        }

        void Styr()
        {
            var f = Jag.Fys;
            f.Styr = Tummar.Foil.varde.x;
            // Höger = kiten svänger åt höger (medurs), på alla kurser, precis som när man drar i bommens högra sida
            f.KiteSida = KiteOmvand ? -Tummar.Kite.varde.x : Tummar.Kite.varde.x;
            f.Bom = Tummar.Kite.varde.y;      // neråt på skärmen = dra in
        }

        void EttSteg()
        {
            Tid += Steg;
            foreach (var d in Deltagare) d.Steg(Steg, Tid);
            skramsel.Clear();
            for (int i = 0; i < Deltagare.Count; i++)
            {
                var f = Deltagare[i].Fys; skramsel.Add(f.Pos);
                if (f.Folj.AntalSlag != antalSlag[i])
                {
                    // Brädan slog i en vågtopp: ett litet plask vid nosen
                    antalSlag[i] = f.Folj.AntalSlag; Inspelning.Plask(f.Pos + KiteFoilFysik.Rikt(f.Kurs) * 0.6f, 0.14f + 0.22f * f.Folj.SlagStyrka, f.Fart, Tid);
                }
                if (f.AntalFall == antalFall[i]) continue;
                // Någon ramlade: plask, större ju fortare det gick
                antalFall[i] = f.AntalFall; Inspelning.Plask(f.Pos + KiteFoilFysik.Rikt(f.Kurs) * 0.5f, Mathf.Clamp(0.6f + f.FallFart.magnitude * 0.055f, 0.6f, 1.5f), f.FallFart, Tid);
                if (i == 0) Inspelning.Markera("PLASK", Tid);
            }
            foreach (var b in rib) skramsel.Add(b.pos);
            faglar.Steg(Steg, Tid, skramsel);
            Vag.Uppdatera(Jag, Tid);
            for (int i = 0; i < rib.Length; i++) { ribForra[i] = rib[i]; rib[i] = KorRib(i, rib[i]); }
            if (++stegNr % 2 == 0)
            {
                Inspelning.Spela(Tid, i => i < Deltagare.Count ? Deltagare[i].Nu : i < Deltagare.Count + rib.Length ? rib[i - Deltagare.Count] : faglar.Nu(i - Deltagare.Count - rib.Length));
                if (Jag.Moment != forraMoment)
                {
                    if (Jag.Moment > forraMoment) Inspelning.Markera(Jag.Moment == 1 ? "START" : Jag.IMal ? "MÅL" : Jag.Moment == 2 ? "1" : Jag.Moment == 4 ? "2" : Jag.Moment == 5 ? "3" : Jag.Moment == 8 ? "5" : "", Tid);
                    forraMoment = Jag.Moment;
                }
                if (Jag.Nu.stall && !forraStall) Inspelning.Markera("STALL", Tid);
                forraStall = Jag.Nu.stall;
            }
        }

        /// <summary>Följebåtarna: den ena följer spelaren, den andra den som leder av de övriga. De håller sig på avstånd.</summary>
        Lage KorRib(int i, Lage r)
        {
            var d = i == 0 ? Jag : Deltagare.Where(q => q != Jag).OrderByDescending(q => q.Ordning()).First();
            Vector3 fram = KiteFoilFysik.Rikt(d.Nu.kurs), sida = new Vector3(fram.z, 0f, -fram.x);
            Vector3 k = d.Nu.kite - d.Nu.pos;
            float s = Vector3.Dot(k, sida) > 0f ? -1f : 1f;                  // på andra sidan om linorna
            Vector3 mal = d.Nu.pos - fram * (18f + 8f * i) + sida * (s * (22f + 14f * i));
            if (Tid < 0f) mal = i == 0 ? new Vector3(-100f, 0f, -35f) : new Vector3(60f, 0f, -110f);
            Vector3 mot = mal - r.pos; mot.y = 0f;
            foreach (var m in new[] { Bana.M1, Bana.S2, Bana.B2, Bana.M5, Bana.Malboj, Bana.Startbat })
            { Vector3 bort = r.pos - m; float a = bort.magnitude; if (a < 14f && a > 0.1f) mot += bort / a * ((14f - a) * 4f); }
            float v = r.fartV.magnitude, onskad = Mathf.Clamp(mot.magnitude * 0.45f, 0f, 19f);
            if (mot.magnitude > 2f) r.kurs += Mathf.Clamp(Mathf.DeltaAngle(r.kurs, Mathf.Atan2(mot.x, mot.z) * Mathf.Rad2Deg), -70f * Steg, 70f * Steg);
            v = Mathf.MoveTowards(v, onskad, 5f * Steg);
            r.fartV = KiteFoilFysik.Rikt(r.kurs) * v; r.pos += r.fartV * Steg;
            return r;
        }

        void Rita(float udt)
        {
            bool repris = Lag == Lagen.Repris;
            float t = repris ? Repris.Markor : Tid, k = Mathf.Clamp01(rest / Steg);
            int folj = repris ? Repris.Folj : 0, vinkel = repris ? Repris.Vinkel : Vinkel;
            Lage Nu(int i) => repris ? Inspelning.Vid(i, t)
                : i < Deltagare.Count ? Lage.Blanda(Deltagare[i].Forra, Deltagare[i].Nu, k) : Lage.Blanda(ribForra[i - Deltagare.Count], rib[i - Deltagare.Count], k);

            for (int i = 0; i < rib.Length; i++) ribRita[i] = Nu(Deltagare.Count + i);
            Hinder();
            Lage huvud = Nu(folj);
            Kamera.Tid = t;
            if (Lag != Lagen.Paus)
            {
                Kamera.Uppdatera(huvud, vinkel, (float)Screen.width / Mathf.Max(1, Screen.height), repris ? Mathf.Max(udt * 0.5f, udt) : udt);
                Kam.transform.SetPositionAndRotation(Kamera.Pos, Kamera.Rot); Kam.fieldOfView = Kamera.Fov;
            }
            Vector3 kp = Kam.transform.position;
            for (int i = 0; i < modeller.Count; i++)
            {
                Lage l = i == folj ? huvud : Nu(i);
                Inspelning.Spar(i, t, l.pos, spar, 40);
                modeller[i].Visa(l, kp, i == folj && vinkel == 1, spar);
            }
            varld.Uppdatera(kp, ribRita, t);
            for (int i = 0; i < faglar.Antal; i++) faglar.Visa(i, repris ? Inspelning.Vid(Deltagare.Count + rib.Length + i, t) : faglar.Nu(i, k));
            varld.Stank.Uppdatera(Inspelning, Deltagare.Count, folj, kp, huvud.pos, t);
            hjalp.Uppdatera(huvud, Jag.Fys, Vag, kp, t, Lag == Lagen.Kor && !Jag.IMal && huvud.fall < 0.1f);
            varld.Hav.Spegla(Kam);
        }

        /// <summary>Det kameran inte får hamna inuti.</summary>
        void Hinder()
        {
            var h = Kamera.HinderLista; h.Clear(); float sjo = Hav.Amplitud;
            for (int i = 0; i < Bana.Bojar.Length; i++)
            { float k = Bana.BojSkala(i); h.Add(new Kameror.Hinder { a = Bana.Bojar[i], b = Bana.Bojar[i], radie = 1.35f * k, topp = 3.6f * k + sjo }); }
            h.Add(new Kameror.Hinder { a = Bana.Startbat + Vector3.right * 3.6f, b = Bana.Startbat - Vector3.right * 3.6f, radie = 1.9f, topp = 3.3f + sjo });
            foreach (var r in ribRita) { Vector3 f = KiteFoilFysik.Rikt(r.kurs) * 2f; h.Add(new Kameror.Hinder { a = r.pos - f, b = r.pos + f, radie = 1.3f, topp = 2.3f + sjo }); }
        }

        // ---------------------------------------------------------------- knapparna

        public void BytKamera() { Vinkel = (Vinkel + 1) % Kameror.AntalKor; PlayerPrefs.SetInt("Vinkel", Vinkel); }
        public void Pausa() { if (Lag == Lagen.Kor) Lag = Lagen.Paus; }
        public void Fortsatt() { Lag = Lagen.Kor; }
        Lagen foreRepris;
        public void OppnaRepris()
        {
            if (Lag == Lagen.Repris || Inspelning.Langd < 1.5f) return;
            foreRepris = Lag; Lag = Lagen.Repris; Repris.Oppna();
        }
        public void StangRepris() { Lag = foreRepris == Lagen.Resultat ? Lagen.Resultat : Lagen.Paus; Kamera.Zoom = 1f; Kamera.Klipp(); }
        public void SattVind(float knop) { Vind.Knop = knop; PlayerPrefs.SetFloat("Vind", knop); OmStart(); }
        public void SattVader(int arstid, int dygn, int vader)
        {
            Stamning.Arstid = (Arstid)arstid; Stamning.Dygn = (Dygn)dygn; Stamning.Vader = (Vaderlek)vader; varld.SattStamning(Kam);
            PlayerPrefs.SetInt("Arstid", arstid); PlayerPrefs.SetInt("Dygn", dygn); PlayerPrefs.SetInt("Vader", vader);
        }
        public void SlumpaVader() { SattVader(Random.Range(0, 4), Random.Range(0, 4), Random.Range(0, 4)); }
        public void BytSpegling() { Hav.Spegling = !Hav.Spegling; PlayerPrefs.SetInt("Spegling", Hav.Spegling ? 1 : 0); }
        public void BytTummar() { Tummar.Bytt = !Tummar.Bytt; PlayerPrefs.SetInt("BytTummar", Tummar.Bytt ? 1 : 0); }
        public void BytKitestyrning() { KiteOmvand = !KiteOmvand; PlayerPrefs.SetInt("KiteOmvand", KiteOmvand ? 1 : 0); }
        public void BytHjalp() { Hjalplinjer.Pa = !Hjalplinjer.Pa; PlayerPrefs.SetInt("Hjalplinjer", Hjalplinjer.Pa ? 1 : 0); }

        void OnApplicationPause(bool p) { if (p) Pausa(); }
        void OnGUI() { if (hud != null && Event.current.type == EventType.Repaint) hud.Rita(); }

        /// <summary>Sparar bilden utan knappar i dubbel upplösning.</summary>
        public void Foto() { StartCoroutine(TaFoto()); }
        System.Collections.IEnumerator TaFoto()
        {
            Repris.GomAllt = true;
            yield return null;
            yield return new WaitForEndOfFrame();
            var bild = ScreenCapture.CaptureScreenshotAsTexture(2);
            Repris.GomAllt = false;
            string mapp = Application.isMobilePlatform ? System.IO.Path.Combine(Application.persistentDataPath, "Bilder")
                : System.IO.Path.Combine(System.Environment.GetFolderPath(System.Environment.SpecialFolder.MyPictures), "Foil Force");
            string fil = "foilforce_" + System.DateTime.Now.ToString("yyyyMMdd_HHmmss") + ".png";
            try
            {
                System.IO.Directory.CreateDirectory(mapp);
                System.IO.File.WriteAllBytes(System.IO.Path.Combine(mapp, fil), bild.EncodeToPNG());
                Repris.Sag("SPARAD: " + System.IO.Path.Combine(mapp, fil));
            }
            catch (System.Exception e) { Repris.Sag("Kunde inte spara bilden: " + e.Message); }
            Destroy(bild);
        }
    }
}
