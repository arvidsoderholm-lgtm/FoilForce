using UnityEngine;

namespace FoilForce
{
    /// <summary>Vatten, himmel, ljus, bojar, startbåt och följebåtar.</summary>
    public class Varld
    {
        public readonly Transform Rot;
        public readonly Transform[] Foljebatar = new Transform[2];
        readonly Transform vatten, himmel;
        readonly Transform[] bojar;
        readonly Transform startbat;
        readonly Transform[] flaggor;

        public static readonly Color Horisont = Bygge.Farg(0xCFE6F0);

        public Varld(Transform foralder)
        {
            Rot = new GameObject("Värld").transform; Rot.SetParent(foralder, false);

            var sol = new GameObject("Sol").AddComponent<Light>();
            sol.transform.SetParent(Rot, false); sol.type = LightType.Directional; sol.transform.rotation = Quaternion.Euler(42f, 215f, 0f);
            sol.intensity = 1.15f; sol.color = Bygge.Farg(0xFFF3DC); sol.shadows = LightShadows.Soft;
            RenderSettings.sun = sol; RenderSettings.skybox = null;
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat; RenderSettings.ambientLight = Bygge.Farg(0x8FB0C4);
            RenderSettings.fog = true; RenderSettings.fogMode = FogMode.Linear; RenderSettings.fogColor = Horisont;
            RenderSettings.fogStartDistance = 350f; RenderSettings.fogEndDistance = 2300f;

            // Vattnet: en enda stor yta som följer med kameran. Mönstret ligger fast i världen (shadern räknar på plats).
            var b = new Bygge(); const float S = 2600f;
            b.Fyr(new Vector3(-S, 0f, -S), new Vector3(S, 0f, -S), new Vector3(S, 0f, S), new Vector3(-S, 0f, S), Color.white, Vector3.down);
            var v = b.Objekt("Vatten", Rot); v.GetComponent<MeshRenderer>().sharedMaterial = Bygge.Material("Vatten"); vatten = v.transform;
            v.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            himmel = Himmel(); Kust();

            Color gul = Bygge.Farg(0xFFD21A), orange = Bygge.Farg(0xFF6A1F);
            bojar = new[] { Boj("Märke 1 och 3", Bana.M1, gul, 1.25f), Boj("2S", Bana.S2, gul, 1f), Boj("2B", Bana.B2, gul, 1f), Boj("Märke 5", Bana.M5, orange, 1f), Boj("Målboj", Bana.Malboj, orange, 1f) };
            startbat = Startbat();
            flaggor = new[] { Flagga(startbat, new Vector3(0f, 7.4f, 0.6f), 1.5f, orange), Flagga(startbat, new Vector3(0f, 5.9f, 0.6f), 1.2f, Bygge.Farg(0x2D6FD0)) };
            for (int i = 0; i < Foljebatar.Length; i++) Foljebatar[i] = Rib(i == 0 ? Bygge.Farg(0xE9552B) : Bygge.Farg(0xF2C230));
        }

        Transform Himmel()
        {
            var b = new Bygge();
            Color topp = Bygge.Farg(0x3E8FCB);
            float[] hojd = { -3f, 2f, 8f, 18f, 35f, 60f, 89f };
            for (int i = 0; i + 1 < hojd.Length; i++)
                for (int j = 0; j < 24; j++)
                {
                    Vector3 P(float h, int k) { float a = k * Mathf.PI / 12f, e = h * Mathf.Deg2Rad; return new Vector3(Mathf.Cos(a) * Mathf.Cos(e), Mathf.Sin(e), Mathf.Sin(a) * Mathf.Cos(e)) * 900f; }
                    Color c = Color.Lerp(Horisont, topp, Mathf.Pow(Mathf.Clamp01((hojd[i] + hojd[i + 1]) * 0.5f / 60f), 0.6f));
                    b.Fyr(P(hojd[i], j), P(hojd[i], j + 1), P(hojd[i + 1], j + 1), P(hojd[i + 1], j), c, Vector3.zero);
                }
            // Några moln
            for (int i = 0; i < 9; i++)
            {
                float a = i * 0.71f + 0.3f, r = 820f; Vector3 c = new Vector3(Mathf.Cos(a) * r, 95f + 37f * (i % 4), Mathf.Sin(a) * r);
                for (int k = 0; k < 3; k++) b.Svarv(c + new Vector3(-Mathf.Sin(a), 0f, Mathf.Cos(a)) * ((k - 1) * 38f), new[] { new Vector2(34f, 0f), new Vector2(30f, 9f + k % 2 * 5f), new Vector2(9f, 18f + k % 2 * 7f) }, 7, Bygge.Farg(0xF4F9FB), Color.white);
            }
            var g = b.Objekt("Himmel", Rot); var mr = g.GetComponent<MeshRenderer>();
            mr.sharedMaterial = Bygge.Material("Himmel"); mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return g.transform;
        }

