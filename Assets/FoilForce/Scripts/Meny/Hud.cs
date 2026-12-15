using System.Linq;
using UnityEngine;

namespace FoilForce
{
    /// <summary>Allt på skärmen: fart, vind, nedräkning, karta, joystickar, pausmeny, repris och resultat. Ritas med IMGUI.</summary>
    public class Hud
    {
        readonly Spel s;
        readonly Texture2D vit = Texture2D.whiteTexture, cirkel, ring, pil;
        GUIStyle st; float u, W, H;
        static readonly Color Mork = new Color(0.04f, 0.1f, 0.15f, 0.62f), Gul = new Color(1f, 0.82f, 0.1f), Rod = new Color(1f, 0.32f, 0.22f), Gron = new Color(0.35f, 0.9f, 0.55f), Svart = new Color(0.05f, 0.09f, 0.12f);

        public Hud(Spel spel)
        {
            s = spel;
            cirkel = Bild(96, (x, y) => Kant(0.97f - Mathf.Sqrt(x * x + y * y), 96));
            ring = Bild(128, (x, y) => Kant(0.06f - Mathf.Abs(Mathf.Sqrt(x * x + y * y) - 0.9f), 128));
            pil = Bild(64, (x, y) => Kant(Mathf.Min((0.95f - y) * 0.5f - Mathf.Abs(x) * 0.98f, y + 0.75f - 0.45f * (1f - Mathf.Abs(x))), 64));   // pekar uppåt
        }

        static float Kant(float d, int n) => Mathf.Clamp01(d * n * 0.5f);
        static Texture2D Bild(int n, System.Func<float, float, float> f)
        {
            var t = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave };
            var p = new Color[n * n];
            for (int j = 0; j < n; j++) for (int i = 0; i < n; i++) p[j * n + i] = new Color(1f, 1f, 1f, f((i + 0.5f) / n * 2f - 1f, (j + 0.5f) / n * 2f - 1f));
            t.SetPixels(p); t.Apply(); return t;
        }

        // ---------------------------------------------------------------- byggstenar

        void Yta(Rect r, Texture t, Color c) { GUI.color = c; GUI.DrawTexture(r, t); GUI.color = Color.white; }
        void Ruta(Rect r, Color c)
        {
            GUI.color = c; float h = Mathf.Min(r.height, r.width) * 0.5f, k = Mathf.Min(h, u * 1.4f);
            GUI.DrawTexture(new Rect(r.x + k, r.y, r.width - 2f * k, r.height), vit);
            GUI.DrawTexture(new Rect(r.x, r.y + k, k, r.height - 2f * k), vit); GUI.DrawTexture(new Rect(r.xMax - k, r.y + k, k, r.height - 2f * k), vit);
            GUI.DrawTextureWithTexCoords(new Rect(r.x, r.y, k, k), cirkel, new Rect(0f, 0.5f, 0.5f, 0.5f)); GUI.DrawTextureWithTexCoords(new Rect(r.xMax - k, r.y, k, k), cirkel, new Rect(0.5f, 0.5f, 0.5f, 0.5f));
            GUI.DrawTextureWithTexCoords(new Rect(r.x, r.yMax - k, k, k), cirkel, new Rect(0f, 0f, 0.5f, 0.5f)); GUI.DrawTextureWithTexCoords(new Rect(r.xMax - k, r.yMax - k, k, k), cirkel, new Rect(0.5f, 0f, 0.5f, 0.5f));
            GUI.color = Color.white;
        }

        void Text(Rect r, string t, float storlek, Color c, TextAnchor a = TextAnchor.MiddleCenter, bool skugga = true)
        {
            st.fontSize = Mathf.Max(8, Mathf.RoundToInt(storlek * u)); st.alignment = a;
            if (skugga) { st.normal.textColor = new Color(0f, 0.05f, 0.1f, 0.6f * c.a); GUI.Label(new Rect(r.x + u * 0.15f, r.y + u * 0.2f, r.width, r.height), t, st); }
            st.normal.textColor = c; GUI.Label(r, t, st);
        }

