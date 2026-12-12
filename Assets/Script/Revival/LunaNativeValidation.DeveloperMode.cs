#if UNITY_EDITOR || DEBUG
using System.Collections;
using System.IO;
using System.Linq;
using GameFramework;
using GameFramework.Setting;
using Luna.Gameplay;
using UnityEngine;
using UnityGameFramework.Runtime;

public sealed partial class LunaNativeValidation
{
    private IEnumerator developerModeContracts()
    {
        beginCase("development", "hotkeys-real-effects-and-normal-save-restoration");
        yield return ensureFixtureLobby();
        require(!LunaDeveloperMode.IsActive && !LunaDeveloperMode.IsInvincible && !LunaDeveloperMode.IsInfiniteMoneyEnabled &&
            !LunaDeveloperMode.IsTimeLimitDisabled, "Developer cheats were enabled by default.");
        DebuggerComponent debugger = GameEntry.GetComponentOrNull<DebuggerComponent>();
        require(debugger.GetDebuggerWindowOrNull(LunaDeveloperMode.WINDOW_PATH) != null, "The native developer window is not registered.");
        bool bWasFull = debugger.ShouldShowFullWindow;
        require(LunaDeveloperMode.Execute(KeyCode.F1) && debugger.ShouldShowFullWindow != bWasFull &&
            !LunaDeveloperMode.IsActive && !LunaUI.AllowsLobbyInteraction(), "Opening the developer menu changed progress, allowed click-through, or did not use the native window.");
        LunaDeveloperMode.Execute(KeyCode.F1);
        LunaDataTable data = LunaDataTable.Instance;
        ISettingManager settings = GameFrameworkEntry.GetModule<ISettingManager>();
        require(LunaRuntimeData.SaveNow(), "Normal progress checkpoint failed.");
        string baseline = settings.GetString("Luna.Progress.v1");
        string savePath = Path.Combine(LunaRuntimeData.SaveDirectory, "LunaSave.dat");
        byte[] savedBytes = File.ReadAllBytes(savePath);
        int gold = data.playerData.Gold;
        int cards = data.UnitTable["Alice"].cardCount;
        require(LunaDeveloperMode.Execute(KeyCode.F3) && data.UnitTable.Values.All(unit => unit.cardCount >= 1), "Not every character was unlocked.");
        require(LunaDeveloperMode.Execute(KeyCode.F4) && data.playerData.Gold >= 1000000 && data.playerData.StarStone >= 100000,
            "The currency command did not refill its balances.");
        require(LunaEconomy.TryDraw(true, out _) && settings.GetString("Luna.Progress.v1") == baseline &&
            File.ReadAllBytes(savePath).SequenceEqual(savedBytes), "A developer purchase modified normal saved progress.");
        require(LunaDeveloperMode.Execute(KeyCode.F6) && data.playerData.UnlockedFloor == 30 &&
            LunaStageTables.Stages.GetAllDataRows().Where(row => !row.Key.StartsWith("TEST"))
                .All(row => LunaStageTables.IsUnlocked(row, data.playerData)), "Stage or dungeon unlock failed.");
        if (!Application.isEditor)
        {
            yield return captureDeveloperPresentation(false);
        }

        yield return loadStage("Stage01-02");
        var game = (BasicDungeon)LunaScenes.CurrentGame;
        holdRoundActors(game);
        var player = (PlayerLogic)game.Player;
        UnitLogic ally = UnitLogic.From(game.gameAllyTower);
        UnitLogic enemy = UnitLogic.From(game.gameEnemyTower);
        require(LunaDeveloperMode.Execute(KeyCode.F2), "Invincibility command failed.");
        float playerHp = player.stat.Hp;
        float allyHp = ally.stat.Hp;
        float enemyHp = enemy.stat.Hp;
        player.AttackRecursive(enemy.gameObject, 1000000f, damageType: UnitLogic.EDamageType.POISON);
        ally.AttackRecursive(enemy.gameObject, 1000000f, damageType: UnitLogic.EDamageType.POISON);
        enemy.AttackRecursive(player.gameObject, 1f, damageType: UnitLogic.EDamageType.POISON);
        require(player.stat.Hp == playerHp && ally.stat.Hp == allyHp && enemy.stat.Hp < enemyHp,
            "God mode failed to protect allies or also protected the enemy.");
        LunaDeveloperMode.Execute(KeyCode.F2);
        player.AttackRecursive(enemy.gameObject, 1f, damageType: UnitLogic.EDamageType.POISON);
        require(player.stat.Hp < playerHp, "Disabling invincibility did not restore damage.");
        require(LunaDeveloperMode.Execute(KeyCode.F5), "Battle resources command failed.");
        game.Roster.Gold = game.Roster.Mana = 0;
        yield return null;
        require(game.Roster.Gold == game.Roster.MaxGold && game.Roster.Mana == game.Roster.MaxMana, "Battle resources did not refill on the next native update.");
        require(LunaDeveloperMode.Execute(KeyCode.F7), "Unlimited time command failed.");
        float limit = game.Definition.Row.TimeLimit;
        try
        {
            game.Definition.Row.TimeLimit = 0.01f;
            yield return new WaitForSeconds(0.2f);
            require(!game.IsStageStopped, "The round timed out while unlimited time was enabled.");
        }
        finally { game.Definition.Row.TimeLimit = limit; }
        if (!Application.isEditor)
        {
            yield return captureDeveloperPresentation(true);
        }

        require(LunaDeveloperMode.Execute(KeyCode.F8), "Current stage clear command failed.");
        yield return until(() => active<UIResult>() != null, "Normal result after the developer clear command");
        require(game.IsStageWon && game.ResultReason == LunaGame.EEndReason.Victory &&
            settings.GetString("Luna.Progress.v1") == baseline && File.ReadAllBytes(savePath).SequenceEqual(savedBytes),
            "A developer victory was misclassified or persisted its rewards.");
        foreach (string key in new[] { "Dungeon01", "Dungeon05_old" })
        {
            LunaStageRow row = LunaStageTables.Get(key);
            float dungeonLimit = row.TimeLimit;
            try
            {
                row.TimeLimit = 0.01f;
                yield return loadDungeonFixture(key);
                LunaGame dungeon = LunaScenes.CurrentGame;
                holdRoundActors(dungeon);
                yield return new WaitForSeconds(0.2f);
                require(!dungeon.IsStageStopped, "Unlimited time failed in " + key);
                require(LunaDeveloperMode.Execute(KeyCode.F8), "Developer objective clear failed in " + key);
                if (dungeon is EndlessDungeon endless)
                {
                    yield return until(() => endless.dungeonLevel >= 1, "Developer Endless floor clear");
                }
                else
                {
                    yield return until(() => active<UIResult>() != null, "Developer boss victory");
                    require(dungeon.IsStageWon, "The developer boss clear was not a normal victory.");
                }
            }
            finally { row.TimeLimit = dungeonLimit; }
        }
        require(LunaDeveloperMode.Execute(KeyCode.F10), "Developer exit command failed.");
        yield return until(() => LunaScenes.CurrentScene == "Lobby" && !LunaDeveloperMode.IsActive &&
            !LunaDeveloperMode.IsRestoring && active<UILobby>() != null, "Restore normal progress after the developer session");
        require(data.playerData.Gold == gold && data.UnitTable["Alice"].cardCount == cards &&
            settings.GetString("Luna.Progress.v1") == baseline && LunaRuntimeData.Reload() &&
            data.playerData.Gold == gold && !LunaDeveloperMode.IsInvincible && !LunaDeveloperMode.IsTimeLimitDisabled,
            "Developer changes survived exit/reload or normal damage/time rules were not restored.");
        endCase("Native F1 window/click blocking, F2/F3/F4/F5/F6/F7/F8 effects, paid draw, actual damage, campaign/boss/Endless unlimited timers and clears, byte-identical saves and F10 lobby restoration verified through the commands used by keyboard and buttons.");
    }

