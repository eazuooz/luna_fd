
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using Luna.Gameplay;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using Spine.Unity;

public class UIEquipDesign : UILuna
{

    private GameObject mUiUpgrade;
    private EquipDesignItemData mEquipData;
    private GameObject mInstCharacterUI;
    private LunaEquipmentEnhancementRow mEnhancement;
    private Button mEnhanceButton;
    private Text mEnhanceCaption;
    private Text mStoneCaption;
    protected override void OnOpen(object userData)
    {
        base.OnOpen(userData);



        mUiUpgrade = GameObject.FindWithTag("UIUpgrade");

        getItemDataByItemTable();
        if (mEquipData == null)
        {
            LunaUI.Close(type);
            return;
        }
        setEquipDataProfile();

        setEquipPartsData("Weapon", mEquipData.weapon, mEquipData.weaponeStr, mEquipData.weaponeDis);
        setEquipPartsData("Shield", mEquipData.shield, mEquipData.shieldStr, mEquipData.shieldDis);
        setEquipPartsData("Ring", mEquipData.ring, mEquipData.ringStr, mEquipData.ringDis);

        setEquipButton();
        bindEnhancement();
    }





    protected override void OnUpdate(float elapsed, float realElapsed)
    {
        base.OnUpdate(elapsed, realElapsed);
    }



    protected override void OnClose(bool bShutdown, object userData)
    {
        try
        {
        }
        finally { base.OnClose(bShutdown, userData); }
    }

    private void getItemDataByItemTable()
    {
        int itemNumber = LunaSession.Current.EquipDesignNumber;

        ItemData data;
        LunaDataTable.Instance.itemTable.TryGetValue(itemNumber, out data);
        mEquipData = data as EquipDesignItemData;
    }

    private void setEquipDataProfile()
    {
        GameObject parentObj = gameObject.transform.Find("Object").gameObject;
        mInstCharacterUI = Instantiate(mEquipData.uiPrefab);
        mInstCharacterUI.transform.SetParent(parentObj.transform);
        mInstCharacterUI.transform.localScale = Vector3.one;
        mInstCharacterUI.transform.localPosition = new Vector3(0.0f, -34.0f, 0.0f);

        gameObject.transform.Find("Name").GetComponent<Text>().text = mEquipData.itemName;
    }

    private void setEquipPartsData(string partsName, Texture texture, string name, string dis)
    {
        GameObject parts = gameObject.transform.Find(partsName).gameObject;

        if (texture != null)
        {
            parts.GetComponent<Image>().sprite
                = LunaUIViews.CreateSpriteOrNull(texture);

            parts.transform.Find("Text").GetComponent<Text>().text
                = name + "\n"
                + dis;
        }
    }

    private void setEquipButton()
    {
        GameObject equipBtt = gameObject.transform.Find("EquipButton").gameObject;
        equipBtt.GetComponent<Button>().onClick.AddListener(OnClickEquipButton);
    }
    private void bindEnhancement()
    {
        mEnhancement = LunaEquipmentEnhancements.Find(mEquipData.itemNumber);
        mEnhanceButton = transform.Find("LevelUpButton").GetComponent<Button>();
        Transform stone = transform.Find("Keystone");
        bool bAvailable = mEnhancement != null;
        mEnhanceButton.gameObject.SetActive(bAvailable);
        stone.gameObject.SetActive(bAvailable);
        transform.Find("Melisa").gameObject.SetActive(false);
        if (!bAvailable)
        {
            return;
        }

        foreach (Transform child in mEnhanceButton.transform)
        {
            if (child.name == "Text" || child.name == "Image")
            {
                child.gameObject.SetActive(false);
            }
        }

        mEnhanceCaption = LunaUIPresentation.Label(mEnhanceButton.transform, "EquipmentEnhanceCaption", "", Vector2.zero,
            new Vector2(300f, 86f), 19, TextAnchor.MiddleCenter);
        ItemData stones = LunaDataTable.Instance.itemTable[LunaEquipmentEnhancements.STONE_ID];
        stone.Find("Image").GetComponent<Image>().sprite = LunaUIViews.CreateSpriteOrNull(stones.IconImage);
        mStoneCaption = stone.Find("Text").GetComponent<Text>();
        mEnhanceButton.onClick.AddListener(onClickEnhance);
        refreshEnhancement("");
    }

    private void refreshEnhancement(string feedback)
    {
        LunaDataTable table = LunaDataTable.Instance;
        int stoneCount = table.itemTable[LunaEquipmentEnhancements.STONE_ID].itemCount;
        bool bComplete = mEquipData.EnhancementRank >= mEnhancement.Rank;
        int baseAttack = Mathf.RoundToInt(table.skiiTable[mEnhancement.EquipmentSkill].coefficient);
        int appliedAttack = baseAttack + (bComplete ? mEnhancement.PartyAttackBonusPoints : 0);
        int upgradedAttack = baseAttack + mEnhancement.PartyAttackBonusPoints;
        string state = bComplete ? "강화 완료" : "파티 공격력 +" + baseAttack + "% → +" + upgradedAttack + "%";
        if (!string.IsNullOrEmpty(feedback))
        {
            state = feedback;
        }

        mEnhanceCaption.text = (bComplete ? "장비 강화 +" + mEquipData.EnhancementRank : "장비 강화") + "\n" + state;
        mStoneCaption.text = stoneCount + " / " + mEnhancement.StoneCost;
        mEnhanceButton.interactable = !bComplete && stoneCount >= mEnhancement.StoneCost && !LunaRuntimeData.IsDeveloperSessionActive;
        transform.Find("Name").GetComponent<Text>().text = mEquipData.itemName + (bComplete ? " · 강화 +" + mEquipData.EnhancementRank : "");
        transform.Find("Weapon/Text").GetComponent<Text>().text = mEquipData.weaponeStr + "\n전체 파티원 공격력 " + appliedAttack + "% 증가";
    }

    private void onClickEnhance()
    {
        if (mEnhancement == null)
        {
            return;
        }

        string feedback;
        bool bSaved = LunaEconomy.TryEnhanceEquipment(mEquipData, out feedback);
        refreshEnhancement(feedback);
        if (bSaved && mUiUpgrade != null)
        {
            mUiUpgrade.GetComponent<UIUpgrade>().RefreshEquipmentPresentation();
        }
    }

    public void OnClickEquipButton()
    {
        LunaDataTable.Instance.playerData.SkinType
            = (PlayerData.ELunaSkin)mEquipData.itemNumber;//PlayerData.eLunaSkin.SkullAx;

        mUiUpgrade.GetComponent<UIUpgrade>().EquipLunaSkin(mEquipData.skinType);
        StartCoroutine(setProfileAnimation(mInstCharacterUI));


        LunaDataTable.Instance.playerData.SetCurPlayer();

        LunaScenes.CurrentLobbyGame?.RefreshRoster();
    }

    public void OnClickReleaseButton()
    {
        LunaUI.Close(type);
    }

    IEnumerator setProfileAnimation(GameObject profile)
    {
        profile.GetComponent<AudioSource>().Play();
        profile.GetComponent<SkeletonGraphic>()
            .AnimationState.SetAnimation(0, "attack", false);
        profile.GetComponent<SkeletonGraphic>()
            .AnimationState.Complete += delegate (Spine.TrackEntry trackEntry)
            {
                if (trackEntry.Animation.Name == "attack")
                {
                    profile.GetComponent<SkeletonGraphic>()
                    .AnimationState.SetAnimation(0, "idle", true);
                }
            };
        yield return null;
    }
}