        void Vrid(Rect r, Texture t, float grader, Color c)
        {
            var m = GUI.matrix; GUIUtility.RotateAroundPivot(grader, r.center); Yta(r, t, c); GUI.matrix = m;
        }

        void Streck(Vector2 a, Vector2 b, float tj, Color c)
        {
            Vector2 d = b - a; float l = d.magnitude; if (l < 0.5f) return;
            var m = GUI.matrix; GUIUtility.RotateAroundPivot(Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg, a);
            Yta(new Rect(a.x, a.y - tj * 0.5f, l, tj), vit, c); GUI.matrix = m;
        }

        /// <summary>Sant den bildruta ett finger landar på knappen (fungerar även när båda tummarna är upptagna).</summary>
        bool Knapp(Rect r, string t, bool vald = false, float storlek = 2.6f)
        {
            s.Tummar.Upptaget.Add(r);
            Ruta(r, vald ? Gul : Mork); Text(r, t, storlek, vald ? Svart : Color.white, TextAnchor.MiddleCenter, !vald);
            foreach (var p in s.Tummar.Nya) if (r.Contains(p)) return true;
            return false;
        }

        // ---------------------------------------------------------------- sidorna

        public void Rita()
        {
            W = Screen.width; H = Screen.height; u = H / 100f;
            if (st == null) st = new GUIStyle(GUI.skin.label) { fontStyle = FontStyle.Bold, wordWrap = false, clipping = TextClipping.Overflow };
            s.Tummar.Upptaget.Clear();
            switch (s.Lag)
            {
                case Spel.Lagen.Kor: Korning(); break;
                case Spel.Lagen.Paus: Paus(); break;
                case Spel.Lagen.Repris: if (!s.Repris.GomAllt) ReprisVy(); break;
                default: Resultat(); break;
            }
        }

        void Korning()
        {
            var d = s.Jag; var f = d.Fys; float t = s.Tid;
            Markering();

            // Farten och vad den beror på
            Text(new Rect(u * 3f, u * 1.5f, u * 22f, u * 11f), f.FartKnop.ToString("0"), 11f, Color.white, TextAnchor.MiddleLeft);
            Text(new Rect(u * 17f, u * 6.5f, u * 20f, u * 4f), "KNOP", 2.6f, Color.white, TextAnchor.MiddleLeft);
            float twa = Mathf.Abs(Mathf.DeltaAngle(Mathf.Atan2(-Vind.Vid(f.Pos, t).x, -Vind.Vid(f.Pos, t).z) * Mathf.Rad2Deg, f.Kurs));
            Matare(0, "KITE", KiteVarde(f)); Matare(1, "VINKEL", VinkelVarde(twa)); Matare(2, "FLYT", f.Hojd > 0.3f ? f.Flyt : 0f);
            Text(new Rect(u * 3f, u * 24.5f, u * 34f, u * 3.5f), $"{twa:0}° MOT VINDEN", 2.2f, new Color(1f, 1f, 1f, 0.85f), TextAnchor.MiddleLeft);

            // Klockan och nästa uppgift
            var mitt = new Rect(W * 0.5f - u * 34f, u * 2f, u * 68f, u * 14f);
            if (t < 0f)
            {
                Text(new Rect(mitt.x, mitt.y, mitt.width, u * 9f), $"START OM {-t:0.0}", t > -10f ? 7.5f : 6f, t > -10f ? Gul : Color.white);
                Text(new Rect(mitt.x, mitt.y + u * 8.5f, mitt.width, u * 4f), TillLinjen(f, t), 2.6f, Color.white);
            }
            else
            {
                Text(new Rect(mitt.x, mitt.y, mitt.width, u * 6f), Klocka(d.IMal ? d.MalTid : t), 4.6f, Color.white);
                bool tjuv = d.Moment == 0 && f.Pos.z > 0.5f;
                Text(new Rect(mitt.x, mitt.y + u * 5.8f, mitt.width, u * 4.5f), tjuv ? "TJUVSTART – VÄND NER BAKOM LINJEN" : d.IMal ? "I MÅL!" : Bana.Moment[d.Moment].text, 3.1f, tjuv ? Rod : Gul);
                int plats = 1 + s.Deltagare.Count(q => q.Ordning() > d.Ordning());
                Text(new Rect(mitt.x, mitt.y + u * 10.3f, mitt.width, u * 3.5f), $"PLATS {plats} AV {s.Deltagare.Count}", 2.3f, Color.white);
            }
            if (t - d.MeddelandeTid < 3f && d.Meddelande != null) Text(new Rect(0f, H * 0.24f, W, u * 8f), d.Meddelande, 5f, Gul);

            if (f.KiteIVattnet) Text(new Rect(0f, H * 0.36f, W, u * 7f), "KITEN I VATTNET – DEN LYFTER SNART", 4f, Rod);
            else if (f.Stall) Text(new Rect(0f, H * 0.36f, W, u * 7f), "BACKSTALL – SLÄPP BOMMEN", 4.4f, Mathf.Repeat(Time.unscaledTime, 0.5f) < 0.3f ? Rod : Color.white);

            // Knapparna
            float b = u * 17f, h = u * 8f, x = W - b - u * 2.5f;
            if (Knapp(new Rect(x, u * 2.5f, b, h), "PAUS")) s.Pausa();
            if (Knapp(new Rect(x - b - u * 1.5f, u * 2.5f, b, h), "REPRIS")) s.OppnaRepris();
            if (Knapp(new Rect(x, u * 12f, b, h), "KAMERA")) s.BytKamera();

            Karta(new Rect(W - u * 25f, u * 22f, u * 22.5f, u * 34f));
            Joystick(s.Tummar.Foil, Tummar.Bytt, "FOIL", false); Joystick(s.Tummar.Kite, !Tummar.Bytt, "KITE", true);
            Bom(f);
            if (Hjalplinjer.Pa && !d.IMal) Uppmaning(f);
        }

