#if UNITY_EDITOR
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace FoilForce.Redigerare
{
    /// <summary>Bygger scenen Utrustning med alla foilar (hopsatta och isärtagna) och brädor ur Resources/Utrustning. Rör inte den scen som är öppen.</summary>
    static class VisaUtrustning
    {
        const string Bas = "Assets/FoilForce/", Scen = Bas + "Scenes/Utrustning.unity";
        static readonly string[] Foilar = { "Glidaren", "Pilen", "Klassikern" }, Bradar = { "Race136", "Race128", "Skate120", "Ficka90" };

        [MenuItem("Foil Force/Bygg visningsscenen för utrustning")]
        static void Bygg()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) { Debug.LogWarning("Stoppa Play först."); return; }
            var sb = new StringBuilder();
            string mp = Bas + "Materials/Utrustning.mat"; var mat = AssetDatabase.LoadAssetAtPath<Material>(mp);
            if (mat == null) { mat = new Material(Resources.Load<Shader>("Lagpoly")); AssetDatabase.CreateAsset(mat, mp); }
            var oppen = EditorSceneManager.GetActiveScene(); var gammal = EditorSceneManager.GetSceneByPath(Scen);
            if (gammal.isLoaded) { Debug.LogWarning("Scenen Utrustning är öppen. Öppna banan först."); return; }
            var sc = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive); EditorSceneManager.SetActiveScene(sc);

            var sol = new GameObject("Sol").AddComponent<Light>(); sol.type = LightType.Directional; sol.intensity = 1.15f; sol.transform.rotation = Quaternion.Euler(48f, 35f, 0f);
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat; RenderSettings.ambientLight = new Color(0.56f, 0.64f, 0.7f);
            var kam = new GameObject("Kamera").AddComponent<Camera>(); kam.tag = "MainCamera"; kam.clearFlags = CameraClearFlags.SolidColor; kam.backgroundColor = new Color(0.76f, 0.83f, 0.88f);
            kam.transform.position = new Vector3(2.2f, 2.6f, 5.6f); kam.transform.LookAt(new Vector3(2.2f, 0.8f, 0f)); kam.nearClipPlane = 0.05f;

            for (int i = 0; i < Foilar.Length; i++)
            {
                var hel = Las("Foil_" + Foilar[i], mat, sb); if (hel != null) hel.transform.position = new Vector3(i * 1.1f, 1.35f, 0f);
                var isar = Las("Foil_" + Foilar[i], mat, null); if (isar == null) continue;
                isar.name += "_isar"; isar.transform.position = new Vector3(i * 1.1f, 1.35f, -1.6f);
                foreach (Transform t in isar.transform)
                    t.localPosition += t.name.Contains("framvinge") || t.name.Contains("faste_fram") ? new Vector3(0f, 0f, 0.2f) : t.name.Contains("bakvinge") || t.name.Contains("faste_bak") ? new Vector3(0f, 0f, -0.2f) : t.name.Contains("_mast") ? Vector3.up * 0.15f : Vector3.zero;
            }
            for (int i = 0; i < Bradar.Length; i++) { var b = Las("Brada_" + Bradar[i], mat, sb); if (b != null) b.transform.position = new Vector3(3.5f + i * 0.65f, 0.6f, 0f); }

            EditorSceneManager.SaveScene(sc, Scen); EditorSceneManager.SetActiveScene(oppen); EditorSceneManager.CloseScene(sc, true);
            string mapp = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Fjarr")); Directory.CreateDirectory(mapp);
            File.WriteAllText(Path.Combine(mapp, "utrustning.txt"), sb.ToString()); Debug.Log("Foil Force: utrustning\n" + sb);
        }

        static GameObject Las(string namn, Material mat, StringBuilder sb)
        {
            var p = Resources.Load<GameObject>("Utrustning/" + namn); if (p == null) { if (sb != null) sb.AppendLine(namn + ": SAKNAS"); return null; }
            var g = Object.Instantiate(p); g.name = namn; if (sb != null) sb.AppendLine(namn);
            foreach (var r in g.GetComponentsInChildren<Renderer>(true))
            {
                var m = new Material[r.sharedMaterials.Length]; for (int i = 0; i < m.Length; i++) m[i] = mat; r.sharedMaterials = m;
                var me = r.GetComponent<MeshFilter>().sharedMesh;
                if (sb != null) sb.AppendLine($"  {r.name}: {r.bounds.size * 1000f:F0} mm, mitt {r.bounds.center * 1000f:F0}, plats {r.transform.localPosition * 1000f:F0}, vrid {r.transform.localEulerAngles:F0}, skala {r.transform.lossyScale:F2}, {me.triangles.Length / 3} tri, färger {me.colors32.Length > 0}");
            }
            return g;
        }
    }
}
#endif
