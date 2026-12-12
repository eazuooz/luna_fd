#if UNITY_EDITOR || DEBUG
using System.Collections;
using System.Linq;
using Luna.Gameplay;
using UnityEngine;
using UnityEngine.UI;

public sealed partial class LunaNativeValidation
{
    private IEnumerator presentationContracts()
    {
        yield return ensureFixtureLobby();
        beginCase("presentation", "initial-selection-and-party-return");
        System.Collections.Generic.Dictionary<string, bool> progress = LunaDataTable.Instance.StageTable.ToDictionary(pair => pair.Key, pair => pair.Value.bCleared);
        string originalStage = LunaDataTable.Instance.playerData.SaveStageName;
        int originalUnlocked = LunaDataTable.Instance.playerData.UnlockedFloor;
        bool bOriginalComplete = LunaDataTable.Instance.playerData.bCampaignComplete;
        try
        {
            foreach (StageData stage in LunaDataTable.Instance.StageTable.Values)
            {
                stage.bCleared = false;
            }

            LunaDataTable.Instance.playerData.SaveStageName = "Stage01-01";
            LunaDataTable.Instance.playerData.UnlockedFloor = 1;
            LunaDataTable.Instance.playerData.bCampaignComplete = false;
            yield return openNativeUi(EUI_TYPE.SELECTSTAGE);
            yield return until(() => nativeUi(EUI_TYPE.STAGEINFO) != null, "Initial map detail");
            require(LunaSession.Current.CurrentStageName == LunaDataTable.Instance.playerData.SaveStageName,
                "First open did not select the saved campaign stage.");
            UILuna map = nativeUi(EUI_TYPE.SELECTSTAGE);
            string finalStage = LunaStageTables.Stages.GetAllDataRows().Where(row => row.Kind == ELunaStageKind.Basic).OrderBy(row => row.ID).Last().Key;
            map.GetComponentsInChildren<StageButton>().Single(row => row.name == finalStage).GetComponent<Button>().onClick.Invoke();
            yield return until(() => nativeUi(EUI_TYPE.STAGEINFO) != null, "Locked stage detail");
            UILuna detail = nativeUi(EUI_TYPE.STAGEINFO);
            require(!detail.transform.Find("BackGround/StartButton").GetComponent<Button>().interactable, "Locked floor enabled battle entry.");
            require(detail.transform.Find("BackGround/StageBriefing").GetComponent<Text>().text.Contains("목표:"), "Stage goal was not presented.");
            Text briefing = detail.transform.Find("BackGround/StageBriefing").GetComponent<Text>();
            using (var generator = new TextGenerator())
            {
                require(generator.GetPreferredHeight(briefing.text, briefing.GetGenerationSettings(briefing.rectTransform.rect.size)) <= briefing.rectTransform.rect.height + 0.1f,
                            "The locked final stage briefing clips its goal, reward or tactical tip.");
            }

            detail.transform.Find("BackGround/SelectButton").GetComponent<Button>().onClick.Invoke();
            yield return until(() => nativeUi(EUI_TYPE.CHARACTERLIST) != null && !LunaUI.IsOpenOrLoading(EUI_TYPE.STAGEINFO), "Map party action");
            yield return closeNativeUi(EUI_TYPE.CHARACTERLIST);
            yield return until(() => nativeUi(EUI_TYPE.STAGEINFO) != null, "Return to selected detail");
            require(LunaSession.Current.CurrentStageName == finalStage, "Party return lost the selected stage.");
            map.transform.Find("Dungeon_Tab").GetComponent<Button>().onClick.Invoke();
            map.GetComponentsInChildren<StageButton>().Single(row => row.name == "Dungeon01").GetComponent<Button>().onClick.Invoke();
            yield return until(() => nativeUi(EUI_TYPE.DUNGEONINFO) != null, "Dungeon detail round trip");
            yield return closeNativeUi(EUI_TYPE.DUNGEONINFO);
            map.transform.Find("Stage_Tab").GetComponent<Button>().onClick.Invoke();
            yield return until(() => nativeUi(EUI_TYPE.STAGEINFO) != null, "Campaign detail after dungeon tab");
            require(LunaSession.Current.CurrentStageName == finalStage, "Dungeon preview replaced the saved campaign selection or left an empty detail panel.");
            yield return closeNativeUi(EUI_TYPE.SELECTSTAGE);
            yield return closeNativeUi(EUI_TYPE.STAGEINFO);
        }
        finally
        {
            foreach (System.Collections.Generic.KeyValuePair<string, bool> pair in progress)
            {
                LunaDataTable.Instance.StageTable[pair.Key].bCleared = pair.Value;
            }

            LunaDataTable.Instance.playerData.SaveStageName = originalStage;
            LunaDataTable.Instance.playerData.UnlockedFloor = originalUnlocked;
            LunaDataTable.Instance.playerData.bCampaignComplete = bOriginalComplete;
        }
        endCase("First open populated the right panel; selecting a locked floor and opening/closing formation retained the selection.");

        beginCase("presentation", "skill-upgrade-material-transaction");
        LunaDataTable table = LunaDataTable.Instance;
        SkillData skill = table.skiiTable["FireBall"];
        ItemData stones = table.itemTable[1001];
        int oldLevel = skill.level;
        int oldStones = stones.itemCount;
        try
        {
            skill.level = 4;
            stones.itemCount = LunaEconomy.SkillStoneCost(4);
            yield return openNativeUi(EUI_TYPE.UPGRADE);
            LunaSession.Current.OnClickSkillName = "FireBall";
            yield return openNativeUi(EUI_TYPE.SKILLINFO);
            var info = (UISkillInfo)nativeUi(EUI_TYPE.SKILLINFO);
            Button button = info.transform.Find("UpgradeSkill").GetComponent<Button>();
            require(button.interactable, "Affordable skill upgrade is disabled.");
            button.onClick.Invoke();
            require(skill.level == 5 && stones.itemCount == 0 && !button.interactable, "Skill upgrade cost/next state differs from its actual transaction.");
            info.OnClickSkillLevelUp();
            require(skill.level == 5 && stones.itemCount == 0, "Insufficient materials allowed a free skill level.");
            skill.level = LunaEconomy.SKILL_MAX_LEVEL;
            stones.itemCount = 1000;
            require(!LunaEconomy.TryLevelUpSkill(skill) && stones.itemCount == 1000, "Max skill level charged materials or advanced.");
        }
        finally { skill.level = oldLevel; stones.itemCount = oldStones; }
        yield return closeNativeUi(EUI_TYPE.SKILLINFO);
        yield return closeNativeUi(EUI_TYPE.UPGRADE);
        endCase("The real upgrade callback charged exactly the displayed stones, crossed LV5, rejected an unaffordable repeat and respected LV20.");

        beginCase("presentation", "inventory-selection-and-real-destination");
        yield return openNativeUi(EUI_TYPE.INVENTORY);
        yield return until(() => nativeUi(EUI_TYPE.ITEMINFO) != null, "First inventory detail");
        Button cell = nativeUi(EUI_TYPE.INVENTORY).GetComponentsInChildren<Button>(true).First(button => button.name == "OwnedItem_1001");
        cell.onClick.Invoke();
        yield return until(() => nativeUi(EUI_TYPE.ITEMINFO) != null, "Selected skill stones");
        require(nativeUi(EUI_TYPE.ITEMINFO).transform.Find("BackGround/Profile/MainText").GetComponent<Text>().text.Contains("보유 수량"), "Item count missing from detail.");
        nativeUi(EUI_TYPE.ITEMINFO).transform.Find("BackGround/Button").GetComponent<Button>().onClick.Invoke();
        yield return until(() => nativeUi(EUI_TYPE.UPGRADE) != null && !LunaUI.IsOpenOrLoading(EUI_TYPE.INVENTORY), "Inventory use destination");
        require(nativeUi(EUI_TYPE.UPGRADE).GetComponentsInChildren<ScrollRect>().Any(scroll => scroll.name == "Skill_ScrollView"), "Skill materials routed to the wrong upgrade tab.");
        yield return closeNativeUi(EUI_TYPE.UPGRADE);
        endCase("The inventory selected an owned item on open, exposed quantity and navigated to actual skill growth without a fictitious currency charge.");

        beginCase("presentation", "growth-affordability-and-party-slot-guards");
        PlayerData profile = table.playerData;
        int oldGold = profile.Gold;
        try
        {
            profile.Gold = LunaEconomy.UnitLevelCost(profile.LunaLevel) - 1;
            yield return openNativeUi(EUI_TYPE.UPGRADE);
            Transform row = nativeUi(EUI_TYPE.UPGRADE).GetComponentsInChildren<Transform>(true).Single(child => child.name == "Luna_LevelUp");
            Button button = row.GetComponentsInChildren<Button>(true).First();
            require(!button.interactable, "Below-cost gold enabled permanent growth.");
            profile.Gold++;
            yield return null;
            require(button.interactable && button.GetComponentsInChildren<Text>(true).Any(label => label.text.Contains(profile.Gold.ToString("N0"))), "Displayed growth price or affordability differs from the actual cost.");
            yield return closeNativeUi(EUI_TYPE.UPGRADE);
            yield return openNativeUi(EUI_TYPE.CHARACTERLIST);
            var list = (UICharacterList)nativeUi(EUI_TYPE.CHARACTERLIST);
            foreach (UICharacterButton card in list.GetComponentsInChildren<UICharacterButton>())
            {
                Text nameLabel = card.GetComponentsInChildren<Text>().Single(label => label.name == "NameText");
                TextGenerationSettings settings = nameLabel.GetGenerationSettings(nameLabel.rectTransform.rect.size);
                using (var generator = new TextGenerator())
                {
                    require(generator.GetPreferredHeight(nameLabel.text, settings) <= nameLabel.rectTransform.rect.height + 0.1f,
                                        "Collection name exceeds its text rectangle: " + nameLabel.text);
                }
            }
            string hero = table.heroTable.First(key => !string.IsNullOrEmpty(key) && !profile.UnitNamesInDeck.Contains(key));
            ObjectData unit = table.UnitTable[hero];
            int oldCards = unit.cardCount;
            string[] deck = profile.UnitNamesInDeck.ToArray();
            try
            {
                unit.cardCount = Mathf.Max(1, oldCards);
                list.ReadyToJoinMyDeck(hero);
                list.OnClickDeckUnitButton(4);
                list.OnClickReleaseButton();
                require(profile.UnitNamesInDeck.SequenceEqual(deck), "An owned hero entered the first soldier slot.");
            }
            finally { unit.cardCount = oldCards; }
        }
        finally { profile.Gold = oldGold; }
        yield return closeNativeUi(EUI_TYPE.CHARACTERLIST);
        endCase("Displayed growth cost matched the real wallet threshold and formation rejected an owned hero in a soldier slot.");

        beginCase("presentation", "result-party-destination");
        yield return loadStage("Stage01-01");
        var round = (BasicDungeon)LunaScenes.CurrentGame;
        UnitLogic.From(round.gameAllyTower).stat.Hp = 0f;
        yield return until(() => nativeUi(EUI_TYPE.RESULT) != null, "Defeat summary");
        require(nativeUi(EUI_TYPE.RESULT).transform.Find("BattleSummary").GetComponent<Text>().text.Contains("소환"), "Result omitted battle actions.");
        ((UIResult)nativeUi(EUI_TYPE.RESULT)).PartyBt();
        yield return until(() => LunaScenes.CurrentScene == "Lobby" && !LunaScenes.IsTransitioning && nativeUi(EUI_TYPE.CHARACTERLIST) != null, "Result to lobby formation");
        require(nativeUi(EUI_TYPE.RESULT) == null && LunaScenes.CurrentGame == null, "Formation stayed behind a completed battle popup.");
        yield return closeNativeUi(EUI_TYPE.CHARACTERLIST);
        endCase("Defeat summary counted actions and the formation button returned to a ready lobby instead of opening beneath the result.");
    }

