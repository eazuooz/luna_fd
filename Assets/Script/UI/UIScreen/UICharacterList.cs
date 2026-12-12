using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Luna.Gameplay;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using Spine;

//Collections.Generic.Dictionary<UnitName, UICharacterList.Unit>
//using UnitCard = System.Collections.Generic.Dictionary<string, UICharacterList.Unit>;
public class UICharacterList : UILuna
{
    public enum EState
    {
        Basic,
        Join,
    }
    private EState mState;
    // Observer Interface


    public void OnResponse(object obj)
    {
        updateStatusData();
    }

    public class Tab
    {
        public GameObject tab;
        public GameObject contents;
        public List<GameObject> unitButtons;
    }

    private GameObject mHeroesTab;
    private GameObject mSoldierTab;
    private GameObject mAllTab;

    private GameObject mHeroScrollView;
    private GameObject mSoldierScrollView;
    private GameObject mAllScrollView;

    private GameObject mAllContents;
    private GameObject mHeroContents;
    private GameObject mSoldierContents;

    private List<GameObject> mSoldierCardButtons;
    private List<GameObject> mHeroCardButtons;
    private List<GameObject> mAllCardButtons;

    #region CardDeckInfo
    private readonly Dictionary<int, UnitButton> mMyDecks
        = new Dictionary<int, UnitButton>();

    //private Dictionary<int, >
    //private Dictionary<string, Unit> deckButtons;
    public class Unit
    {
        public Unit()
        {
            button = null;
            unitObject = null;
            unitStatus = null;
        }
        /// <summary>
        /// Click Button Objet
        /// </summary>
        public Button button;
        /// <summary>
        /// UICharacter Object
        /// </summary>
        public GameObject unitObject;
        /// <summary>
        /// Character Status Object
        /// </summary>
        public GameObject unitStatus;

    }

    public class UnitButton
    {
        public string name;
        public Unit unit;
    }

    private string mPickedUnitName;
    public string PickedUnitName
    {
        get
        {
            return mPickedUnitName;
        }
        set
        {
            mPickedUnitName = value;
        }
    }
    private List<GameObject> mArrows = new List<GameObject>();
    #endregion

    protected override void OnOpen(object userData)
    {
        base.OnOpen(userData);
        mMyDecks.Clear();



        mState = EState.Basic;

        mArrows = LunaUIViews.FindChildObjects(gameObject, "Arrow");
        setActiveArrows(false);

        scrollViewInit();
        tabButtonInitialize();
        createCardButton();
        cardDeckInit();
        characterCardInitialize();
        setDeckData();
        observerInitialize();
        scrollViewInitialize();
        foreach (Text label in GetComponentsInChildren<Text>(true))
        {
            if (label.text.Contains("현재 파티를") || label.text.StartsWith("파티 설정"))
            {
                label.gameObject.SetActive(false);
            }
        }

        LunaUIPresentation.Label(transform, "PartyHelp", "편성 중인 영웅 4명 · 병사 2명\n카드는 강화 재료이며 보유 여부와 구분됩니다.", new Vector2(-330f, 195f), new Vector2(350f, 56f), 17, TextAnchor.MiddleCenter);
        LunaUIPresentation.Button(transform, "SortOwned", "보유 우선", new Vector2(160f, 240f), new Vector2(180f, 36f), () => sortCollection(false));
        LunaUIPresentation.Button(transform, "SortLevel", "레벨순", new Vector2(360f, 240f), new Vector2(180f, 36f), () => sortCollection(true));
        sortCollection(false);
        refreshCollectionRoles();
    }
    private void refreshCollectionRoles()
    {
        foreach (GameObject card in mHeroCardButtons.Concat(mSoldierCardButtons).Concat(mAllCardButtons))
        {
            UICharacterButton view = card.GetComponent<UICharacterButton>();
            string name = view.CharacterUI.GetComponent<UnitView>().Data.engName;
            view.SetEquipped(mMyDecks.Values.Any(slot => slot.name == name));
        }
    }
    private void sortCollection(bool bByLevel)
    {
        foreach (List<GameObject> list in new[] { mHeroCardButtons, mSoldierCardButtons, mAllCardButtons })
        {
            GameObject[] ordered = list.Where(go => go != null).OrderByDescending(go =>
            {
                ObjectData data = go.GetComponent<UICharacterButton>().CharacterUI.GetComponent<UnitView>().Data;
                return bByLevel ? data.Level : LunaUIPresentation.Owned(data) ? 1 : 0;
            }).ThenBy(go => go.name).ToArray();
            for (int i = 0; i < ordered.Length; i++)
            {
                ordered[i].transform.SetSiblingIndex(i);
            }
        }
    }





