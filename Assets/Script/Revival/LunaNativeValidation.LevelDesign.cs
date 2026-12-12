#if UNITY_EDITOR || DEBUG
using System.Collections;
using System.IO;
using System.Linq;
using GameFramework;
using GameFramework.Setting;
using Luna.Gameplay;
using UnityEngine;
using UnityEngine.UI;

public sealed partial class LunaNativeValidation
{
    private IEnumerator levelDesignContracts()
    {
        yield return ensureFixtureLobby();
        yield return cardShopContract();
        prototypeSaveContract();
        yield return stageSelectionContract();
        yield return bossPhaseContract();
        yield return turnToThreatContract();
        yield return campaignReplayContract();
        yield return campaignFinaleContract();
        yield return battleFeedbackContracts();
        yield return presentationRepairContracts();
        yield return presentationContracts();
        yield return developerModeContracts();
    }

    private IEnumerator presentationRepairContracts()
    {
        beginCase("presentation", "shop-reveal-layer-and-close");
        yield return ensureFixtureLobby();
        PlayerData profile = LunaDataTable.Instance.playerData;
        profile.Gold = LunaEconomy.SINGLE_DRAW_GOLD;
        yield return openNativeUi(EUI_TYPE.GAMESHOP);
        var shop = (UIGameShop)nativeUi(EUI_TYPE.GAMESHOP);
        shop.OnClickSummon();
        yield return until(() => nativeUi(EUI_TYPE.LOTTERY) != null, "Paid draw result");
        var reveal = (UILottery)nativeUi(EUI_TYPE.LOTTERY);
        require(LunaUI.IsTop(EUI_TYPE.LOTTERY) && !shop.gameObject.activeInHierarchy &&
            reveal.GetComponentsInChildren<Canvas>().Count(canvas => canvas.overrideSorting) == 1,
            "The paid reveal is behind its shop or an avatar bypasses its form depth.");
        require(profile.Gold == 0, "Paid reveal did not charge once.");
        yield return new WaitForSecondsRealtime(0.6f);
        reveal.Continue();
        yield return until(() => !LunaUI.IsOpenOrLoading(EUI_TYPE.LOTTERY) && shop.gameObject.activeInHierarchy,
            "Reveal close restores shop");
        yield return closeNativeUi(EUI_TYPE.GAMESHOP);
        endCase("A real paid purchase covered the shop, inherited canvas depth and returned to the shop without residual avatars.");

        beginCase("presentation", "map-viewport-and-dungeon-artwork");
        yield return openNativeUi(EUI_TYPE.SELECTSTAGE);
        UILuna map = nativeUi(EUI_TYPE.SELECTSTAGE);
        yield return null;
        map.transform.Find("Stage_Tab/Stage_ScrollView").GetComponent<ScrollRect>().verticalNormalizedPosition = 1f;
        Canvas.ForceUpdateCanvases();
        var viewport = (RectTransform)map.transform.Find("Stage_Tab/Stage_ScrollView/Stage_Viewport");
        StageButton first = map.GetComponentsInChildren<StageButton>(true).Single(row => row.name == "Stage01-01");
        var firstRect = (RectTransform)first.transform;
        Vector3[] corners = new Vector3[4];
        firstRect.GetWorldCorners(corners);
        Vector2[] local = corners.Select(corner => (Vector2)viewport.InverseTransformPoint(corner)).ToArray();
        mCurrent.observations.Add("Stage row in viewport " + viewport.rect + ": " + string.Join(", ", local.Select(point => point.ToString())));
        require(local.All(point => point.x >= viewport.rect.xMin - 0.1f && point.x <= viewport.rect.xMax + 0.1f &&
            point.y >= viewport.rect.yMin - 0.1f && point.y <= viewport.rect.yMax + 0.1f),
            "The first stage row is clipped by its viewport.");
        first.GetComponent<Button>().onClick.Invoke();
        yield return until(() => nativeUi(EUI_TYPE.STAGEINFO) != null, "Map side preview");
        UILuna detail = nativeUi(EUI_TYPE.STAGEINFO);
        require(!detail.transform.Find("Image").gameObject.activeInHierarchy, "The side preview covers the whole map.");
        map.transform.Find("Dungeon_Tab").GetComponent<Button>().onClick.Invoke();
        StageButton[] cards = map.GetComponentsInChildren<StageButton>().ToArray();
        require(cards.Length == 5 && cards.All(card => card.transform.Find("DungeonImage").GetComponent<Image>().sprite != null &&
            !string.IsNullOrWhiteSpace(card.transform.Find("Manual").GetComponent<Text>().text)),
            "A public dungeon lost its artwork or description.");
        yield return closeNativeUi(EUI_TYPE.SELECTSTAGE);
        endCase("The original illustrated dungeon cards listed all five encounters, and the stage row fit its map viewport.");

        beginCase("presentation", "initial-camera-follow-with-ui-and-shake");
        yield return loadStage("Stage01-01");
        LunaGame game = LunaScenes.CurrentGame;
        holdRoundActors(game);
        var player = (PlayerLogic)game.Player;
        Camera camera = LunaBootstrap.GameplayCamera;
        float startX = camera.transform.position.x;
        player.SetMovement(1);
        yield return new WaitForSeconds(2f);
        game.ShakeCameraOn(2);
        active<UIPlayer>().OnClickSummon(4);
        yield return new WaitForSeconds(4f);
        player.NMove();
        Vector3 point = camera.WorldToViewportPoint(player.transform.position);
        require(camera.transform.position.x > startX + 1f && point.x >= 0.05f && point.x <= 0.95f &&
            (game.IsCameraAttached || game.ShouldFollowCamera), "First-life movement or camera shake lost camera tracking.");
        yield return ensureFixtureLobby();
        endCase("Normal first-life movement stayed inside the following camera after a summon action and camera shake.");
    }

