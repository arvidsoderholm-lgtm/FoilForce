using System.Collections.Generic;
using UnityEngine;

namespace FoilForce
{
    /// <summary>
    /// Havet. Vågorna är fyra vågtåg som går med vinden. De räknas här och i Hav.cginc med samma formel, så att allt som
    /// flyter ligger på den yta man ser. Höjden beror bara på plats och tid: i reprisen rör sig havet rätt, även bakåt.
    /// </summary>
    public class Hav
    {
        static readonly Vector4[] A = new Vector4[4], B = new Vector4[4];
        static float satt = -1f;
        public static float Amplitud { get; private set; }
        /// <summary>0 = inga vita gäss, 1 = skum överallt.</summary>
        public static float Skum { get; private set; }
        /// <summary>Spegling av kitar, bojar och öar. Kostar en extra rendering, så den är av på mobilen från början.</summary>
        public static bool Spegling = true;

        static void Rakna()
        {
            if (Mathf.Abs(satt - Vind.Knop) < 0.01f) return;
            satt = Vind.Knop; float k = satt / 10f;
            Amplitud = 0.16f * Mathf.Pow(k, 1.87f); Skum = Mathf.Clamp01((satt - 11f) / 14f);
            float langd = 9f * Mathf.Pow(k, 1.2f) + 5f;
            void V(int i, float l, float a, float spets, float grader)
            {
                float r = grader * Mathf.Deg2Rad, vt = 2f * Mathf.PI / (langd * l);
                A[i] = new Vector4(Mathf.Sin(r), -Mathf.Cos(r), vt, Mathf.Sqrt(9.81f * vt)); B[i] = new Vector4(Amplitud * a, spets, 0f, 0f);
            }
            V(0, 1f, 0.575f, 0.16f, 8f); V(1, 0.62f, 0.31f, 0.16f, -22f); V(2, 0.39f, 0.17f, 0.14f, 35f); V(3, 0.24f, 0.09f, 0.10f, -40f);
        }

        /// <summary>Vattenytans höjd. Samma som VagHojd i shadern.</summary>
        public static float Hojd(float x, float z, float t)
        {
            Rakna(); float h = 0f;
            for (int i = 0; i < 4; i++)
            {
                float th = (A[i].x * x + A[i].y * z) * A[i].z - A[i].w * t;
                h += B[i].x * (Mathf.Cos(th) + B[i].y * Mathf.Cos(2f * th));
            }
            return h * (0.78f + 0.22f * Mathf.Sin(x * 0.023f + z * 0.031f + t * 0.13f) * Mathf.Sin(x * 0.017f - z * 0.012f + 1.3f));
        }
        public static float Hojd(Vector3 p, float t) => Hojd(p.x, p.z, t);
        public static Vector3 Normal(Vector3 p, float t, float e)
            => new Vector3(Hojd(p.x - e, p.z, t) - Hojd(p.x + e, p.z, t), 2f * e, Hojd(p.x, p.z - e, t) - Hojd(p.x, p.z + e, t)).normalized;

        // ---------------------------------------------------------------- ytan och speglingen

        const int VattenLager = 4, HjalpLager = 1;      // Unitys egna lager Water och TransparentFX
        readonly Transform yta; Camera spegel; RenderTexture bild;

        public Hav(Transform foralder)
        {
            var g = Bygge.Objekt(Skiva(), foralder); g.name = "Hav"; g.layer = VattenLager; yta = g.transform;
            var r = g.GetComponent<MeshRenderer>(); r.sharedMaterial = Bygge.Material("Vatten");
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false;
        }

        /// <summary>Det här ska inte synas i speglingen (hjälplinjer och annat som inte finns på riktigt).</summary>
        public static void BaraForOgat(GameObject g) { g.layer = HjalpLager; }