        /// <summary>Låga öar vid horisonten så att man kan orientera sig.</summary>
        void Kust()
        {
            var b = new Bygge();
            for (int i = 0; i < 16; i++)
            {
                float a = (i * 0.21f + (i % 3) * 0.06f) - 0.35f, r = 1500f + 130f * (i % 4); float br = 90f + 45f * (i % 5), h = 16f + 12f * (i * 7 % 5);
                Vector3 c = new Vector3(Mathf.Cos(a) * r, -2f, 250f + Mathf.Sin(a) * r);
                b.Svarv(c, new[] { new Vector2(br, 0f), new Vector2(br * 0.93f, 7f), new Vector2(br * 0.55f, h * 0.8f), new Vector2(br * 0.12f, h) }, 7, Bygge.Farg(0x9A9486), Bygge.Farg(0x5F7F58), Bygge.Farg(0x4D6E4C));
            }
            b.Objekt("Kust", Rot);
        }

        Transform Boj(string namn, Vector3 p, Color c, float skala)
        {
            var b = new Bygge();
            b.Svarv(Vector3.zero, new[] { new Vector2(0.95f, -0.5f), new Vector2(1.2f, 0f), new Vector2(1.15f, 1.5f), new Vector2(1.1f, 2.1f), new Vector2(1.02f, 3.2f), new Vector2(0.75f, 3.5f) }, 10, c, c, Bygge.Farg(0xF7F7F2), c, c);
            var t = b.Objekt(namn, Rot).transform; t.position = p; t.localScale = Vector3.one * skala;
            return t;
        }

        static void Skrov(Bygge b, float langd, float halv, float hojd, Color sida, Color dack)
        {
            var z = new[] { -0.5f, -0.2f, 0.15f, 0.36f, 0.5f }; var w = new[] { 0.9f, 1f, 0.95f, 0.6f, 0.05f };
            var r = new System.Collections.Generic.List<Vector3[]>();
            for (int i = 0; i < z.Length; i++)
            {
                float h = hojd * (1f + Mathf.Max(0f, z[i]) * 0.5f), x = halv * w[i], zz = z[i] * langd;
                r.Add(new[] { new Vector3(-x, h, zz), new Vector3(x, h, zz), new Vector3(x * 0.8f, 0f, zz * 0.97f), new Vector3(0f, -0.45f, zz * 0.92f), new Vector3(-x * 0.8f, 0f, zz * 0.97f) });
            }
            b.Ringar(r, new[] { sida });
            b.Lada(new Vector3(0f, hojd + 0.02f, -langd * 0.1f), new Vector3(halv * 1.6f, 0.05f, langd * 0.72f), dack);
        }

        Transform Startbat()
        {
            var b = new Bygge(); Color vit = Bygge.Farg(0xF3F3EE), glas = Bygge.Farg(0x25323C);
            Skrov(b, 10f, 1.7f, 1.1f, vit, Bygge.Farg(0xC9A878));
            b.Lada(new Vector3(0f, 1.95f, 0.5f), new Vector3(2.3f, 1.7f, 3.2f), vit);
            b.Lada(new Vector3(0f, 2.25f, 0.5f), new Vector3(2.36f, 0.6f, 3.26f), glas);
            b.Lada(new Vector3(0f, 2.88f, 0.4f), new Vector3(2.6f, 0.14f, 3.7f), Bygge.Farg(0x2D6FD0));
            b.Lada(new Vector3(0f, 5.2f, 0.6f), new Vector3(0.1f, 4.8f, 0.1f), Bygge.Farg(0xB9BEC4));
            b.Lada(new Vector3(0f, 0.55f, 0f), new Vector3(3.46f, 0.18f, 6f), Bygge.Farg(0xFF6A1F));
            for (int i = 0; i < 2; i++) Figur(b, new Vector3(i == 0 ? -0.6f : 0.6f, 1.15f, -2.3f - i * 0.6f), i == 0 ? Bygge.Farg(0xFFD21A) : Bygge.Farg(0xE9552B));
            var t = b.Objekt("Startbåt", Rot).transform; t.position = Bana.Startbat; t.rotation = Quaternion.Euler(0f, -90f, 0f);
            return t;
        }

