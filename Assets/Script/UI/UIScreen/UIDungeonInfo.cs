using Luna.Gameplay;
using UnityEngine;
using UnityEngine.UI;

public class UIDungeonInfo : UILuna
{
    private LunaStageRow mRow;

    protected override void OnOpen(object userData)
    {
        base.OnOpen(userData);
        LunaStageDefinition stage = LunaSession.Current.selectDungeon?.GetComponent<LunaStageDefinition>();
        if (stage == null)
        {
            LunaUI.Close(type);
            return;
        }
        mRow = stage.Row;
        PlayerData profile = LunaDataTable.Instance.playerData;
        bool bUnlocked = LunaStageTables.IsUnlocked(mRow, profile);
        transform.Find("BackGround/Title/Text").GetComponent<Text>().text = mRow.DisplayName;
        transform.Find("BackGround/SelectButton/LevelText").GetComponent<Text>().text =
            bUnlocked ? "권장 Lv. " + mRow.RecommendedLevel : mRow.UnlockAfter + "층 클리어 후";
        transform.Find("BackGround/StartButton").GetComponent<Button>().interactable = bUnlocked;
        LunaStagePreview.Layout(transform, false);
        LunaStagePreview.Fill(transform, stage);
        LunaStagePreview.AddBriefing(transform, mRow, 145f);
        LunaUIPresentation.ConfigurePartyButton(transform);
        LunaUIPresentation.Caption(transform.Find("BackGround/StartButton").GetComponent<Button>(), bUnlocked ? "던전 입장" : "아직 잠긴 던전");
    }

    public void ReleaseThisUI() => LunaUI.Close(type);

    public void OnClickSelectDungeon(int index)
    {
        if (mRow == null || !LunaStageTables.IsUnlocked(mRow, LunaDataTable.Instance.playerData))
        {
            return;
        }

        LunaUI.Close(type);
        LunaUI.Close(EUI_TYPE.SELECTSTAGE);
        foreach (GameObject unit in LunaSession.Current.lobbyUnits)
        {
            if (unit != null)
            {
                unit.GetComponent<UnitLogic>().unitState.bIsLobbyStartMove = true;
            }
        }

        LunaScenes.FadeIn(1.5f, () => LunaScenes.Load("Dungeon"));
    }
}
