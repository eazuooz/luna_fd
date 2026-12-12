using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using Luna.Gameplay;
using UnityEngine.UI;

public class UICharacterInfo : UILuna
{
    public enum EState
    {
        Basic,
        JoinToParty,
    }

    private readonly EState mState;
    private string mClickedType;
    private GameObject mLevelUpTab;
    private GameObject mWakeUpTab;
    private GameObject mLevelup;
    private GameObject mWakeup;

    private GameObject mPrefabObj;
    private ObjectData mObjData;


    private UICharacterList mUiCharacterList;
    public UICharacterList UICharacterList
    {
        get
        {
            return mUiCharacterList;
        }
        set
        {
            mUiCharacterList = value;
        }
    }


    public void OnResponse(object obj)
    {
        updateLevelUpInfo();
        updateRankUpButton();
        //CharacterStarRankInfoUpdate();
        //StarInfoInit();
    }
    //private Text infoText;



    protected override void OnOpen(object userData)
    {
        base.OnOpen(userData);


        mUiCharacterList = GameObject.FindWithTag("UICharacterList").GetComponent<UICharacterList>();

        if (mUiCharacterList.PickedUnitName == null)
        {
            LunaUI.Close(type);
            return;
        }

        string[] info = mUiCharacterList.PickedUnitName.Split('_');
        mClickedType = info[1];


        mPrefabObj = getClickedUIPrefab(info[0]);
        mUiCharacterList.PickedUnitName = "";

        if (mPrefabObj == null)
        {
            return;
        }
        mObjData = mPrefabObj.GetComponent<UnitView>().Data;

        initTab();
        ((RectTransform)mLevelUpTab.transform).anchoredPosition = new Vector2(-103f, 247f);
        ((RectTransform)mWakeUpTab.transform).anchoredPosition = new Vector2(-103f, 139f);
        initializeUnitData(mLevelup);
        updateLevelUpInfo();
        updateRankUpButton();





        LunaDataTable.Instance.UnitTable[mObjData.engName].Changed += OnResponse;
    }





    protected override void OnUpdate(float elapsed, float realElapsed)
    {
        base.OnUpdate(elapsed, realElapsed);



    }



    protected override void OnClose(bool bShutdown, object userData)
    {
        try
        {
            if (mObjData != null)
            {
                mObjData.Changed -= OnResponse;
            }
        }
        finally { base.OnClose(bShutdown, userData); }
    }

    public void ReleaseUI()
    {
        //uICharacterList = GameObject.FindWithTag("UICharacterList");
        //if(uICharacterList)
        //    uICharacterList.GetComponent<UICharacterList>().SetActivCardDeck(true);

        LunaUI.Close(type);
    }

    private void initTab()
    {
        mWakeUpTab = LunaUIViews.FindChildObjectOrNull(gameObject, "wakeUpTab");
        mLevelUpTab = LunaUIViews.FindChildObjectOrNull(gameObject, "levelupTab");

        mWakeUpTab.GetComponent<Button>().onClick.AddListener(() => onTabClick(mWakeUpTab.name));
        mLevelUpTab.GetComponent<Button>().onClick.AddListener(() => onTabClick(mLevelUpTab.name));

        if (mLevelup == null)
        {
            mLevelup = LunaUIViews.FindChildObjectOrNull(gameObject, "bgLevelUp");
        }

        if (mWakeup == null)
        {
            mWakeup = LunaUIViews.FindChildObjectOrNull(gameObject, "bgWakeUp");
        }

        initializePartyButtons();

        mLevelup.SetActive(true);
        mWakeup.SetActive(false);
    }

    private void onTabClick(string tabName)
    {
        switch (tabName)
        {
            case "levelupTab":
                {
                    mLevelup.SetActive(true);
                    mWakeup.SetActive(false);
                    initializeUnitData(mLevelup);
                    updateLevelUpInfo();
                }
                break;

            case "wakeUpTab":
                {
                    mLevelup.SetActive(false);
                    mWakeup.SetActive(true);
                    initializeUnitData(mWakeup);
                    updateWakeUpInfo();
                    updateRankUpButton();
                }
                break;


            default:
                {
                    Debug.Log("Debug info Tab!!");
                }
                break;
        }
    }

    private GameObject getClickedUIPrefab(string name)
    {
        ObjectData objData = LunaDataTable.Instance.UnitTable[name];

        GameObject prefab = null;
        if (objData.UnitType == EUnitType.Hero)
        {
            prefab = Resources.Load<GameObject>("Prefabs/01Heroes/" + name);
        }
        else
        {
            prefab = Resources.Load<GameObject>("Prefabs/02Soldiers/" + name);
        }

        return prefab;
    }

