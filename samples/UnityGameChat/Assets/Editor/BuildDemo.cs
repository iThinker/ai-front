using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.Build;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class BuildDemo
{
    public static void Run()
    {
        const string scenePath = "Assets/Scenes/GameChatDemo.unity";
        if (!File.Exists(scenePath))
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            new GameObject("Harbor Adventure Demo").AddComponent<Demo>();
            Directory.CreateDirectory("Assets/Scenes");
            EditorSceneManager.SaveScene(scene, scenePath);
        }
        var target = (BuildTarget)Enum.Parse(typeof(BuildTarget), Environment.GetEnvironmentVariable("GAMECHAT_BUILD_TARGET"));
        if (target == BuildTarget.StandaloneOSX)
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Standalone, Environment.GetEnvironmentVariable("GAMECHAT_BACKEND") == "Mono" ? ScriptingImplementation.Mono2x : ScriptingImplementation.IL2CPP);
        var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
        {
            scenes = new[] { scenePath },
            locationPathName = Environment.GetEnvironmentVariable("GAMECHAT_BUILD_PATH"),
            target = target,
            options = BuildOptions.None
        });
        if (report.summary.result != BuildResult.Succeeded)
            throw new Exception("Player build failed: " + report.summary.result);
        Debug.Log("Game Chat demo build succeeded: " + report.summary.outputPath);
    }
}
