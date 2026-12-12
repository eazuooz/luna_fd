#if UNITY_EDITOR || DEBUG
using System;
using System.Collections;
using System.Linq;
using Luna.Gameplay;
using UnityEngine;
using UnityGameFramework.Runtime;

public sealed partial class LunaNativeValidation
{
    private static LunaUIFormData uiDefinition(EUI_TYPE type) => LunaUI.Definitions.Single(value => value.Type == type);
    private static UILuna nativeUi(EUI_TYPE type) => GameEntry.GetComponentOrNull<UIComponent>().GetUIFormOrNull(uiDefinition(type).AssetName)?.Logic as UILuna;

    private IEnumerator openNativeUi(EUI_TYPE type)
    {
        int serial = LunaUI.Open(type);
        require(serial > 0, "Native UI request did not receive a serial: " + type);
        yield return until(() => nativeUi(type) != null, "Native form open: " + type);
        UIForm native = GameEntry.GetComponentOrNull<UIComponent>().GetUIFormOrNull(serial);
        require(native != null && native.Logic == nativeUi(type) && nativeUi(type).type == type,
            "Native form serial, logic, or typed opening data differs: " + type);
        yield return null;
    }

    private IEnumerator closeNativeUi(EUI_TYPE type)
    {
        LunaUI.Close(type);
        UIComponent ui = GameEntry.GetComponentOrNull<UIComponent>();
        string address = uiDefinition(type).AssetName;
        yield return until(() => !ui.IsLoadingUIForm(address) && ui.GetUIForms(address).Length == 0, "Native form close: " + type);
        yield return null;
    }

    private static bool battleUi(EUI_TYPE type) => type == EUI_TYPE.PLAYER || type == EUI_TYPE.SKILL ||
        type == EUI_TYPE.PROGRESSBAR || type == EUI_TYPE.STAGETEXT || type == EUI_TYPE.SELECTPOPUP || type == EUI_TYPE.RESULT;
    private static bool lobbyColliders(bool bEnabled) => LunaSession.Current.lobbyUnits.Where(unit => unit != null)
        .All(unit =>
            {
                Collider2D collider;
                return !unit.TryGetComponent<Collider2D>(out collider) || collider.enabled == bEnabled;
            });

    private IEnumerator uiLobby()
    {
        Time.timeScale = 1f;
        if (LunaScenes.CurrentScene != "Lobby" || LunaScenes.CurrentGame != null)
        {
            LunaScenes.Load("Lobby");
            yield return until(() => LunaScenes.CurrentScene == "Lobby" && !LunaScenes.IsTransitioning && nativeUi(EUI_TYPE.LOBBY) != null, "UI fixture lobby");
        }
        foreach (LunaUIFormData definition in LunaUI.Definitions)
        {
            if (definition.Type != EUI_TYPE.LOBBY && definition.Type != EUI_TYPE.GOODS)
            {
                LunaUI.Close(definition.Type);
            }
        }

        yield return openNativeUi(EUI_TYPE.LOBBY);
        yield return until(() => nativeUi(EUI_TYPE.LOBBY) is UILobby lobby && lobby.IsProfileReady && LunaSpawn.PendingCount == 0, "Lobby presentation ready");
    }