    private void initializePartyButtons()
    {
        List<GameObject> joinButtons = LunaUIViews.FindChildObjects(transform.gameObject, "JoinPartyButton");
        foreach (GameObject go in joinButtons)
        {
            go.GetComponent<Button>().interactable = LunaUIPresentation.Owned(mObjData);
            go.GetComponent<Button>().onClick.AddListener(OnClickJoinMyDeck);
        }

        List<GameObject> exitButtons = LunaUIViews.FindChildObjects(transform.gameObject, "ExitPartyButton");
        foreach (GameObject go in exitButtons)
        {
            go.GetComponent<Button>().onClick.AddListener(OnClickExitMyDeck);
        }

        switch (mClickedType)
        {
            case "Card":
                {
                    foreach (GameObject go in exitButtons)
                    {
                        go.SetActive(false);
                    }
                }
                break;

            case "Deck":
                {
                    foreach (GameObject go in joinButtons)
                    {
                        go.SetActive(false);
                    }
                }
                break;
            default:
                break;
        }
    }

    private void initializeUnitData(GameObject infoObj)
    {
        characterInfo_SetIllustration(infoObj.name, mObjData.illustPicture);
        characterInfo_SetName(infoObj.name, mObjData.illustName);
        characterInfo_SetInfoText(infoObj.name);
    }

    private void characterInfo_SetIllustration(string tabName, Sprite sprite)
    {
        if (sprite == null)
        {
            return;
        }

        Transform bgTr = gameObject.transform.Find(tabName);
        Transform illustTr = bgTr.Find("Illustration");
        Transform imageTr = illustTr.Find("Image");
        imageTr.GetComponent<Image>().sprite = sprite;
        imageTr.GetComponent<Image>().preserveAspect = true;
        imageTr.GetComponent<RectTransform>().sizeDelta = new Vector2(250f, 270f);
    }

    private void characterInfo_SetName(string tabName, string name)
    {
        if (name == "")
        {
            return;
        }

        Transform bgTr = gameObject.transform.Find(tabName);
        Transform illustTr = bgTr.Find("Illustration");
        Transform nameTextTr = illustTr.Find("NameText");

        nameTextTr.GetComponent<Text>().text = name;
    }

    private void updateCharacterInfoText(Text text)
    {
        int star = Mathf.Min(5, (int)mObjData.ultState);
        int ultState = Mathf.Max(0, (int)mObjData.ultState - 5);

        text.text = (LunaUIPresentation.Owned(mObjData) ? "" : "미보유 · 소환에서 획득\n") + "-" + mObjData.Level + (mObjData.Level < LunaEconomy.UNIT_MAX_LEVEL ? "<color=lime>(+1)</color>" : " (최대)") + " 레벨\n"
                        + "- " + star.ToString() + "성" + "\n"
                        + "- " + ultState.ToString() + "각성\n"
                        + "- 강화 카드 " + mObjData.cardCount + "장\n"
                        + (mObjData.ultState >= EUltState.ULT2 ? "최고 등급" : "승급: 카드 " + LunaEconomy.RankCardCost(mObjData.ultState) +
                            "장 · 별석 " + LunaEconomy.RankStoneCost(mObjData.ultState));
    }

    private string calculateTempString(string frontString)
    {
        string binStr = "";
        for (int i = frontString.Length - 1; i < 5; i++)
        {
            binStr += "  ";
        }

        return binStr;
    }

    private void updateLevelUpInfo()
    {
        Transform cost = LunaUIViews.FindChildObjectOrNull(mLevelup, "LevelupButton").transform.Find("CostText");
        cost.GetComponent<Text>().text = mObjData.Level >= LunaEconomy.UNIT_MAX_LEVEL ? "최대" : "×" + LunaEconomy.UnitLevelCost(mObjData.Level);
        cost.parent.GetComponent<Button>().interactable = LunaUIPresentation.Owned(mObjData) && mObjData.Level < LunaEconomy.UNIT_MAX_LEVEL && LunaDataTable.Instance.playerData.Gold >= LunaEconomy.UnitLevelCost(mObjData.Level);
        GameObject statObj
            = LunaUIViews.FindChildObjectOrNull(mLevelup, "LevelUpStat");

        GameObject subObj = statObj.transform.Find("Text").gameObject;
        Text statText = subObj.GetComponent<Text>();

        //공격력 HP
        //방어력 스킬공격력
        statText.text = "-공격력 " + mObjData.GetAttackDamage_Value().ToString()
                        + "<color=lime>(+" + mObjData.LevelUpAttPoint.ToString() + ")</color>"
                        + calculateTempString(mObjData.LevelUpAttPoint.ToString())
                        + "-HP " + mObjData.GetCurrentLevelHP_Value().ToString()
                        + "<color=lime>(+" + mObjData.LevelUpHpPoint.ToString() + ")</color>\n"
                        + "-방어력 " + mObjData.GetArmour_ValueInt().ToString()
                        + "<color=lime>(+" + mObjData.LevelUpArmourPoint.ToString() + ")</color>\n"
                        + calculateTempString(mObjData.LevelUpArmourPoint.ToString())
                        + "-스킬 공격력 " + mObjData.GetResultSkillAtt_Value().ToString()
                        + "<color=lime>(+" + mObjData.LevelUpSkillDamage.ToString() + ")</color>\n";

        GameObject specialObj
             = LunaUIViews.FindChildObjectOrNull(mLevelup, "SpecialStat");

        specialObj.GetComponent<Text>().text
            = mObjData.skillName.ToString();

        GameObject subSpecialObj = specialObj.transform.Find("Text").gameObject;
        Text specialText = subSpecialObj.GetComponent<Text>();
        specialText.text = mObjData.skillStr;

        subSpecialObj = specialObj.transform.Find("Image").gameObject;
        Image image = subSpecialObj.GetComponent<Image>();
        image.sprite = mObjData.skillIcon;
        //image.SetNativeSize();

    }

