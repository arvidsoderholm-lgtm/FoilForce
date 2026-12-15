using UnityEngine;

namespace FoilForce
{
    /// <summary>Testscenen för kiten: reglage för luft, vikning och resning, och en strandstart som går av sig själv. Spelet startar inte i den scenen.</summary>
    public class KiteTest : MonoBehaviour
    {
        KiteModell kite; readonly KiteLuft luft = new KiteLuft(); Camera kam; Transform bom;
        float knop = 14f, fyllnad = 1f, vikV, vikH, resning = 1f, hojd = 5f, tid, rest, vantat;
        bool sjalv = true, strand; string rad = "";
        float gir, lut = 8f, avstand = 13f; Vector3 blick = new Vector3(0f, 4f, 0f), blickNu = new Vector3(0f, 4f, 0f);
        GUIStyle text, knapp; float skala = 1f; Rect panel;
        static readonly Vector3 Akare = new Vector3(0f, 0f, -14f);

        void Start()
        {
            Application.targetFrameRate = 60;
            var sol = new GameObject("Sol").AddComponent<Light>(); sol.type = LightType.Directional; sol.intensity = 1.1f; sol.color = Bygge.Farg(0xFFF3DC); sol.shadows = LightShadows.Soft; sol.transform.rotation = Quaternion.Euler(48f, 35f, 0f);
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat; RenderSettings.ambientLight = Bygge.Farg(0x9FB6C4); RenderSettings.fog = false; QualitySettings.shadowDistance = 60f;
            kam = new GameObject("Kamera").AddComponent<Camera>(); kam.tag = "MainCamera"; kam.clearFlags = CameraClearFlags.SolidColor; kam.backgroundColor = Bygge.Farg(0xA9CFE6); kam.fieldOfView = 50f; kam.nearClipPlane = 0.1f; kam.farClipPlane = 600f;

            var b = new Bygge(); Vector3 ner = Vector3.down * 5f;
            void Yta(float x0, float x1, float z0, float z1, float y, Color c) => b.Fyr(new Vector3(x0, y, z0), new Vector3(x1, y, z0), new Vector3(x1, y, z1), new Vector3(x0, y, z1), c, ner);
            Yta(-300f, 22f, -300f, 300f, 0f, Bygge.Farg(0xE6D3A3)); Yta(22f, 27f, -300f, 300f, -0.01f, Bygge.Farg(0xC9B485)); Yta(27f, 300f, -300f, 300f, -0.02f, Bygge.Farg(0x3E93AE));
            // Åkaren, 1,8 m, som mått
            Color vast = Bygge.Farg(0xF5D21F), mork = Bygge.Farg(0x1B1D22), hud = Bygge.Farg(0xC98B63);
            for (int s = -1; s <= 1; s += 2) { b.Lada(Akare + new Vector3(0.13f * s, 0.42f, 0f), new Vector3(0.15f, 0.84f, 0.17f), s > 0 ? mork : mork); b.Lada(Akare + new Vector3(0.2f * s, 1.2f, 0.27f), new Vector3(0.09f, 0.09f, 0.5f), hud); }
            b.Lada(Akare + new Vector3(0f, 1.12f, 0f), new Vector3(0.42f, 0.6f, 0.24f), vast); b.Lada(Akare + new Vector3(0f, 1.63f, 0f), new Vector3(0.2f, 0.26f, 0.22f), Bygge.Farg(0xE9E34B));
            b.Objekt("Strand och åkare", transform);
            var bb = new Bygge(); bb.Lada(Vector3.zero, new Vector3(0.52f, 0.035f, 0.035f), mork); bb.Lada(new Vector3(-0.2f, 0f, 0f), new Vector3(0.12f, 0.05f, 0.05f), AkarModell.BomRod); bb.Lada(new Vector3(0.2f, 0f, 0f), new Vector3(0.12f, 0.05f, 0.05f), AkarModell.BomBla);
            bom = bb.Objekt("Bom", transform).transform; bom.position = Akare + new Vector3(0f, 1.2f, 0.55f);

            kite = new KiteModell(transform); kite.Rot.rotation = Quaternion.Euler(0f, 0f, 180f); luft.Satt(1f);
        }

