using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Luna.Gameplay;
using UnityEngine.SceneManagement;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using System;
using Spine.Unity;
public class UIUpgrade : UILuna
{
    public delegate void ContentsCallBack();
    public delegate void SkillContentCallBack(string name);
    public class Contents
    {
        //basic
        public GameObject parent;
        public GameObject insertPrefab;
        public GameObject profile;
        public Text nameText;
        public Text cardText;

        public int currentLevel;
        public int maxLevel;

        //upgrade
        public Button button;

        //Equip
        public Button equipButton;
        public Button designButton;
    }

    private UILobby mUiLobby;
    #region tab and view
    private GameObject mLunaTab;
    private GameObject mEquipTab;
    private GameObject mSkillTab;

    private GameObject mLunaUI;
    private GameObject mLunaUIInstance;
    private GameObject mLunaDiscription;
    private GameObject mEquipDiscription;
    private GameObject mSkillDiscription;

    private GameObject mLunaScrollView;
    private GameObject mEquipScrollView;
    private GameObject mSkillScrollView;
    #endregion

    public GameObject player;

    private readonly Dictionary<string, Contents> mContentsMap
        = new Dictionary<string, Contents>();

    private readonly List<GameObject> mEquipSkillButtons
        = new List<GameObject>();
    protected override void OnOpen(object userData)
    {
        base.OnOpen(userData);


        mUiLobby = GameObject.FindWithTag("UILobby").GetComponent<UILobby>();

        initTabAndScrollView();
        initProfile();
        initContents();
        initUpgradeCardText();
        initEquipContentsText();

        initTabs();
        applyRequestedTab();
        refreshUpgradeCosts();
    }


    protected override void OnUpdate(float elapsed, float realElapsed)
    {
        base.OnUpdate(elapsed, realElapsed);
        refreshUpgradeCosts();
    }
    protected override void OnResume()
    {
        base.OnResume();
        applyRequestedTab();
        refreshUpgradeCosts();
    }
    private void applyRequestedTab()
    {
        string tab = LunaSession.Current.PreferredUpgradeTab;
        if (string.IsNullOrEmpty(tab))
        {
            return;
        }

        LunaSession.Current.PreferredUpgradeTab = null;
        OnTabClick(tab);
    }
    private void refreshUpgradeCosts()
    {
        PlayerData data = LunaDataTable.Instance.playerData;
        foreach (KeyValuePair<string, Contents> pair in mContentsMap)
        {
            int level;
            int max;
            switch (pair.Key)
            {
                case "Luna_LevelUp":
                    level = data.LunaLevel;
                    max = 20;
                    break;
                case "IncreaseLunaMoveSpeed":
                    level = data.LunaMoveSpeedLevel;
                    max = 5;
                    break;
                case "IncreaseTowerHp":
                    level = data.TowerHPLevel;
                    max = 10;
                    break;
                case "IncreaseGoldSpeed":
                    level = data.GoldSpeedLevel;
                    max = 20;
                    break;
                case "IncreaseAuroraRange":
                    level = data.AuroraLevel;
                    max = 3;
                    break;
                case "IncreaseUnitMoveSpeed":
                    level = data.UnitMoveSpeedLevel;
                    max = 5;
                    break;
                case "IncreaseLunaRevivalTime":
                    level = data.LunaReviveTimeLevel;
                    max = 3;
                    break;
                default:
                    continue;
            }
            Button button = pair.Value.button;
            if (button == null)
            {
                continue;
            }

            int cost = pair.Key == "Luna_LevelUp" ? LunaEconomy.UnitLevelCost(level) : 1000;
            button.interactable = level < max && data.Gold >= cost;
            foreach (Text label in button.GetComponentsInChildren<Text>(true))
            {
                if (System.Text.RegularExpressions.Regex.IsMatch(label.text.Trim(), @"^(?:[x×]?\s*[0-9,]+\s*G?|MAX)$"))
                {
                    label.text = level >= max ? "MAX" : cost.ToString("N0") + " G";
                    label.color = button.interactable ? Color.white : LunaUIPresentation.MUTED;
                }
            }

            if (pair.Value.cardText != null)
            {
                pair.Value.cardText.fontSize = 17;
                pair.Value.cardText.lineSpacing = 1f;
            }
        }
    }