    private IEnumerator battleFeedbackContracts()
    {
        foreach (LunaGame.EEndReason reason in new[] { LunaGame.EEndReason.TimeExpired, LunaGame.EEndReason.TowerDestroyed, LunaGame.EEndReason.PlayerDefeated })
        {
            beginCase("feedback", "result-" + reason);
            if (reason == LunaGame.EEndReason.PlayerDefeated)
            {
                yield return loadDungeonFixture("Dungeon01");
            }
            else
            {
                yield return loadStage("Stage01-01");
            }

            LunaGame game = LunaScenes.CurrentGame;
            holdRoundActors(game);
            Time.timeScale = 5f;
            if (reason == LunaGame.EEndReason.TimeExpired)
            {
                var basic = (BasicDungeon)game;
                UnitLogic.From(basic.gameEnemyTower).stat.Hp = UnitLogic.From(basic.gameEnemyTower).HealthBarHpPoint * 0.42f;
                float limit = game.Definition.Row.TimeLimit;
                try
                {
                    game.Definition.Row.TimeLimit = game.StageCount + 0.2f;
                    yield return until(() => active<UIResult>() != null, "Timeout result");
                }
                finally { game.Definition.Row.TimeLimit = limit; }
                require(Mathf.Abs(game.RemainingObjectiveHealth - 0.42f) < 0.001f &&
                    active<UIResult>().transform.Find("ResultBoard/ResultText").GetComponent<Text>().text.Contains("42%"),
                    "Timeout result lost the frozen objective health.");
            }
            else
            {
                if (game is BasicDungeon basic)
                {
                    UnitLogic.From(basic.gameAllyTower).stat.Hp = 0f;
                }
                else
                {
                    game.Player.stat.Hp = 0f;
                }

                yield return until(() => active<UIResult>() != null, "Defeat result");
            }
            require(!game.IsStageWon && game.ResultReason == reason, "The real end condition produced the wrong defeat reason.");
            Canvas.ForceUpdateCanvases();
            Text detail = active<UIResult>().transform.Find("ResultBoard/ResultText").GetComponent<Text>();
            require(detail.cachedTextGenerator.lines.Count == 2,
                "The rendered result clipped its objective-health line.");
            yield return ensureFixtureLobby();
            endCase("Normal timeout, tower destruction or player death produced its distinct result and retained objective progress.");
        }
        yield return summonFeedbackContract();
        yield return openingGuidanceContract();
        yield return attackWarningContract();
    }

    private IEnumerator summonFeedbackContract()
    {
        beginCase("feedback", "summon-status-and-health");
        yield return loadStage("Stage01-01");
        LunaGame game = LunaScenes.CurrentGame;
        holdRoundActors(game);
        UIPlayer hud = active<UIPlayer>();
        LunaBattleRoster roster = game.Roster;
        roster.Gold = 0;
        yield return until(() => roster.GetSlot(0).Remaining <= 0f, "Normal summon cooldown");
        require(hud.SummonStatus(0).Contains("부족"), "Unaffordable summon is not explained.");
        roster.Gold = 100;
        require(hud.SummonStatus(0) == "소환 가능", "Ready summon is not distinguished.");
        hud.OnClickSummon(0);
        yield return until(() => roster.GetSlot(0).LiveUnit != null, "Real hero summon");
        UnitLogic hero = roster.GetSlot(0).LiveUnit;
        hero.Invincible(0f);
        hero.stat.Hp = hero.HealthBarHpPoint * 0.25f;
        yield return null;
        require(hud.SummonStatus(0).Contains("HP 25%") && !roster.CanSummon(0) &&
            hud.SummonCards[0].StatusText.text.Contains("HP 25%"),
            "Live hero health is absent or the status enables a duplicate summon.");
        hud.OnClickSummon(4);
        yield return until(() => !roster.GetSlot(4).IsPending, "Real soldier summon");
        require(roster.GetSlot(4).Remaining > 0f && hud.SummonStatus(4).StartsWith("대기 "),
            "Soldier cooldown has no duration.");
        yield return ensureFixtureLobby();
        endCase("Actual HUD requests separated unaffordable/ready/live/cooldown states and showed injured hero health.");
    }