    private IEnumerator collectionPanelCaptures()
    {
        var oldSize = new Vector2Int(Screen.width, Screen.height);
        System.Collections.Generic.Dictionary<string, bool> progress = LunaDataTable.Instance.StageTable.ToDictionary(pair => pair.Key, pair => pair.Value.bCleared);
        string originalStage = LunaDataTable.Instance.playerData.SaveStageName;
        int originalUnlocked = LunaDataTable.Instance.playerData.UnlockedFloor;
        bool bOriginalComplete = LunaDataTable.Instance.playerData.bCampaignComplete;
        try
        {
            foreach (Vector2Int size in new[] { new Vector2Int(1280, 720), new Vector2Int(1920, 1080), new Vector2Int(1024, 768) })
            {
                Screen.SetResolution(size.x, size.y, FullScreenMode.Windowed);
                yield return new WaitForSecondsRealtime(0.2f);
                yield return ensureFixtureLobby();
                foreach (StageData stage in LunaDataTable.Instance.StageTable.Values)
                {
                    stage.bCleared = false;
                }

                LunaDataTable.Instance.playerData.SaveStageName = "Stage01-01";
                LunaDataTable.Instance.playerData.UnlockedFloor = 1;
                LunaDataTable.Instance.playerData.bCampaignComplete = false;
                yield return openNativeUi(EUI_TYPE.SELECTSTAGE);
                yield return until(() => nativeUi(EUI_TYPE.STAGEINFO) != null, "Initial selection capture");
                captureFlowPanel("map-initial-" + size.x + "x" + size.y, nativeUi(EUI_TYPE.STAGEINFO), size.x, size.y,
                    "BackGround/StageBriefing", "BackGround/StageArtwork", "BackGround/StartButton");
                yield return closeNativeUi(EUI_TYPE.SELECTSTAGE);
                yield return closeNativeUi(EUI_TYPE.STAGEINFO);
                foreach (System.Collections.Generic.KeyValuePair<string, bool> pair in progress)
                {
                    LunaDataTable.Instance.StageTable[pair.Key].bCleared = pair.Value;
                }

                LunaDataTable.Instance.playerData.SaveStageName = originalStage;
                LunaDataTable.Instance.playerData.UnlockedFloor = originalUnlocked;
                LunaDataTable.Instance.playerData.bCampaignComplete = bOriginalComplete;
                yield return openNativeUi(EUI_TYPE.CHARACTERLIST);
                captureFlowPanel("collection-" + size.x + "x" + size.y, nativeUi(EUI_TYPE.CHARACTERLIST), size.x, size.y, "PartyHelp", "SortOwned");
                ((UICharacterList)nativeUi(EUI_TYPE.CHARACTERLIST)).PickedUnitName = "Alice_Card";
                yield return openNativeUi(EUI_TYPE.CHARACTERINFO);
                captureFlowPanel("character-info-" + size.x + "x" + size.y, nativeUi(EUI_TYPE.CHARACTERINFO), size.x, size.y, "levelupTab", "wakeUpTab");
                yield return closeNativeUi(EUI_TYPE.CHARACTERINFO);
                yield return closeNativeUi(EUI_TYPE.CHARACTERLIST);
                yield return openNativeUi(EUI_TYPE.UPGRADE);
                captureFlowPanel("growth-" + size.x + "x" + size.y, nativeUi(EUI_TYPE.UPGRADE), size.x, size.y, "Board");
                LunaSession.Current.OnClickSkillName = "FireBall";
                yield return openNativeUi(EUI_TYPE.SKILLINFO);
                captureFlowPanel("skill-info-" + size.x + "x" + size.y, nativeUi(EUI_TYPE.SKILLINFO), size.x, size.y, "UpgradeSkill", "SkillResourceHint");
                yield return closeNativeUi(EUI_TYPE.SKILLINFO);
                yield return closeNativeUi(EUI_TYPE.UPGRADE);
                yield return openNativeUi(EUI_TYPE.INVENTORY);
                yield return until(() => nativeUi(EUI_TYPE.ITEMINFO) != null, "Inventory detail capture");
                captureFlowPanel("inventory-" + size.x + "x" + size.y, nativeUi(EUI_TYPE.ITEMINFO), size.x, size.y, "BackGround/Button", "BackGround/Profile/MainText");
                yield return closeNativeUi(EUI_TYPE.INVENTORY);
                yield return closeNativeUi(EUI_TYPE.ITEMINFO);
            }
        }
        finally
        {
            foreach (System.Collections.Generic.KeyValuePair<string, bool> pair in progress)
            {
                LunaDataTable.Instance.StageTable[pair.Key].bCleared = pair.Value;
            }

            LunaDataTable.Instance.playerData.SaveStageName = originalStage;
            LunaDataTable.Instance.playerData.UnlockedFloor = originalUnlocked;
            LunaDataTable.Instance.playerData.bCampaignComplete = bOriginalComplete;
            Screen.SetResolution(oldSize.x, oldSize.y, FullScreenMode.Windowed);
        }
    }
}
#endif
