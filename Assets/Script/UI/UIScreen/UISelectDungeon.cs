using System.Collections;
using System.Linq;
using Luna.Gameplay;
using UnityEngine;
using UnityEngine.UI;

public class UISelectDungeon : UILuna
{
    private GameObject mStageView;
    private GameObject mDungeonView;
    private LunaStageRow mSelected;
    private LunaStageRow mSelectedCampaign;
    private GameObject mListPanel;
    private GameObject mDetailPanel;
    private Text mProgress;
    private bool mbReturningFromParty;

    protected override void OnOpen(object userData)
    {
        base.OnOpen(userData);
        mSelected = mSelectedCampaign = null;
        mListPanel = mDetailPanel = null;
        mProgress = null;
        mbReturningFromParty = false;
        Transform stages = transform.Find("Stage_Tab");
        Transform dungeons = transform.Find("Dungeon_Tab");
        mStageView = stages.Find("Stage_ScrollView").gameObject;
        mDungeonView = dungeons.Find("Dungeon_ScrollView").gameObject;
        var dungeonRect = (RectTransform)mDungeonView.transform;
        dungeonRect.anchoredPosition = new Vector2(413f, -323f);
        dungeonRect.sizeDelta = new Vector2(1060f, 510f);
        mDungeonView.GetComponent<ScrollRect>().horizontal = true;
        dungeonRect.Find("KeyInfo").gameObject.SetActive(false);
        Text dungeonHint = dungeonRect.Find("ExplaneText").GetComponent<Text>();
        dungeonHint.rectTransform.anchoredPosition = new Vector2(120f, 290f);
        dungeonHint.rectTransform.sizeDelta = new Vector2(720f, 40f);
        dungeonHint.alignment = TextAnchor.MiddleRight;
        dungeonHint.text = "좌우로 넘겨 던전의 이미지와 설명을 확인하세요.";
        RectTransform navigation = LunaUIPresentation.Rect(transform, "DungeonNavigation", new Vector2(370f, -315f), new Vector2(330f, 34f));
        ScrollRect dungeonScroll = mDungeonView.GetComponent<ScrollRect>();
        LunaUIPresentation.Button(navigation, "Previous", "이전", new Vector2(-100f, 0f), new Vector2(100f, 32f), () => dungeonScroll.horizontalNormalizedPosition = Mathf.Clamp01(dungeonScroll.horizontalNormalizedPosition - 0.5f));
        LunaUIPresentation.Button(navigation, "Next", "다음", new Vector2(100f, 0f), new Vector2(100f, 32f), () => dungeonScroll.horizontalNormalizedPosition = Mathf.Clamp01(dungeonScroll.horizontalNormalizedPosition + 0.5f));
        LunaUIPresentation.Label(navigation, "Count", "총 5곳", Vector2.zero, new Vector2(95f, 32f), 17, TextAnchor.MiddleCenter);
        stages.GetComponent<Button>().onClick.AddListener(() => setTab(false));
        dungeons.GetComponent<Button>().onClick.AddListener(() => setTab(true));
        setTab(false);

        PlayerData profile = LunaDataTable.Instance.playerData;
        mSelected = LunaStageTables.Get(profile.SaveStageName);
        mListPanel = LunaUIPresentation.Panel(transform.Find("BG"), "StageListPanel", new Vector2(-352f, -47f), new Vector2(426f, 536f), LunaUIPresentation.INK).gameObject;
        mDetailPanel = LunaUIPresentation.Panel(transform.Find("BG"), "StageDetailPanel", new Vector2(210f, -47f), new Vector2(703f, 536f), LunaUIPresentation.PAPER).gameObject;
        LunaUIPresentation.Label(mListPanel.transform, "ListTitle", "스테이지 목록", new Vector2(0f, 241f), new Vector2(390f, 30f), 23);
        mProgress = LunaUIPresentation.Label(transform, "MapProgress", "", new Vector2(100f, 260f), new Vector2(620f, 50f), 22);
        LunaUIPresentation.Label(mDetailPanel.transform, "DetailTitle", "스테이지 정보", new Vector2(0f, 241f), new Vector2(660f, 30f), 23);
        transform.Find("LineImage").gameObject.SetActive(false);
        mStageView.transform.Find("Text").gameObject.SetActive(false);
        ((RectTransform)mStageView.transform).anchoredPosition = new Vector2(158f, -328f);
        ((RectTransform)mStageView.transform).sizeDelta = new Vector2(400f, 460f);
        LunaUIPresentation.Button(transform, "JumpToProgress", "진행 중인 층으로", new Vector2(-336f, -315f), new Vector2(300f, 27f), () =>
        {
            LunaStageRow row = LunaStageTables.Get(profile.SaveStageName);
            preview(row);
            StartCoroutine(scrollToFloor(LunaSession.CampaignFloor(row.Key)));
        });
        Transform stageRoot = mStageView.transform.Find("Stage_Viewport/Stage_Content");
        Transform dungeonRoot = mDungeonView.transform.Find("Dungeon_Scroll View_Viewport/Dungeon_Content");
        var stageRect = (RectTransform)stageRoot;
        stageRect.anchorMin = new Vector2(0f, 1f);
        stageRect.anchorMax = Vector2.one;
        stageRect.pivot = new Vector2(0.5f, 1f);
        stageRect.anchoredPosition = stageRect.sizeDelta = Vector2.zero;
        stageRoot.GetComponent<ContentSizeFitter>().horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
        stageRoot.GetComponent<VerticalLayoutGroup>().childControlWidth = true;
        var viewport = (RectTransform)dungeonRoot.parent;
        viewport.offsetMin = viewport.offsetMax = Vector2.zero;
        var content = (RectTransform)dungeonRoot;
        content.anchorMin = content.anchorMax = new Vector2(0f, 1f);
        content.pivot = new Vector2(0f, 1f);
        content.anchoredPosition = Vector2.zero;
        content.sizeDelta = new Vector2(0f, 510f);
        HorizontalLayoutGroup layout = content.GetComponent<HorizontalLayoutGroup>();
        layout.childControlWidth = layout.childControlHeight = false;
        layout.childForceExpandWidth = layout.childForceExpandHeight = false;
        layout.spacing = 20f;
        layout.padding = new RectOffset(6, 6, 4, 4);
        content.GetComponent<ContentSizeFitter>().horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
        content.GetComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.Unconstrained;
        GameObject bossTemplate = dungeonRoot.Find("RedDragon").gameObject;
        GameObject endlessTemplate = dungeonRoot.Find("SixHeroes").gameObject;
        foreach (Transform old in dungeonRoot)
        {
            old.gameObject.SetActive(false);
        }

        GameObject buttonPrefab = Resources.Load<GameObject>("Prefabs/09UI/StageButton");
        foreach (LunaStageRow row in LunaStageTables.Stages.GetAllDataRows().OrderBy(value => value.ID))
        {
            if (row.Key.StartsWith("TEST", System.StringComparison.Ordinal))
            {
                continue;
            }

            bool bCampaign = row.Kind == ELunaStageKind.Basic;
            StageButton view;
            if (bCampaign)
            {
                view = Instantiate(buttonPrefab, stageRoot, false).GetComponent<StageButton>();
            }
            else
            {
                view = Instantiate(row.Kind == ELunaStageKind.Endless ? endlessTemplate : bossTemplate,
                            dungeonRoot, false).AddComponent<StageButton>();
            }

            view.name = row.Key;
            if (bCampaign)
            {
                view.Bind(row, LunaStageTables.IsUnlocked(row, profile), row.Key == profile.SaveStageName, () => preview(row));
            }
            else
            {
                view.BindDungeon(row, LunaStageTables.IsUnlocked(row, profile), () => preview(row));
            }

            view.gameObject.SetActive(true);
        }
        StartCoroutine(scrollToFloor(LunaSession.CampaignFloor(profile.SaveStageName)));
        updateTabAppearance(false);
        preview(mSelected);
    }

