using System;
using UnityEditor;
using UnityEngine;
using UnityEngine.Networking;

public static class CompanionSmokeCheck
{
    public static void Run()
    {
        var request = UnityWebRequest.Get("http://127.0.0.1:47653/health");
        request.timeout = 5;
        request.redirectLimit = 0;
        try
        {
            request.SendWebRequest().completed += _ =>
            {
                var success = request.result == UnityWebRequest.Result.Success && request.responseCode == 200;
                Debug.Log(success ? "Companion loopback connection succeeded." : "Companion loopback connection failed: " + request.error);
                request.Dispose();
                EditorApplication.Exit(success ? 0 : 1);
            };
        }
        catch (Exception exception)
        {
            Debug.LogError("Companion loopback connection failed: " + exception.GetType().Name);
            request.Dispose();
            EditorApplication.Exit(1);
        }
    }
}
