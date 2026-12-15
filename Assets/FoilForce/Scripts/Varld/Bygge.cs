using System.Collections.Generic;
using UnityEngine;

namespace FoilForce
{
    /// <summary>Bygger lågpolymodeller i kod: platta ytor med färg i hörnen. Ersätts efter hand av modeller från Blender.</summary>
    public class Bygge
    {
        readonly List<Vector3> p = new List<Vector3>();
        readonly List<Color> f = new List<Color>();
        readonly List<int> t = new List<int>();

        /// <summary>En triangel som vänds bort från mitten av formen.</summary>
        public void Tri(Vector3 a, Vector3 b, Vector3 c, Color farg, Vector3 mitt)
        {
            if (Vector3.Dot(Vector3.Cross(b - a, c - a), (a + b + c) / 3f - mitt) < 0f) { var x = b; b = c; c = x; }
            int n = p.Count;
            p.Add(a); p.Add(b); p.Add(c); f.Add(farg); f.Add(farg); f.Add(farg); t.Add(n); t.Add(n + 1); t.Add(n + 2);
        }

        public void Fyr(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Color farg, Vector3 mitt) { Tri(a, b, c, farg, mitt); Tri(a, c, d, farg, mitt); }

        public void Lada(Vector3 mitt, Vector3 storlek, Color farg)
        {
            Vector3 h = storlek * 0.5f;
            var v = new Vector3[8];
            for (int i = 0; i < 8; i++) v[i] = mitt + new Vector3((i & 1) == 0 ? -h.x : h.x, (i & 2) == 0 ? -h.y : h.y, (i & 4) == 0 ? -h.z : h.z);
            Fyr(v[0], v[1], v[3], v[2], farg, mitt); Fyr(v[4], v[5], v[7], v[6], farg, mitt);
            Fyr(v[0], v[1], v[5], v[4], farg, mitt); Fyr(v[2], v[3], v[7], v[6], farg, mitt);
            Fyr(v[0], v[2], v[6], v[4], farg, mitt); Fyr(v[1], v[3], v[7], v[5], farg, mitt);
        }

        /// <summary>Kropp genom ringar med lika många punkter, med lock i ändarna.</summary>
        public void Ringar(List<Vector3[]> ringar, Color[] farger, bool lock0 = true, bool lock1 = true)
        {
            for (int i = 0; i + 1 < ringar.Count; i++)
            {
                var a = ringar[i]; var b = ringar[i + 1];
                Vector3 m = (Mitt(a) + Mitt(b)) * 0.5f;
                for (int j = 0; j < a.Length; j++) { int k = (j + 1) % a.Length; Fyr(a[j], a[k], b[k], b[j], farger[i % farger.Length], m); }
            }
            if (lock0) Lock(ringar[0], ringar[1], farger[0]);
            if (lock1) Lock(ringar[ringar.Count - 1], ringar[ringar.Count - 2], farger[(ringar.Count - 2) % farger.Length]);
        }

        void Lock(Vector3[] r, Vector3[] inre, Color farg)
        {
            Vector3 m = Mitt(r), bort = Mitt(inre);
            for (int j = 0; j < r.Length; j++) Tri(m, r[j], r[(j + 1) % r.Length], farg, bort);
        }

        static Vector3 Mitt(Vector3[] r) { Vector3 s = Vector3.zero; foreach (var v in r) s += v; return s / r.Length; }

        public static Vector3[] Cirkel(Vector3 c, float radie, int n, float vrid = 0f)
        {
            var r = new Vector3[n];
            for (int i = 0; i < n; i++) { float a = (i + vrid) * 2f * Mathf.PI / n; r[i] = c + new Vector3(Mathf.Cos(a) * radie, 0f, Mathf.Sin(a) * radie); }
            return r;
        }

        /// <summary>Svarvad form runt y-axeln. profil = (radie, höjd).</summary>
        public void Svarv(Vector3 c, Vector2[] profil, int n, params Color[] farger)
        {
            var r = new List<Vector3[]>();
            foreach (var q in profil) r.Add(Cirkel(c + Vector3.up * q.y, Mathf.Max(0.002f, q.x), n));
            Ringar(r, farger);
        }

        public Mesh Klar(string namn)
        {
            var m = new Mesh { name = namn };
            if (p.Count > 65000) m.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            m.SetVertices(p); m.SetColors(f); m.SetTriangles(t, 0);
            m.RecalculateNormals(); m.RecalculateBounds();
            return m;
        }

        public GameObject Objekt(string namn, Transform foralder) => Objekt(Klar(namn), foralder);

        public static GameObject Objekt(Mesh mesh, Transform foralder)
        {
            var g = new GameObject(mesh.name);
            if (foralder != null) g.transform.SetParent(foralder, false);
            g.AddComponent<MeshFilter>().sharedMesh = mesh;
            g.AddComponent<MeshRenderer>().sharedMaterial = Material("Lagpoly");
            return g;
        }

        static readonly Dictionary<string, Material> material = new Dictionary<string, Material>();
        /// <summary>Material av en shader i Resources (följer därför alltid med i bygget).</summary>
        public static Material Material(string shader)
        {
            if (material.TryGetValue(shader, out var m) && m != null) return m;
            m = new Material(Resources.Load<Shader>(shader)) { name = shader };
            material[shader] = m;
            return m;
        }

        public static Color Farg(int rgb) => new Color(((rgb >> 16) & 255) / 255f, ((rgb >> 8) & 255) / 255f, (rgb & 255) / 255f);
    }
}