        void Update()
        {
            float dt = Mathf.Min(Time.deltaTime, 0.1f); tid += dt; rest += dt; float ms = knop * 0.5144f;
            while (rest > 0.02f)
            {
                rest -= 0.02f;
                if (strand) Strandsteg(0.02f, ms); else if (sjalv) luft.Steg(0.02f, ms, 1f, 1f);
            }
            var f = kite.Form;
            if (sjalv || strand)
            {
                for (int i = 0; i < KiteForm.Sektioner; i++) { f.Tryck[i] = luft.Tryck[i]; f.Vik[i] = luft.Vik[i]; }
                fyllnad = luft.Medel; vikV = Summa(1); vikH = Summa(-1);
            }
            else Handstall(f);
            f.Resning = resning; f.Hojd = hojd; f.Tid = tid; f.Vind = Mathf.Clamp(ms / 7.2f, 0f, 1.6f);
            kite.Rot.position = Vector3.up * hojd;
            kite.Rita(bom.TransformPoint(new Vector3(-0.25f, 0f, 0f)), bom.TransformPoint(new Vector3(0.25f, 0f, 0f)), bom.position + Vector3.forward * 0.1f, 0.02f);
            Kamera(dt);
        }

        float Summa(int sida) { float s = 0f; for (int k = 1; k <= 6; k++) s += luft.Vik[6 + sida * k]; return s; }

        /// <summary>Reglagen: fyllnaden sprids från mitten och utåt, vikningen delas mellan de fyra yttersta lederna.</summary>
        void Handstall(KiteForm f)
        {
            float[] del = { 0f, 0f, 0.05f, 0.15f, 0.25f, 0.28f, 0.27f };
            for (int k = -6; k <= 6; k++)
            {
                int a = Mathf.Abs(k); f.Tryck[6 + k] = Mathf.Clamp01(fyllnad * 1.8f - 0.8f * a / 6f);
                f.Vik[6 + k] = del[a] * (k > 0 ? vikV : vikH);
            }
        }

        void Strandsteg(float dt, float ms)
        {
            // Mitten öppnar sig mot vinden när den börjar fyllas. När det mesta är fullt reser sig hela kiten och lyfter
            float mitt = luft.Tryck[6]; bool lyfter = luft.Medel > 0.7f && resning > 0.4f;
            luft.Steg(dt, ms, 0.35f + 0.65f * resning, lyfter || hojd > 0f ? 1f : 0.3f);
            float mal = lyfter ? 1f : 0.5f * Mathf.Clamp01((mitt - 0.12f) / 0.5f);
            resning = Mathf.MoveTowards(resning, Mathf.Max(resning, mal), dt * (lyfter ? 0.4f : 0.16f));
            if (resning > 0.98f) hojd = Mathf.MoveTowards(hojd, 5f, dt * 1.3f * Mathf.Clamp01(hojd + 0.25f));
            vantat += dt;
            rad = hojd >= 5f ? "Kiten flyger" : hojd > 0f ? "Lyfter" : lyfter ? "Reser sig" : vantat > 14f ? "För lite vind, kiten blir inte hård nog" : mitt < 0.25f ? "Vinden letar sig in i mitten" : "Luften går ut mot tipparna";
            if (hojd >= 5f) { strand = false; sjalv = true; }
        }

        void Kamera(float dt)
        {
            Vector2 m = new Vector2(Input.mousePosition.x, Screen.height - Input.mousePosition.y); bool iPanel = panel.Contains(m / skala);
            if (Input.GetMouseButton(0) && !iPanel) { gir += Input.GetAxis("Mouse X") * 4f; lut = Mathf.Clamp(lut - Input.GetAxis("Mouse Y") * 3f, -25f, 85f); }
            if (!iPanel) avstand = Mathf.Clamp(avstand * (1f - Input.mouseScrollDelta.y * 0.08f), 2.5f, 45f);
            blick = new Vector3(0f, hojd * 0.85f + 0.8f, 0.2f); blickNu = Vector3.Lerp(blickNu, blick, 1f - Mathf.Exp(-4f * dt));
            var q = Quaternion.Euler(lut, gir, 0f); Vector3 p = blickNu - q * Vector3.forward * avstand; p.y = Mathf.Max(p.y, 0.25f);
            kam.transform.position = p; kam.transform.LookAt(blickNu);
        }

        // ---------------------------------------------------------------- panelen

        float Reglage(ref float y, string namn, string varde, float v, float a, float b)
        {
            GUI.Label(new Rect(24f, y, 190f, 24f), namn, text); GUI.Label(new Rect(250f, y, 90f, 24f), varde, text); y += 25f;
            float n = GUI.HorizontalSlider(new Rect(24f, y, 300f, 18f), v, a, b); y += 27f; return n;
        }