        static void Figur(Bygge b, Vector3 p, Color jacka)
        {
            b.Lada(p + new Vector3(0f, 0.4f, 0f), new Vector3(0.3f, 0.8f, 0.22f), Bygge.Farg(0x2A3140));
            b.Lada(p + new Vector3(0f, 1.1f, 0f), new Vector3(0.46f, 0.6f, 0.28f), jacka);
            b.Svarv(p + new Vector3(0f, 1.42f, 0f), new[] { new Vector2(0.08f, 0f), new Vector2(0.13f, 0.1f), new Vector2(0.08f, 0.26f) }, 7, Bygge.Farg(0xC98B63));
        }

        Transform Rib(Color c)
        {
            var b = new Bygge(); Color gra = Bygge.Farg(0x3C424B);
            Skrov(b, 5.6f, 0.85f, 0.35f, gra, Bygge.Farg(0x565D67));
            for (int s = -1; s <= 1; s += 2)
            {
                b.Lada(new Vector3(s * 0.95f, 0.42f, -0.5f), new Vector3(0.42f, 0.42f, 4.2f), c);
                b.Fyr(new Vector3(s * 1.16f, 0.62f, 1.6f), new Vector3(s * 0.74f, 0.62f, 1.6f), new Vector3(0f, 0.8f, 2.9f), new Vector3(s * 0.1f, 0.75f, 3f), c, Vector3.zero);
                b.Fyr(new Vector3(s * 1.16f, 0.62f, 1.6f), new Vector3(s * 1.16f, 0.2f, 1.6f), new Vector3(s * 0.1f, 0.4f, 3f), new Vector3(s * 0.1f, 0.75f, 3f), c, Vector3.zero);
            }
            b.Lada(new Vector3(0f, 0.85f, 0.1f), new Vector3(0.7f, 0.9f, 0.5f), Bygge.Farg(0xF0F0EC));
            b.Lada(new Vector3(0f, 1.4f, 0.28f), new Vector3(0.66f, 0.35f, 0.05f), Bygge.Farg(0x25323C));
            b.Lada(new Vector3(0f, 0.75f, -2.75f), new Vector3(0.4f, 0.9f, 0.45f), Bygge.Farg(0x1B1D22));
            Figur(b, new Vector3(0f, 0.4f, -0.5f), Bygge.Farg(0xE03A2C));
            return b.Objekt("Följebåt", Rot).transform;
        }

        Transform Flagga(Transform foralder, Vector3 p, float l, Color c)
        {
            var b = new Bygge();
            b.Lada(new Vector3(0f, 0f, l * 0.5f), new Vector3(0.03f, l * 0.6f, l), c);
            var t = b.Objekt("Flagga", null).transform; t.SetParent(foralder, false); t.localPosition = p;
            return t;
        }

        public void Uppdatera(Vector3 kamera, Lage[] foljebatar, float tid)
        {
            vatten.position = new Vector3(kamera.x, 0f, kamera.z);
            himmel.position = new Vector3(kamera.x, 0f, kamera.z);
            for (int i = 0; i < Foljebatar.Length; i++)
            {
                float v = foljebatar[i].fartV.magnitude;
                Foljebatar[i].position = foljebatar[i].pos + Vector3.up * (0.05f + 0.02f * v);
                Foljebatar[i].rotation = Quaternion.Euler(-Mathf.Min(7f, v * 0.7f), foljebatar[i].kurs, 0f);
            }
            for (int i = 0; i < bojar.Length; i++) bojar[i].rotation = Quaternion.Euler(Mathf.Sin(tid * 1.3f + i) * 2.5f - 2f, 0f, Mathf.Sin(tid * 1.1f + i * 2f) * 2.5f);
            Vector3 w = Vind.Vid(startbat.position, tid);
            for (int i = 0; i < flaggor.Length; i++) flaggor[i].rotation = Quaternion.LookRotation(w.normalized) * Quaternion.Euler(0f, Mathf.Sin(tid * 7f + i) * 9f, 0f);
            Bygge.Material("Vatten").SetFloat("_Tid", tid);
        }
    }
}
