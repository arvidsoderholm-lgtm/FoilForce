#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace FoilForce.Redigerare
{
    /// <summary>Skapar scenen Kappsegling första gången projektet öppnas och lägger den i bygget.</summary>
    [InitializeOnLoad]
    static class ForstaStart
    {
        const string Scen = "Assets/FoilForce/Scenes/Kappsegling.unity";

        static ForstaStart() { EditorApplication.delayCall += Kolla; }

        static void Kolla()
        {
            if (File.Exists(Scen) || EditorApplication.isPlayingOrWillChangePlaymode || EditorSceneManager.GetActiveScene().isDirty) return;
            Skapa();
        }

        [MenuItem("Foil Force/Öppna banan")]
        static void Skapa()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            if (File.Exists(Scen)) { EditorSceneManager.OpenScene(Scen); return; }
            Directory.CreateDirectory(Path.GetDirectoryName(Scen));
            var s = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            new GameObject("Foil Force").AddComponent<Spel>();
            var k = new GameObject("Kamera") { tag = "MainCamera" }; k.AddComponent<Camera>(); k.AddComponent<AudioListener>();
            // Samma dis som spelet sätter, annars plockar bygget bort dis ur shaderna
            RenderSettings.fog = true; RenderSettings.fogMode = FogMode.Linear;
            EditorSceneManager.SaveScene(s, Scen);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(Scen, true) };
        }
    }
}
#endif
