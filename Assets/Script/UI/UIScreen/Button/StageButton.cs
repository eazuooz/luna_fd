using System;
using Luna.Gameplay;
using UnityEngine;
using UnityEngine.UI;

public class StageButton : MonoBehaviour
{
    private bool mbIsUnlocked;
    public void Select(bool bSelected)
    {
        Transform check = transform.Find("CheckImage");
        if (check != null)
        {
            check.gameObject.SetActive(bSelected);
        }

        Outline outline = (((GetComponent<Outline>()) is { } coalescedValue1) ? (Outline)coalescedValue1 : (Outline)(gameObject.AddComponent<Outline>()));
        outline.effectColor = LunaUIPresentation.GOLD;
        outline.effectDistance = new Vector2(3f, -3f);
        outline.enabled = bSelected;
        Image image = GetComponent<Image>();
        if (image != null)
        {
            image.color = bSelected ? new Color(1f, 0.94f, 0.75f) : mbIsUnlocked ? Color.white : new Color(0.65f, 0.68f, 0.69f);
        }
    }
    public void Bind(LunaStageRow row, bool bUnlocked, bool bSelected, Action clicked)
    {
        mbIsUnlocked = bUnlocked;
        transform.Find("CheckImage").gameObject.SetActive(bSelected);
        transform.Find("BossImage").gameObject.SetActive(row.bIsBossStage);
        transform.Find("DungeonInfos")?.gameObject.SetActive(false);
        Text label = transform.Find("Text").GetComponent<Text>();
        label.rectTransform.offsetMin = new Vector2(45f, 0f);
        label.rectTransform.offsetMax = new Vector2(-55f, 0f);
        var check = (RectTransform)transform.Find("CheckImage");
        check.anchorMin = check.anchorMax = new Vector2(0f, 0.5f);
        check.anchoredPosition = new Vector2(22f, 0f);
        var boss = (RectTransform)transform.Find("BossImage");
        boss.anchorMin = boss.anchorMax = new Vector2(1f, 0.5f);
        boss.anchoredPosition = new Vector2(-24f, 0f);
        bool bCleared = LunaDataTable.Instance.StageTable[row.Key].bCleared;
        label.text = row.DisplayName + "\n" + (bUnlocked ? bCleared ? "클리어 · 재도전 가능" : "도전 가능" : "잠김 · " + (row.ID - 1) + "층 클리어 후");
        label.fontSize = 19;
        label.lineSpacing = 1f;
        label.resizeTextMaxSize = label.fontSize;
        label.resizeTextMinSize = 15;
        label.resizeTextForBestFit = true;
        GetComponent<Button>().onClick.AddListener(() => clicked());
        Select(bSelected);
    }

    public void BindDungeon(LunaStageRow row, bool bUnlocked, Action clicked)
    {
        mbIsUnlocked = bUnlocked;
        Button button = gameObject.AddComponent<Button>();
        button.targetGraphic = GetComponent<Image>();
        button.onClick.AddListener(() => clicked());
        Button start = transform.Find("StartButton").GetComponent<Button>();
        start.onClick = new Button.ButtonClickedEvent();
        start.onClick.AddListener(() => clicked());
        transform.Find("Name/Text").GetComponent<Text>().text = row.DisplayName;
        Text subtitle = transform.Find("ExplaneText").GetComponent<Text>();
        subtitle.text = (row.Kind == ELunaStageKind.Endless ? "무한 생존" : "보스 토벌") + (bUnlocked ? " · 입장 가능" : " · 잠김");
        Text manual = transform.Find("Manual").GetComponent<Text>();
        manual.rectTransform.anchoredPosition = new Vector2(0f, -52f);
        manual.rectTransform.sizeDelta = new Vector2(315f, 160f);
        manual.fontSize = 19;
        manual.lineSpacing = 1f;
        manual.text = "권장 Lv. " + row.RecommendedLevel + "\n" + row.Tip + "\n" +
            (row.Kind == ELunaStageKind.Endless ? "완료 층당 " + row.Gold + " G" : "첫 승리 " + (row.Gold + row.FirstClearGold) + " G");
        start.transform.Find("Text").GetComponent<Text>().text = bUnlocked ? "정보 확인 · 출전 준비" : "해금 조건 보기 · " + row.UnlockAfter + "층";
        foreach (Text text in new[] { subtitle, transform.Find("Name/Text").GetComponent<Text>() })
        {
            text.resizeTextForBestFit = true;
            text.resizeTextMinSize = 16;
            text.resizeTextMaxSize = 24;
            text.lineSpacing = 1f;
        }
        if (row.Kind == ELunaStageKind.Boss && row.Key != "Dungeon01")
        {
            ObjectData data = LunaStageTables.RequireAsset<GameObject>(row.Boss).GetComponent<UnitView>().Data;
            Image image = transform.Find("DungeonImage").GetComponent<Image>();
            image.sprite = data.illustPicture != null ? data.illustPicture : data.profilePicture;
            image.preserveAspect = true;
        }
        Image art = transform.Find("DungeonImage").GetComponent<Image>();
        art.preserveAspect = true;
        RectTransform artRect = art.rectTransform;
        artRect.anchoredPosition = new Vector2(0f, 112f);
        artRect.sizeDelta = new Vector2(320f, 94f);
        Image plate = LunaUIPresentation.Panel(transform, "ArtworkPlate", artRect.anchoredPosition, artRect.sizeDelta, LunaUIPresentation.INK);
        plate.transform.SetSiblingIndex(art.transform.GetSiblingIndex());
    }
}
