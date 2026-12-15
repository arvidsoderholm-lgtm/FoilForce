using UnityEngine;

namespace FoilForce
{
    /// <summary>
    /// Pausreprisen: stoppar spelet och spelar upp de senaste 90 sekunderna. Spola, sakta ner, byt vinkel och åkare,
    /// dra på bilden för fri kamera, nyp eller hjulet för att zooma och FOTO för att spara en bild utan knappar.
    /// Datorn: mellanslag spela/pausa, vänster/höger spola, upp/ner fart, 1–8 vinkel, F foto, V göm knapparna, P eller Esc klar.
    /// </summary>
    public class Repris
    {
        static readonly float[] Farter = { 1f, 0.5f, 0.25f, 0.1f };
        public static readonly string[] FartNamn = { "1×", "½×", "¼×", "1/10×" };
        readonly Spel spel;
        public float Markor { get; private set; }
        public int Vinkel { get; private set; }
        public int Folj { get; private set; }
        public int Fart { get; private set; }
        public bool Spelar { get; private set; }
        public bool Knappar = true, GomAllt;
        public Rect Tidslinje;                      // sätts av Hud
        public string Text = ""; public float TextTid = -99f;
        bool draTid, trycker, drogs; Vector2 start, forra; float nyp, tryckTid;

        public Repris(Spel s) { spel = s; }
        Inspelning I => spel.Inspelning;

        public void Oppna()
        {
            Markor = Mathf.Max(I.TMin, I.TMax - 8f); Spelar = true; Knappar = true; GomAllt = false; Folj = 0; Vinkel = spel.Vinkel; Fart = 0;
            draTid = trycker = false; nyp = 0f; spel.Kamera.Zoom = 1f; spel.Kamera.Klipp();
        }

        public void Sag(string s) { Text = s; TextTid = Time.unscaledTime; }
        public void SpelaPaus() { if (!Spelar && Markor >= I.TMax - 0.02f) Markor = Mathf.Max(I.TMin, I.TMax - 8f); Spelar = !Spelar; }
        public void Hoppa(float t) { Markor = Mathf.Clamp(t, I.TMin, I.TMax); }
        public void BytFart() { Fart = (Fart + 1) % Farter.Length; }
        public void ValjVinkel(int v) { if (v == Kameror.Fri && Vinkel != v) BliFri(); else { Vinkel = v; spel.Kamera.Zoom = 1f; } }
        public void BytAkare() { Folj = (Folj + 1) % spel.Deltagare.Count; spel.Kamera.Klipp(); }

        public void Zooma(float f)
        {
            var k = spel.Kamera;
            if (Vinkel == Kameror.Fri) k.FriAvst = Mathf.Clamp(k.FriAvst * f, 2.5f, 90f); else k.Zoom = Mathf.Clamp(k.Zoom * f, 0.5f, 3f);
        }

        /// <summary>Fri kamera som börjar där kameran står.</summary>
        void BliFri()
        {
            var k = spel.Kamera; Vector3 d = k.Pos - (I.Vid(Folj, Markor).pos + Vector3.up * 2f);
            k.FriAvst = Mathf.Clamp(d.magnitude, 4f, 60f);
            k.FriYaw = Mathf.Atan2(-d.x, -d.z) * Mathf.Rad2Deg; k.FriPitch = Mathf.Clamp(Mathf.Asin(Mathf.Clamp(d.y / Mathf.Max(0.1f, d.magnitude), -1f, 1f)) * Mathf.Rad2Deg, -8f, 80f);
            Vinkel = Kameror.Fri;
        }

        public void Uppdatera(float udt)
        {
            if (Input.GetKeyDown(KeyCode.Space)) SpelaPaus();
            if (Input.GetKeyDown(KeyCode.LeftArrow)) Hoppa(Markor - 3f);
            if (Input.GetKeyDown(KeyCode.RightArrow)) Hoppa(Markor + 3f);
            if (Input.GetKeyDown(KeyCode.DownArrow)) Fart = Mathf.Min(Farter.Length - 1, Fart + 1);
            if (Input.GetKeyDown(KeyCode.UpArrow)) Fart = Mathf.Max(0, Fart - 1);
            if (Input.GetKeyDown(KeyCode.V)) Knappar = !Knappar;
            if (Input.GetKeyDown(KeyCode.F)) spel.Foto();
            for (int i = 0; i < Kameror.Namn.Length; i++) if (Input.GetKeyDown(KeyCode.Alpha1 + i)) ValjVinkel(i);

            Pek();
            if (Spelar && !draTid)
            {
                Markor += udt * Farter[Fart];
                if (Markor >= I.TMax) { Markor = I.TMax; Spelar = false; }
            }
            Markor = Mathf.Clamp(Markor, I.TMin, I.TMax);
        }

        void Pek()
        {
            float hjul = Input.mouseScrollDelta.y;
            if (Mathf.Abs(hjul) > 0.01f) Zooma(1f - hjul * 0.1f);
            if (Input.touchCount >= 2)
            {
                float d = Vector2.Distance(Input.GetTouch(0).position, Input.GetTouch(1).position);
                if (nyp > 1f && d > 1f) Zooma(nyp / d);
                nyp = d; trycker = draTid = false; return;
            }
            nyp = 0f;
            Vector2 p = Input.mousePosition; p.y = Screen.height - p.y;
            if (Input.GetMouseButtonDown(0))
            {
                draTid = Knappar && Tidslinje.Contains(p);
                bool knapp = false;
                if (Knappar) foreach (var r in spel.Tummar.Upptaget) if (r.Contains(p)) knapp = true;
                trycker = !draTid && !knapp; drogs = false; start = forra = p; tryckTid = Time.unscaledTime;
            }
            if (Input.GetMouseButton(0))
            {
                if (draTid) { Spelar = false; Hoppa(Mathf.Lerp(I.TMin, I.TMax, (p.x - Tidslinje.x) / Mathf.Max(1f, Tidslinje.width))); }
                else if (trycker)
                {
                    if (!drogs && (p - start).magnitude > Screen.height * 0.02f) { drogs = true; if (Vinkel != Kameror.Fri) BliFri(); }
                    if (drogs) { var k = spel.Kamera; k.FriYaw += (p.x - forra.x) / Screen.height * 170f; k.FriPitch = Mathf.Clamp(k.FriPitch + (p.y - forra.y) / Screen.height * 120f, -8f, 80f); }
                    forra = p;
                }
            }
            if (Input.GetMouseButtonUp(0))
            {
                if (trycker && !drogs && Time.unscaledTime - tryckTid < 0.4f) Knappar = !Knappar;
                trycker = draTid = false;
            }
        }
    }
}
