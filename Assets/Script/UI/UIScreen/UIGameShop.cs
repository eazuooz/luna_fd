using Luna.Gameplay;
using UnityEngine;
using UnityEngine.UI;

public class UIGameShop : UILuna
{
    private Button mSingleButton;
    private Button mBundleButton;
    private Text mStatus;

    protected override void OnOpen(object userData)
    {
        base.OnOpen(userData);
        Transform board = transform.Find("Board");
        foreach (string tab in new[] { "Gold_Tab", "StarStone_Tab", "Ruby_Tab", "RainbowStone_Tab" })
        {
            board.Find(tab)?.gameObject.SetActive(false);
        }

        Transform view = board.Find("Summon_Tab/Summon_ScrollView");
        view.gameObject.SetActive(true);
        Transform cards = view.Find("Summon_Scroll View_Viewport/Summon_Content");
        cards.Find("ViewAD").gameObject.SetActive(false);
        cards.GetComponent<ContentSizeFitter>().horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
        HorizontalLayoutGroup layout = cards.GetComponent<HorizontalLayoutGroup>();
        layout.childAlignment = TextAnchor.UpperCenter;
        layout.childForceExpandWidth = false;
        layout.spacing = 100f;
        mSingleButton = cards.Find("BuyOnce/SlimeOnceButton").GetComponent<Button>();
        mBundleButton = cards.Find("BuyTens/SlimeOnceButton").GetComponent<Button>();
        setOfferCaption(mSingleButton, "한 장씩 성장", "영웅과 병사 강화 카드 1장");
        setOfferCaption(mBundleButton, "덱을 키우는 묶음", "첫 5장 무료 · 이후 영웅 보장 10장");
        var label = new GameObject("ShopStatus", typeof(RectTransform), typeof(Text));
        var rect = (RectTransform)label.transform;
        rect.SetParent(board, false);
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 1f);
        rect.pivot = new Vector2(0.5f, 1f);
        rect.anchoredPosition = new Vector2(38f, -16f);
        rect.sizeDelta = new Vector2(820f, 70f);
        mStatus = label.GetComponent<Text>();
        mStatus.font = mSingleButton.transform.Find("Text").GetComponent<Text>().font;
        mStatus.fontSize = 23;
        mStatus.alignment = TextAnchor.UpperCenter;
        mStatus.raycastTarget = false;
        refreshShop();
    }

    private static void setOfferCaption(Button button, string title, string detail)
    {
        button.transform.Find("Image").gameObject.SetActive(false);
        Text price = button.transform.Find("KeyCount").GetComponent<Text>();
        price.rectTransform.anchoredPosition = new Vector2(0f, -15f);
        price.alignment = TextAnchor.MiddleCenter;
        var panel = new GameObject("OfferCaption", typeof(RectTransform), typeof(Image));
        var rect = (RectTransform)panel.transform;
        rect.SetParent(button.transform.parent, false);
        rect.anchorMin = new Vector2(0.035f, 0.025f);
        rect.anchorMax = new Vector2(0.965f, 0.285f);
        rect.offsetMin = rect.offsetMax = Vector2.zero;
        Image background = panel.GetComponent<Image>();
        background.color = new Color32(62, 53, 41, 255);
        background.raycastTarget = false;
        var caption = new GameObject("Text", typeof(RectTransform), typeof(Text));
        Text label = caption.GetComponent<Text>();
        label.rectTransform.SetParent(rect, false);
        label.rectTransform.anchorMin = Vector2.zero;
        label.rectTransform.anchorMax = Vector2.one;
        label.rectTransform.offsetMin = new Vector2(8f, 0f);
        label.rectTransform.offsetMax = new Vector2(-8f, 0f);
        label.font = price.font;
        label.fontSize = 16;
        label.alignment = TextAnchor.MiddleCenter;
        label.raycastTarget = false;
        label.text = "<size=23>" + title + "</size>\n" + detail;
    }

    protected override void OnResume()
    {
        base.OnResume();
        if (mStatus != null)
        {
            refreshShop();
        }
    }

    public void OnClickSummon() => draw(false);
    public void OnClickSummons() => draw(true);

    private void draw(bool bBundle)
    {
        if (!LunaUI.IsTop(type) || LunaUI.IsOpenOrLoading(EUI_TYPE.LOTTERY))
        {
            return;
        }

        string message;
        if (!LunaEconomy.TryDraw(bBundle, out message))
        {
            refreshShop(message);
            return;
        }
        refreshShop();
        LunaUI.Open(EUI_TYPE.LOTTERY);
    }

    private void refreshShop()
    {
        refreshShop("");
    }

    private void refreshShop(string message)
    {
        PlayerData profile = LunaDataTable.Instance.playerData;
        mSingleButton.transform.Find("Text").GetComponent<Text>().text = "1장 소환";
        mSingleButton.transform.Find("KeyCount").GetComponent<Text>().text = LunaEconomy.SINGLE_DRAW_GOLD + " G";
        mBundleButton.transform.Find("Text").GetComponent<Text>().text = profile.bBeginning ? "첫 5장" : "10장 소환";
        mBundleButton.transform.Find("KeyCount").GetComponent<Text>().text = profile.bBeginning ? "무료" : LunaEconomy.BUNDLE_DRAW_GOLD + " G";
        mSingleButton.interactable = profile.Gold >= LunaEconomy.SINGLE_DRAW_GOLD;
        mBundleButton.interactable = profile.bBeginning || profile.Gold >= LunaEconomy.BUNDLE_DRAW_GOLD;
        mStatus.text = "골드 " + profile.Gold.ToString("N0") + " · 별석 " + profile.StarStone + "\n" +
            (string.IsNullOrEmpty(message) ? $"영웅 {LunaEconomy.HERO_CHANCE}% · 덱 우선 {LunaEconomy.DECK_FOCUS_CHANCE}% · 10장 소환 영웅 1장 보장" : message);
    }

    // These names are bound to the old prefab. The prototype buttons no longer grant currency.
    public void OnClickBuyStarStone() => refreshShop("별석은 첫 클리어와 무한던전 기록에서 얻습니다.");
    public void EquipLunaSlimeSkin()
    {
        LunaSession.Current.EquipDesignNumber = 3;
        LunaUI.Open(EUI_TYPE.EQUIPDESIGN);
    }
    public void OnReleaseButton() => LunaUI.Close(type);
}