    protected override void OnClose(bool bShutdown, object userData)
    {
        try
        {
        }
        finally { base.OnClose(bShutdown, userData); }
    }
    private void onClickContent(Contents contents, ContentsCallBack callBack)
    {
        callBack();
    }
    private void onClickSkillContents(string name, SkillContentCallBack callBack)
    {
        callBack(name);
    }
    private void onClickViewEquipDesign(int itemNumber)
    {
        LunaSession.Current.EquipDesignNumber = itemNumber;
        LunaUI.Open(EUI_TYPE.EQUIPDESIGN);
    }
    private void addLunaContentInContentsDictionary(string contentName, GameObject prefab, ContentsCallBack callBack)
    {
        Contents content = new Contents();
        content.parent = LunaUIViews.FindChildObjectOrNull(gameObject, contentName);
        content.profile = LunaUIViews.FindChildObjectOrNull(content.parent, "Profile");
        content.button = LunaUIViews.FindComponentByChildObject<Button>(content.parent, "Button");


        GameObject NameObj = LunaUIViews.FindChildObjectOrNull(content.parent, "Name");

        if (NameObj != null)
        {
            content.nameText = NameObj.GetComponent<Text>();
            content.cardText = LunaUIViews.FindComponentByChildObject<Text>(content.parent, "Manual");
        }
        content.insertPrefab = prefab;

        if (content.button != null)
        {
            content.button.onClick.AddListener(() => onClickContent(content, callBack));
        }

        mContentsMap.Add(contentName, content);
    }
    private void addSKillContentInContentsDictionary(string contentName, GameObject prefab, SkillContentCallBack callBack)
    {
        Contents content = new Contents();
        content.parent = LunaUIViews.FindChildObjectOrNull(gameObject, contentName);
        content.button = LunaUIViews.FindComponentByChildObject<Button>(content.parent, "Button");
        content.insertPrefab = prefab;

        if (content.button != null)
        {
            content.button.onClick.AddListener(() => onClickSkillContents(contentName, callBack));
        }

        mContentsMap.Add(contentName, content);
    }
    private void addSkinContentInContentsDictionary(string contentName, GameObject prefab, ContentsCallBack callBack, int itemNumber)
    {
        Contents content = new Contents();
        content.parent = LunaUIViews.FindChildObjectOrNull(gameObject, contentName);
        content.profile = LunaUIViews.FindChildObjectOrNull(content.parent, "Profile");
        content.equipButton = LunaUIViews.FindComponentByChildObject<Button>(content.parent, "EquipButton");
        content.designButton = LunaUIViews.FindComponentByChildObject<Button>(content.parent, "DesignButton");

        GameObject NameObj = LunaUIViews.FindChildObjectOrNull(content.parent, "Name");
        content.nameText = NameObj.GetComponent<Text>();
        content.cardText = LunaUIViews.FindComponentByChildObject<Text>(content.parent, "Manual");
        content.insertPrefab = prefab;

        if (content.equipButton != null)
        {
            content.equipButton.onClick.AddListener(() => onClickContent(content, callBack));
        }

        if (content.designButton != null)
        {
            content.designButton.onClick.AddListener(() => onClickViewEquipDesign(itemNumber));
        }

        mContentsMap.Add(contentName, content);
    }
    private void initStatText()
    {
        Transform dis01 = mLunaDiscription.transform.Find("Discription01");
        Transform dis02 = mLunaDiscription.transform.Find("Discription02");

        string type = LunaDataTable.Instance.playerData.GetStringSkinType();

        ObjectData objData = null;
        LunaDataTable.Instance.lunaTable.TryGetValue(type, out objData);

        Text nameText = transform.Find("Board").Find("Title").Find("Name").GetComponent<Text>();
        nameText.text = "<루나 LV" + objData.Level.ToString() + ">";

        dis01.GetComponent<Text>().text
            = "-공격력 : " + objData.GetAttackDamage_Value().ToString() + "\n"
            + "-방어력 : " + objData.GetArmour_ValueInt().ToString() + "\n"
            + "-체력 : " + objData.GetCurrentLevelHP_Value().ToString() + "\n";


        dis02.GetComponent<Text>().text
            = "-공격속도 : " + objData.AttackOnceBySecondValue.ToString() + "초 \n"
            + "-이동속도 : " + objData.GetResultMoveSpeed_Value().ToString() + "\n";
    }
    private void updateStatText()
    {
        Transform dis01 = mLunaDiscription.transform.Find("Discription01");
        Transform dis02 = mLunaDiscription.transform.Find("Discription02");

        string type = LunaDataTable.Instance.playerData.GetStringSkinType();

        ObjectData objData = null;
        LunaDataTable.Instance.lunaTable.TryGetValue(type, out objData);

        Text nameText = transform.Find("Board").Find("Title").Find("Name").GetComponent<Text>();
        nameText.text = "<루나 LV" + objData.Level.ToString() + ">";

        dis01.GetComponent<Text>().text
            = "-공격력 : " + "<color=#00ff00>" + objData.GetAttackDamage_Value().ToString() + "</color>" + "\n"
            + "-방어력 : " + "<color=#00ff00>" + objData.GetArmour_ValueInt().ToString() + "</color>" + "\n"
            + "-체력 : " + "<color=#00ff00>" + objData.GetCurrentLevelHP_Value().ToString() + "</color>" + "\n";


        dis02.GetComponent<Text>().text
            = "-공격속도 : " + "<color=#00ff00>" + objData.AttackOnceBySecondValue.ToString() + "</color>" + "초 \n"
            + "-이동속도 : " + "<color=#00ff00>" + objData.GetResultMoveSpeed_Value().ToString() + "</color>" + "\n";
    }
    private void initializeSkillSlot()
    {
        List<string> equipSkills = LunaDataTable.Instance.playerData.equippedSkill;

        int idx = 1;
        foreach (string skillName in equipSkills)
        {
            string childName = "Skill0" + idx.ToString();

            GameObject bttObject = mSkillDiscription.transform.Find(childName).gameObject;

            mEquipSkillButtons.Add(bttObject.transform.Find("EquipSlotEffect").gameObject);

            Image image = bttObject.GetComponent<Image>();
            SkillData data = LunaDataTable.Instance.skiiTable[skillName];
            image.sprite = data.skillImage;

            int skillIndex = idx - 1;
            bttObject.GetComponent<Button>().onClick.AddListener
                (() => OnClickSkillEquipButton(bttObject, skillIndex));

            idx += 1;
        }

        foreach (GameObject item in mEquipSkillButtons)
        {
            item.SetActive(false);
        }
    }
    internal void RefreshEquipmentPresentation()
    {
        initEquipContentsText();
        UpdateEquipDesignData();
    }

