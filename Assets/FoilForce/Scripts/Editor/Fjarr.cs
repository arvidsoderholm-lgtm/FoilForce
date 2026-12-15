#if UNITY_EDITOR
using System;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.Compilation;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace FoilForce.Redigerare
{
    /// <summary>
    /// Fjärrstyrning av editorn, som i Speedo Mopeedo. Läser kommandon (ett per rad) ur &lt;projekt&gt;/Fjarr/kommando.txt,
    /// kör dem och svarar i Fjarr/svar.txt. Fungerar även när Unity inte har fokus.
    ///   refresh     läs in ändrade filer (kompilerar om skript har ändrats)
    ///   kompilera   importera om ändrade skript och shaders och kompilera
    ///   play, stopp
    ///   lage        Play, kompilering, fel, scen
    ///   annat       en menyväg, t.ex. File/Save Project eller Foil Force/Öppna banan
    /// Skripten rörs aldrig medan Unity är i Play: då svarar refresh och kompilera med ett fel.
    /// </summary>
    [InitializeOnLoad]
    static class Fjarr
    {
        const string Nyckel = "FoilForce.Fjarr.";
        static readonly string Mapp = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Fjarr"));
        static readonly DateTime senastLaddad = DateTime.UtcNow.AddSeconds(-5);
        static double nasta;

        static Fjarr()
        {
            EditorApplication.update += Tick;
            EditorApplication.playModeStateChanged += PlayAndrat;
            CompilationPipeline.compilationStarted += _ => { SessionState.SetInt(Nyckel + "KompFel", 0); SessionState.SetString(Nyckel + "KompText", ""); };
            CompilationPipeline.assemblyCompilationFinished += Kompilerat;
            Application.logMessageReceived += Logg;
        }

        // ---------------------------------------------------------------- det lage berättar

        static void Kompilerat(string fil, CompilerMessage[] rader)
        {
            foreach (var m in rader)
                if (m.type == CompilerMessageType.Error) Raknat("Komp", m.message);
        }

        static void Logg(string text, string spar, LogType typ)
        {
            if (!EditorApplication.isPlaying || typ == LogType.Log || typ == LogType.Warning) return;
            Raknat("Play", text + "\n    " + spar.Trim().Split('\n')[0]);
        }

        /// <summary>Räknar felen och sparar de tre första. SessionState överlever omkompilering.</summary>
        static void Raknat(string sort, string text)
        {
            int n = SessionState.GetInt(Nyckel + sort + "Fel", 0) + 1;
            SessionState.SetInt(Nyckel + sort + "Fel", n);
            if (n <= 3) SessionState.SetString(Nyckel + sort + "Text", SessionState.GetString(Nyckel + sort + "Text", "") + "  " + text + "\n");
        }

        static void PlayAndrat(PlayModeStateChange l)
        {
            if (l == PlayModeStateChange.ExitingEditMode) { SessionState.SetInt(Nyckel + "PlayFel", 0); SessionState.SetString(Nyckel + "PlayText", ""); }
            if (l == PlayModeStateChange.EnteredPlayMode && SessionState.GetBool(Nyckel + "Startad", false))
                Application.runInBackground = true;          // annars står spelet still när Unity inte har fokus
            if (l == PlayModeStateChange.EnteredEditMode) SessionState.SetBool(Nyckel + "Startad", false);
        }

        static bool IPlay => EditorApplication.isPlayingOrWillChangePlaymode;

        static string Lage()
        {
            var s = EditorSceneManager.GetActiveScene();
            int komp = SessionState.GetInt(Nyckel + "KompFel", 0), play = SessionState.GetInt(Nyckel + "PlayFel", 0);
            string t = "play: " + (IPlay ? EditorApplication.isPaused ? "ja (pausad)" : "ja" : "nej")
                + "\nkompilerar: " + (EditorApplication.isCompiling || EditorApplication.isUpdating ? "ja" : "nej")
                + "\nkompileringsfel: " + (EditorUtility.scriptCompilationFailed ? Mathf.Max(1, komp) : 0)
                + "\nfel i senaste Play: " + play
                + "\nscen: " + s.name + (s.isDirty ? " (osparad)" : "")
                + "\nskripten laddade: " + senastLaddad.AddSeconds(5).ToLocalTime().ToString("HH:mm:ss");
            if (EditorUtility.scriptCompilationFailed) t += "\n" + SessionState.GetString(Nyckel + "KompText", "").TrimEnd();
            if (play > 0) t += "\n" + SessionState.GetString(Nyckel + "PlayText", "").TrimEnd();
            return t;
        }

        // ---------------------------------------------------------------- kommandona

        static string Refresh()
        {
            if (IPlay) return "fel: Unity är i Play, stoppa först";
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            return "ok refresh";
        }

        static string Kompilera()
        {
            if (IPlay) return "fel: Unity är i Play, stoppa först";
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            int n = 0;
            foreach (var fil in Directory.GetFiles(Path.Combine(Application.dataPath, "FoilForce"), "*.*", SearchOption.AllDirectories))
            {
                if (!fil.EndsWith(".cs") && !fil.EndsWith(".shader")) continue;
                if (File.GetLastWriteTimeUtc(fil) < senastLaddad) continue;
                AssetDatabase.ImportAsset("Assets" + fil.Substring(Application.dataPath.Length).Replace('\\', '/'), ImportAssetOptions.ForceUpdate); n++;
            }
            CompilationPipeline.RequestScriptCompilation();
            return $"ok kompilera ({n} ändrade filer)";
        }

        static string Play()
        {
            if (IPlay) return "ok play (var redan igång)";
            if (EditorApplication.isCompiling || EditorApplication.isUpdating) return "fel: Unity kompilerar, försök igen strax";
            if (EditorUtility.scriptCompilationFailed) return "fel: det finns kompileringsfel, se lage";
            SessionState.SetBool(Nyckel + "Startad", true);
            EditorApplication.isPlaying = true;
            return "ok play";
        }

        static string Kor(string r)
        {
            switch (r)
            {
                case "refresh": return Refresh();
                case "kompilera": return Kompilera();
                case "play": return Play();
                case "stopp": EditorApplication.isPlaying = false; return "ok stopp";
                case "lage": return Lage();
                default: return (EditorApplication.ExecuteMenuItem(r) ? "ok " : "hittade inte menyn ") + r;
            }
        }

        static void Tick()
        {
            if (EditorApplication.timeSinceStartup < nasta) return;
            nasta = EditorApplication.timeSinceStartup + 1.0;
            string fil = Path.Combine(Mapp, "kommando.txt");
            if (!File.Exists(fil)) return;
            string[] rader; bool gammal;
            try
            {
                // Ett kommando som blivit liggande medan Unity var stängt ska inte köras i efterhand
                gammal = DateTime.UtcNow - File.GetLastWriteTimeUtc(fil) > TimeSpan.FromMinutes(3);
                rader = File.ReadAllLines(fil); File.Delete(fil);
            }
            catch (IOException) { return; }                  // filen skrivs just nu, försök igen om en sekund
            catch (UnauthorizedAccessException) { return; }

            var svar = new StringBuilder();
            foreach (var rad in rader)
            {
                string r = rad.Trim().TrimStart('﻿');
                if (r.Length == 0) continue;
                svar.AppendLine("> " + r);
                try { svar.AppendLine(gammal ? "hoppade över: kommandot var äldre än 3 minuter" : Kor(r)); }
                catch (Exception e) { svar.AppendLine("fel: " + e.Message); }
            }
            try
            {
                Directory.CreateDirectory(Mapp);
                File.WriteAllText(Path.Combine(Mapp, "svar.txt"), DateTime.Now.ToString("HH:mm:ss") + "\n" + svar);
            }
            catch (Exception e) { Debug.LogWarning("Foil Force: kunde inte skriva fjärrsvaret: " + e.Message); }
            Debug.Log("Foil Force: fjärrkommando " + string.Join(" | ", rader));
        }
    }
}
#endif
