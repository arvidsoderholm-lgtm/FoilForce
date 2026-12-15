#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace FoilForce.Redigerare
{
    /// <summary>Spelet läser hörnen i kitens mesh när det körs, så modellen måste vara läsbar.</summary>
    class KiteImport : AssetPostprocessor
    {
        void OnPreprocessModel() { if (assetPath.Contains("/Resources/Kite/")) ((ModelImporter)assetImporter).isReadable = true; }
    }

    static class KiteScen
    {
        const string Scen = "Assets/FoilForce/Scenes/Kitetest.unity";

        [MenuItem("Foil Force/Öppna testscenen för kiten")]
        static void Oppna()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) { Debug.LogWarning("Stoppa Play först."); return; }
            if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) EditorSceneManager.OpenScene(Scen);
        }

        /// <summary>I Play: skriver läget till Fjarr/kite.txt och startar en strandstart om kiten redan flyger.</summary>
        [MenuItem("Foil Force/Kitetest i Play: strandstart och läge")]
        static void Prova()
        {
            var t = Object.FindAnyObjectByType<KiteTest>(); if (t == null || !EditorApplication.isPlaying) { Debug.LogWarning("Öppna testscenen och tryck Play först."); return; }
            string s = t.Lagesrad; File.AppendAllText(Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Fjarr", "kite.txt")), "\n" + s); Debug.Log(s);
            if (s.Contains("flyger,")) t.Strandstart();
        }

        [MenuItem("Foil Force/Bygg testscenen för kiten")]
        static void Bygg()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) { Debug.LogWarning("Stoppa Play först."); return; }
            if (!EditorSceneManager.GetSceneByPath(Scen).isLoaded)
            {
                var oppen = EditorSceneManager.GetActiveScene(); var sc = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive); EditorSceneManager.SetActiveScene(sc);
                new GameObject("Kitetest").AddComponent<KiteTest>(); EditorSceneManager.SaveScene(sc, Scen); EditorSceneManager.SetActiveScene(oppen); EditorSceneManager.CloseScene(sc, true);
            }
            var me = Resources.Load<GameObject>("Kite/Kite_Race11").GetComponentInChildren<MeshFilter>(true); var m = me.sharedMesh; var v = m.vertices;
            var f = new KiteForm(KiteForm.LasAdresser(v, m.uv, out var ad)); var mark = new bool[f.P.Length]; int n = 0; foreach (var a in ad) if (!mark[a]) { mark[a] = true; n++; }
            f.Vind = 0f; f.Rakna(); float fel = 0f, pz = 0f; for (int i = 0; i < v.Length; i++) if (ad[i] == KiteForm.Mitt * KiteForm.Punkter + 8) pz = v[i].z;
            for (int i = 0; i < v.Length; i++) fel = Mathf.Max(fel, (f.P[ad[i]] - new Vector3(v[i].x, pz - v[i].z, pz + v[i].y)).magnitude);
            string s = $"hörn {v.Length}, trianglar {m.triangles.Length / 3}, läsbar {m.isReadable}, adresser {n} av {f.P.Length}, storlek {m.bounds.size:F3}, läge {me.transform.localEulerAngles:F0} {me.transform.lossyScale:F2}, färger {m.colors32.Length > 0}, största fel {fel * 1000f:F1} mm";
            File.WriteAllText(Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Fjarr", "kite.txt")), s); Debug.Log("Foil Force: kite " + s);
        }
    }
}
#endif