    private IEnumerator uiContracts()
    {
        LunaSession session = LunaSession.Current;
        LunaDataTable data = LunaDataTable.Instance;
        float originalTimeScale = Time.timeScale;
        int originalItem = session.pickItemNumber;
        int originalDesign = session.EquipDesignNumber;
        string originalSkill = session.OnClickSkillName;
        string originalDungeon = session.SelectDungeonString;
        GameObject originalDungeonPrefab = session.selectDungeon;
        string[] originalLottery = data.LotteryResult.ToArray();
        try
        {
            LunaUIFormData[] definitions = LunaUI.Definitions.ToArray();
            require(definitions.Length == 26 && definitions.Select(value => value.AssetName).Distinct().Count() == 26,
                "The native UI content contract requires all 26 distinct addresses.");
            session.pickItemNumber = data.itemTable.Keys.First();
            session.EquipDesignNumber = data.itemTable.First(pair => pair.Value is EquipDesignItemData design && design.uiPrefab != null).Key;
            session.selectDungeon = Resources.Load<GameObject>("Prefabs/11Dungeons/Dungeon01");
            require(session.selectDungeon != null, "Dungeon info fixture has no authored Dungeon01.");
            session.SelectDungeonString = "Dungeon01";
            data.LotteryResult.Clear();
            data.LotteryResult.Add("Alice");

            if (includes("ui", "lobby-session-ownership"))
            {
                beginCase("ui", "lobby-session-ownership");
                yield return uiLobby();
                LunaLobbyGame lobbyGame = LunaScenes.CurrentLobbyGame;
                require(lobbyGame != null && lobbyGame.Backdrop != null, "Lobby session/backdrop is not initialized.");
                int[] ids = session.lobbyUnits.Select(unit => unit != null ? UnitLogic.From(unit).ID : 0).ToArray();
                require(ids[6] > 0, "Lobby player has no native identity.");
                Time.timeScale = 0f;
                for (int cycle = 0; cycle < 2; cycle++)
                {
                    yield return closeNativeUi(EUI_TYPE.LOBBY);
                    yield return openNativeUi(EUI_TYPE.LOBBY);
                    lobbyGame.RefreshRoster();
                    require(ReferenceEquals(lobbyGame, LunaScenes.CurrentLobbyGame), "Form reopen replaced its lobby session.");
                    require(ids.SequenceEqual(session.lobbyUnits.Select(unit => unit != null ? UnitLogic.From(unit).ID : 0)),
                        "Lobby form reopen or unchanged refresh replaced native roster lives.");
                }
                string originalHero = data.playerData.UnitNamesInDeck[0];
                try
                {
                    GameObject alternate = Resources.LoadAll<GameObject>("Prefabs/01Heroes").First(prefab => prefab.name != originalHero && prefab.GetComponent<UnitView>() != null);
                    data.playerData.UnitNamesInDeck[0] = alternate.name;
                    lobbyGame.RefreshRoster();
                    LunaUI.Open(EUI_TYPE.POPUP);
                    yield return until(() => session.lobbyUnits[0] != null && UnitLogic.From(session.lobbyUnits[0]).ID != ids[0] && LunaSpawn.PendingCount == 0,
                        "Changed lobby slot completed asynchronously");
                    require(Enumerable.Range(1, 6).All(index => (session.lobbyUnits[index] != null ? UnitLogic.From(session.lobbyUnits[index]).ID : 0) == ids[index]),
                        "Changing one deck slot replaced unrelated lobby actors.");
                    Collider2D collider;
                    if (session.lobbyUnits[0].TryGetComponent<Collider2D>(out collider))
                    {
                        require(!collider.enabled, "Late roster completion ignored the current interaction state.");
                    }
                }
                finally
                {
                    data.playerData.UnitNamesInDeck[0] = originalHero;
                    lobbyGame.RefreshRoster();
                    LunaUI.Close(EUI_TYPE.POPUP);
                }
                yield return until(() => LunaSpawn.PendingCount == 0, "Restored lobby deck");
                require(lobbyColliders(true), "Closing the popup did not restore lobby interaction.");
                yield return openNativeUi(EUI_TYPE.UPGRADE);
                yield return openNativeUi(EUI_TYPE.POPUP);
                require(lobbyColliders(false), "Nested lobby forms did not block actor interaction.");
                yield return closeNativeUi(EUI_TYPE.POPUP);
                require(lobbyColliders(false), "Closing the top popup unlocked actors beneath an open upgrade form.");
                yield return closeNativeUi(EUI_TYPE.UPGRADE);
                require(lobbyColliders(true), "Closing the final blocking form did not restore actor interaction.");

                ObjectData hero = data.UnitTable[originalHero];
                int originalLevel = hero.Level;
                try
                {
                    yield return openNativeUi(EUI_TYPE.UPGRADE);
                    int previousID = UnitLogic.From(session.lobbyUnits[0]).ID;
                    hero.Level = originalLevel + 1;
                    yield return closeNativeUi(EUI_TYPE.UPGRADE);
                    yield return until(() => session.lobbyUnits[0] != null && UnitLogic.From(session.lobbyUnits[0]).ID != previousID && LunaSpawn.PendingCount == 0,
                        "Same-prefab upgrade refreshed lobby unit data");
                    require(UnitLogic.From(session.lobbyUnits[0]).Data.Level == originalLevel + 1, "Lobby unit retained its pre-upgrade level snapshot.");
                }
                finally { hero.Level = originalLevel; lobbyGame.RefreshRoster(); }
                yield return until(() => LunaSpawn.PendingCount == 0, "Restored lobby hero level");

                string originalEquippedSkill = data.playerData.equippedSkill[0];
                try
                {
                    yield return openNativeUi(EUI_TYPE.UPGRADE);
                    int previousID = UnitLogic.From(session.lobbyUnits[6]).ID;
                    string replacement = originalEquippedSkill == "Thunder" ? "Healing" : "Thunder";
                    data.playerData.equippedSkill[0] = replacement;
                    yield return closeNativeUi(EUI_TYPE.UPGRADE);
                    yield return until(() => session.lobbyUnits[6] != null && UnitLogic.From(session.lobbyUnits[6]).ID != previousID && LunaSpawn.PendingCount == 0,
                        "Same-skin loadout refreshed lobby player data");
                    require(UnitLogic.From(session.lobbyUnits[6]).Data.PlayerLoadout.Skills[0].name == replacement,
                        "Lobby player retained its previous equipped skill snapshot.");
                }
                finally { data.playerData.equippedSkill[0] = originalEquippedSkill; lobbyGame.RefreshRoster(); }
                yield return until(() => LunaSpawn.PendingCount == 0, "Restored lobby skill loadout");
                checkOwnership();
                endCase("Unchanged form reopens retained native lives; deck, same-prefab level and same-skin skill changes refreshed data; pending/nested UI correctly blocked and restored actor interaction.");
            }

            if (includes("ui", "pending-close-and-duplicate"))
            {
                beginCase("ui", "pending-close-and-duplicate");
                yield return uiLobby();
                yield return closeNativeUi(EUI_TYPE.ITEMINFO);
                UIComponent native = GameEntry.GetComponentOrNull<UIComponent>();
                string address = uiDefinition(EUI_TYPE.ITEMINFO).AssetName;
                int first = LunaUI.Open(EUI_TYPE.ITEMINFO);
                int second = LunaUI.Open(EUI_TYPE.ITEMINFO);
                require(first > 0 && first == second, "Duplicate native UI requests received different serials.");
                require(native.IsLoadingUIForm(first), "Pending-close fixture did not exercise an asynchronous open.");
                yield return closeNativeUi(EUI_TYPE.ITEMINFO);
                yield return until(() => !native.IsLoadingUIForm(address), "Canceled form load settled");
                yield return openNativeUi(EUI_TYPE.ITEMINFO);
                require(native.GetUIForms(address).Length == 1, "Canceled/duplicate UI request left more than one native form.");
                yield return closeNativeUi(EUI_TYPE.ITEMINFO);
                checkOwnership();
                endCase("Duplicate opens shared one native serial; closing the pending request prevented a late form, and a new open remained unique.");
            }

            if (includes("ui", "equipment-stone-skull-axe"))
            {
                yield return equipmentEnhancementContract();
            }

            // Forms which depend on a battle run after all lobby forms; RESULT uses the normal loss transition last.
            foreach (LunaUIFormData definition in definitions.OrderBy(value => battleUi(value.Type) ? value.Type == EUI_TYPE.RESULT ? 2 : 1 : 0).ThenBy(value => (int)value.Type))
            {
                EUI_TYPE type = definition.Type;
                if (!includes("ui", type.ToString()))
                {
                    continue;
                }

                beginCase("ui", type.ToString());
                if (!battleUi(type))
                {
                    yield return uiLobby();
                }
                else if (!(LunaScenes.CurrentGame is BasicDungeon round) || round.IsStageStopped)
                {
                    yield return loadStage("Stage01-01");
                }

                if (type == EUI_TYPE.CHARACTERINFO)
                {
                    yield return openNativeUi(EUI_TYPE.CHARACTERLIST);
                }

                if (type == EUI_TYPE.EQUIPDESIGN || type == EUI_TYPE.SKILLINFO)
                {
                    yield return openNativeUi(EUI_TYPE.UPGRADE);
                }

                if (type == EUI_TYPE.RESULT)
                {
                    Time.timeScale = 1f;
                    UnitLogic.From(((BasicDungeon)LunaScenes.CurrentGame).gameAllyTower).stat.Hp = 0f;
                    yield return until(() => LunaScenes.CurrentGame.IsStageStopped && nativeUi(type) != null, "Normal defeat result form");
                }
                Time.timeScale = 0f;
                yield return closeNativeUi(type);
                int firstChildren = -1;
                for (int cycle = 0; cycle < 2; cycle++)
                {
                    if (type == EUI_TYPE.CHARACTERINFO)
                    {
                        ((UICharacterList)nativeUi(EUI_TYPE.CHARACTERLIST)).PickedUnitName = "Alice_Card";
                    }

                    if (type == EUI_TYPE.SKILLINFO)
                    {
                        session.OnClickSkillName = "Thunder";
                    }

                    yield return openNativeUi(type);
                    yield return until(() => LunaSpawn.PendingCount == 0, "UI native previews ready: " + type);
                    UILuna logic = nativeUi(type);
                    require(logic != null && logic.isActiveAndEnabled, "Form did not remain active after its normal OnOpen: " + type);
                    require(GameEntry.GetComponentOrNull<UIComponent>().GetUIForms(definition.AssetName).Length == 1,
                        "UI form has duplicate native instances: " + type);
                    if (type == EUI_TYPE.ACCOUNTSHOP || type == EUI_TYPE.PVP || type == EUI_TYPE.POPUP)
                    {
                        require(logic is UIPopup, "Popup alias resolved to a different implementation: " + type);
                    }

                    int children = logic.GetComponentsInChildren<Transform>(true).Length;
                    if (cycle == 0)
                    {
                        firstChildren = children;
                    }
                    else
                    {
                        require(children == firstChildren, "Repeated OnOpen changed child count: " + type + " " + firstChildren + " -> " + children);
                    }

                    checkOwnership();
                    mCurrent.observations.Add("open " + (cycle + 1) + ": native " + logic.UIForm.SerialID + ", children " + children);
                    yield return closeNativeUi(type);
                }
                if (type == EUI_TYPE.CHARACTERINFO)
                {
                    yield return closeNativeUi(EUI_TYPE.CHARACTERLIST);
                }

                if (type == EUI_TYPE.EQUIPDESIGN || type == EUI_TYPE.SKILLINFO)
                {
                    yield return closeNativeUi(EUI_TYPE.UPGRADE);
                }

                endCase("Opened and closed the real native form twice with its required selection/scene state; native identity and hierarchy size remained consistent.");
            }
        }
        finally
        {
            Time.timeScale = originalTimeScale;
            session.pickItemNumber = originalItem;
            session.EquipDesignNumber = originalDesign;
            session.OnClickSkillName = originalSkill;
            session.SelectDungeonString = originalDungeon;
            session.selectDungeon = originalDungeonPrefab;
            data.LotteryResult.Clear();
            data.LotteryResult.AddRange(originalLottery);
        }
    }
}
#endif