    protected override void OnUpdate(float elapsed, float realElapsed)
    {
        base.OnUpdate(elapsed, realElapsed);

    }



    protected override void OnClose(bool bShutdown, object userData)
    {
        foreach (KeyValuePair<string, ObjectData> card in LunaDataTable.Instance.UnitTable)
        {
            card.Value.Changed -= OnResponse;
        }

        base.OnClose(bShutdown, userData);
    }

    private void setActiveArrow(int idx, bool value)
    {
        mArrows[idx].SetActive(value);
    }
    private void setActiveArrows(bool value)
    {
        foreach (GameObject a in mArrows)
        {
            a.SetActive(value);
        }
    }
    private void setActiveArrows(EUnitType type, bool value)
    {
        if (type == EUnitType.Hero)
        {
            for (int i = 0; i < 4; i++)
            {
                mArrows[i].SetActive(value);
            }
        }
        else
        {
            for (int i = 4; i < 6; i++)
            {
                mArrows[i].SetActive(value);
            }
        }
    }
    private void scrollViewInitialize()
    {
        mHeroScrollView.SetActive(true);
        mSoldierScrollView.SetActive(false);
        mAllScrollView.SetActive(false);
    }
    private void observerInitialize()
    {
        foreach (KeyValuePair<string, ObjectData> card in LunaDataTable.Instance.UnitTable)
        {
            card.Value.Changed -= OnResponse;
            card.Value.Changed += OnResponse;
        }
    }
    private UnitButton setUnitButton(int index, string unitName)
    {
        UnitButton unitButton = mMyDecks[index];
        unitButton.name = unitName;

        string cardName = "Card_0" + index.ToString();
        Transform card = transform.Find("DeckBackGround").Find(cardName);

        unitButton.unit.unitObject = CreateUnitUIObjectOrNull(ECardUiType.UnitUI, unitName);
        if (unitButton.unit.unitObject != null)
        {
            SetParent(card.transform, unitButton.unit.unitObject.transform, new Vector2(0.0f, -30.0f));
        }

        unitButton.unit.unitStatus = CreateUnitUIObjectOrNull(ECardUiType.Status, unitName);
        if (unitButton.unit.unitObject != null)
        {
            SetParent(card.transform, unitButton.unit.unitStatus.transform, new Vector2(0.95f, 1.0f));
        }

        return unitButton;
    }
    private void addUnitButtonInMyDeck(int key, UnitButton value)
    {
        mMyDecks[key] = value;
        mMyDecks[key].unit = value.unit;
        mMyDecks[key].unit.button = value.unit.button;
        mMyDecks[key].unit.unitObject = value.unit.unitObject;
        mMyDecks[key].unit.unitStatus = value.unit.unitStatus;

        //myDecks.Add(key, value);
    }
    private void createCardButton()
    {
        for (int index = 0; index < Defined.MaxUnitCnt; index++)
        {
            UnitButton unitButton = new UnitButton();
            unitButton.name = "";

            string cardName = "Card_0" + index.ToString();
            Transform card = transform.Find("DeckBackGround").Find(cardName);

            unitButton.unit = new Unit();
            unitButton.unit.button = card.GetComponent<Button>();

            int cardIndex = index;
            unitButton.unit.button.onClick.RemoveAllListeners();
            unitButton.unit.button.onClick.AddListener(() => OnClickDeckUnitButton(cardIndex));

            addUnitButtonInMyDeck(index, unitButton);
        }



    }
    private void cardDeckInit()
    {
        List<string> saveUnitNames = LunaDataTable.Instance.playerData.UnitNamesInDeck;
        for (int i = 0; i < Defined.MaxUnitCnt; i++)
        {
            string unitName = saveUnitNames[i];
            if (unitName == "" || unitName == null)
            {
                continue;
            }

            setUnitButton(i, unitName);

            //myDecks.Add(i, unitButton);
            //AddUnitButtonInMyDeck(i, unitButton);
        }
    }
    private void tabButtonInitialize()
    {
        mHeroesTab = GameObject.Find("HeroTab");
        mSoldierTab = GameObject.Find("SoldierTab");
        mAllTab = GameObject.Find("AllTab");

        mHeroesTab.GetComponent<Button>().onClick.AddListener(() => OnTabClick(mHeroScrollView.name));
        mSoldierTab.GetComponent<Button>().onClick.AddListener(() => OnTabClick(mSoldierScrollView.name));
        mAllTab.GetComponent<Button>().onClick.AddListener(() => OnTabClick(mAllScrollView.name));

        mAllContents = LunaUIViews.FindChildObjectOrNull(gameObject, "AllContent");
        mHeroContents = LunaUIViews.FindChildObjectOrNull(gameObject, "HeroContent");
        ;
        mSoldierContents = LunaUIViews.FindChildObjectOrNull(gameObject, "SoldierContent");
        ;
    }
    private void createCharacterCard(ref GameObject contents, ref List<GameObject> addList, ObjectData data)
    {
        GameObject bgPrefab = Resources.Load<GameObject>("Prefabs/09UI/BackCardButton");
        GameObject charButton = Instantiate(bgPrefab, contents.transform);

        if (data.UnitType == EUnitType.Hero)
        {
            charButton.GetComponent<UICharacterButton>().SetCharacterPrefab(EUnitType.Hero, data.name);
            charButton.GetComponent<Button>().onClick.AddListener(() => OnClickCard(data.name));
            charButton.GetComponent<UICharacterButton>().SetUICharacter(data.name);
            charButton.GetComponent<UICharacterButton>().InstantiateUIObject();

            charButton.GetComponent<UICharacterButton>().SetBGImageInfo();
        }
        else
        {
            charButton.GetComponent<UICharacterButton>().SetCharacterPrefab(EUnitType.Soldier, data.name);
            charButton.GetComponent<Button>().onClick.AddListener(() => OnClickCard(data.name));
            charButton.GetComponent<UICharacterButton>().SetUICharacter(data.name);
            charButton.GetComponent<UICharacterButton>().InstantiateUIObject();

            charButton.GetComponent<UICharacterButton>().SetBGImageInfo(17);
        }

        charButton.SetActive(true);
        addList.Add(charButton);
    }
    private void characterCardInitialize()
    {
        mAllCardButtons = new List<GameObject>();
        mHeroCardButtons = new List<GameObject>();
        mSoldierCardButtons = new List<GameObject>();

        foreach (KeyValuePair<string, ObjectData> data in LunaDataTable.Instance.UnitTable)
        {
            if (data.Key == null)
            {
                break;
            }

            //HeroTab
            if (data.Value.UnitType == EUnitType.Hero)
            {
                createCharacterCard(ref mHeroContents, ref mHeroCardButtons, data.Value);
            }
            //SoldierTab
            else
            {
                createCharacterCard(ref mSoldierContents, ref mSoldierCardButtons, data.Value);
            }


            //AllTab
            createCharacterCard(ref mAllContents, ref mAllCardButtons, data.Value);
        }
    }
    private void scrollViewInit()
    {
        mHeroScrollView = transform.Find("HeroScroll View").gameObject;
        mSoldierScrollView = transform.Find("SoldierScroll View").gameObject;
        mAllScrollView = transform.Find("AllScroll View").gameObject;

        mHeroScrollView.SetActive(true);
        mSoldierScrollView.SetActive(true);
        mAllScrollView.SetActive(true);
    }
    public void OnTabClick(string tabName)
    {
        if (tabName == "HeroScroll View")
        {
            mHeroScrollView.SetActive(true);
            mSoldierScrollView.SetActive(false);
            mAllScrollView.SetActive(false);
        }
        else if (tabName == "SoldierScroll View")
        {
            mHeroScrollView.SetActive(false);
            mSoldierScrollView.SetActive(true);
            mAllScrollView.SetActive(false);
        }
        else if (tabName == "AllScroll View")
        {
            mHeroScrollView.SetActive(false);
            mSoldierScrollView.SetActive(false);
            mAllScrollView.SetActive(true);
        }
    }
    public void OnClickCard(string name)
    {
        switch (mState)
        {
            case EState.Basic:
                {
                    PickedUnitName = name + "_Card";
                    showCharacterInfo();
                }
                break;

            case EState.Join:
                {

                }
                break;
            default:
                break;
        }
    }
    private void setDeckData()
    {

    }
    public void ReadyToJoinMyDeck(string name)
    {
        ObjectData owned;
        if (!LunaDataTable.Instance.UnitTable.TryGetValue(name, out owned) || !LunaUIPresentation.Owned(owned))
        {
            return;
        }

        mState = EState.Join;
        mPickedUnitName = name;
        ObjectData data = LunaDataTable.Instance.UnitTable[name];
        if (data.UnitType == EUnitType.Hero)
        {
            setActiveArrows(EUnitType.Hero, true);
        }
        else
        {
            setActiveArrows(EUnitType.Soldier, true);
        }
    }
    public void ExitMyDeck(string name)
    {
        removeCardAsMyDeck(name);
        refreshCollectionRoles();

        setActiveArrows(false);
    }
    private void removeCard(UnitButton unitButton)
    {
        unitButton.name = null;
        //unitButton.unit.button.onClick.RemoveAllListeners();
        //unitButton.unit.button = null;
        Destroy(unitButton.unit.unitObject);
        unitButton.unit.unitObject = null;
        unitButton.unit.unitStatus = null;
    }
    private void removeCardAsMyCard(int key, UnitButton value)
    {
        if (mMyDecks[key].name != "")
        {
            removeCard(value);
            //myDecks.Remove(key);
        }
    }
    private void removeCardAsMyDeck(string name)
    {
        foreach (KeyValuePair<int, UnitButton> go in mMyDecks)
        {
            if (go.Value.name == name)
            {
                removeCardAsMyCard(go.Key, go.Value);
                break;
            }
        }
    }
    private bool insertUnitMyDeck(int idx)
    {
        UnitButton unitButton = setUnitButton(idx, mPickedUnitName);
        addUnitButtonInMyDeck(idx, unitButton);
        refreshCollectionRoles();
        mPickedUnitName = "";

        return true;
    }
    private bool duplicatedCardCheck(int idx, string name)
    {
        ObjectData selected;
        if (idx < 0 || idx >= Defined.MaxHeroCnt + Defined.MaxSoldierCnt || !LunaDataTable.Instance.UnitTable.TryGetValue(name, out selected) || !LunaUIPresentation.Owned(selected))
        {
            return false;
        }

        foreach (KeyValuePair<int, UnitButton> go in mMyDecks)
        {
            if (go.Value.name == name)
            {
                return false;
            }
        }

        ObjectData data
        = LunaDataTable.Instance.UnitTable[name];

        if (data.UnitType == EUnitType.Hero)
        {
            if (idx >= Defined.MaxHeroCnt)
            {
                return false;
            }
        }
        else
        {
            if (idx < Defined.MaxHeroCnt)
            {
                return false;
            }
        }

        if (mMyDecks[idx].name == name)
        {
            return false;
        }

        foreach (KeyValuePair<int, UnitButton> go in mMyDecks)
        {
            if (go.Value.name == name)
            {
                return false;
            }
        }

        return true;
    }
    public void OnClickDeckUnitButton(int idx)
    {
        setActiveArrows(false);
        switch (mState)
        {
            case EState.Basic:
                {
                    if (mMyDecks[idx].name == "")
                    {
                        return;
                    }

                    PickedUnitName = mMyDecks[idx].name + "_Deck";
                    showCharacterInfo();
                }
                break;

            case EState.Join:
                {
                    mState = EState.Basic;
                    bool bDuplicated = duplicatedCardCheck(idx, PickedUnitName);

                    if (!bDuplicated)
                    {
                        break;
                    }

                    if (mMyDecks.ContainsKey(idx))
                    {
                        removeCardAsMyCard(idx, mMyDecks[idx]);
                    }

                    insertUnitMyDeck(idx);
                }
                break;
            default:
                break;
        }
    }
    public void OnClickReleaseButton()
    {
        saveUnitsData();
        LunaSession.Current.RefreshDeckPrefabs();

        foreach (KeyValuePair<string, ObjectData> card in LunaDataTable.Instance.UnitTable)
        {
            card.Value.Changed -= OnResponse;
        }

        if (LunaUI.IsTop(EUI_TYPE.CHARACTERINFO))
        {
            LunaUI.Close(EUI_TYPE.CHARACTERINFO);
        }

        LunaUI.Close(type);

        if (SceneManager.GetActiveScene().name == "Lobby")
        {
            LunaScenes.CurrentLobbyGame?.RefreshRoster();
        }
    }
    public enum ECardUiType
    {
        UnitUI,
        Status,
    }
    public void SetParent(Transform parent, Transform child, Vector3 locaPosition)
    {
        //locaPosition = Vector3.zero;

        child.SetParent(parent);
        child.localScale = Vector3.one;

        child.position = parent.position;
        child.localPosition = locaPosition;//new Vector2(0.0f, -30.0f);
    }
    public GameObject CreateUnitUIObjectOrNull(ECardUiType type, string name)
    {
        if (name == "")
        {
            return null;
        }

        GameObject unitUIObject = null;

        string prefabDir = "Prefabs/09UI/";
        switch (type)
        {
            case ECardUiType.UnitUI:
                {
                    prefabDir += "UICharcter/";
                    prefabDir += name + "UI";
                }
                break;
            case ECardUiType.Status:
                {
                    prefabDir += "CharacterUIBackground";
                }
                break;
            default:
                break;
        }

        GameObject unitPrefab =
            Resources.Load(prefabDir) as GameObject;

        if (unitPrefab == null)
        {
            return null;
        }

        unitUIObject = Instantiate(unitPrefab);

        if (type == ECardUiType.Status)
        {
            setStatusData(name, unitUIObject);
        }

        return unitUIObject;
    }
    private void setStatusData(string name, GameObject statusObject)
    {
        ObjectData objectData
            = LunaDataTable.Instance.UnitTable[name];
        Transform charTr = statusObject.transform.Find("NameText");

        Text charText = charTr.GetComponent<Text>();

        charText.text = objectData.UnitName;
        charText.text += " LV";
        charText.text += objectData.Level;

        Text cardCountText
            = LunaUIViews.FindComponentByChildObject<Text>(statusObject, "CardText");

        LunaUIPresentation.CardQuantity(cardCountText, objectData.cardCount);

        GameObject[] starts = new GameObject[5];

        for (int i = 0; i < 5; i++)
        {
            GameObject starObj
                = statusObject.transform.Find("StarImage" + i.ToString()).gameObject;
            //= LunaUIViews.FindChildObject(statusObject, "StarImage" + i.ToString());

            starts[i] = starObj;
            if (starts[i] != null)
            {
                starts[i].SetActive(false);
            }
        }

        int starLength = (int)objectData.ultState;
        for (int i = 0; i < starLength; i++)
        {
            if (i > 4)
            {
                break;
            }

            if (starts[i] != null)
            {
                starts[i].SetActive(true);
            }
        }
    }
    private void saveUnitsData()
    {
        LunaDataTable.Instance.playerData.ReleaseUnitNameDeck();
        foreach (KeyValuePair<int, UnitButton> go in mMyDecks)
        {
            LunaDataTable.Instance.playerData.UnitNamesInDeck[go.Key] = go.Value.name;
        }
    }
    private void updateStatusData()
    {
        foreach (KeyValuePair<int, UnitButton> item in mMyDecks)
        {
            setStatusData(item.Value.name, item.Value.unit.unitStatus);

        }
    }
    private bool showCharacterInfo()
    {
        if (LunaUI.IsTop(EUI_TYPE.CHARACTERINFO))
        {
            GameObject uiInfo = GameObject.FindWithTag("UICharacterInfo");
            LunaUI.Close(EUI_TYPE.CHARACTERINFO);
            LunaUI.Open(EUI_TYPE.CHARACTERINFO);
        }
        else
        {
            LunaUI.Open(EUI_TYPE.CHARACTERINFO);
        }

        return true;
    }
    public void OnClickPopup()
    {
        LunaUI.Open(EUI_TYPE.POPUP);
    }
}