    private IEnumerator scrollToFloor(int floor)
    {
        yield return null;
        mStageView.GetComponent<ScrollRect>().verticalNormalizedPosition = 1f - (floor - 1) / 29f;
    }

    private void setTab(bool bDungeon)
    {
        LunaUI.Close(EUI_TYPE.STAGEINFO);
        LunaUI.Close(EUI_TYPE.DUNGEONINFO);
        mStageView.SetActive(!bDungeon);
        mDungeonView.SetActive(bDungeon);
        updateTabAppearance(bDungeon);
        if (!bDungeon && mSelectedCampaign != null)
        {
            preview(mSelectedCampaign);
        }
    }

    private void updateTabAppearance(bool bDungeon)
    {
        if (mListPanel != null)
        {
            mListPanel.SetActive(!bDungeon);
        }

        if (mDetailPanel != null)
        {
            mDetailPanel.SetActive(!bDungeon);
        }

        Transform jump = transform.Find("JumpToProgress");
        if (jump != null)
        {
            jump.gameObject.SetActive(!bDungeon);
        }

        Transform navigation = transform.Find("DungeonNavigation");
        if (navigation != null)
        {
            navigation.gameObject.SetActive(bDungeon);
        }

        transform.Find("Stage_Tab").GetComponent<Image>().color = bDungeon ? Color.gray : LunaUIPresentation.GOLD;
        transform.Find("Dungeon_Tab").GetComponent<Image>().color = bDungeon ? LunaUIPresentation.GOLD : Color.gray;
        if (mProgress != null)
        {
            mProgress.text = bDungeon ? "보스 토벌 · 무한 생존" :
            "악몽의 성 · " + LunaDataTable.Instance.StageTable.Values.Count(row => row.bCleared) + " / 30층 클리어";
        }
    }

