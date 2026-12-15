#if UNITY_EDITOR
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace FoilForce.Redigerare
{
    /// <summary>Kompilerar alla shaders och kollar att fågelmodellerna har vingar. Resultatet hamnar i Fjarr/kontroll.txt.</summary>
    static class Kontroll
    {
        [MenuItem("Foil Force/Kontrollera shaders och modeller")]
        static void Kor()
        {
            var sb = new StringBuilder();
            foreach (var namn in new[] { "Lagpoly", "Vatten", "Himmel", "Spar", "SparVatten" })
            {
                var s = Resources.Load<Shader>(namn); if (s == null) { sb.AppendLine(namn + ": SAKNAS"); continue; }
                var m = new Material(s);
                for (int i = 0; i < m.passCount; i++) ShaderUtil.CompilePass(m, i, true);
                sb.AppendLine($"{namn}: {(ShaderUtil.ShaderHasError(s) ? "FEL" : "ok")} ({m.passCount} pass, stöds: {s.isSupported})");
                foreach (var f in ShaderUtil.GetShaderMessages(s)) sb.AppendLine($"  {f.severity} {Path.GetFileName(f.file)}:{f.line} {f.message}");
                Object.DestroyImmediate(m);
            }
            foreach (var namn in new[] { "Svan", "SvanSimmande", "Gas", "GasStaende", "Havsorn" })
            {
                var g = Resources.Load<GameObject>("Faglar/" + namn); if (g == null) { sb.AppendLine(namn + ": SAKNAS"); continue; }
                var b = new Bounds(); bool ny = true; string vingar = "";
                foreach (var r in g.GetComponentsInChildren<Renderer>(true)) { if (ny) { b = r.bounds; ny = false; } else b.Encapsulate(r.bounds); }
                foreach (var t in g.GetComponentsInChildren<Transform>(true)) if (t.name.Contains("inge")) vingar += " [" + t.name + "]";
                sb.AppendLine($"{namn}: storlek {b.size:F2}, underkant {b.min.y:F2}, vingar:{vingar}");
            }
            string mapp = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Fjarr")); Directory.CreateDirectory(mapp);
            File.WriteAllText(Path.Combine(mapp, "kontroll.txt"), sb.ToString()); Debug.Log("Foil Force: kontroll\n" + sb);
        }
    }
}
#endif