    private IEnumerator openingGuidanceContract()
    {
        beginCase("feedback", "first-three-floors-guidance-and-opening-skill");
        PlayerData profile = LunaDataTable.Instance.playerData;
        System.Collections.Generic.List<string> oldSkills = profile.equippedSkill.ToList();
        profile.equippedSkill = new[] { "FireBall", "Healing", "Thunder" }.ToList();
        try
        {
            for (int floor = 1; floor <= 3; floor++)
            {
                string key = "Stage01-0" + floor;
                StageData progress = LunaDataTable.Instance.StageTable[key];
                bool bCleared = progress.bCleared;
                progress.bCleared = false;
                try
                {
                    yield return loadStage(key);
                    LunaGame game = LunaScenes.CurrentGame;
                    holdRoundActors(game);
                    Time.timeScale = 4f;
                    if (floor == 1)
                    {
                        yield return until(() => game.Roster.CanSummon(4), "Starter soldier affordability");
                        active<UIPlayer>().OnClickSummon(4);
                        yield return until(() => game.Roster.SummonsCompleted > 0, "Guided summon native completion");
                        require(game.GuidanceText.Contains("동료 합류 완료"), "Summon guidance did not advance.");
                    }
                    else
                    {
                        var player = (PlayerLogic)game.Player;
                        if (floor == 2)
                        {
                            player.SetMovement(-1);
                            yield return until(() => game.HasRetreated, "Normal player retreat");
                            player.NMove();
                            require(game.GuidanceText.Contains("후퇴 완료"), "Movement guidance did not advance.");
                            player.stat.Hp = player.HealthBarHpPoint * 0.5f;
                        }
                        string skill = floor == 2 ? "Healing" : "FireBall";
                        PlayerSkillSnapshot snapshot = player.Abilities.Loadout.Skills.Single(value => value.name == skill);
                        yield return until(() => player.Abilities.Ready(snapshot) && game.Roster.Mana >= snapshot.mana,
                            "Opening skill with natural mana and cooldown", 12f);
                        int mana = game.Roster.Mana;
                        active<UISkill>().transform.Find("Skill_Button_" + (floor == 2 ? 1 : 0)).GetComponent<Button>().onClick.Invoke();
                        require(game.SkillsUsed == 1 && game.Roster.Mana == mana - snapshot.mana &&
                            player.Abilities.Remaining(snapshot) == snapshot.coolTime && game.FirstSkillTime <= 10f,
                            "Opening skill did not use the real cost or restore its full reuse cooldown.");
                        require(game.GuidanceText.Contains(floor == 2 ? "회복 완료" : "스킬 사용 완료"), "Skill guidance did not advance.");
                    }
                    yield return null;
                    require(active<UIPlayer>().transform.Find("BattleGuidance").GetComponent<Text>().text == game.GuidanceText,
                        "The tutorial action was not reflected in the visible HUD.");
                    yield return ensureFixtureLobby();
                }
                finally { progress.bCleared = bCleared; }
            }
        }
        finally { profile.equippedSkill = oldSkills; }
        endCase("Real summon, movement, heal and attack callbacks advanced opening guidance. Natural first skills were affordable by 10 seconds and paid once.");
    }

    private IEnumerator attackWarningContract()
    {
        beginCase("feedback", "dragon-mark-dodge-hit-and-death-cancel");
        yield return ensureFixtureLobby();
        int round = newFixtureRound();
        GameObject prefab = Resources.Load<GameObject>("Prefabs/03EliteMonters/RedDragon");
        RedDragon dragon = null;
        PlayerLogic victim = null;
        try
        {
            GameObject playerPrefab = LunaSession.Current.Players[0];
            yield return showFixture<PlayerLogic>(playerPrefab, controlledData(playerPrefab, new Vector3(-1f, 0f), round, EUnitSide.Allied), actor => victim = actor);
            yield return showFixture<RedDragon>(prefab, controlledData(prefab, Vector3.zero, round, EUnitSide.Enemy), actor => dragon = actor);
            holdAutomaticActions(victim);
            holdAutomaticActions(dragon);
            noDefence(victim);
            float before = victim.stat.Hp;
            dragon.BeginSkill();
            yield return until(() => dragon.WarningPosition.HasValue, "Natural dragon skill warning");
            require(dragon.WarningSeconds >= 0.6f && victim.stat.Hp == before, "The warning arrived after damage or left no reaction time.");
            Vector3 marked = dragon.WarningPosition.Value;
            victim.SetMovement(-1);
            yield return until(() => Mathf.Abs(victim.transform.position.x - marked.x) > dragon.WarningRadius + 0.05f,
                "Normal player movement leaves the marked area", 1f);
            victim.NMove();
            yield return until(() => !dragon.WarningPosition.HasValue, "Marked strike resolves");
            require(victim.stat.Hp == before, "The marked strike followed an escaped target.");
            yield return until(() => dragon.WarningPosition.HasValue, "Second marked strike");
            yield return until(() => victim.stat.Hp < before, "Remaining in the marked area takes damage");
            yield return until(() => dragon.WarningPosition.HasValue, "Third marked strike");
            float afterHit = victim.stat.Hp;
            dragon.stat.Hp = 0f;
            yield return new WaitForSeconds(1.2f);
            require(victim.stat.Hp == afterHit && !dragon.WarningPosition.HasValue, "A defeated caster left a damaging pending strike or warning.");
        }
        finally { LunaSpawn.CancelRound(round); }
        yield return retireFixture(round);
        endCase("The actual native skill warned before damage, missed an escaped target, hit a stationary target, and cancelled on caster death.");
    }

