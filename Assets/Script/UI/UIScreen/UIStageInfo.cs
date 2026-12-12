using Luna.Gameplay;
using UnityEngine;
using UnityEngine.UI;

public class UIStageInfo : UILuna
{
    private LunaStageRow mRow;

    protected override void OnOpen(object userData)
    {
        base.OnOpen(userData);
        LunaStageDefinition stage = LunaSession.Current.SelectStagePrefab.GetComponent<LunaStageDefinition>();
        mRow = stage.Row;
        bool bUnlocked = LunaStageTables.IsUnlocked(mRow, LunaDataTable.Instance.playerData);
        transform.Find("BackGround/Title/Text").GetComponent<Text>().text = mRow.DisplayName;
        transform.Find("BackGround/SelectButton/LevelText").GetComponent<Text>().text =
            bUnlocked ? "권장 Lv. " + mRow.RecommendedLevel : (mRow.ID - 1) + "층 클리어 후";
        transform.Find("BackGround/StartButton").GetComponent<Button>().interactable = bUnlocked;
        transform.Find("BackGround/Title/Skull").gameObject.SetActive(mRow.bIsBossStage);
        LunaStagePreview.Layout(transform, true);
        LunaStagePreview.Fill(transform, stage);
        LunaStagePreview.AddBriefing(transform, mRow, 128f);
        LunaUIPresentation.ConfigurePartyButton(transform);
        LunaUIPresentation.Caption(transform.Find("BackGround/StartButton").GetComponent<Button>(), bUnlocked ? "전투 시작" : "아직 잠긴 스테이지");
        transform.Find("BackGround/ReleaseButton").gameObject.SetActive(false);
    }

    public void OnClickStartGame()
    {
        PlayerData profile = LunaDataTable.Instance.playerData;
        if (mRow == null || !LunaStageTables.IsUnlocked(mRow, profile))
        {
            return;
        }

        profile.SaveStageName = mRow.Key;
        LunaSession.Current.CurrentStageName = mRow.Key;
        LunaSession.Current.SetStagePrefab(mRow.Key);
        LunaUI.Close(type);
        LunaUI.Close(EUI_TYPE.SELECTSTAGE);
        LunaScenes.CurrentLobbyGame?.OpenDoor();
        foreach (GameObject unit in LunaSession.Current.lobbyUnits)
        {
            if (unit != null)
            {
                unit.GetComponent<UnitLogic>().unitState.bIsLobbyStartMove = true;
            }
        }

        LunaScenes.FadeIn(1.5f, () => LunaScenes.Load("Game"));
    }

    public void PushPopupUI() => LunaUI.Open(type);
    public void ReleaseThisUI() => LunaUI.Close(type);
}