    public void OpenParty()
    {
        LunaUI.Close(EUI_TYPE.STAGEINFO);
        LunaUI.Close(EUI_TYPE.DUNGEONINFO);
        LunaUI.Open(EUI_TYPE.CHARACTERLIST);
        mbReturningFromParty = true;
    }
    protected override void OnUpdate(float elapsed, float realElapsed)
    {
        base.OnUpdate(elapsed, realElapsed);
        if (!mbReturningFromParty || LunaUI.IsOpenOrLoading(EUI_TYPE.CHARACTERLIST))
        {
            return;
        }

        mbReturningFromParty = false;
        if (mSelected != null)
        {
            preview(mSelected);
        }
    }

    private void preview(LunaStageRow row)
    {
        mSelected = row;
        foreach (StageButton button in GetComponentsInChildren<StageButton>(true))
        {
            button.Select(button.name == row.Key);
        }

        if (row.Kind == ELunaStageKind.Basic)
        {
            mSelectedCampaign = row;
            LunaUI.Close(EUI_TYPE.STAGEINFO);
            LunaSession.Current.CurrentStageName = row.Key;
            LunaSession.Current.SetStagePrefab(row.Key);
            LunaUI.Open(EUI_TYPE.STAGEINFO);
        }
        else
        {
            LunaUI.Close(EUI_TYPE.DUNGEONINFO);
            LunaSession.Current.SelectDungeonString = row.Key;
            LunaSession.Current.selectDungeon = LunaStageTables.RequireAsset<GameObject>("Prefabs/11Dungeons/" + row.Key);
            LunaUI.Open(EUI_TYPE.DUNGEONINFO);
        }
    }

    // Inspector callbacks on the original dungeon cards.
    public void OnClickSelectDungeon(int index) => preview(LunaStageTables.Get("Dungeon" + index.ToString("D2")));

    public void OnClickReleaseButton()
    {
        LunaUI.Close(EUI_TYPE.STAGEINFO);
        LunaUI.Close(EUI_TYPE.DUNGEONINFO);
        LunaUI.Close(type);
    }
}