    private IEnumerator cardShopContract()
    {
        beginCase("economy", "finite-card-shop");
        LunaDataTable data = LunaDataTable.Instance;
        PlayerData profile = data.playerData;
        profile.bBeginning = true;
        profile.Gold = LunaEconomy.SINGLE_DRAW_GOLD + LunaEconomy.BUNDLE_DRAW_GOLD;
        int initialCards = data.UnitTable.Values.Sum(unit => unit.cardCount);
        int initialGold = profile.Gold;
        int stones = profile.StarStone;
        yield return openNativeUi(EUI_TYPE.GAMESHOP);
        var shop = (UIGameShop)nativeUi(EUI_TYPE.GAMESHOP);
        UIGoods goods = active<UIGoods>();
        require(goods != null && !goods.transform.Find("Ruby").gameObject.activeSelf &&
            !shop.transform.Find("Board/Summon_Tab/Summon_ScrollView/Summon_Scroll View_Viewport/Summon_Content/ViewAD").gameObject.activeSelf,
            "The wallet or shop still exposes a prototype currency or ad button.");
        shop.OnClickBuyStarStone();
        require(profile.StarStone == stones, "The prototype shop granted free stones.");
        shop.OnClickSummons();
        shop.OnClickSummons();
        yield return until(() => nativeUi(EUI_TYPE.LOTTERY) != null, "Free starter reveal");
        require(!profile.bBeginning && profile.Gold == initialGold && data.LotteryResult.Count == 5 &&
            data.LotteryResult.Distinct().Count() == 5 &&
            data.UnitTable.Values.Sum(unit => unit.cardCount) == initialCards + 5,
            "Starter pack repeated, charged, or granted the wrong number of cards.");
        yield return closeNativeUi(EUI_TYPE.LOTTERY);
        shop.OnClickSummon();
        yield return until(() => nativeUi(EUI_TYPE.LOTTERY) != null, "Paid single reveal");
        require(profile.Gold == LunaEconomy.BUNDLE_DRAW_GOLD && data.LotteryResult.Count == 1, "Single draw did not charge once.");
        yield return closeNativeUi(EUI_TYPE.LOTTERY);
        shop.OnClickSummons();
        yield return until(() => nativeUi(EUI_TYPE.LOTTERY) != null, "Paid bundle reveal");
        require(profile.Gold == 0 && data.LotteryResult.Count == 10 &&
            data.LotteryResult.Any(name => data.UnitTable[name].UnitType == EUnitType.Hero) &&
            data.UnitTable.Values.Sum(unit => unit.cardCount) == initialCards + 16, "Bundle gold, quantity or hero guarantee failed.");
        yield return closeNativeUi(EUI_TYPE.LOTTERY);
        shop.OnClickSummon();
        require(!LunaUI.IsOpenOrLoading(EUI_TYPE.LOTTERY) && profile.Gold == 0 &&
            data.UnitTable.Values.Sum(unit => unit.cardCount) == initialCards + 16, "Insufficient gold yielded an award.");
        yield return closeNativeUi(EUI_TYPE.GAMESHOP);
        require(LunaRuntimeData.Reload() && profile.Gold == 0 && !profile.bBeginning &&
            data.UnitTable.Values.Sum(unit => unit.cardCount) == initialCards + 16, "Paid shop progress did not survive reload.");

        ObjectData unit = data.UnitTable["Alice"];
        EUltState oldRank = unit.ultState;
        int oldCards = unit.cardCount;
        int oldStones = profile.StarStone;
        unit.ultState = EUltState.STAR5;
        unit.cardCount = LunaEconomy.RankCardCost(unit.ultState);
        profile.StarStone = 0;
        require(!LunaEconomy.TryRankUp(profile, unit), "A rank upgrade borrowed missing stones.");
        profile.StarStone = LunaEconomy.RankStoneCost(unit.ultState);
        require(LunaEconomy.TryRankUp(profile, unit) && unit.ultState == EUltState.ULT1 &&
            unit.cardCount == 0 && profile.StarStone == 0, "Rank upgrade did not deduct exact cards and stones.");
        unit.ultState = oldRank;
        unit.cardCount = oldCards;
        profile.StarStone = oldStones;
        endCase("Real shop UI paid once, revealed 5/1/10 cards, guaranteed a bundle hero, rejected overspending and persisted the purchase. Rank costs use both balances.");
    }

