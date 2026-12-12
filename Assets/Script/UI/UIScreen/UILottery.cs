using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using Luna.Gameplay;

public class UILottery : UILuna
{
    private bool mbRevealReady;
    protected override void OnOpen(object userData)
    {
        base.OnOpen(userData);
        mbRevealReady = false;
        GetComponent<Image>().color = new Color(0.03f, 0.02f, 0.04f, 0.96f);
        var scroll = (RectTransform)transform.Find("LotteryScroll View");
        scroll.anchorMin = new Vector2(0.03f, 0.08f);
        scroll.anchorMax = new Vector2(0.97f, 0.88f);
        scroll.offsetMin = scroll.offsetMax = Vector2.zero;
        var viewport = (RectTransform)scroll.Find("LotteryViewport");
        viewport.offsetMin = viewport.offsetMax = Vector2.zero;
        var content = (RectTransform)viewport.Find("LotteryContent");
        content.anchorMin = new Vector2(0f, 1f);
        content.anchorMax = Vector2.one;
        content.pivot = new Vector2(0.5f, 1f);
        content.anchoredPosition = content.sizeDelta = Vector2.zero;
        Canvas.ForceUpdateCanvases();
        int count = LunaDataTable.Instance.LotteryResult.Count;
        int columns = count == 1 ? 1 : 5;
        int rows = Mathf.CeilToInt((float)count / columns);
        float width = Mathf.Min(count == 1 ? 300f : 220f,
            (viewport.rect.width - 32f - (columns - 1) * 14f) / columns,
            (viewport.rect.height - 16f - (rows - 1) * 12f) / Mathf.Max(1, rows) * 310f / 445f);
        GridLayoutGroup grid = content.GetComponent<GridLayoutGroup>();
        grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
        grid.constraintCount = columns;
        grid.cellSize = new Vector2(width, width * 445f / 310f);
        grid.spacing = new Vector2(14f, 12f);
        grid.padding = new RectOffset(8, 8, 8, 8);
        grid.childAlignment = TextAnchor.UpperCenter;
        GameObject cardPrefab = Resources.Load<GameObject>("Prefabs/09UI/LotteryCard");
        var shownNew = new HashSet<string>();
        foreach (string key in LunaDataTable.Instance.LotteryResult)
        {
            GameObject card = Instantiate(cardPrefab, content, false);
            card.name = key + "Card";
            ((RectTransform)card.transform).sizeDelta = grid.cellSize;
            card.AddComponent<RectMask2D>();
            ObjectData data = LunaDataTable.Instance.UnitTable[key];
            card.GetComponent<Image>().sprite = data.cardPicture;
            GameObject characterPrefab = Resources.Load<GameObject>("Prefabs/09UI/UICharcter/" + key + "UI");
            GameObject character = Instantiate(characterPrefab, card.transform, false);
            RectTransform rect = character.GetComponent<RectTransform>();
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = new Vector2(0f, -35f);
            rect.localScale = characterPrefab.transform.localScale * (width / 310f);
            foreach (Canvas canvas in character.GetComponentsInChildren<Canvas>(true))
            {
                canvas.overrideSorting = false;
            }

            Image footer = LunaUIPresentation.Panel(card.transform, "CardResultInfo", Vector2.zero, Vector2.zero, new Color32(19, 33, 37, 255), false);
            footer.rectTransform.anchorMin = Vector2.zero;
            footer.rectTransform.anchorMax = new Vector2(1f, 0.31f);
            footer.rectTransform.offsetMin = new Vector2(3f, 3f);
            footer.rectTransform.offsetMax = new Vector2(-3f, 0f);
            bool bFirst = LunaDataTable.Instance.LotteryNewUnits.Contains(key) && shownNew.Add(key);
            int nameSize = Mathf.Clamp(Mathf.RoundToInt(width * 0.09f), 13, 21);
            Text title = LunaUIPresentation.Label(footer.transform, "UnitName", (bFirst ? "NEW · " : "") + data.UnitName,
                new Vector2(0f, footer.rectTransform.rect.height * 0.22f), new Vector2(width - 10f, 28f), nameSize, TextAnchor.MiddleCenter);
            title.color = bFirst ? LunaUIPresentation.GOLD : Color.white;
            LunaUIPresentation.Label(footer.transform, "AwardInfo", LunaUIPresentation.Role(data) + "\n강화 카드 +1 · 보유 " + data.cardCount + "장",
                new Vector2(0f, -footer.rectTransform.rect.height * 0.2f), new Vector2(width - 10f, 38f), Mathf.Max(11, nameSize - 3), TextAnchor.MiddleCenter);
        }
        Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        addLabel("RevealTitle", count + "장 소환 결과", font, new Vector2(0.5f, 1f), new Vector2(0f, -40f));
        Button next = LunaUIPresentation.Button(transform, "RevealContinue", "확인 · 상점으로", Vector2.zero, new Vector2(280f, 45f), Continue, true);
        var nextRect = (RectTransform)next.transform;
        nextRect.anchorMin = nextRect.anchorMax = new Vector2(0.5f, 0f);
        nextRect.anchoredPosition = new Vector2(0f, 32f);
        StartCoroutine(readyToClose());
    }
    private void addLabel(string name, string message, Font font, Vector2 anchor, Vector2 position)
    {
        Text label = new GameObject(name, typeof(RectTransform), typeof(Text)).GetComponent<Text>();
        label.rectTransform.SetParent(transform, false);
        label.rectTransform.anchorMin = label.rectTransform.anchorMax = anchor;
        label.rectTransform.anchoredPosition = position;
        label.rectTransform.sizeDelta = new Vector2(600f, 45f);
        label.font = font;
        label.fontSize = 26;
        label.alignment = TextAnchor.MiddleCenter;
        label.text = message;
        label.color = Color.white;
        label.raycastTarget = false;
    }
    protected override void OnUpdate(float elapsed, float realElapsed)
    {
        base.OnUpdate(elapsed, realElapsed);
        if (mbRevealReady && (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Escape)))
        {
            Continue();
        }
    }
    public void Continue()
    {
        if (mbRevealReady)
        {
            LunaUI.Close(type);
        }
    }
    private IEnumerator readyToClose()
    {
        yield return new WaitForSecondsRealtime(0.5f);
        mbRevealReady = true;
    }
}
