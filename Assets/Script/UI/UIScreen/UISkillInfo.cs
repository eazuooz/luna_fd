
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using Luna.Gameplay;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using Spine.Unity;

public class UISkillInfo : UILuna
{

    private GameObject mUiUpgrade;
    private SkillData mSkillData;
    private UILobby mUiLobby;
    private string mSkillName;
    protected override void OnOpen(object userData)
    {
        base.OnOpen(userData);


        mUiUpgrade = GameObject.FindWithTag("UIUpgrade");
        mUiLobby = LunaUIViews.FindWithTagGameObjectComponent<UILobby>("UILobby");

        mSkillName = LunaSession.Current.OnClickSkillName;
        mSkillData = LunaDataTable.Instance.skiiTable[mSkillName];

        transform.Find("Object").GetComponent<Image>().sprite = mSkillData.skillImage;
        refreshSkill();


        transform.Find("Discription").GetComponent<Text>().text
            = mSkillData.skillDiscription;

        transform.Find("LevelupStat").GetComponent<Text>().text
            = mSkillData.skillLevelDiscription;

        LunaSession.Current.OnClickSkillName = "";
        foreach (string path in new[] { "LevelUpButton", "Keystone", "Melisa" })
        {
            transform.Find(path).gameObject.SetActive(false);
        }

        Button button = LunaUIPresentation.Button(transform, "UpgradeSkill", "", new Vector2(210f, -255f), new Vector2(320f, 88f), OnClickSkillLevelUp, true);
        LunaUIPresentation.Label(transform, "SkillResourceHint", "스킬 강화석은 스테이지 보상으로 획득합니다.\nLV 5 · 10 · 15 · 20에서 추가 효과가 적용됩니다.", new Vector2(210f, 110f), new Vector2(640f, 44f), 17, TextAnchor.MiddleCenter);
        ((RectTransform)transform.Find("Object")).sizeDelta = new Vector2(110f, 110f);
        var description = (RectTransform)transform.Find("Discription");
        description.anchoredPosition = new Vector2(215f, 35f);
        description.sizeDelta = new Vector2(640f, 80f);
        var milestones = (RectTransform)transform.Find("LevelupStat");
        milestones.anchoredPosition = new Vector2(215f, -110f);
        milestones.sizeDelta = new Vector2(640f, 165f);
        refreshSkill();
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

    public void OnClickSkillLevelUp()
    {
        int beforeLevel = mSkillData.level;
        int beforeStones = LunaDataTable.Instance.itemTable[1001].itemCount;
        if (!LunaEconomy.TryLevelUpSkill(mSkillData))
        {
            return;
        }

        if (!LunaRuntimeData.SaveNow())
        {
            mSkillData.level = beforeLevel;
            LunaDataTable.Instance.itemTable[1001].itemCount = beforeStones;
        }
        refreshSkill();
    }
    private void refreshSkill()
    {
        transform.Find("Name").GetComponent<Text>().text = mSkillData.skillName + " · LV " + mSkillData.level;
        Transform upgrade = transform.Find("UpgradeSkill");
        if (upgrade == null)
        {
            return;
        }

        ItemData stones;
        int have = LunaDataTable.Instance.itemTable.TryGetValue(1001, out stones) ? stones.itemCount : 0;
        int cost = LunaEconomy.SkillStoneCost(mSkillData.level);
        upgrade.Find("Caption").GetComponent<Text>().text = mSkillData.level >= LunaEconomy.SKILL_MAX_LEVEL ? "최대 레벨" : "LV " + mSkillData.level + " → " + (mSkillData.level + 1) + " 강화\n스킬 강화석 " + have + " / " + cost;
        upgrade.GetComponent<Button>().interactable = mSkillData.level < LunaEconomy.SKILL_MAX_LEVEL && have >= cost;
    }


    public void OnClickRelease()
    {
        LunaUI.Close(type);
    }

    public void OnClickEquipButton()
    {
        mUiUpgrade.GetComponent<UIUpgrade>().TurnOn_Off_SkillEffect(true);
        LunaUI.Close(type);
        LunaSession.Current.OnClickSkillName = mSkillName;

    }


}