        /// <summary>En rad om vad man bör göra, och gröna pilar vid joystickarna åt det håll tummen ska.</summary>
        void Uppmaning(KiteFoilFysik f)
        {
            var v = s.Vag; if (v.Rad.Length == 0) return;
            if (!f.Stall) Text(new Rect(0f, H - u * 13f, W, u * 5f), v.Rad, 3f, v.RadBra ? Gron : v.Slag ? Gul : Color.white);
            float r = Tummar.Radie, puls = 0.6f + 0.4f * Mathf.Sin(Time.unscaledTime * 9f);
            void Pil(Tummar.Spak sp, bool hoger, float grader, Vector2 hall)
            {
                Vector2 c = (sp.finger >= 0 ? sp.mitt : new Vector2(hoger ? W - r * 1.75f : r * 1.75f, H - r * 1.6f)) + hall * r * 1.28f; float k = r * 0.28f;
                Vrid(new Rect(c.x - k, c.y - k, k * 2f, k * 2f), pil, grader, new Color(Gron.r, Gron.g, Gron.b, puls));
            }
            if (!v.KursOk) { bool h = Mathf.DeltaAngle(f.Kurs, v.Kurs) > 0f; Pil(s.Tummar.Foil, Tummar.Bytt, h ? 90f : -90f, new Vector2(h ? 1f : -1f, 0f)); }
            if (f.Stall) Pil(s.Tummar.Kite, !Tummar.Bytt, 0f, new Vector2(0f, -1f));
            else if (!v.KiteOk) { bool h = (v.KiteMal > f.Klocka) != Spel.KiteOmvand; Pil(s.Tummar.Kite, !Tummar.Bytt, h ? 90f : -90f, new Vector2(h ? 1f : -1f, 0f)); }
        }

        string TillLinjen(KiteFoilFysik f, float t)
        {
            if (f.Pos.z > 0f) return "DU ÄR ÖVER LINJEN – VÄND NER BAKOM DEN";
            if (f.Fart.z < 1f) return "KORSA LINJEN MED FULL FART NÄR KLOCKAN SLÅR NOLL";
            float tid = -f.Pos.z / f.Fart.z, skillnad = tid + t;
            return $"LINJEN OM {tid:0} s   " + (skillnad < -0.7f ? $"{-skillnad:0} s FÖR TIDIGT" : skillnad > 0.7f ? $"{skillnad:0} s FÖR SENT" : "PERFEKT!");
        }