    private void prototypeSaveContract()
    {
        beginCase("economy", "v1-wallet-and-progress-migration");
        LunaDataTable data = LunaDataTable.Instance;
        PlayerData profile = data.playerData;
        ISettingManager settings = GameFrameworkEntry.GetModule<ISettingManager>();
        const string KEY = "Luna.Progress.v1";
        require(LunaRuntimeData.SaveNow(), "Seed before migration fixture.");
        string original = settings.GetString(KEY);
        try
        {
            profile.Gold = 1186567 + 2400;
            profile.StarStone = 1234567 + 4000;
            profile.SaveStageName = "Stage01-06";
            ObjectData alice = data.UnitTable["Alice"];
            alice.cardCount = 103;
            alice.ultState = EUltState.ULT2;
            alice.Level = 4;
            require(LunaRuntimeData.SaveNow(), "Seed prototype wallet.");
            string legacy = settings.GetString(KEY).Replace("\"version\":2", "\"version\":1");
            require(legacy.Contains("\"version\":1"), "Fixture did not produce a v1 document.");
            settings.SetString(KEY, legacy);
            require(settings.Save() && LunaRuntimeData.Reload(), "v1 progress reload failed.");
            require(profile.Gold == LunaEconomy.STARTING_GOLD + 2400 && profile.StarStone == 0 &&
                profile.UnlockedFloor >= 6 && alice.cardCount == 4 && alice.ultState == EUltState.STAR1 && alice.Level == 4,
                "Prototype migration lost earned progress or kept the debug stock.");
            require(LunaRuntimeData.SaveNow() && LunaRuntimeData.Reload() && alice.cardCount == 4 &&
                profile.Gold == LunaEconomy.STARTING_GOLD + 2400, "Economy migration was applied twice.");
        }
        finally
        {
            settings.SetString(KEY, original);
            require(settings.Save() && LunaRuntimeData.Reload(), "Restore isolated progress after migration fixture.");
        }
        endCase("A v1 save with the shipped prototype grants preserved earned excess, unit level and campaign access. The migrated v2 data reloaded unchanged.");
    }

    private IEnumerator stageSelectionContract()
    {
        beginCase("level-design", "locked-map-and-dungeon-list");
        PlayerData profile = LunaDataTable.Instance.playerData;
        int previous = profile.UnlockedFloor;
        profile.UnlockedFloor = 1;
        yield return openNativeUi(EUI_TYPE.SELECTSTAGE);
        UILuna map = nativeUi(EUI_TYPE.SELECTSTAGE);
        StageButton[] rows = map.GetComponentsInChildren<StageButton>(true);
        require(rows.Length == 35 && rows.Select(row => row.name).Distinct().Count() == 35, "Map omitted a public encounter or included a test arena.");
        rows.Single(row => row.name == "Stage03-10").GetComponent<Button>().onClick.Invoke();
        yield return until(() => nativeUi(EUI_TYPE.STAGEINFO) != null, "Locked campaign preview");
        var stage = (UIStageInfo)nativeUi(EUI_TYPE.STAGEINFO);
        require(!stage.transform.Find("BackGround/StartButton").GetComponent<Button>().interactable, "Locked stage start is enabled.");
        stage.OnClickStartGame();
        require(LunaScenes.CurrentScene == "Lobby" && LunaScenes.RequestedScene == null, "Locked campaign entry bypassed the map.");
        map.transform.Find("Dungeon_Tab").GetComponent<Button>().onClick.Invoke();
        rows.Single(row => row.name == "Dungeon05_old").GetComponent<Button>().onClick.Invoke();
        yield return until(() => nativeUi(EUI_TYPE.DUNGEONINFO) != null, "Second Endless preview");
        var dungeon = (UIDungeonInfo)nativeUi(EUI_TYPE.DUNGEONINFO);
        require(!dungeon.transform.Find("BackGround/StartButton").GetComponent<Button>().interactable &&
            LunaSession.Current.SelectDungeonString == "Dungeon05_old", "Dungeon gate or native encounter identity differs.");
        dungeon.OnClickSelectDungeon(0);
        require(LunaScenes.RequestedScene == null, "Locked dungeon entry bypassed progression.");
        profile.UnlockedFloor = previous;
        yield return closeNativeUi(EUI_TYPE.DUNGEONINFO);
        yield return closeNativeUi(EUI_TYPE.SELECTSTAGE);
        endCase("Campaign and dungeon tabs listed 30/5 encounters. Locked previews were readable and rejected real entry callbacks.");
    }

    private IEnumerator bossPhaseContract()
    {
        beginCase("level-design", "boss-two-health-thresholds");
        yield return loadDungeonFixture("Dungeon01");
        var game = (BossDungeon)LunaScenes.CurrentGame;
        Time.timeScale = 4f;
        System.Collections.Generic.List<LunaStageWaveRow> phases = LunaStageTables.GetWaves(game.Definition.Row.ID, "BossPhase");
        int first = phases.Where(wave => wave.At > 0.5f).Sum(wave => wave.Count);
        int total = phases.Sum(wave => wave.Count);
        int countSupports() => UnitLogic.ActiveUnits.Count(actor => actor != game.Boss && actor.Data != null &&
            actor.Data.RoundID == game.RoundID && actor.UnitSide == EUnitSide.Enemy);
        require(countSupports() == 0 && first > 0 && total > first, "Boss started with untelegraphed reinforcements or invalid thresholds.");
        game.Boss.stat.Hp = game.Boss.HealthBarHpPoint * 0.64f;
        yield return until(() => countSupports() >= first && game.PendingSpawnCount == 0, "First boss reinforcements");
        yield return new WaitForSeconds(2f);
        require(countSupports() == first, "First health threshold spawned repeatedly.");
        game.Boss.stat.Hp = game.Boss.HealthBarHpPoint * 0.29f;
        yield return until(() => countSupports() >= total && game.PendingSpawnCount == 0, "Second boss reinforcements");
        require(countSupports() == total && !game.IsStageStopped, "Second health threshold did not preserve the encounter.");
        yield return ensureFixtureLobby();
        endCase("Boss reinforcement groups appeared once per descending health threshold.");
    }