    private void updateWakeUpInfo()
    {
        GameObject statObj
            = LunaUIViews.FindChildObjectOrNull(mWakeup, "WakeUpStat");

        GameObject subObj = statObj.transform.Find("Text").gameObject;
        Text statText = subObj.GetComponent<Text>();

        statText.text = "3 성 : " + mObjData.start3.ToString() + "\n"
                        + "5 성 : " + mObjData.start5.ToString() + "\n\n"
                        + "1각성 : " + mObjData.ultra1.ToString() + "\n"
                        + "2각성 : " + mObjData.ultra2.ToString() + "\n"
                        + "승급마다 전투 배치 체력과 공격력 +5%";
    }

    private void updateRankUpButton()
    {
        GameObject button = LunaUIViews.FindChildObjectOrNull(mWakeup, "WakeUpButton");
        Text cost = button.transform.Find("CostText")?.GetComponent<Text>();
        if (cost != null)
        {
            cost.text = mObjData.ultState >= EUltState.ULT2 ? "최대" : "×" + LunaEconomy.RankCardCost(mObjData.ultState);
        }

        button.GetComponent<Button>().interactable = mObjData.ultState < EUltState.ULT2 && mObjData.cardCount >= LunaEconomy.RankCardCost(mObjData.ultState) && LunaDataTable.Instance.playerData.StarStone >= LunaEconomy.RankStoneCost(mObjData.ultState);
        Transform stones = button.transform.Find("StarStone");
        if (stones != null)
        {
            int amount = LunaEconomy.RankStoneCost(mObjData.ultState);
            stones.gameObject.SetActive(mObjData.ultState < EUltState.ULT2 && amount > 0);
            stones.Find("CostText").GetComponent<Text>().text = "×" + amount;
        }
    }

    private void characterInfo_SetInfoText(string tabName)
    {
        Transform bgTr = gameObject.transform.Find(tabName);
        Transform illustTr = bgTr.Find("Illustration");
        Transform infoTextTr = illustTr.Find("InfoText");

        Text tempText = infoTextTr.GetComponent<Text>();
        updateCharacterInfoText(tempText);
    }

    public void OnClickCharacterLevelUp(int levelUpPrice)
    {
        if (!LunaUIPresentation.Owned(mObjData))
        {
            return;
        }

        if (!LunaEconomy.TryLevelUp(LunaDataTable.Instance.playerData, mObjData))
        {
            return;
        }

        LunaRuntimeData.SaveNow();

        Text infoText =
            LunaUIViews.FindComponentByChildObject<Text>(mLevelup, "InfoText");

        updateCharacterInfoText(infoText);
        updateLevelUpInfo();

    }

    public void OnClickRankUp()
    {
        if (!LunaEconomy.TryRankUp(LunaDataTable.Instance.playerData, mObjData))
        {
            return;
        }

        LunaRuntimeData.SaveNow();

        Text infoText =
             LunaUIViews.FindComponentByChildObject<Text>(mWakeup, "InfoText");
        updateCharacterInfoText(infoText);
        updateRankUpButton();
    }

    public void OnClickJoinMyDeck()
    {
        if (!LunaUIPresentation.Owned(mObjData))
        {
            return;
        }

        string unitName = mObjData.engName;
        mUiCharacterList.GetComponent<UICharacterList>().ReadyToJoinMyDeck(unitName);

        ReleaseUI();
    }

    public void OnClickExitMyDeck()
    {
        string unitName = mObjData.engName;
        mUiCharacterList.GetComponent<UICharacterList>().ExitMyDeck(unitName);



        ReleaseUI();
    }
}