        /// <summary>1 när kiten drar åt rätt håll och anfallsvinkeln är bra.</summary>
        static float KiteVarde(KiteFoilFysik f)
        {
            if (f.Stall || f.KiteIVattnet || f.Framdrift <= 0f) return 0.04f;
            return Mathf.Clamp01(1f - Mathf.Abs(f.Alfa - 11.5f) / 11f) * Mathf.InverseLerp(0.1f, 0.75f, Mathf.Abs(Mathf.Sin(f.Klocka * Mathf.Deg2Rad)));
        }
        static float VinkelVarde(float twa) => twa < 48f ? Mathf.InverseLerp(25f, 48f, twa) : twa > 138f ? Mathf.Lerp(1f, 0.2f, Mathf.InverseLerp(138f, 170f, twa)) : 1f;

        void Matare(int i, string namn, float v)
        {
            float y = u * (13.5f + i * 3.6f);
            Text(new Rect(u * 3f, y, u * 11f, u * 3.2f), namn, 1.9f, Color.white, TextAnchor.MiddleLeft);
            var r = new Rect(u * 14f, y + u * 0.9f, u * 18f, u * 1.4f);
            Yta(r, vit, Mork); Yta(new Rect(r.x, r.y, r.width * Mathf.Clamp01(v), r.height), vit, Color.Lerp(Rod, Gron, v));
        }

        static string Klocka(float t) => $"{(int)(t / 60f)}:{t % 60f:00.0}";

        void Joystick(Tummar.Spak sp, bool hoger, string namn, bool kite)
        {
            float r = Tummar.Radie; bool aktiv = sp.finger >= 0;
            Vector2 c = aktiv ? sp.mitt : new Vector2(hoger ? W - r * 1.75f : r * 1.75f, H - r * 1.6f);
            float a = aktiv ? 0.75f : 0.4f;
            Yta(new Rect(c.x - r, c.y - r, r * 2f, r * 2f), cirkel, new Color(0.04f, 0.1f, 0.15f, a * 0.4f)); Yta(new Rect(c.x - r, c.y - r, r * 2f, r * 2f), ring, new Color(1f, 1f, 1f, a));
            Vector2 k = aktiv ? c + Vector2.ClampMagnitude(sp.nu - sp.mitt, r) : c + sp.varde * r * 0.8f; float kr = r * 0.4f;
            if (kite)
            {
                // Spaken är en bom: röd vänster, blå höger. Den sida man drar i går neråt.
                var m = GUI.matrix; GUIUtility.RotateAroundPivot(sp.varde.x * 26f, k);
                float lb = r * 0.95f, tj = r * 0.17f, al = aktiv ? 1f : 0.8f; Color ro = AkarModell.BomRod, bl = AkarModell.BomBla; ro.a = bl.a = al;
                Ruta(new Rect(k.x - lb, k.y - tj, lb * 2f, tj * 2f), new Color(0.08f, 0.09f, 0.11f, al));
                Ruta(new Rect(k.x - lb - tj * 0.4f, k.y - tj * 1.35f, lb * 0.52f, tj * 2.7f), ro); Ruta(new Rect(k.x + lb * 0.48f + tj * 0.4f, k.y - tj * 1.35f, lb * 0.52f, tj * 2.7f), bl);
                Text(new Rect(k.x - r, k.y - tj, r * 2f, tj * 2f), namn, 1.7f, Color.white, TextAnchor.MiddleCenter, false);
                GUI.matrix = m;
            }
            else
            {
            Yta(new Rect(k.x - kr, k.y - kr, kr * 2f, kr * 2f), cirkel, new Color(1f, 1f, 1f, a));
            Text(new Rect(k.x - r, k.y - kr, r * 2f, kr * 2f), namn, 1.9f, new Color(0.05f, 0.09f, 0.12f, 0.9f), TextAnchor.MiddleCenter, false);
            }
            if (kite && !aktiv)
            {
                Text(new Rect(c.x - r, c.y - r * 0.93f, r * 2f, u * 3f), "SLÄPP", 1.7f, new Color(1f, 1f, 1f, 0.7f)); Text(new Rect(c.x - r, c.y + r * 0.93f - u * 3f, r * 2f, u * 3f), "DRA", 1.7f, new Color(1f, 1f, 1f, 0.7f));
            }
        }