    private IEnumerator campaignFinaleContract()
    {
        beginCase("level-design", "final-floor-completion");
        yield return loadStage("Stage03-10");
        var game = (BasicDungeon)LunaScenes.CurrentGame;
        holdRoundActors(game);
        UnitLogic.From(game.gameEnemyTower).stat.Hp = 0f;
        yield return until(() => active<UIResult>() != null, "Final campaign result");
        PlayerData profile = LunaDataTable.Instance.playerData;
        require(game.IsStageWon && !game.HasNextStage && profile.bCampaignComplete && profile.UnlockedFloor == 30 &&
            profile.SaveStageName == "Stage03-10" &&
            !active<UIResult>().transform.Find("ImagePlate/NextStage").gameObject.activeSelf, "The campaign finale wrapped or failed to mark completion.");
        active<UIResult>().GoNextStage();
        require(LunaScenes.RequestedScene == null, "Final stage next action restarted the campaign.");
        yield return ensureFixtureLobby();
        require(LunaRuntimeData.Reload() && profile.bCampaignComplete, "Campaign completion did not persist.");
        endCase("30th-floor victory persisted completion and offered no wraparound next floor.");
    }

    private IEnumerator turnToThreatContract()
    {
        beginCase("level-design", "luna-turns-to-enemy-behind");
        yield return loadStage("Stage01-01");
        LunaGame round = LunaScenes.CurrentGame;
        var player = (PlayerLogic)round.Player;
        player.Data.TargetID = 0;
        UnitLogic threat = null;
        round.SpawnUnit(Resources.Load<GameObject>("Prefabs/04Monsters/SkeletonSword"),
            player.transform.position + Vector3.left * 0.8f, shown: actor => threat = actor);
        yield return until(() => threat != null, "Enemy behind player");
        holdAutomaticActions(threat);
        float before = threat.stat.Hp;
        yield return until(() => threat.stat.Hp < before, "Native attack facing the enemy behind", 8f);
        require(player.Animation.Skeleton.ScaleX < 0f, "Luna did not face her acquired target.");
        yield return ensureFixtureLobby();
        endCase("A real stationary Luna attack acquired a newly spawned threat behind her and turned toward it.");
    }

    private IEnumerator campaignReplayContract()
    {
        beginCase("level-design", "first-win-next-and-replay");
        LunaDataTable data = LunaDataTable.Instance;
        PlayerData profile = data.playerData;
        const string FIRST = "Stage01-01";
        data.StageTable[FIRST].bCleared = false;
        profile.UnlockedFloor = 1;
        yield return loadStage(FIRST);
        var game = (BasicDungeon)LunaScenes.CurrentGame;
        LunaStageRow stage = game.Definition.Row;
        int before = profile.Gold;
        int firstRound = game.RoundID;
        holdRoundActors(game);
        UnitLogic.From(game.gameEnemyTower).stat.Hp = 0f;
        yield return until(() => active<UIResult>() != null, "First victory reward");
        require(profile.Gold - before == stage.Gold + stage.FirstClearGold &&
            profile.UnlockedFloor == 2 && data.StageTable[FIRST].bCleared, "First victory did not pay/unlock once.");
        active<UIResult>().GoNextStage();
        yield return until(() => LunaScenes.CurrentGame is BasicDungeon next &&
            next.RoundID != firstRound && next.StageKey == "Stage01-02" && next.PhaseName == "Combat",
            "Normal next-floor scene transition");
        require(!entities().Any(actor => actor.SpawnData.RoundID == firstRound), "Next floor retained the retired combat actors.");
        yield return loadStage(FIRST);
        game = (BasicDungeon)LunaScenes.CurrentGame;
        holdRoundActors(game);
        before = profile.Gold;
        UnitLogic.From(game.gameEnemyTower).stat.Hp = 0f;
        yield return until(() => active<UIResult>() != null, "Replay reward");
        require(profile.Gold - before == stage.Gold && profile.UnlockedFloor == 2, "Replay duplicated the first-clear bonus or advanced the frontier.");
        yield return ensureFixtureLobby();
        endCase("Normal next-floor transition retired the completed round. Replay paid only its repeat reward.");
    }

