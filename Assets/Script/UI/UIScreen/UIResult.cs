using Luna.Gameplay;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Displays the round's settled result; the round owns progress and rewards.</summary>
public class UIResult : UILuna
{
    protected override void OnOpen(object userData)
    {
        base.OnOpen(userData);
        LunaGame round = LunaScenes.CurrentGame;
        if (round == null)
        {
            throw new System.InvalidOperationException("Result form requires its completed round.");
        }

        bool bWon = round.IsStageWon;
        Transform plate = transform.Find("ImagePlate");
        plate.Find("ImageTitle/ResultText").GetComponent<Text>().text = round is EndlessDungeon endless
            ? endless.dungeonLevel + "층 돌파" : bWon ? "승리!" : "패배!";
        Text detail = transform.Find("ResultBoard/ResultText").GetComponent<Text>();
        detail.transform.parent.Find("MainText").gameObject.SetActive(false);
        detail.rectTransform.anchoredPosition = Vector2.zero;
        detail.rectTransform.sizeDelta = new Vector2(600f, 80f);
        detail.alignment = TextAnchor.MiddleCenter;
        detail.fontSize = 24;
        detail.lineSpacing = 1f;
        detail.color = Color.white;
        detail.resizeTextForBestFit = true;
        detail.resizeTextMinSize = 20;
        detail.resizeTextMaxSize = 24;
        string reason = round.ResultReason switch
        {
            LunaGame.EEndReason.TimeExpired => "시간 초과",
            LunaGame.EEndReason.TowerDestroyed => "아군 거점 파괴",
            LunaGame.EEndReason.PlayerDefeated => "루나 쓰러짐",
            _ => "승리!"
        };
        detail.text = bWon ? reason : "<color=#FF8272>" + reason + "</color>";
        if (!bWon && (round is BasicDungeon || round is BossDungeon))
        {
            detail.text += "\n적 " + (round is BossDungeon ? "보스" : "거점") + " 체력 " +
                        Mathf.CeilToInt(round.RemainingObjectiveHealth * 100f) + "% 남음";
        }

        bool bCampaign = round is BasicDungeon;
        bool bNextAvailable = round is BasicDungeon basic && bWon && basic.HasNextStage;
        plate.Find("NextStage").gameObject.SetActive(bNextAvailable);
        Transform retry = plate.Find("CurrentStage");
        if (!bNextAvailable)
        {
            retry.localPosition = new Vector2(0f, -225f);
        }

        retry.Find("CurrentStage_Text").GetComponent<Text>().text = bCampaign ? LunaSession.Current.CurrentStageLevelString() : "다시 도전";
        plate.Find("NextStage/NextStage_Text").GetComponent<Text>().text = bCampaign ? LunaSession.Current.NextStageLevelString() : string.Empty;
        transform.Find("Coin/Text").GetComponent<Text>().text = "골드 +" + LunaDataTable.Instance.playerData.RewardGold +
            (round.RewardStones > 0 ? "  별석 +" + round.RewardStones : string.Empty);
        LunaUIPresentation.Label(transform, "BattleSummary", "전투 " + Mathf.CeilToInt(round.StageCount) + "초 · 소환 " + round.Roster.SummonsCompleted +
            "회 · 스킬 " + round.SkillsUsed + "회\n" + (bWon ? round.IsFirstClear ? "첫 승리 보상 획득" : "재도전 보상 획득" : "편성을 바꾸거나 성장한 뒤 다시 도전하세요."),
            new Vector2(0f, -50f), new Vector2(650f, 66f), 20, TextAnchor.MiddleCenter);

        Transform contents = transform.Find("Item_ScrollView/Item_Scroll View_Viewport/Item_Content");
        GameObject prefab = Resources.Load<GameObject>("Prefabs/09UI/ProfileInformation");
        int count = 0;
        foreach (System.Collections.Generic.KeyValuePair<int, int> reward in LunaSession.Current.pickUpData)
        {
            ItemData item;
            if (!LunaDataTable.Instance.itemTable.TryGetValue(reward.Key, out item) || item.IconImage == null)
            {
                continue;
            }

            GameObject row = Instantiate(prefab, contents, false);
            RectTransform rect = row.GetComponent<RectTransform>();
            rect.localScale = Vector3.one;
            rect.localPosition = Vector3.zero;
            rect.localRotation = Quaternion.identity;
            rect.sizeDelta = new Vector2(100f, 100f);
            ProfileInformation profile = row.GetComponent<ProfileInformation>();
            profile.SetProfilePicture(LunaUIViews.CreateSpriteOrNull(item.IconImage));
            profile.SetCountText("x" + reward.Value);
            count++;
        }
        contents.GetComponent<HorizontalLayoutGroup>().spacing = count == 2 ? -400 : count == 3 ? -300 : count == 4 ? -150 : 0;
        if (count == 0)
        {
            LunaUIPresentation.Label(contents.parent, "NoItemReward", "이번 전투의 추가 아이템 보상은 없습니다.", Vector2.zero, new Vector2(700f, 35f), 19, TextAnchor.MiddleCenter);
        }
    }

    public void ReStage()
    {
        string scene = LunaScenes.CurrentGame is BasicDungeon ? "Game" : "Dungeon";
        LunaUI.Close(EUI_TYPE.RESULT);
        LunaScenes.FadeIn(1.5f, () => LunaScenes.Load(scene));
    }
    public void GoNextStage() => (LunaScenes.CurrentGame as BasicDungeon)?.ToNextStage();
    public void ReleaseBt()
    {
        LunaUI.Close(EUI_TYPE.RESULT);
        IdentifyFunc.PickingUnits(unit => UnitLogic.From(unit).unitState.bIsLobbyBackMove = true, IdentifyFunc.IsAlly, IdentifyFunc.IsNotTower);
        LunaScenes.FadeIn(1.5f, () => LunaScenes.Load("Lobby"));
    }
    public void PartyBt()
    {
        LunaSession.Current.bShowPartyOnLobby = true;
        ReleaseBt();
    }
}