        /// <summary>Bommens läge, längst ner i mitten.</summary>
        void Bom(KiteFoilFysik f)
        {
            float b = u * 36f; var r = new Rect(W * 0.5f - b * 0.5f, H - u * 5f, b, u * 1.6f);
            Yta(r, vit, Mork);
            Yta(new Rect(r.x + b * 0.675f, r.y, b * 0.325f, r.height), vit, new Color(1f, 0.32f, 0.22f, 0.55f));           // här börjar den stalla
            Yta(new Rect(r.x + b * 0.5f - u * 0.15f, r.y - u * 0.4f, u * 0.3f, r.height + u * 0.8f), vit, Color.white);
            float x = r.x + b * (f.BomNu + 1f) * 0.5f; Yta(new Rect(x - u * 1.3f, r.center.y - u * 1.3f, u * 2.6f, u * 2.6f), cirkel, f.Stall ? Rod : Gul);
            Text(new Rect(r.x - u * 14f, r.y - u, u * 13f, r.height + u * 2f), "SLÄPPT", 1.8f, Color.white, TextAnchor.MiddleRight); Text(new Rect(r.xMax + u, r.y - u, u * 13f, r.height + u * 2f), "INDRAGET", 1.8f, Color.white, TextAnchor.MiddleLeft);
        }

        /// <summary>Pilen till nästa märke. Ligger vid skärmkanten när märket är utanför bild.</summary>
        void Markering()
        {
            var d = s.Jag; if (d.IMal) return;
            Vector3 m = Bana.Moment[d.Moment].mal, p = s.Kam.WorldToScreenPoint(m + Vector3.up * 5.5f);
            float av = Vector3.Distance(d.Nu.pos, m);
            bool bakom = p.z < 0f; float x = bakom ? (Vector3.Dot(m - s.Kam.transform.position, s.Kam.transform.right) > 0f ? W : 0f) : p.x;
            float y = bakom ? H * 0.5f : H - p.y, kant = u * 6f;
            bool ute = x < kant || x > W - kant;
            x = Mathf.Clamp(x, kant, W - kant); y = Mathf.Clamp(y, H * 0.3f, H * 0.62f);
            Vrid(new Rect(x - u * 2f, y - u * 2f, u * 4f, u * 4f), pil, ute ? (x < W * 0.5f ? -90f : 90f) : 180f, Gul);
            float tx = ute ? (x < W * 0.5f ? x + u * 9f : x - u * 9f) : x;
            Text(new Rect(tx - u * 12f, ute ? y - u * 2f : y - u * 6f, u * 24f, u * 4f), $"{av:0} m", 2.4f, Color.white);
        }

        void Karta(Rect r)
        {
            Ruta(r, new Color(0.04f, 0.1f, 0.15f, 0.5f));
            const float x0 = -190f, x1 = 190f, z0 = -125f, z1 = 570f;
            Vector2 P(Vector3 v) => new Vector2(Mathf.Lerp(r.x + u, r.xMax - u, (v.x - x0) / (x1 - x0)), Mathf.Lerp(r.yMax - u, r.y + u * 4.5f, (v.z - z0) / (z1 - z0)));
            void Prick(Vector3 v, float st, Color c) { var p = P(v); Yta(new Rect(p.x - st * u, p.y - st * u, st * 2f * u, st * 2f * u), cirkel, c); }
            Vector3 w = Vind.Vid(s.Jag.Nu.pos, s.Tid);
            Vrid(new Rect(r.center.x - u * 7.5f, r.y + u * 0.8f, u * 3.2f, u * 3.2f), pil, Mathf.Atan2(w.x, w.z) * Mathf.Rad2Deg, new Color(0.6f, 0.9f, 1f));
            Text(new Rect(r.center.x - u * 3.5f, r.y + u * 0.6f, u * 14f, u * 3.6f), $"{w.magnitude * Vind.MsTillKnop:0} KNOP", 2f, Color.white, TextAnchor.MiddleLeft);
            var linje = new Color(1f, 1f, 1f, 0.55f);
            Streck(P(Bana.M5), P(Bana.Startbat), u * 0.25f, linje); Streck(P(Bana.Startbat), P(Bana.Malboj), u * 0.25f, linje); Streck(P(Bana.S2), P(Bana.B2), u * 0.2f, linje);
            var d = s.Jag; 
            if (!d.IMal && Hjalplinjer.Pa) for (int i = 0; i + 1 < s.Vag.Vag.Count; i++) Streck(P(s.Vag.Vag[i]), P(s.Vag.Vag[i + 1]), u * 0.3f, new Color(0.3f, 1f, 0.5f, 0.75f));
            Color gul = new Color(1f, 0.85f, 0.15f), or = new Color(1f, 0.45f, 0.15f);
            Prick(Bana.M1, 0.9f, gul); Prick(Bana.S2, 0.75f, gul); Prick(Bana.B2, 0.75f, gul); Prick(Bana.M5, 0.75f, or); Prick(Bana.Malboj, 0.75f, or); Prick(Bana.Startbat, 0.9f, Color.white);
            for (int i = s.Deltagare.Count - 1; i > 0; i--) Prick(s.Deltagare[i].Nu.pos, 0.6f, AkarModell.Paletter[i].kite);
            var j = P(d.Nu.pos); Vrid(new Rect(j.x - u * 1.5f, j.y - u * 1.5f, u * 3f, u * 3f), pil, d.Nu.kurs, Color.white);
        }