    private IEnumerator designPanelCaptures()
    {
        yield return collectionPanelCaptures();
        yield return repairedFlowCaptures();
        yield return openNativeUi(EUI_TYPE.GAMESHOP);
        captureDesignPanel("shop", nativeUi(EUI_TYPE.GAMESHOP), "Board/ShopStatus",
            "Board/Summon_Tab/Summon_ScrollView/Summon_Scroll View_Viewport/Summon_Content/BuyOnce/SlimeOnceButton",
            "Board/Summon_Tab/Summon_ScrollView/Summon_Scroll View_Viewport/Summon_Content/BuyTens/SlimeOnceButton");
        yield return closeNativeUi(EUI_TYPE.GAMESHOP);

        yield return openNativeUi(EUI_TYPE.SELECTSTAGE);
        UILuna map = nativeUi(EUI_TYPE.SELECTSTAGE);
        map.transform.Find("Dungeon_Tab").GetComponent<Button>().onClick.Invoke();
        yield return null;
        const string DUNGEON_VIEW = "Dungeon_Tab/Dungeon_ScrollView";
        const string DUNGEON_CARDS = DUNGEON_VIEW + "/Dungeon_Scroll View_Viewport/Dungeon_Content/";
        captureDesignPanel("dungeon-list", map, DUNGEON_VIEW, DUNGEON_CARDS + "Dungeon01", DUNGEON_CARDS + "Dungeon02");
        ScrollRect dungeonScroll = map.transform.Find(DUNGEON_VIEW).GetComponent<ScrollRect>();
        dungeonScroll.horizontalNormalizedPosition = 1f;
        Canvas.ForceUpdateCanvases();
        captureDesignPanel("dungeon-list-last", map, DUNGEON_VIEW, DUNGEON_CARDS + "Dungeon05_old");
        dungeonScroll.horizontalNormalizedPosition = 0f;
        Canvas.ForceUpdateCanvases();
        StageButton firstBoss = map.GetComponentsInChildren<StageButton>().Single(row => row.name == "Dungeon01");
        firstBoss.GetComponent<Button>().onClick.Invoke();
        yield return until(() => nativeUi(EUI_TYPE.DUNGEONINFO) != null, "Boss preview render");
        captureDesignPanel("boss-briefing", nativeUi(EUI_TYPE.DUNGEONINFO), "BackGround/StageBriefing", "BackGround/StartButton");
        yield return closeNativeUi(EUI_TYPE.DUNGEONINFO);
        yield return closeNativeUi(EUI_TYPE.SELECTSTAGE);
        StageData opening = LunaDataTable.Instance.StageTable["Stage01-01"];
        bool bCleared = opening.bCleared;
        opening.bCleared = false;
        try
        {
            yield return loadStage("Stage01-01");
            holdRoundActors(LunaScenes.CurrentGame);
            yield return null;
            UIPlayer hud = active<UIPlayer>();
            captureDesignPanel("battle-guidance", hud, "BattleGuidance", "Button_0/SummonStatus", "Button_5/SummonStatus",
                "Button_0/Summons/Text", "Button_5/Summons/Text", "PlayerHealth", "BattleSpeed");
            var game = (BasicDungeon)LunaScenes.CurrentGame;
            UnitLogic.From(game.gameAllyTower).stat.Hp = 0f;
            yield return until(() => active<UIResult>() != null, "Result detail render");
            captureDesignPanel("defeat-detail", active<UIResult>(), "ResultBoard/ResultText", "BattleSummary");
        }
        finally { opening.bCleared = bCleared; }
        yield return loadDungeonFixture("Dungeon01");
        var dragon = (RedDragon)((BossDungeon)LunaScenes.CurrentGame).Boss;
        dragon.BeginSkill();
        yield return until(() => dragon.WarningPosition.HasValue, "Boss warning render");
        yield return null;
        captureDesignPanel("boss-warning", active<UIPlayer>(), "AttackWarning", "AttackWarning/WarningText");
        yield return ensureFixtureLobby();
    }