    private IEnumerator captureDeveloperPresentation(bool bBattle)
    {
        require(SystemInfo.graphicsDeviceType != UnityEngine.Rendering.GraphicsDeviceType.Null, "Developer presentation requires graphics.");
        yield return until(() => bBattle ? active<UIPlayer>() != null : active<UIGoods>() != null, "Developer presentation form ready");
        yield return new WaitForSecondsRealtime(0.6f);
        var oldSize = new Vector2Int(Screen.width, Screen.height);
        try
        {
            foreach (Vector2Int size in new[] { new Vector2Int(1280, 720), new Vector2Int(1920, 1080), new Vector2Int(1024, 768) })
            {
                Screen.SetResolution(size.x, size.y, FullScreenMode.Windowed);
                yield return new WaitForSecondsRealtime(0.2f);
                Canvas.ForceUpdateCanvases();
                UILuna form = bBattle ? (UILuna)active<UIPlayer>() : active<UIGoods>();
                string[] paths = bBattle ? new[] { "TimeText", "GoldText", "ManaText" } : new[] { "Gold/GoldText", "StarStone/StarStoneText" };
                require(form.transform.Find(paths[0]).GetComponent<UnityEngine.UI.Text>().text == (bBattle ? "시간 무제한" : "∞"), "Developer status text is stale.");
                mRenderBoundsFailures.Clear();
                Texture2D texture = captureOffscreen(size.x, size.y, (width, height) =>
                {
                    foreach (string path in paths)
                    {
                        measureUiRect(form, path, width, height);
                    }

                    var indicator = (RectTransform)LunaBootstrap.RootCanvas.transform.Find("DeveloperModeIndicator");
                    require(indicator != null && indicator.gameObject.activeInHierarchy, "Active developer mode lacks its visible indicator.");
                    measureUiRect(indicator, "DeveloperModeIndicator", width, height);
                });
                try
                {
                    string name = "render-developer-" + (bBattle ? "battle-" : "wallet-") + size.x + "x" + size.y + ".png";
                    File.WriteAllBytes(Path.Combine(PlayerOutputDirectory, name), texture.EncodeToPNG());
                    require(mRenderBoundsFailures.Count == 0, "Developer status exceeds screen bounds: " + string.Join("; ", mRenderBoundsFailures));
                    mCurrent.observations.Add("Developer UGUI status captured at " + size.x + "x" + size.y + ". Native IMGUI menu pixels are not part of this offscreen capture.");
                }
                finally { Destroy(texture); }
            }
        }
        finally { Screen.SetResolution(oldSize.x, oldSize.y, FullScreenMode.Windowed); }
    }
}
#endif