        bool vaderSida;
        void Paus()
        {
            if (vaderSida) { Vadersida(); return; }
            Yta(new Rect(0f, 0f, W, H), vit, new Color(0.02f, 0.07f, 0.12f, 0.55f));
            Text(new Rect(0f, u * 6f, W, u * 10f), "FOIL FORCE: FULL SEND", 6.5f, Color.white);
            float b = u * 62f, h = u * 9f, x = W * 0.5f - b * 0.5f, y = u * 20f, g = u * 1.8f, halv = (b - g) * 0.5f;
            if (Knapp(new Rect(x, y, b, h), "FORTSÄTT", true, 3.4f)) s.Fortsatt();
            y += h + g; if (Knapp(new Rect(x, y, halv, h), "REPRIS")) s.OppnaRepris(); if (Knapp(new Rect(x + halv + g, y, halv, h), "OM START")) s.OmStart();
            y += h + g; if (Knapp(new Rect(x, y, b, h), "KAMERA: " + Kameror.Namn[s.Vinkel])) s.BytKamera();
            y += h + g; if (Knapp(new Rect(x, y, b, h), Tummar.Bytt ? "TUMMAR: KITE VÄNSTER, FOIL HÖGER" : "TUMMAR: FOIL VÄNSTER, KITE HÖGER")) s.BytTummar();
            y += h + g; if (Knapp(new Rect(x, y, halv, h), Hjalplinjer.Pa ? "HJÄLPLINJER: PÅ" : "HJÄLPLINJER: AV", false, 2.2f)) s.BytHjalp(); if (Knapp(new Rect(x + halv + g, y, halv, h), Spel.KiteOmvand ? "KITESTYRNING: OMVÄND" : "KITESTYRNING: NORMAL", false, 2.2f)) s.BytKitestyrning();
            y += h + g; if (Knapp(new Rect(x, y, b, h), "VÄDER, VIND OCH ÅRSTID")) vaderSida = true;
            Text(new Rect(0f, y + h + u, W, u * 4f), "Datorn: A/D foil, pilarna kite och bom, C kamera, P repris, R om start, U årstid, I tid på dygnet, O väder", 1.8f, new Color(1f, 1f, 1f, 0.75f));
        }

