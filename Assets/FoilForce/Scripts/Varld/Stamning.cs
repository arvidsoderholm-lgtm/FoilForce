using UnityEngine;

namespace FoilForce
{
    public enum Arstid { Var, Sommar, Host, Vinter }
    public enum Dygn { Morgon, Dag, Kvall, Natt }
    public enum Vaderlek { Sol, Molnigt, Dimma, Regn }

    /// <summary>
    /// Ljus, himmel, dis och vattenfärg. Grunden är tiden på dygnet (färgerna kommer från stämningarna i Speedo Mopeedo:
    /// Tidig morgon, Augustieftermiddag, Gyllene timmen). Vädret lägger sig ovanpå och årstiden justerar solen och vattnet.
    /// </summary>
    public static class Stamning
    {
        public static Arstid Arstid = Arstid.Sommar; public static Dygn Dygn = Dygn.Dag; public static Vaderlek Vader = Vaderlek.Sol;
        public static readonly string[] ArstidNamn = { "VÅR", "SOMMAR", "HÖST", "VINTER" }, DygnNamn = { "MORGON", "DAG", "KVÄLL", "NATT" }, VaderNamn = { "SOL", "MOLNIGT", "DIMMA", "REGN" };

        /// <summary>Skummets och stänkets färg i det här ljuset.</summary>
        public static Color Skum { get; private set; } = Color.white;
        /// <summary>0–1. På vintern faller det som snö.</summary>
        public static float Nederbord => Vader == Vaderlek.Regn ? 1f : 0f;
        public static bool Sno => Arstid == Arstid.Vinter;

        struct Grund
        {
            public float hojd, rikt, styrka, glod, moln, stjarnor, d0, d1; public Color sol, topp, hor, moln1, moln2, ljus, djup, grunt, skum;
            public static Grund Blanda(Grund a, Grund b, float k)
            {
                a.styrka = Mathf.Lerp(a.styrka, b.styrka, k); a.glod = Mathf.Lerp(a.glod, b.glod, k); a.moln = Mathf.Lerp(a.moln, b.moln, k);
                a.sol = Color.Lerp(a.sol, b.sol, k); a.topp = Color.Lerp(a.topp, b.topp, k); a.hor = Color.Lerp(a.hor, b.hor, k); a.moln1 = Color.Lerp(a.moln1, b.moln1, k); a.moln2 = Color.Lerp(a.moln2, b.moln2, k);
                a.ljus = Color.Lerp(a.ljus, b.ljus, k); a.djup = Color.Lerp(a.djup, b.djup, k); a.grunt = Color.Lerp(a.grunt, b.grunt, k); a.skum = Color.Lerp(a.skum, b.skum, k);
                return a;
            }
        }
        static Color H(int rgb) => Bygge.Farg(rgb);
        static Color Ganger(Color c, float f) => new Color(c.r * f, c.g * f, c.b * f, 1f);
        static float Ljushet(Color c) => c.r * 0.3f + c.g * 0.59f + c.b * 0.11f;

        static Grund Tid(Dygn d)
        {
            switch (d)
            {
                case Dygn.Morgon: return new Grund { hojd = 9f, rikt = 62f, styrka = 0.8f, glod = 0.9f, moln = 0.28f, d0 = 160f, d1 = 1500f, sol = H(0xFFD1A0), topp = H(0x6A93CC), hor = H(0xE8D9CC), moln1 = H(0xFFF0E0), moln2 = H(0xA6ADBF), ljus = H(0x8D9DB6), djup = H(0x12405A), grunt = H(0x4AA3A4), skum = H(0xFFF1E4) };
                case Dygn.Kvall: return new Grund { hojd = 8f, rikt = 292f, styrka = 1.1f, glod = 1.2f, moln = 0.34f, d0 = 250f, d1 = 1900f, sol = H(0xFFA45A), topp = H(0x3A4F7A), hor = H(0xFFB070), moln1 = H(0xFFB89A), moln2 = H(0x6A5A80), ljus = H(0x8C86A0), djup = H(0x16324A), grunt = H(0x3C7F86), skum = H(0xFFE0CA) };
                case Dygn.Natt: return new Grund { hojd = 34f, rikt = 40f, styrka = 0.34f, glod = 0.16f, moln = 0.26f, stjarnor = 1f, d0 = 180f, d1 = 1600f, sol = H(0x9FB4D8), topp = H(0x070C20), hor = H(0x22324E), moln1 = H(0x2A3750), moln2 = H(0x141C2E), ljus = H(0x3E4C68), djup = H(0x04121E), grunt = H(0x0F3442), skum = H(0x7C90A6) };
                default: return new Grund { hojd = 40f, rikt = 222f, styrka = 1.15f, glod = 0.35f, moln = 0.34f, d0 = 400f, d1 = 2400f, sol = H(0xFFEFD2), topp = H(0x3A78C8), hor = H(0xCFE2EC), moln1 = H(0xFFFFFA), moln2 = H(0xB3BCCC), ljus = H(0x93AEC2), djup = H(0x0A4463), grunt = H(0x2FAAAA), skum = H(0xF6FBFD) };
            }
        }