        /// <summary>Rund skiva som är tät i mitten och glesare utåt. Följer kameran. Innersta ringen ritas först.</summary>
        static Mesh Skiva()
        {
            const int Varv = 112, Ringar = 96; var p = new List<Vector3> { Vector3.zero }; var t = new List<int>();
            float r = 0.5f;
            for (int i = 0; i < Ringar; i++)
            {
                for (int j = 0; j < Varv; j++) { float a = (j + (i & 1) * 0.5f) * 2f * Mathf.PI / Varv; p.Add(new Vector3(Mathf.Cos(a) * r, 0f, Mathf.Sin(a) * r)); }
                r += Mathf.Max(0.5f, r * 0.078f);
            }
            for (int j = 0; j < Varv; j++) { t.Add(0); t.Add(1 + (j + 1) % Varv); t.Add(1 + j); }
            for (int i = 0; i + 1 < Ringar; i++)
                for (int j = 0; j < Varv; j++)
                {
                    int a = 1 + i * Varv + j, b = 1 + i * Varv + (j + 1) % Varv, c = a + Varv, d = b + Varv;
                    if ((i & 1) == 0) { t.Add(a); t.Add(b); t.Add(c); t.Add(b); t.Add(d); t.Add(c); }
                    else { t.Add(a); t.Add(d); t.Add(c); t.Add(a); t.Add(b); t.Add(d); }
                }
            var m = new Mesh { name = "Hav" }; m.SetVertices(p); m.SetTriangles(t, 0);
            m.bounds = new Bounds(Vector3.zero, new Vector3(9000f, 60f, 9000f));
            return m;
        }

        public void Uppdatera(Vector3 kamera, float tid)
        {
            Rakna(); yta.position = new Vector3(kamera.x, 0f, kamera.z);
            Shader.SetGlobalVectorArray("_VagA", A); Shader.SetGlobalVectorArray("_VagB", B);
            Shader.SetGlobalVector("_HavData", new Vector4(Amplitud, Skum, Vind.Knop / Vind.MsTillKnop, tid));
        }

        /// <summary>Ritar världen upp och ner i en textur som vattnet sedan speglar.</summary>
        public void Spegla(Camera k)
        {
            Shader.SetGlobalFloat("_HarSpegel", Spegling ? 1f : 0f);
            if (!Spegling) return;
            int b = Mathf.Max(64, Screen.width / 2), h = Mathf.Max(64, Screen.height / 2);
            if (bild == null || bild.width != b || bild.height != h)
            {
                if (bild != null) { bild.Release(); Object.Destroy(bild); }
                bild = new RenderTexture(b, h, 16, RenderTextureFormat.DefaultHDR) { name = "Spegling", wrapMode = TextureWrapMode.Clamp };
            }
            if (spegel == null) { var g = new GameObject("Spegelkamera"); g.transform.SetParent(yta.parent, false); spegel = g.AddComponent<Camera>(); spegel.enabled = false; }
            spegel.CopyFrom(k); spegel.enabled = false; spegel.targetTexture = bild; spegel.depthTextureMode = DepthTextureMode.None; spegel.allowMSAA = false;
            spegel.cullingMask = ~((1 << VattenLager) | (1 << HjalpLager)); spegel.farClipPlane = 1800f;
            var s = Matrix4x4.identity; s.m11 = -1f;                               // spegla i y = 0
            spegel.worldToCameraMatrix = k.worldToCameraMatrix * s;
            // Klipp bort allt under ytan
            Matrix4x4 v = spegel.worldToCameraMatrix; Vector3 n = v.MultiplyVector(Vector3.up).normalized, p = v.MultiplyPoint(new Vector3(0f, -0.05f, 0f));
            spegel.projectionMatrix = k.CalculateObliqueMatrix(new Vector4(n.x, n.y, n.z, -Vector3.Dot(p, n)));
            bool vand = GL.invertCulling; GL.invertCulling = !vand;
            spegel.Render();
            GL.invertCulling = vand;
            Shader.SetGlobalTexture("_Spegel", bild);
        }
    }
}