    public void UpdateEquipDesignData()
    {
        {
            int itemNumber = (int)LunaDataTable.Instance.playerData.SkinType;
            ItemData data = LunaDataTable.Instance.itemTable[itemNumber];

            mEquipDiscription.transform.Find("Name").GetComponent<Text>().text
                = data.itemName.Replace(">", "LV") + data.level.ToString() + ">" + enhancementSuffix(data as EquipDesignItemData);
        }
        {
            int itemNumber = (int)LunaDataTable.Instance.playerData.SkinType;
            ItemData data = LunaDataTable.Instance.itemTable[itemNumber];
            EquipDesignItemData equipData = data as EquipDesignItemData;
            Image imageUI = mEquipDiscription.transform.Find("Sword").GetComponent<Image>();
            imageUI.sprite = LunaUIViews.CreateSpriteOrNull(equipData.weapon);
        }

        {
            int itemNumber = (int)LunaDataTable.Instance.playerData.SkinType;
            ItemData data = LunaDataTable.Instance.itemTable[itemNumber];
            EquipDesignItemData equipData = data as EquipDesignItemData;
            Image imageUI = mEquipDiscription.transform.Find("Shiled").GetComponent<Image>();
            imageUI.sprite = LunaUIViews.CreateSpriteOrNull(equipData.shield);
        }

        {
            int itemNumber = (int)LunaDataTable.Instance.playerData.SkinType;
            ItemData data = LunaDataTable.Instance.itemTable[itemNumber];
            EquipDesignItemData equipData = data as EquipDesignItemData;
            Image imageUI = mEquipDiscription.transform.Find("Ring").GetComponent<Image>();
            imageUI.sprite = LunaUIViews.CreateSpriteOrNull(equipData.ring);
        }
    }
    private void initProfile()
    {
        PlayerData.ELunaSkin skinType
            = LunaDataTable.Instance.playerData.SkinType;
        initializeLunaUI(mLunaUI, skinType);

        initStatText();
        //UpdateStatText();
        initializeSkillSlot();
        UpdateEquipDesignData();


    }
    public void TurnOn_Off_SkillEffect(bool value)
    {

        foreach (GameObject item in mEquipSkillButtons)
        {
            item.SetActive(value);
        }
    }
    private void initTabAndScrollView()
    {
        mLunaTab = GameObject.Find("Luna_Tab");
        mEquipTab = GameObject.Find("Equip_Tab");
        mSkillTab = GameObject.Find("Skill_Tab");

        Transform title = transform.Find("Board").Find("Title");
        mLunaUI = title.Find("LunaUI").gameObject;



        mLunaDiscription = title.Find("Upgrade").gameObject;
        mEquipDiscription = title.Find("Equip").gameObject;
        mSkillDiscription = title.Find("Skill").gameObject;



        mLunaScrollView = transform.Find("Luna_ScrollView").gameObject;
        mEquipScrollView = transform.Find("Equip_ScrollView").gameObject;
        mSkillScrollView = transform.Find("Skill_ScrollView").gameObject;

        mLunaTab.GetComponent<Button>().onClick.AddListener(() => OnTabClick(mLunaScrollView.name));
        mEquipTab.GetComponent<Button>().onClick.AddListener(() => OnTabClick(mEquipScrollView.name));
        mSkillTab.GetComponent<Button>().onClick.AddListener(() => OnTabClick(mSkillScrollView.name));
    }
    private void initContents()
    {
        initUpgradeContents();
        initEquipContents();
        initSkillContents();
    }
    private void initUpgradeContents()
    {
        addLunaContentInContentsDictionary("Luna_LevelUp", player, luna_LevelUp);
        addLunaContentInContentsDictionary("IncreaseLunaMoveSpeed", player, lunaMoveSpeedLevelUp);
        addLunaContentInContentsDictionary("IncreaseTowerHp", player, towerHpLevelUp);
        addLunaContentInContentsDictionary("IncreaseGoldSpeed", player, goldSpeed_LevelUp);
        addLunaContentInContentsDictionary("IncreaseAuroraRange", player, auroraRange_LevelUp);
        addLunaContentInContentsDictionary("IncreaseUnitMoveSpeed", player, unitMoveSpeed_LevelUp);
        addLunaContentInContentsDictionary("IncreaseLunaRevivalTime", player, lunaRevivalTime_LevelUp);
        //AddLunaContentInContentsDictionary("IncreaseTowerLevel", player, Tower_LevelUp);
    }
    private void initEquipContents()
    {
        addSkinContentInContentsDictionary("luna_basic", player, equipLunaBasic, 0);
        addSkinContentInContentsDictionary("luna_wood", player, equipLunaWoodSkin, 1);
        addSkinContentInContentsDictionary("luna_skull_ax", player, equipLunaSkullAxSkin, 2);
        addSkinContentInContentsDictionary("luna_slime", player, EquipLunaSlimeSkin, 3);
        addSkinContentInContentsDictionary("luna_rich", player, equipLunaRichSkin, 4);
        addSkinContentInContentsDictionary("luna_dragon", player, equipLunaDragonSkin, 5);
        addSkinContentInContentsDictionary("luna_lene", player, equipLunaLeneSkin, 6);
    }
    private void initSkillContents()
    {
        addSKillContentInContentsDictionary("FireBall", player, onClickSkillButton);
        addSKillContentInContentsDictionary("Blizzard", player, onClickSkillButton);
        addSKillContentInContentsDictionary("Healing", player, onClickSkillButton);
        addSKillContentInContentsDictionary("AngerArmy", player, onClickSkillButton);
        addSKillContentInContentsDictionary("BeleifWave", player, onClickSkillButton);
        addSKillContentInContentsDictionary("DemiGod", player, onClickSkillButton);

        addSKillContentInContentsDictionary("Dwarf", player, onClickSkillButton);
        addSKillContentInContentsDictionary("GoldyBlessing", player, onClickSkillButton);
        addSKillContentInContentsDictionary("KingSlime", player, onClickSkillButton);
        addSKillContentInContentsDictionary("LoneBleesing", player, onClickSkillButton);
        addSKillContentInContentsDictionary("SerenBlessing", player, onClickSkillButton);
        addSKillContentInContentsDictionary("SkeletonArcher", player, onClickSkillButton);
        addSKillContentInContentsDictionary("Thunder", player, onClickSkillButton);
        addSKillContentInContentsDictionary("WaterDropBarrier", player, onClickSkillButton);

    }
    private void initTabs()
    {
        mLunaScrollView.SetActive(true);
        mEquipScrollView.SetActive(false);
        mSkillScrollView.SetActive(false);

        mLunaDiscription.SetActive(true);
        mEquipDiscription.SetActive(false);
        mSkillDiscription.SetActive(false);
    }
    public void OnTabClick(string tabName)
    {
        switch (tabName)
        {
            case "Luna_ScrollView":
                {
                    mLunaScrollView.SetActive(true);
                    mEquipScrollView.SetActive(false);
                    mSkillScrollView.SetActive(false);

                    mLunaDiscription.SetActive(true);
                    mEquipDiscription.SetActive(false);
                    mSkillDiscription.SetActive(false);

                }
                break;

            case "Equip_ScrollView":
                {
                    mLunaScrollView.SetActive(false);
                    mEquipScrollView.SetActive(true);
                    mSkillScrollView.SetActive(false);

                    mLunaDiscription.SetActive(false);
                    mEquipDiscription.SetActive(true);
                    mSkillDiscription.SetActive(false);
                }
                break;

            case "Skill_ScrollView":
                {
                    mLunaScrollView.SetActive(false);
                    mEquipScrollView.SetActive(false);
                    mSkillScrollView.SetActive(true);

                    mLunaDiscription.SetActive(false);
                    mEquipDiscription.SetActive(false);
                    mSkillDiscription.SetActive(true);
                }
                break;

            default:
                {
                    Debug.Log("Debug Upgrade Tab!!");
                }
                break;
        }

    }
    private GameObject luna_LoadPrefab(PlayerData.ELunaSkin skinType)
    {
        GameObject prefab = null;
        switch (skinType)
        {
            case PlayerData.ELunaSkin.Basic:
                {
                    prefab = Resources.Load<GameObject>("Prefabs/09UI/UILuna/LunaBasicUI");
                }
                break;
            case PlayerData.ELunaSkin.Wood:
                {
                    prefab = Resources.Load<GameObject>("Prefabs/09UI/UILuna/LunaWoodUI");
                }
                break;
            case PlayerData.ELunaSkin.SkullAx:
                {
                    prefab = Resources.Load<GameObject>("Prefabs/09UI/UILuna/LunaSkullUI");
                }
                break;
            case PlayerData.ELunaSkin.Slime:
                {
                    prefab = Resources.Load<GameObject>("Prefabs/09UI/UILuna/LunaSlimeUI");
                }
                break;
            case PlayerData.ELunaSkin.Rich:
                {
                    prefab = Resources.Load<GameObject>("Prefabs/09UI/UILuna/LunaRichUI");
                }
                break;
            case PlayerData.ELunaSkin.Dragon:
                {
                    prefab = Resources.Load<GameObject>("Prefabs/09UI/UILuna/LunaDragonUI");
                }
                break;
            case PlayerData.ELunaSkin.Lene:
                {
                    prefab = Resources.Load<GameObject>("Prefabs/09UI/UILuna/LunaLeneUI");
                }
                break;
            default:
                break;
        }

        return prefab;
    }
    private void initializeLunaUI(GameObject parent, PlayerData.ELunaSkin skinType)
    {
        GameObject prefab = luna_LoadPrefab(skinType);

        if (prefab == null)
        {
            return;
        }

        mLunaUIInstance = Instantiate(prefab);
        if (mLunaUIInstance == null)
        {
            return;
        }

        mLunaUIInstance.transform.SetParent(parent.transform);
        mLunaUIInstance.transform.localScale = prefab.transform.localScale;
        mLunaUIInstance.transform.position = parent.transform.position;
        mLunaUIInstance.transform.localPosition = Vector3.zero;
    }
    public void OnClickSkillEquipButton(GameObject bttObject, int idx)
    {
        string skillName = LunaSession.Current.OnClickSkillName;

        if (skillName == "")
        {
            string temp = LunaDataTable.Instance.playerData.equippedSkill[idx];
            onClickSkillButton(temp);
            TurnOn_Off_SkillEffect(false);

            return;
        }

        bool bExist = LunaDataTable.Instance.playerData.equippedSkill.Contains(skillName);
        if (bExist == false)
        {
            Image image = bttObject.GetComponent<Image>();
            SkillData data = LunaDataTable.Instance.skiiTable[skillName];
            image.sprite = data.skillImage;

            LunaDataTable.Instance.playerData.equippedSkill[idx] = skillName;

            mUiLobby.UpdateLunaProfile();

            LunaSession.Current.OnClickSkillName = "";
        }

        TurnOn_Off_SkillEffect(false);
    }
    public void OnClickReleaseButton()
    {
        if (SceneManager.GetActiveScene().name == "Lobby")
        {
            LunaScenes.CurrentLobbyGame?.RefreshRoster();
        }

        LunaUI.Close(type);

    }
    private void initUpgradeContentsInfo(Contents content, System.Func<string> nameFunc, System.Func<string> textFunc)
    {
        string nameStr = nameFunc();
        updateNameText(content.nameText, nameStr);

        string str = textFunc();
        updateManualText(content.cardText, str);
    }
    private void initEquipContentsInfo(Contents content, System.Func<string> nameFunc, System.Func<string> textFunc)
    {
        //callBack();
        string nameStr = nameFunc();
        updateNameText(content.nameText, nameStr);

        string str = textFunc();
        updateManualText(content.cardText, str);
    }
    private void initUpgradeCardText()
    {
        Contents outContent;

        //UPGRADE
        mContentsMap.TryGetValue("Luna_LevelUp", out outContent);
        initUpgradeContentsInfo(outContent, getLunaLevelString, getLunaLevelUpInfoString);

        mContentsMap.TryGetValue("IncreaseLunaMoveSpeed", out outContent);
        initUpgradeContentsInfo(outContent, getLunaMoveSpeedNameString, getLunaMoveSpeedLevelUpInfoString);

        mContentsMap.TryGetValue("IncreaseTowerHp", out outContent);
        initUpgradeContentsInfo(outContent, getTowerHPNameString, getTowerHPInfoString);

        mContentsMap.TryGetValue("IncreaseGoldSpeed", out outContent);
        initUpgradeContentsInfo(outContent, getGoldSpeedNameString, getGoldSpeedInfoString);

        mContentsMap.TryGetValue("IncreaseAuroraRange", out outContent);
        initUpgradeContentsInfo(outContent, auroraRangeNameString, auroraRangeInfoString);

        mContentsMap.TryGetValue("IncreaseUnitMoveSpeed", out outContent);
        initUpgradeContentsInfo(outContent, unitMoveSpeedNameString, unitMoveSpeedInfoString);

        mContentsMap.TryGetValue("IncreaseLunaRevivalTime", out outContent);
        initUpgradeContentsInfo(outContent, lunaRevivalTimeNameString, lunaRevivalTimeInfoString);

        //contentsMap.TryGetValue("IncreaseTowerLevel", out outContent);
        //initUpgradeContentsInfo(outContent, TowerLevelNameString, TowerLevelInfoString);
    }
    private void initEquipContentsText()
    {
        Contents outContent;

        mContentsMap.TryGetValue("luna_basic", out outContent);
        initEquipContentsInfo(outContent, getEquipDesignBasicString, getEquipDesignInfoBasicString);

        mContentsMap.TryGetValue("luna_wood", out outContent);
        initEquipContentsInfo(outContent, getEquipDesignWoodString, getEquipDesignInfoWoodString);

        mContentsMap.TryGetValue("luna_skull_ax", out outContent);
        initEquipContentsInfo(outContent, getEquipDesignSkullAxString, getEquipDesignInfoSkullAxString);

        mContentsMap.TryGetValue("luna_slime", out outContent);
        initEquipContentsInfo(outContent, getEquipDesignSlimeString, getEquipDesignInfoSlimeString);

        mContentsMap.TryGetValue("luna_rich", out outContent);
        initEquipContentsInfo(outContent, getEquipDesignRichString, getEquipDesignInfoRichString);

        mContentsMap.TryGetValue("luna_dragon", out outContent);
        initEquipContentsInfo(outContent, getEquipDesignDragonString, getEquipDesignInfoDragonString);

        mContentsMap.TryGetValue("luna_lene", out outContent);
        initEquipContentsInfo(outContent, getEquipDesignLeneString, getEquipDesignInfoLeneString);

    }
    private void updateManualText(Text cardText, string str)
    {
        cardText.text = str;
        cardText.color = Color.white;
    }
    private void updateNameText(Text nameText, string str)
    {
        nameText.text = str;
    }
    #region UPGRADE
    private bool increaseLevel(int cost)
    {
        PlayerData playerData = LunaDataTable.Instance.playerData;
        if (playerData.LunaLevelUp(cost) == false)
        {
            return false;
        }

        LunaDataTable.Instance.SetLunaDatasLevel(playerData.LunaLevel);

        updateStatText();
        return true;
    }
    private bool increaseLunaMoveSpeed(int cost)
    {
        PlayerData playerData = LunaDataTable.Instance.playerData;
        if (playerData.LunaMoveSpeedLevelUp(cost) == false)
        {
            return false;
        }

        ObjectData objectData
            = LunaSession.Current.LunaPlayer.GetComponent<UnitView>().Data;

        objectData.moveSpeedLevel += 1;
        return true;
    }
    private bool increaseGoldSpeed(int cost)
    {
        PlayerData playerData = LunaDataTable.Instance.playerData;
        if (playerData.GoldSpeedLevelUp(cost) == false)
        {
            return false;
        }

        return true;
    }
    private bool increaseTowerHP(int cost)
    {
        PlayerData playerData = LunaDataTable.Instance.playerData;
        if (playerData.TowerHpLevelUp(cost) == false)
        {
            return false;
        }

        return true;
    }
    private bool increaseAuroraRangeLevel(int cost)
    {
        PlayerData playerData = LunaDataTable.Instance.playerData;
        if (playerData.AuroraLevelUp(cost) == false)
        {
            return false;
        }

        return true;
    }
    private bool increaseUnitMoveSpeedLevel(int cost)
    {
        PlayerData playerData = LunaDataTable.Instance.playerData;
        if (playerData.UnitMoveSpeedLevelUp(cost) == false)
        {
            return false;
        }

        return true;
    }
    private bool increaseLunaRevivalTimeLevel(int cost)
    {
        PlayerData playerData = LunaDataTable.Instance.playerData;
        if (playerData.LunaReviveTimeLevelUp(cost) == false)
        {
            return false;
        }

        return true;
    }
    //private void IncreaseTowerLevel(int cost)
    //{
    //    //LunaDataTable.Instance.playerData.Gold -= cost;
    //    //LunaDataTable.Instance.playerData.TowerLevel += 1;
    //}
    private void luna_LevelUp()
    {
        if (increaseLevel(LunaEconomy.UnitLevelCost(LunaDataTable.Instance.playerData.LunaLevel)) == false)
        {
            return;
        }

        Contents outContent;
        mContentsMap.TryGetValue("Luna_LevelUp", out outContent);

        string nameStr = getLunaLevelString();
        updateNameText(outContent.nameText, nameStr);

        string str = getLunaLevelUpInfoString();
        updateManualText(outContent.cardText, str);
    }
    private string getLunaLevelString()
    {
        ObjectData playerData
            = LunaSession.Current.LunaPlayer.GetComponent<UnitView>().Data;

        string nameStr = "루나의 레벨이 "
           + playerData.Level + "입니다. (최대 20)";

        return nameStr;
    }
    private string getLunaLevelUpInfoString()
    {
        ObjectData objectData
            = LunaSession.Current.LunaPlayer.GetComponent<UnitView>().Data;

        string str = "";
        str += "- 공격력 " + objectData.GetAttackDamage_Value() + "( +" + objectData.LevelUpAttPoint.ToString() + ")";
        str += "    - 체력 " + objectData.GetCurrentLevelHP_Value() + "( +" + objectData.LevelUpHpPoint.ToString() + ")\n";
        str += "- 아머 " + objectData.GetArmour_ValueInt() + "( +" + objectData.LevelUpArmourPoint.ToString() + ")";
        str += "\n" + (objectData.Level >= LunaEconomy.UNIT_MAX_LEVEL ? "최대 레벨" : "괄호는 다음 레벨의 증가량입니다.");
        //str += "    - 스킬공격력 " + objectData.GetResultSkillAtt_Value() + "( +" + objectData.levelUpSkillDamagePoint.ToString() + ")\n";

        return str;
    }
    private void lunaMoveSpeedLevelUp()
    {

        if (!increaseLunaMoveSpeed(1000))
        {
            return;
        }

        Contents outContent;
        mContentsMap.TryGetValue("IncreaseLunaMoveSpeed", out outContent);

        string nameStr = getLunaMoveSpeedNameString();
        updateNameText(outContent.nameText, nameStr);

        string str = getLunaMoveSpeedLevelUpInfoString();
        updateManualText(outContent.cardText, str);
    }
    private string getLunaMoveSpeedNameString()
    {
        ObjectData objectData
            = LunaSession.Current.LunaPlayer.GetComponent<UnitView>().Data;

        string nameStr = "루나의 이동속도가 <color=whilte>"
            + objectData.GetAddedMoveSpeed().ToString()
            + "%</color> 증가합니다.";

        return nameStr;
    }
    private string getLunaMoveSpeedLevelUpInfoString()
    {
        ObjectData objectData
            = LunaSession.Current.LunaPlayer.GetComponent<UnitView>().Data;

        string str = "";
        str += "LV " + objectData.moveSpeedLevel.ToString() + "\n";
        str += "현재 " + objectData.GetAddedMoveSpeed().ToString() + "%";
        str += " -> " + objectData.GetAddedLevelUpMoveSpeed().ToString() + "%";

        return str;
    }
    private void towerHpLevelUp()
    {
        if (increaseTowerHP(1000) == false)
        {
            return;
        }

        Contents outContent;
        mContentsMap.TryGetValue("IncreaseTowerHp", out outContent);

        string nameStr = getTowerHPNameString();
        updateNameText(outContent.nameText, nameStr);

        string str = getTowerHPInfoString();
        updateManualText(outContent.cardText, str);

    }
    private string getTowerHPNameString()
    {
        string nameStr = "아군 타워의 최대 체력 <color=white>"
                        + Mathf.RoundToInt(100f * LunaEconomy.TowerHealthMultiplier(LunaDataTable.Instance.playerData.TowerHPLevel))
                        + "%</color>";

        return nameStr;
    }
    private string getTowerHPInfoString()
    {
        string str = "";
        str += "LV " + LunaDataTable.Instance.playerData.TowerHPLevel.ToString() + "\n";
        int level = LunaDataTable.Instance.playerData.TowerHPLevel;
        str += "현재 " + Mathf.RoundToInt(100f * LunaEconomy.TowerHealthMultiplier(level)) + "%";
        str += " → " + Mathf.RoundToInt(100f * LunaEconomy.TowerHealthMultiplier(level + 1)) + "%";

        return str;
    }
    private void goldSpeed_LevelUp()
    {
        if (increaseGoldSpeed(1000) == false)
        {
            return;
        }

        Contents outContent;
        mContentsMap.TryGetValue("IncreaseGoldSpeed", out outContent);

        string nameStr = getGoldSpeedNameString();
        updateNameText(outContent.nameText, nameStr);

        string str = getGoldSpeedInfoString();
        updateManualText(outContent.cardText, str);
    }
    private string getGoldSpeedNameString()
    {
        string nameStr = "소환력이 <color=whilte>"
                + LunaDataTable.Instance.playerData.GoldSpeedLevel.ToString()
                + "%</color> 증가합니다.";

        return nameStr;
    }
    private string getGoldSpeedInfoString()
    {
        string str = "";
        str += "LV " + LunaDataTable.Instance.playerData.GoldSpeedLevel.ToString() + "\n";
        str += "현재 " + LunaDataTable.Instance.playerData.GoldSpeedLevel.ToString() + "%";
        str += " -> " + (LunaDataTable.Instance.playerData.GoldSpeedLevel + 1).ToString() + "%";

        return str;
    }
    private void auroraRange_LevelUp()
    {
        if (increaseAuroraRangeLevel(1000) == false)
        {
            return;
        }

        Contents outContent;
        mContentsMap.TryGetValue("IncreaseAuroraRange", out outContent);

        string nameStr = auroraRangeNameString();
        updateNameText(outContent.nameText, nameStr);

        string str = auroraRangeInfoString();
        updateManualText(outContent.cardText, str);
    }
    private string auroraRangeNameString()
    {
        string nameStr = "오로라 범위가 <color=whilte>"
        + LunaDataTable.Instance.playerData.AuroraLevel.ToString()
        + "%</color> 증가합니다.";

        return nameStr;
    }
    private string auroraRangeInfoString()
    {
        string str = "";
        str += "LV " + LunaDataTable.Instance.playerData.AuroraLevel.ToString() + "\n";
        str += "현재 " + LunaDataTable.Instance.playerData.AuroraLevel.ToString() + "%";
        str += " -> " + (LunaDataTable.Instance.playerData.AuroraLevel + 1).ToString() + "%";

        return str;
    }
    private void unitMoveSpeed_LevelUp()
    {
        if (increaseUnitMoveSpeedLevel(1000))
        {
            return;
        }

        Contents outContent;
        mContentsMap.TryGetValue("IncreaseUnitMoveSpeed", out outContent);

        string nameStr = unitMoveSpeedNameString();
        updateNameText(outContent.nameText, nameStr);

        string str = unitMoveSpeedInfoString();
        updateManualText(outContent.cardText, str);
    }
    private string unitMoveSpeedNameString()
    {
        string nameStr = "유닛 이동속도가 <color=whilte>"
                       + LunaDataTable.Instance.playerData.UnitMoveSpeedLevel.ToString()
                       + "%</color> 증가합니다.";

        return nameStr;
    }
    private string unitMoveSpeedInfoString()
    {
        string str = "";
        str += "LV " + LunaDataTable.Instance.playerData.UnitMoveSpeedLevel.ToString() + "\n";
        str += "현재 " + LunaDataTable.Instance.playerData.UnitMoveSpeedLevel.ToString() + "%";
        str += " -> " + (LunaDataTable.Instance.playerData.UnitMoveSpeedLevel + 1).ToString() + "%";

        return str;
    }
    private void lunaRevivalTime_LevelUp()
    {
        if (increaseLunaRevivalTimeLevel(1000) == false)
        {
            return;
        }

        Contents outContent;
        mContentsMap.TryGetValue("IncreaseLunaRevivalTime", out outContent);

        string nameStr = lunaRevivalTimeNameString();
        updateNameText(outContent.nameText, nameStr);

        string str = lunaRevivalTimeInfoString();
        updateManualText(outContent.cardText, str);
    }
    private string lunaRevivalTimeNameString()
    {
        string nameStr = "루나 리스폰 시간이 <color=whilte>"
               + LunaDataTable.Instance.playerData.LunaReviveTimeLevel.ToString()
               + "%</color> 감소합니다.";

        return nameStr;
    }
    private string lunaRevivalTimeInfoString()
    {
        string str = "";
        str += "LV " + LunaDataTable.Instance.playerData.LunaReviveTimeLevel.ToString() + "\n";
        str += "현재 " + LunaDataTable.Instance.playerData.LunaReviveTimeLevel.ToString() + "%";
        str += " -> " + (LunaDataTable.Instance.playerData.LunaReviveTimeLevel + 1).ToString() + "%";

        return str;
    }
    //private void Tower_LevelUp()
    //{
    //    IncreaseTowerLevel(1000);

