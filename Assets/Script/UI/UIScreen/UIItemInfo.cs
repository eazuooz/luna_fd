using Luna.Gameplay;
using UnityEngine;
using UnityEngine.UI;

public class UIItemInfo : UILuna
{
    private ItemData mItem;
    protected override void OnOpen(object userData)
    {
        base.OnOpen(userData);
        if (!LunaDataTable.Instance.itemTable.TryGetValue(LunaSession.Current.pickItemNumber, out mItem))
        {
            LunaUI.Close(type);
            return;
        }
        Transform board = transform.Find("BackGround");
        board.Find("Profile").GetComponent<Image>().sprite = LunaUIViews.CreateSpriteOrNull(mItem.IconImage);
        board.Find("Profile/NameText").GetComponent<Text>().text = mItem.itemName;
        Text description = board.Find("Profile/MainText").GetComponent<Text>();
        description.fontSize = 20;
        description.lineSpacing = 1f;
        string hint;
        if (mItem.itemNumber == 1001)
        {
            hint = "스킬 상세에서 강화 재료로 사용합니다.";
        }
        else if (mItem.itemNumber == LunaEquipmentEnhancements.STONE_ID)
        {
            hint = "장비 상세에서 해골 도끼병의 갑옷을 강화할 때 사용합니다.";
        }
        else if (mItem.type == ItemData.EItemType.DESIGN)
        {
            hint = "장비 정보에서 파츠와 효과를 확인하세요.";
        }
        else if (mItem.type == ItemData.EItemType.MATERIAL)
        {
            hint = "현재 보관 가능한 수집 재료입니다.\n이 재료의 소비 기능은 준비 중입니다.";
        }
        else
        {
            hint = "스테이지 보상에서 획득할 수 있습니다.";
        }

        description.text = "보유 수량  " + mItem.itemCount + "개\n\n" + mItem.itemDiscription + "\n\n" + hint;
        Button button = board.Find("Button").GetComponent<Button>();
        button.onClick = new Button.ButtonClickedEvent();
        button.onClick.AddListener(OnClickStartGame);
        button.transform.Find("Image").gameObject.SetActive(false);
        string caption = mItem.itemNumber == 1001 ? "스킬 강화 열기" : "스테이지 보상 보기";
        if (mItem.itemNumber == LunaEquipmentEnhancements.STONE_ID)
        {
            caption = "장비 강화 열기";
        }
        else if (mItem.itemNumber != 1001 && (mItem.type == ItemData.EItemType.DESIGN || mItem.type == ItemData.EItemType.MATERIAL))
        {
            caption = "장비 정보 보기";
        }

        LunaUIPresentation.Caption(button, caption);
        button.transform.Find("Text").GetComponent<RectTransform>().anchoredPosition = Vector2.zero;
    }
    public void OnClickStartGame()
    {
        if (mItem == null)
        {
            return;
        }

        LunaUI.Close(type);
        LunaUI.Close(EUI_TYPE.INVENTORY);
        if (mItem.type == ItemData.EItemType.MATERIAL || mItem.type == ItemData.EItemType.DESIGN)
        {
            LunaSession.Current.PreferredUpgradeTab = mItem.itemNumber == 1001 ? "Skill_ScrollView" : "Equip_ScrollView";
            LunaUI.Open(EUI_TYPE.UPGRADE);
        }
        else
        {
            LunaUI.Open(EUI_TYPE.SELECTSTAGE);
        }
    }
    public void PushPopupUI() => LunaUI.Open(type);
    public void ReleaseThisUI() => LunaUI.Close(type);
}