        /// <summary>Sätter allt: solen, ljuset, dimman och färgerna i shadern.</summary>
        public static void Satt(Light sol, Camera kam)
        {
            Grund g = Tid(Dygn);
            float ljus = Mathf.Lerp(Ljushet(g.hor), Ljushet(g.topp), 0.5f);
            // Årstiden: låg sol på vintern, klar turkos på sommaren, mörkare och gråare vatten på hösten
            float hojd = g.hojd * (Arstid == Arstid.Sommar ? 1.2f : Arstid == Arstid.Var ? 1f : Arstid == Arstid.Host ? 0.75f : 0.5f);
            float mork = 0.35f + Mathf.Clamp01(Ljushet(g.grunt) * 1.6f);
            if (Arstid == Arstid.Var) g.grunt = Color.Lerp(g.grunt, Ganger(H(0x5FA88A), mork), 0.35f);
            if (Arstid == Arstid.Host) { g.grunt = Color.Lerp(g.grunt, Ganger(H(0x567A6A), mork), 0.55f); g.djup = Color.Lerp(g.djup, Ganger(H(0x1B3438), mork), 0.4f); }
            if (Arstid == Arstid.Vinter) { g.grunt = Color.Lerp(g.grunt, Ganger(H(0x6F929C), mork), 0.6f); g.djup = Color.Lerp(g.djup, Ganger(H(0x243B4A), mork), 0.5f); g.hor = Color.Lerp(g.hor, Ganger(H(0xE4ECF2), ljus * 1.4f), 0.25f); }

            // Vädret
            Color gra = Ganger(H(0xC4CBD0), Mathf.Clamp(ljus * 1.45f, 0.14f, 1f));
            if (Vader != Vaderlek.Sol)
            {
                bool regn = Vader == Vaderlek.Regn, dim = Vader == Vaderlek.Dimma;
                float m = regn ? 0.62f : dim ? 1f : 0.86f;
                var v = g; Color tak = Ganger(gra, m);
                v.topp = Ganger(tak, regn ? 0.72f : dim ? 0.92f : 0.80f); v.hor = tak; v.moln1 = Ganger(tak, 0.97f); v.moln2 = Ganger(tak, regn ? 0.68f : 0.80f);
                v.sol = Color.Lerp(g.sol, H(0xD9E0EB), 0.6f); v.styrka = g.styrka * (regn ? 0.22f : dim ? 0.35f : 0.45f); v.glod = dim ? 0.25f : 0.06f; v.moln = regn ? 1f : dim ? 0.9f : 0.92f;
                v.ljus = Color.Lerp(g.ljus, Ganger(gra, 0.86f), 0.6f); v.djup = Color.Lerp(g.djup, Ganger(H(0x2B4148), mork), 0.5f); v.grunt = Color.Lerp(g.grunt, Ganger(H(0x5E8285), mork), 0.5f); v.skum = Color.Lerp(g.skum, gra, 0.45f);
                g = Grund.Blanda(g, v, 0.85f); g.stjarnor *= 0.05f;
                if (regn) { g.d0 = 45f; g.d1 = 620f; } else if (dim) { g.d0 = 14f; g.d1 = 210f; } else { g.d0 *= 0.6f; g.d1 *= 0.75f; }
            }
            Skum = g.skum;

            Vector3 mot = -(Quaternion.Euler(hojd, g.rikt + 180f, 0f) * Vector3.forward);
            sol.transform.rotation = Quaternion.Euler(Mathf.Max(hojd, 6f), g.rikt + 180f, 0f);
            sol.color = g.sol; sol.intensity = g.styrka; sol.shadowStrength = Vader == Vaderlek.Sol ? 0.85f : 0.35f;
            RenderSettings.ambientLight = g.ljus; RenderSettings.fogColor = g.hor; RenderSettings.fogStartDistance = g.d0; RenderSettings.fogEndDistance = g.d1;
            kam.backgroundColor = g.hor;

            Shader.SetGlobalVector("_SolRikt", new Vector4(mot.x, mot.y, mot.z, Mathf.Clamp01(g.styrka)));
            V("_SolFarg", g.sol); V("_HimTopp", g.topp); V("_HimHor", g.hor); V("_MolnFarg", g.moln1); V("_MolnSkugga", g.moln2);
            V("_VattenDjup", g.djup); V("_VattenGrund", g.grunt); V("_SkumFarg", g.skum);
            Shader.SetGlobalVector("_HimData", new Vector4(g.moln, g.stjarnor, g.glod, Vader == Vaderlek.Regn ? 3f : 1f));
            float grums = Arstid == Arstid.Host ? 1.5f : Arstid == Arstid.Var ? 1.2f : 1f;
            Shader.SetGlobalVector("_VattenAbs", new Vector4(0.46f, 0.15f, 0.11f, 0f) * grums);
        }

        /// <summary>Globala vektorer räknas inte om av Unity: gör det här så att färgen blir rätt i Linear.</summary>
        static void V(string namn, Color c) { c = QualitySettings.activeColorSpace == ColorSpace.Linear ? c.linear : c; Shader.SetGlobalVector(namn, new Vector4(c.r, c.g, c.b, 1f)); }
    }
}