        /// <summary>Väljer man något ser man det direkt bakom knapparna.</summary>
        void Vadersida()
        {
            float b = u * 92f, h = u * 7.5f, x = W * 0.5f - b * 0.5f, y = u * 30f, g = u * 1.4f, kb = (b - 4f * g - u * 18f) / 4f;
            int Rad(string namn, string[] val, int nu)
            {
                int ut = -1; Text(new Rect(x, y, u * 18f, h), namn, 2.3f, Color.white, TextAnchor.MiddleLeft);
                for (int i = 0; i < val.Length; i++) if (Knapp(new Rect(x + u * 18f + g + i * (kb + g), y, kb, h), val[i], i == nu, 2.1f)) ut = i;
                y += h + g; return ut;
            }
            int a = (int)Stamning.Arstid, d = (int)Stamning.Dygn, v = (int)Stamning.Vader, n;
            if ((n = Rad("ÅRSTID", Stamning.ArstidNamn, a)) >= 0) s.SattVader(n, d, v);
            if ((n = Rad("TID", Stamning.DygnNamn, d)) >= 0) s.SattVader(a, n, v);
            if ((n = Rad("VÄDER", Stamning.VaderNamn, v)) >= 0) s.SattVader(a, d, n);
            int vi = -1; for (int i = 0; i < Vindar.Length; i++) if (Mathf.Abs(Vind.Knop - Vindar[i]) < 0.5f) vi = i;
            if ((n = Rad("VIND", VindNamn, vi)) >= 0 && n != vi) { vaderSida = false; s.SattVind(Vindar[n]); return; }
            y += g; float tre = (b - 2f * g) / 3f;
            if (Knapp(new Rect(x, y, tre, h), "SLUMPA", false, 2.3f)) s.SlumpaVader();
            if (Knapp(new Rect(x + tre + g, y, tre, h), Hav.Spegling ? "SPEGLING: PÅ" : "SPEGLING: AV", false, 2.3f)) s.BytSpegling();
            if (Knapp(new Rect(x + 2f * (tre + g), y, tre, h), "KLAR", true, 2.6f)) vaderSida = false;
            Text(new Rect(0f, y + h + u * 0.6f, W, u * 4f), "Byter du vind börjar racet om", 1.8f, new Color(1f, 1f, 1f, 0.85f));
        }
        static readonly float[] Vindar = { 10f, 14f, 18f, 24f }; static readonly string[] VindNamn = { "10 KNOP", "14 KNOP", "18 KNOP", "24 KNOP" };

        void ReprisVy()
        {
            var r = s.Repris; var ins = s.Inspelning;
            if (Time.unscaledTime - r.TextTid < 4f) Text(new Rect(0f, u * 14f, W, u * 4f), r.Text, 2.2f, Gul);
            if (!r.Knappar) return;
            Text(new Rect(u * 3f, u * 3f, u * 60f, u * 5f), "REPRIS", 4f, Color.white, TextAnchor.MiddleLeft);
            float bak = ins.TMax - r.Markor; Text(new Rect(u * 21f, u * 3.4f, u * 40f, u * 5f), bak < 0.05f ? "NU" : $"−{bak:0.0} s", 2.8f, Gul, TextAnchor.MiddleLeft);
            float b = u * 17f, h = u * 8f;
            if (Knapp(new Rect(W - b - u * 2.5f, u * 2.5f, b, h), "KLAR", true)) { s.StangRepris(); return; }
            if (Knapp(new Rect(W - 2f * b - u * 4f, u * 2.5f, b, h), "FOTO")) s.Foto();
            if (Knapp(new Rect(W - 3.4f * b - u * 5.5f, u * 2.5f, b * 1.4f, h), "FÖLJ: " + s.Deltagare[r.Folj].Namn)) r.BytAkare();

            int n = Kameror.Namn.Length; float g = u, cb = Mathf.Min(u * 20f, (W - u * 6f - g * (n - 1)) / n), x = W * 0.5f - (cb * n + g * (n - 1)) * 0.5f, y = H - u * 31f;
            for (int i = 0; i < n; i++) if (Knapp(new Rect(x + i * (cb + g), y, cb, u * 6.5f), Kameror.Namn[i], r.Vinkel == i, 1.9f)) r.ValjVinkel(i);
            y += u * 8.5f; float k = u * 15f; x = W * 0.5f - (k * 4f + g * 3f) * 0.5f;
            if (Knapp(new Rect(x, y, k, h), "−3 s")) r.Hoppa(r.Markor - 3f); x += k + g;
            if (Knapp(new Rect(x, y, k, h), r.Spelar ? "PAUSA" : "SPELA", true)) r.SpelaPaus(); x += k + g;
            if (Knapp(new Rect(x, y, k, h), "+3 s")) r.Hoppa(r.Markor + 3f); x += k + g;
            if (Knapp(new Rect(x, y, k, h), Repris.FartNamn[r.Fart], r.Fart > 0)) r.BytFart();

            // Tidslinjen med märken
            var l = new Rect(u * 8f, H - u * 8f, W - u * 16f, u * 1.4f); r.Tidslinje = new Rect(l.x, l.y - u * 3.5f, l.width, u * 8f);
            Yta(l, vit, Mork); float span = Mathf.Max(0.1f, ins.Langd), kx = l.x + l.width * (r.Markor - ins.TMin) / span;
            Yta(new Rect(l.x, l.y, kx - l.x, l.height), vit, new Color(1f, 1f, 1f, 0.7f));
            foreach (var m in ins.Markorer)
            {
                float mx = l.x + l.width * (m.tid - ins.TMin) / span; Yta(new Rect(mx - u * 0.2f, l.y - u, u * 0.4f, l.height + u * 2f), vit, Gul);
                if (m.namn.Length > 0) Text(new Rect(mx - u * 8f, l.y + u * 2.2f, u * 16f, u * 3f), m.namn, 1.6f, Gul);
            }
            Yta(new Rect(kx - u * 1.7f, l.center.y - u * 1.7f, u * 3.4f, u * 3.4f), cirkel, Color.white);
            Text(new Rect(0f, H - u * 36f, W, u * 3.5f), "Dra på bilden för fri kamera, nyp eller hjulet zoomar, tryck på bilden för att gömma knapparna", 1.8f, new Color(1f, 1f, 1f, 0.8f));
        }

