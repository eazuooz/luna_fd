#if UNITY_EDITOR || DEBUG
using System.Collections;
using System.Linq;
using GameFramework;
using Luna.Gameplay;
using UnityEngine;
using UnityGameFramework.Runtime;

public sealed partial class LunaNativeValidation
{
    private IEnumerator playerProbeWithShutdown(string mode)
    {
        yield return playerProbe(mode);
        // This is terminal: no test may initialize tables or native modules afterward.
        yield return shutdownOwnership();
    }

    private IEnumerator shutdownOwnership()
    {
        beginCase("shutdown", "owned-assets-and-native-release");
        Object[] assets = LunaRuntimeData.GetRuntimeAssets();
        Sprite[] sprites = LunaUIViews.GetRuntimeSprites();
        EntityComponent entities = GameEntry.GetComponentOrNull<EntityComponent>();
        FsmComponent fsms = GameEntry.GetComponentOrNull<FsmComponent>();
        var resources = GameEntry.GetComponentOrNull<ResourceComponent>()?.ResourceManager as ResourceManager;
        require(entities != null && fsms != null && resources != null, "Native shutdown fixture did not capture the live managers.");
        require(assets.Length > 0 && assets.All(asset => asset != null), "Shutdown fixture had no complete live runtime asset ownership snapshot.");
        require(sprites.Length > 0 && sprites.All(sprite => sprite != null), "Shutdown fixture had no complete live cached Sprite ownership snapshot.");
        int initialEntities = entities.EntityCount;
        int initialFsms = fsms.Count;
        int initialHandles = resources.LoadedHandleCount;
        require(initialEntities > 0 && initialFsms > 0 && initialHandles > 0, "Shutdown fixture did not start with native consumers and resource handles.");
        GameObject pendingPrefab = Resources.Load<GameObject>("Prefabs/01Heroes/Alice");
        require(pendingPrefab != null && pendingPrefab.GetComponent<UnitView>() != null, "Shutdown pending-spawn fixture prefab is missing.");
        HeroData pendingData = HeroData.CreateFrom(pendingPrefab.GetComponent<UnitView>(), new Vector3(0f, -50f));
        pendingData.RoundID = newFixtureRound();
        pendingData.InitialMode = EUnitSpawnMode.Preview;
        int pendingID = pendingData.ID;
        int completedCallbacks = 0;
        int failedCallbacks = 0;
        LunaSpawn.Show<HeroUnitLogic>(pendingPrefab, pendingData, shown => completedCallbacks++, error => failedCallbacks++);
        require(LunaSpawn.PendingCount > 0 && pendingData.ID == pendingID && completedCallbacks == 0 && failedCallbacks == 0,
            "Shutdown fixture did not reach an actual pending native spawn before cancellation.");
        mCurrent.observations.Add("Before shutdown: runtimeAssets=" + assets.Length + "; runtimeSprites=" + sprites.Length +
            "; nativeEntities=" + initialEntities + "; nativeFsms=" + initialFsms + "; loadedResourceHandles=" + initialHandles +
            "; pendingLoads=" + resources.PendingLoadCount + "; pendingUnloads=" + resources.PendingUnloadCount + "; pendingSpawns=" + LunaSpawn.PendingCount);

        yield return LunaBootstrap.Shutdown();
        require(LunaBootstrap.IsShutdownComplete && !LunaBootstrap.IsReady, "Coordinated shutdown did not reach its terminal state.");
        require(assets.All(asset => asset == null) && sprites.All(sprite => sprite == null), "Previously owned runtime assets or Sprites remain alive after shutdown returned.");
        require(pendingData.ID == 0 && completedCallbacks == 0 && failedCallbacks == 0,
            "Shutdown did not return the pending EntityData exactly to its cleared state, or dispatched a cancelled callback.");
        assertStoppedOwners(entities, fsms, resources);
        mCurrent.observations.Add("First shutdown: all captured runtime asset/Sprite objects destroyed; all native owner/cache/handle counters zero.");

        yield return LunaBootstrap.Shutdown();
        yield return null;
        require(assets.All(asset => asset == null) && sprites.All(sprite => sprite == null), "Repeated shutdown resurrected or retained captured runtime assets.");
        require(pendingData.ID == 0 && completedCallbacks == 0 && failedCallbacks == 0,
            "A cancelled pending native spawn escaped after repeated shutdown.");
        assertStoppedOwners(entities, fsms, resources);
        mCurrent.observations.Add("Pending native request " + pendingID + " was present before shutdown, its typed data now has Id=0, and both completion/failure callback counts stayed0.");
        mCurrent.observations.Add("Second shutdown plus one normal frame: still terminal, no late native entity, FSM, resource handle, pending load/unload or spawn.");
        endCase("The actual coordinated shutdown destroyed the captured owner-created SO/Sprite objects, released native consumers and resource handles, and remained idempotent; no claim is made about unrelated engine UTP shutdown aggregates.");
    }

    private static void assertStoppedOwners(EntityComponent entities, FsmComponent fsms, ResourceManager resources)
    {
        // Reuse captured managers. GameEntry/GetModule calls here could recreate a
        // cleared registry/module and would invalidate the ownership assertion.
        require(!LunaRuntimeData.IsInitialized && LunaRuntimeData.RuntimeAssetCount == 0 && LunaUIViews.RuntimeSpriteCount == 0,
            "Runtime data or Sprite caches retained owned objects after shutdown.");
        require(LunaSession.Current == null && !UnitLogic.ActiveUnits.Any() && LunaSpawn.PendingCount == 0,
            "Gameplay session, live units or pending entity requests survived shutdown.");
        require(entities.EntityCount == 0 && entities.GetAllLoadingEntityIds().Length == 0 && fsms.Count == 0,
            "Captured native entity or FSM manager retained consumers after shutdown.");
        require(resources.IsShutdown && resources.LoadedHandleCount == 0 && resources.PendingLoadCount == 0 && resources.PendingUnloadCount == 0,
            "Addressables adapter retained loaded or pending handles after shutdown: loaded=" + resources.LoadedHandleCount +
            ", loading=" + resources.PendingLoadCount + ", unloading=" + resources.PendingUnloadCount);
        SReferencePoolInfo[] pools = ReferencePool.GetAllReferencePoolInfos();
        require(pools.All(pool => pool.UsingReferenceCount == 0),
            "Reference pool usage is nonzero or negative after native shutdown: " +
            string.Join(", ", pools.Where(pool => pool.UsingReferenceCount != 0).Select(pool => pool.Type.Name + "=" + pool.UsingReferenceCount)));
    }
}
#endif
