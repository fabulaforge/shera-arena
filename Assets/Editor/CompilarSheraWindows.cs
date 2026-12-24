using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

public static class CompilarSheraWindows
{
    [MenuItem("Shera/Compilar juego Windows")]
    public static void Compilar()
    {
        string root = Directory.GetParent(Application.dataPath).FullName;
        string output = Path.Combine(root, "Builds", "Windows");
        string[] scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
        if (scenes.Length == 0) throw new InvalidOperationException("No hay escenas habilitadas.");
        Directory.CreateDirectory(output);
        var options = new BuildPlayerOptions
        {
            scenes = scenes,
            locationPathName = Path.Combine(output, "Shera.exe"),
            target = BuildTarget.StandaloneWindows64,
            options = BuildOptions.None
        };
        BuildReport report = BuildPipeline.BuildPlayer(options);
        if (report.summary.result != BuildResult.Succeeded)
            throw new InvalidOperationException("Falló la compilación Windows: " + report.summary.result);
        Debug.Log("Shera.exe generado en " + output);
    }
}
