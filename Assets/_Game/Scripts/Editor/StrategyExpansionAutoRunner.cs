using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace SekiroLike.EditorTools
{
    [InitializeOnLoad]
    public static class StrategyExpansionAutoRunner
    {
        const string RunFlagRelativePath = "Temp/codex_run_strategy_builder.flag";
        static bool queued;
        static double nextAttemptTime;

        static StrategyExpansionAutoRunner()
        {
            EditorApplication.delayCall -= TryRun;
            EditorApplication.delayCall += TryRun;
            EditorApplication.update -= TryRun;
            EditorApplication.update += TryRun;
        }

        static void TryRun()
        {
            if (queued)
            {
                return;
            }

            if (EditorApplication.timeSinceStartup < nextAttemptTime)
            {
                return;
            }

            if (EditorApplication.isCompiling || EditorApplication.isUpdating)
            {
                EditorApplication.delayCall -= TryRun;
                EditorApplication.delayCall += TryRun;
                return;
            }

            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                nextAttemptTime = EditorApplication.timeSinceStartup + 1.5d;
                return;
            }

            nextAttemptTime = EditorApplication.timeSinceStartup + 1d;
            string runFlagPath = GetProjectPath(RunFlagRelativePath);
            if (!File.Exists(runFlagPath))
            {
                return;
            }

            queued = true;
            try
            {
                StrategyExpansionBuilder.BuildInActiveScene();
                File.Delete(runFlagPath);
                Debug.Log("Codex autorun rebuilt StrategyExpansion in the active scene.");
            }
            catch (Exception exception)
            {
                nextAttemptTime = EditorApplication.timeSinceStartup + 5d;
                Debug.LogException(exception);
            }
            finally
            {
                queued = false;
            }
        }

        static string GetProjectPath(string relativePath)
        {
            string projectRoot = Directory.GetParent(Application.dataPath)?.FullName ?? Directory.GetCurrentDirectory();
            return Path.Combine(projectRoot, relativePath.Replace('/', Path.DirectorySeparatorChar));
        }
    }
}