    private IEnumerator repairedFlowCaptures()
    {
        var oldSize = new Vector2Int(Screen.width, Screen.height);
        try
        {
            foreach (Vector2Int size in new[] { new Vector2Int(1280, 720), new Vector2Int(1920, 1080), new Vector2Int(1024, 768) })
            {
                Screen.SetResolution(size.x, size.y, FullScreenMode.Windowed);
                yield return new WaitForSecondsRealtime(0.2f);
                yield return openNativeUi(EUI_TYPE.SELECTSTAGE);
                UILuna map = nativeUi(EUI_TYPE.SELECTSTAGE);
                yield return null;
                map.transform.Find("Stage_Tab/Stage_ScrollView").GetComponent<ScrollRect>().verticalNormalizedPosition = 1f;
                Canvas.ForceUpdateCanvases();
                map.GetComponentsInChildren<StageButton>().Single(row => row.name == "Stage01-05")
                    .GetComponent<Button>().onClick.Invoke();
                yield return until(() => nativeUi(EUI_TYPE.STAGEINFO) != null, "Side-by-side map render");
                UILuna side = nativeUi(EUI_TYPE.STAGEINFO);
                var viewport = (RectTransform)map.transform.Find("Stage_Tab/Stage_ScrollView/Stage_Viewport");
                var board = (RectTransform)side.transform.Find("BackGround");
                var corners = new Vector3[4];
                viewport.GetWorldCorners(corners);
                var detailCorners = new Vector3[4];
                board.GetWorldCorners(detailCorners);
                require(corners[2].x < detailCorners[0].x, "The map list overlaps its detail board.");
                captureFlowPanel("map-" + size.x + "x" + size.y, side, size.x, size.y,
                    "BackGround", "BackGround/StageBriefing", "Monster_ScrollView", "Item_ScrollView");
                yield return closeNativeUi(EUI_TYPE.STAGEINFO);
                map.transform.Find("Dungeon_Tab").GetComponent<Button>().onClick.Invoke();
                captureFlowPanel("dungeons-" + size.x + "x" + size.y, map, size.x, size.y,
                    "Dungeon_Tab/Dungeon_ScrollView");
                yield return closeNativeUi(EUI_TYPE.SELECTSTAGE);
                foreach (int count in new[] { 5, 1, 10 })
                {
                    PlayerData profile = LunaDataTable.Instance.playerData;
                    profile.Gold = 10000;
                    profile.bBeginning = count == 5;
                    yield return openNativeUi(EUI_TYPE.GAMESHOP);
                    var shop = (UIGameShop)nativeUi(EUI_TYPE.GAMESHOP);
                    if (count == 1)
                    {
                        shop.OnClickSummon();
                    }
                    else
                    {
                        shop.OnClickSummons();
                    }

                    yield return until(() => nativeUi(EUI_TYPE.LOTTERY) != null, "Draw reveal render");
                    var reveal = (UILottery)nativeUi(EUI_TYPE.LOTTERY);
                    Canvas.ForceUpdateCanvases();
                    Transform content = reveal.transform.Find("LotteryScroll View/LotteryViewport/LotteryContent");
                    require(content.childCount == count && !shop.gameObject.activeInHierarchy, "Wrong reveal count or shop overlap.");
                    captureFlowPanel("draw-" + count + "-" + size.x + "x" + size.y, reveal, size.x, size.y,
                        "RevealTitle", "RevealContinue");
                    yield return new WaitForSecondsRealtime(0.6f);
                    reveal.Continue();
                    yield return until(() => !LunaUI.IsOpenOrLoading(EUI_TYPE.LOTTERY), "Close draw reveal");
                    yield return closeNativeUi(EUI_TYPE.GAMESHOP);
                }
            }
        }
        finally { Screen.SetResolution(oldSize.x, oldSize.y, FullScreenMode.Windowed); }
    }

    private void captureFlowPanel(string name, UILuna form, int width, int height, params string[] paths)
    {
        beginCase("render-flow", name);
        mRenderBoundsFailures.Clear();
        Texture2D texture = captureOffscreen(width, height, (w, h) =>
        {
            foreach (string path in paths)
            {
                measureUiRect(form, path, w, h);
            }

            if (form is UILottery)
            {
                var viewport = (RectTransform)form.transform.Find("LotteryScroll View/LotteryViewport");
                foreach (RectTransform card in form.transform.Find("LotteryScroll View/LotteryViewport/LotteryContent"))
                {
                    measureUiRect(card, "reveal/" + card.name, w, h);
                    requireInsideViewport(card, viewport, true);
                }
            }
            if (form is UIStageInfo || form is UIDungeonInfo)
            {
                foreach (string path in new[] { "Monster_ScrollView", "Item_ScrollView" })
                {
                    ScrollRect scroll = form.transform.Find(path).GetComponent<ScrollRect>();
                    foreach (RectTransform icon in scroll.content)
                    {
                        requireInsideViewport(icon, scroll.viewport, false);
                        requireInsideViewport((RectTransform)icon.Find("Button"), scroll.viewport, false);
                    }
                }
            }
        });
        try
        {
            File.WriteAllBytes(Path.Combine(PlayerOutputDirectory, "render-flow-" + name + ".png"), texture.EncodeToPNG());
            require(mRenderBoundsFailures.Count == 0, "Repaired flow exceeds screen bounds: " + string.Join("; ", mRenderBoundsFailures));
            endCase("Actual selection/purchase callbacks rendered the repaired flow at the requested aspect ratio.");
        }
        finally { Destroy(texture); }
    }

    private void requireInsideViewport(RectTransform item, RectTransform viewport, bool bHorizontal)
    {
        var corners = new Vector3[4];
        item.GetWorldCorners(corners);
        foreach (Vector3 world in corners)
        {
            Vector3 point = viewport.InverseTransformPoint(world);
            require(point.y >= viewport.rect.yMin - 0.1f && point.y <= viewport.rect.yMax + 0.1f &&
                (!bHorizontal || point.x >= viewport.rect.xMin - 0.1f && point.x <= viewport.rect.xMax + 0.1f),
                item.name + " is clipped by its viewport.");
        }
    }

    private void captureDesignPanel(string name, UILuna form, params string[] paths)
    {
        beginCase("render", name);
        mRenderBoundsFailures.Clear();
        Texture2D texture = captureOffscreen(1280, 720, (width, height) =>
        {
            foreach (string path in paths)
            {
                measureUiRect(form, path, width, height);
            }
        });
        try
        {
            File.WriteAllBytes(Path.Combine(PlayerOutputDirectory, "render-design-" + name + ".png"), texture.EncodeToPNG());
            require(mRenderBoundsFailures.Count == 0, "Design controls exceed render bounds: " + string.Join("; ", mRenderBoundsFailures));
            endCase("Rendered the actual panel offscreen and measured its new controls at 1280x720.");
        }
        finally { Destroy(texture); }
    }
}
#endif
