#if UNITY_EDITOR || DEBUG
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Luna.Gameplay;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityGameFramework.Runtime;

public sealed partial class LunaNativeValidation
{
    private void startEarlyPlayerShutdown(Scene scene, LoadSceneMode mode)
    {
        SceneManager.sceneLoaded -= startEarlyPlayerShutdown;
        StartCoroutine(guard(earlyPlayerShutdown(scene)));
    }

    private IEnumerator earlyPlayerShutdown(Scene scene)
    {
        beginCase("shutdown", "before-native-procedure-start");
        require(scene.name == "Loading", "Early shutdown did not observe the actual boot scene: " + scene.name);
        ProcedureComponent procedure = GameEntry.GetComponentOrNull<ProcedureComponent>();
        EntityComponent entities = GameEntry.GetComponentOrNull<EntityComponent>();
        FsmComponent fsms = GameEntry.GetComponentOrNull<FsmComponent>();
        var resources = GameEntry.GetComponentOrNull<ResourceComponent>()?.ResourceManager as ResourceManager;
        require(procedure != null && entities != null && fsms != null && resources != null,
            "Early shutdown must run after the native components' Awake methods.");
        require(procedure.enabled && fsms.Count == 0 && !LunaBootstrap.IsReady && !LunaRuntimeData.IsInitialized,
            "Early fixture missed the pre-Start window: procedureEnabled=" + procedure.enabled + "; fsms=" + fsms.Count +
            "; ready=" + LunaBootstrap.IsReady + "; runtimeData=" + LunaRuntimeData.IsInitialized);
        require(LunaRuntimeData.RuntimeAssetCount == 0 && LunaUIViews.RuntimeSpriteCount == 0 && LunaSession.Current == null,
            "Gameplay ownership was initialized before the early-shutdown fixture.");
        Dictionary<string, byte[]> saveBefore = snapshotEarlySave();
        require(saveBefore.ContainsKey("LunaSave.dat") && saveBefore.ContainsKey("LunaSave.dat.bak"),
            "Early shutdown requires preexisting isolated primary and backup save sentinels.");
        mCurrent.observations.Add("sceneLoaded after Awake/before Start: native FSM count=0; Procedure enabled; runtime data/session/assets absent.");

        IEnumerator shutdown = LunaBootstrap.Shutdown();
        try
        {
            // Execute the public entry synchronously inside sceneLoaded. A plain
            // next-frame test would miss the original uninitialized Procedure FSM bug.
            bool bYielded = shutdown.MoveNext();
            require(LunaBootstrap.IsShuttingDown && !procedure.enabled && fsms.Count == 0,
                "Public shutdown did not synchronously disable Procedure before Start could initialize its FSM.");
            mCurrent.observations.Add("Public Shutdown reached its first yield without accessing an uninitialized Procedure FSM; Procedure disabled synchronously.");
            if (bYielded)
            {
                yield return shutdown.Current;
            }

            yield return shutdown;
        }
        finally { (shutdown as IDisposable)?.Dispose(); }

        require(LunaBootstrap.IsShutdownComplete, "Early shutdown failed to reach its completed terminal state.");
        assertStoppedOwners(entities, fsms, resources);
        for (int frame = 0; frame < 3; frame++)
        {
            yield return null;
            require((procedure == null || !procedure.enabled) && !LunaBootstrap.IsReady && fsms.Count == 0,
                "Native Procedure initialized late after early shutdown on frame " + frame + ".");
            assertStoppedOwners(entities, fsms, resources);
        }
        yield return LunaBootstrap.Shutdown();
        assertStoppedOwners(entities, fsms, resources);
        Dictionary<string, byte[]> saveAfter = snapshotEarlySave();
        require(saveBefore.Count == saveAfter.Count && saveBefore.All(pair =>
            {
                byte[] bytes;
                return saveAfter.TryGetValue(pair.Key, out bytes) && pair.Value.SequenceEqual(bytes);
            }),
            "Early shutdown changed isolated save bytes or created/deleted a save file before runtime data initialized.");
        mCurrent.observations.Add("After shutdown, 3 normal frames and repeated Shutdown: native FSM/entity/resource/pending/reference-pool counters zero; all isolated save files byte-identical.");
        endCase("Pre-Start shutdown quiesced synchronously, never initialized gameplay late, preserved saves, and was idempotent. The launcher separately requires process exit0 after repeated public Quit requests.");
    }

    private Dictionary<string, byte[]> snapshotEarlySave() => Directory.GetFiles(mReport.saveDirectory, "*", SearchOption.AllDirectories)
        .ToDictionary(path => path.Substring(mReport.saveDirectory.Length).TrimStart(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar), File.ReadAllBytes, StringComparer.Ordinal);
}
#endif