    //    Contents outContent;
    //    contentsMap.TryGetValue("IncreaseTowerLevel", out outContent);

    //    string nameStr = TowerLevelNameString();
    //    UpdateNameText(outContent.nameText, nameStr);

    //    string str = TowerLevelInfoString();
    //    UpdateManualText(outContent.cardText, str);
    //}
    //private string TowerLevelNameString()
    //{
    //    //int level = LunaDataTable.Instance.playerData.TowerLevel;

    //    //string nameStr = "<타워 LV"
    //    //   + level.ToString() + ">";

    //   // string nameStr = "타워 레벨이 <color=whilte>+"
    //   //+ LunaDataTable.Instance.playerData.TowerLevel.ToString()
    //   //+ "</color> 증가합니다.";

    //   // return nameStr;
    //}
    //private string TowerLevelInfoString()
    //{
    //    //string str = "";
    //    //str += "- 타워 업그레이드";

    //    string str = "";
    //    str += "LV " + LunaDataTable.Instance.playerData.TowerLevel.ToString() + "\n";
    //    str += "LV 5, LV 10, LV 15 특수 공격추가\n";

    //    return str;
    //}
    #endregion
    #region EQUIP BUTTON
    private void onClickDesignPopup()
    {
        LunaUI.Open(EUI_TYPE.EQUIPDESIGN);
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
    private void equipButtonAnimation(GameObject inst)
    {
        //Contents outContent;
        //contentsMap.TryGetValue(contentName, out outContent);
        StartCoroutine(setProfileAnimation(inst));
    }
    public void EquipLunaSkin(PlayerData.ELunaSkin skinType)
    {
        Destroy(mLunaUIInstance);
        mLunaUIInstance = null;

        initializeLunaUI(mLunaUI, skinType);
        UpdateEquipDesignData();
        mUiLobby.UpdateLunaProfile();
    }
    private void equipLunaBasic()
    {
        Destroy(mLunaUIInstance);
        mLunaUIInstance = null;

        initializeLunaUI(mLunaUI, PlayerData.ELunaSkin.Basic);

        equipButtonAnimation(mLunaUIInstance);
        LunaDataTable.Instance.playerData.SkinType
            = PlayerData.ELunaSkin.Basic;
        LunaDataTable.Instance.playerData.SetCurPlayer();

        LunaScenes.CurrentLobbyGame?.RefreshRoster();

        LunaUI.Open(EUI_TYPE.POPUP);
        //UIPopup popup = Game.Instance.uiManager.Top() as UIPopup;
        //popup.SetMainText("장착하였습니다.");

        UpdateEquipDesignData();
        mUiLobby.UpdateLunaProfile();
    }
    private void equipLunaWoodSkin()
    {
        Destroy(mLunaUIInstance);
        mLunaUIInstance = null;

        initializeLunaUI(mLunaUI, PlayerData.ELunaSkin.Wood);

        equipButtonAnimation(mLunaUIInstance);
        LunaDataTable.Instance.playerData.SkinType
            = PlayerData.ELunaSkin.Wood;
        LunaDataTable.Instance.playerData.SetCurPlayer();

        LunaScenes.CurrentLobbyGame?.RefreshRoster();
        UpdateEquipDesignData();
        mUiLobby.UpdateLunaProfile();
    }
    private void equipLunaSkullAxSkin()
    {
        Destroy(mLunaUIInstance);
        mLunaUIInstance = null;

        initializeLunaUI(mLunaUI, PlayerData.ELunaSkin.SkullAx);

        equipButtonAnimation(mLunaUIInstance);
        LunaDataTable.Instance.playerData.SkinType
            = PlayerData.ELunaSkin.SkullAx;
        LunaDataTable.Instance.playerData.SetCurPlayer();

        LunaScenes.CurrentLobbyGame?.RefreshRoster();
        UpdateEquipDesignData();
        mUiLobby.UpdateLunaProfile();
    }
    private void EquipLunaSlimeSkin()
    {
        Destroy(mLunaUIInstance);
        mLunaUIInstance = null;

        initializeLunaUI(mLunaUI, PlayerData.ELunaSkin.Slime);

        equipButtonAnimation(mLunaUIInstance);
        LunaDataTable.Instance.playerData.SkinType
            = PlayerData.ELunaSkin.Slime;
        LunaDataTable.Instance.playerData.SetCurPlayer();

        LunaScenes.CurrentLobbyGame?.RefreshRoster();
        UpdateEquipDesignData();
        mUiLobby.UpdateLunaProfile();
    }
    private void equipLunaRichSkin()
    {
        Destroy(mLunaUIInstance);
        mLunaUIInstance = null;

        initializeLunaUI(mLunaUI, PlayerData.ELunaSkin.Rich);

        equipButtonAnimation(mLunaUIInstance);
        LunaDataTable.Instance.playerData.SkinType
            = PlayerData.ELunaSkin.Rich;
        LunaDataTable.Instance.playerData.SetCurPlayer();

        LunaScenes.CurrentLobbyGame?.RefreshRoster();
        UpdateEquipDesignData();
        mUiLobby.UpdateLunaProfile();
    }
    private void equipLunaDragonSkin()
    {
        Destroy(mLunaUIInstance);
        mLunaUIInstance = null;

        initializeLunaUI(mLunaUI, PlayerData.ELunaSkin.Dragon);

        equipButtonAnimation(mLunaUIInstance);
        LunaDataTable.Instance.playerData.SkinType
            = PlayerData.ELunaSkin.Dragon;
        LunaDataTable.Instance.playerData.SetCurPlayer();

        LunaScenes.CurrentLobbyGame?.RefreshRoster();
        UpdateEquipDesignData();
        mUiLobby.UpdateLunaProfile();
    }
    private void equipLunaLeneSkin()
    {
        Destroy(mLunaUIInstance);
        mLunaUIInstance = null;

        initializeLunaUI(mLunaUI, PlayerData.ELunaSkin.Lene);

        equipButtonAnimation(mLunaUIInstance);
        LunaDataTable.Instance.playerData.SkinType
            = PlayerData.ELunaSkin.Lene;
        LunaDataTable.Instance.playerData.SetCurPlayer();

        LunaScenes.CurrentLobbyGame?.RefreshRoster();
        UpdateEquipDesignData();
        mUiLobby.UpdateLunaProfile();
    }
    private string getEquipDesignBasicString()
    {
        int itemNumber = (int)PlayerData.ELunaSkin.Basic;

        EquipDesignItemData data
            = LunaDataTable.Instance.itemTable[itemNumber] as EquipDesignItemData;

        string designName = data.itemName;
        designName = designName.Replace("<", "");
        designName = designName.Replace(">", "");

        string nameStr = "<" + designName + "LV"
           + data.level.ToString() + ">";

        return nameStr;
    }
    private string getEquipDesignInfoBasicString()
    {
        int itemNumber = (int)PlayerData.ELunaSkin.Basic;

        EquipDesignItemData data
            = LunaDataTable.Instance.itemTable[itemNumber] as EquipDesignItemData;

        string str = "";
        str += "- 파츠 " + data.level + "/4 활성화" + "\n";
        str += " -" + data.dropStageLevel.ToString() + "스테이지에서 도안, 재료 드랍\n";

        return str;
    }
    private string getEquipDesignWoodString()
    {
        int itemNumber = (int)PlayerData.ELunaSkin.Wood;

        EquipDesignItemData data
            = LunaDataTable.Instance.itemTable[itemNumber] as EquipDesignItemData;

        string designName = data.itemName;
        designName = designName.Replace("<", "");
        designName = designName.Replace(">", "");

        string nameStr = "<" + designName + "LV"
           + data.level.ToString() + ">";

        return nameStr;
    }
    private string getEquipDesignInfoWoodString()
    {
        int itemNumber = (int)PlayerData.ELunaSkin.Wood;

        EquipDesignItemData data
            = LunaDataTable.Instance.itemTable[itemNumber] as EquipDesignItemData;

        string str = "";
        str += "- 파츠 " + data.level + "/4 활성화" + "\n";
        str += " -" + data.dropStageLevel.ToString() + "스테이지에서 도안, 재료 드랍\n";

        return str;
    }
    private string getEquipDesignSkullAxString()
    {
        int itemNumber = (int)PlayerData.ELunaSkin.SkullAx;

        EquipDesignItemData data
            = LunaDataTable.Instance.itemTable[itemNumber] as EquipDesignItemData;

        string designName = data.itemName;
        designName = designName.Replace("<", "");
        designName = designName.Replace(">", "");

        string nameStr = "<" + designName + "LV"
           + data.level.ToString() + ">";

        return nameStr + enhancementSuffix(data);
    }

    private static string enhancementSuffix(EquipDesignItemData design) =>
        design != null && design.EnhancementRank > 0 ? " · 강화 +" + design.EnhancementRank : "";

    private string getEquipDesignInfoSkullAxString()
    {
        int itemNumber = (int)PlayerData.ELunaSkin.SkullAx;

        EquipDesignItemData data
            = LunaDataTable.Instance.itemTable[itemNumber] as EquipDesignItemData;

        string str = "";
        str += "- 파츠 " + data.level + "/4 활성화" + "\n";
        str += " -" + data.dropStageLevel.ToString() + "스테이지에서 도안, 재료 드랍\n";

        return str;
    }
    private string getEquipDesignSlimeString()
    {
        int itemNumber = (int)PlayerData.ELunaSkin.Slime;

        EquipDesignItemData data
            = LunaDataTable.Instance.itemTable[itemNumber] as EquipDesignItemData;

        string designName = data.itemName;
        designName = designName.Replace("<", "");
        designName = designName.Replace(">", "");

        string nameStr = "<" + designName + "LV"
           + data.level.ToString() + ">";

        return nameStr;
    }
    private string getEquipDesignInfoSlimeString()
    {
        int itemNumber = (int)PlayerData.ELunaSkin.Slime;

        EquipDesignItemData data
            = LunaDataTable.Instance.itemTable[itemNumber] as EquipDesignItemData;

        string str = "";
        str += "- 파츠 " + data.level + "/4 활성화" + "\n";
        str += " -" + data.dropStageLevel.ToString() + "스테이지에서 도안, 재료 드랍\n";

        return str;
    }
    private string getEquipDesignRichString()
    {
        int itemNumber = (int)PlayerData.ELunaSkin.Rich;

        EquipDesignItemData data
            = LunaDataTable.Instance.itemTable[itemNumber] as EquipDesignItemData;

        string designName = data.itemName;
        designName = designName.Replace("<", "");
        designName = designName.Replace(">", "");

        string nameStr = "<" + designName + "LV"
           + data.level.ToString() + ">";

        return nameStr;
    }
    private string getEquipDesignInfoRichString()
    {
        int itemNumber = (int)PlayerData.ELunaSkin.Rich;

        EquipDesignItemData data
            = LunaDataTable.Instance.itemTable[itemNumber] as EquipDesignItemData;

        string str = "";
        str += "- 파츠 " + data.level + "/4 활성화" + "\n";
        str += " -" + data.dropStageLevel.ToString() + "스테이지에서 도안, 재료 드랍\n";

        return str;
    }
    private string getEquipDesignDragonString()
    {
        int itemNumber = (int)PlayerData.ELunaSkin.Dragon;

        EquipDesignItemData data
            = LunaDataTable.Instance.itemTable[itemNumber] as EquipDesignItemData;

        string designName = data.itemName;
        designName = designName.Replace("<", "");
        designName = designName.Replace(">", "");

        string nameStr = "<" + designName + "LV"
           + data.level.ToString() + ">";

        return nameStr;
    }
    private string getEquipDesignInfoDragonString()
    {
        int itemNumber = (int)PlayerData.ELunaSkin.Dragon;

        EquipDesignItemData data
            = LunaDataTable.Instance.itemTable[itemNumber] as EquipDesignItemData;

        string str = "";
        str += "- 파츠 " + data.level + "/4 활성화" + "\n";
        str += " -" + data.dropStageLevel.ToString() + "스테이지에서 도안, 재료 드랍\n";

        return str;
    }
    private string getEquipDesignLeneString()
    {
        int itemNumber = (int)PlayerData.ELunaSkin.Lene;

        EquipDesignItemData data
            = LunaDataTable.Instance.itemTable[itemNumber] as EquipDesignItemData;

        string designName = data.itemName;
        designName = designName.Replace("<", "");
        designName = designName.Replace(">", "");

        string nameStr = "<" + designName + "LV"
           + data.level.ToString() + ">";

        return nameStr;
    }
    private string getEquipDesignInfoLeneString()
    {
        int itemNumber = (int)PlayerData.ELunaSkin.Lene;

        EquipDesignItemData data
            = LunaDataTable.Instance.itemTable[itemNumber] as EquipDesignItemData;

        string str = "";
        str += "- 파츠 " + data.level + "/4 활성화" + "\n";
        str += " -" + data.dropStageLevel.ToString() + "스테이지에서 도안, 재료 드랍\n";

        return str;
    }
    #endregion
    #region SKILL
    private void onClickSkillButton(string skillName)
    {
        LunaSession.Current.OnClickSkillName = skillName;
        LunaUI.Open(EUI_TYPE.SKILLINFO);
    }
    #endregion
}