        void Resultat()
        {
            Yta(new Rect(0f, 0f, W, H), vit, new Color(0.02f, 0.07f, 0.12f, 0.5f));
            var lista = s.Deltagare.OrderByDescending(d => d.Ordning()).ToList();
            Text(new Rect(0f, u * 6f, W, u * 10f), $"DU KOM {Plats(lista.IndexOf(s.Jag) + 1)}", 7f, Gul);
            float b = u * 106f, x = W * 0.5f - b * 0.5f, y = u * 20f;
            void Rad(string a, string t, string st, string sf, string top, Color c)
            {
                Text(new Rect(x + u * 2f, y, u * 30f, u * 6f), a, 2.6f, c, TextAnchor.MiddleLeft); Text(new Rect(x + u * 34f, y, u * 16f, u * 6f), t, 2.6f, c, TextAnchor.MiddleRight);
                Text(new Rect(x + u * 50f, y, u * 18f, u * 6f), st, 2.6f, c, TextAnchor.MiddleRight); Text(new Rect(x + u * 68f, y, u * 18f, u * 6f), sf, 2.6f, c, TextAnchor.MiddleRight); Text(new Rect(x + u * 86f, y, u * 18f, u * 6f), top, 2.6f, c, TextAnchor.MiddleRight);
            }
            Ruta(new Rect(x, y, b, u * 52f), Mork);
            Rad("", "TID", "START", "STARTFART", "TOPPFART", new Color(1f, 1f, 1f, 0.7f)); y += u * 7f; int i = 1;
            foreach (var d in lista) { Rad($"{i++}  {d.Namn}", d.IMal ? Klocka(d.MalTid) : "på banan", d.Startat ? $"+{d.StartTid:0.0} s" : "–", d.Startat ? $"{d.StartFart:0} kn" : "–", $"{d.ToppFart:0} kn", d == s.Jag ? Gul : Color.white); y += u * 7f; }
            float kb = u * 34f; if (Knapp(new Rect(W * 0.5f - kb - u, H - u * 20f, kb, u * 10f), "REPRIS")) s.OppnaRepris();
            if (Knapp(new Rect(W * 0.5f + u, H - u * 20f, kb, u * 10f), "KÖR IGEN", true)) s.OmStart();
        }
        static string Plats(int n) => n == 1 ? "ETTA" : n == 2 ? "TVÅA" : n == 3 ? "TREA" : n == 4 ? "FYRA" : n == 5 ? "FEMMA" : "SEXA";
    }
}