        void OnGUI()
        {
            if (kite == null) return;
            if (text == null) { text = new GUIStyle(GUI.skin.label) { fontSize = 16 }; text.normal.textColor = Color.white; knapp = new GUIStyle(GUI.skin.button) { fontSize = 15 }; }
            skala = Mathf.Max(0.5f, Screen.height / 900f); GUI.matrix = Matrix4x4.Scale(new Vector3(skala, skala, 1f));
            panel = new Rect(10f, 10f, 330f, 640f); GUI.color = new Color(0.05f, 0.1f, 0.14f, 0.82f); GUI.DrawTexture(panel, Texture2D.whiteTexture); GUI.color = Color.white;
            float y = 20f;
            if (GUI.Button(new Rect(24f, y, 300f, 38f), "Starta från stranden", knapp)) Strandstart();
            y += 46f;
            if (GUI.Button(new Rect(24f, y, 146f, 32f), "Vik vänster tipp", knapp)) Stot(1); if (GUI.Button(new Rect(178f, y, 146f, 32f), "Vik höger tipp", knapp)) Stot(-1); y += 38f;
            if (GUI.Button(new Rect(24f, y, 146f, 32f), "Töm i luften", knapp)) { Luft(); luft.Satt(0.03f); sjalv = true; } if (GUI.Button(new Rect(178f, y, 146f, 32f), "Full kite", knapp)) { Luft(); luft.Satt(1f); sjalv = true; } y += 44f;

            knop = Reglage(ref y, "Vind", $"{knop:F0} knop", knop, 0f, 25f);
            bool s2 = GUI.Toggle(new Rect(24f, y, 300f, 24f), sjalv || strand, "  Luften räknas av sig själv"); if (!strand) sjalv = s2; y += 32f;
            float n = Reglage(ref y, "Fyllnad", $"{fyllnad * 100f:F0} %", fyllnad, 0f, 1f); if (Andrad(n, fyllnad)) { Hand(); fyllnad = n; }
            n = Reglage(ref y, "Vikning vänster", $"{vikV:F0}°", vikV, 0f, 240f); if (Andrad(n, vikV)) { Hand(); vikV = n; }
            n = Reglage(ref y, "Vikning höger", $"{vikH:F0}°", vikH, 0f, 240f); if (Andrad(n, vikH)) { Hand(); vikH = n; }
            n = Reglage(ref y, "Resning (liggande → stående)", $"{resning * 100f:F0} %", resning, 0f, 1f); if (Andrad(n, resning)) { strand = false; resning = n; if (n < 0.98f) hojd = 0f; }

            // Trycket i de 13 sektionerna, sett från åkaren
            GUI.Label(new Rect(24f, y, 300f, 24f), "Tryck per sektion", text); y += 28f;
            for (int i = 0; i < 13; i++)
            {
                float t = kite.Form.Tryck[12 - i], x = 24f + i * 23f; GUI.color = new Color(1f, 1f, 1f, 0.14f); GUI.DrawTexture(new Rect(x, y, 20f, 60f), Texture2D.whiteTexture);
                GUI.color = Color.Lerp(new Color(0.95f, 0.45f, 0.2f), new Color(0.3f, 0.8f, 0.75f), t); GUI.DrawTexture(new Rect(x, y + 60f * (1f - t), 20f, 60f * t), Texture2D.whiteTexture);
            }
            GUI.color = Color.white; y += 66f;
            if (strand || rad == "Kiten flyger") GUI.Label(new Rect(24f, y, 310f, 24f), rad, text);
            y += 26f; GUI.Label(new Rect(24f, y, 310f, 24f), "Dra med musen för att vrida, hjulet zoomar", text);
        }

        public void Strandstart() { luft.Satt(0.03f); resning = 0f; hojd = 0f; strand = true; vantat = 0f; lut = 14f; }
        public string Lagesrad => $"{tid:F1} s: {(strand ? "strandstart" : "flyger")}, {rad}, fyllnad {fyllnad * 100f:F0} %, resning {resning * 100f:F0} %, höjd {hojd:F1} m, bärande yta {luft.Barande(0) * 100f:F0} %, {Time.deltaTime * 1000f:F1} ms per bild";

        static bool Andrad(float a, float b) => Mathf.Abs(a - b) > 0.0005f * Mathf.Max(1f, Mathf.Abs(b));
        void Hand() { strand = false; sjalv = false; rad = ""; }
        void Luft() { strand = false; rad = ""; resning = 1f; hojd = 5f; }
        void Stot(int sida) { if (resning < 0.98f || hojd < 5f) Luft(); if (!sjalv) luft.Satt(1f); sjalv = true; luft.Stot(sida, 1f); }
    }
}
