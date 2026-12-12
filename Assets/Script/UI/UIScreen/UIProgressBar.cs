using System.Collections.Generic;
using GameFramework.Event;
using UnityEngine;
using UnityEngine.UI;
using UnityGameFramework.Runtime;
using Luna.Gameplay;

public class UIProgressBar : UILuna
{
    private readonly Dictionary<int, GameObject> mProfiles = new Dictionary<int, GameObject>();
    private readonly List<int> mRetired = new List<int>();
    private RectTransform mMinimap;
    private Image mTitleImage;
    private Text mTitleText;
    private EventComponent mEvents;
    private bool mbSubscribed;
    private float mAge;
    protected override void OnOpen(object userData)
    {
        base.OnOpen(userData);
        mAge = 0f;
        mMinimap = transform.Find("MinimapImage") as RectTransform;
        mTitleImage = transform.Find("TitleImage").GetComponent<Image>();
        mTitleText = transform.Find("TitleText").GetComponent<Text>();
        mTitleText.text = "악마의 탑\n지하 " + LunaSession.Current.CurrentStageLevelString();
        transform.Find("MinimapText").GetComponent<Text>().text = "악마의 탑 지하 " + LunaSession.Current.CurrentStageLevelString();
        mEvents = GameEntry.GetComponentOrNull<EventComponent>();
        mEvents.Subscribe(ShowEntitySuccessEventArgs.EVENT_ID, onEntityShown);
        mEvents.Subscribe(HideEntityCompleteEventArgs.EVENT_ID, onEntityHidden);
        mbSubscribed = true;
        foreach (UnitLogic unit in UnitLogic.ActiveUnits)
        {
            add(unit);
        }
    }
    public void PushProfile(GameObject instance) => add(UnitLogic.From(instance));
    public void ReleaseMinimapObject(GameObject instance)
    {
        UnitLogic unit = UnitLogic.From(instance);
        if (unit != null)
        {
            remove(unit.ID);
        }
    }
    private void add(UnitLogic unit)
    {
        if (unit == null || unit.IsHiding || !unit.IsAvailable || unit.SpawnData == null || LunaScenes.CurrentGame == null ||
            unit.SpawnData.RoundID != LunaScenes.CurrentGame.RoundID || mProfiles.ContainsKey(unit.ID))
        {
            return;
        }

        if (!unit.objectData.TypeLunaPlayer && unit.UnitType != EUnitType.Hero && unit.UnitType != EUnitType.Tower &&
            unit.UnitType != EUnitType.TowerAndBoss && unit.UnitType != EUnitType.Boss)
        {
            return;
        }

        if (unit.objectData.minimapPicture == null)
        {
            return;
        }

        GameObject prefab = Resources.Load<GameObject>("Prefabs/09UI/minimapObject");
        GameObject icon = Instantiate(prefab, mMinimap, false);
        icon.transform.localScale = Vector3.one;
        Image image = icon.GetComponent<Image>();
        image.sprite = unit.objectData.minimapPicture;
        image.SetNativeSize();
        Transform distance = icon.transform.Find("DistanceText");
        if (distance != null)
        {
            distance.gameObject.SetActive(unit.UnitType == EUnitType.Hero || unit.objectData.TypeLunaPlayer);
        }

        mProfiles.Add(unit.ID, icon);
    }
    private void onEntityShown(object sender, GameEventArgs args) => add(((ShowEntitySuccessEventArgs)args).Entity.Logic as UnitLogic);
    private void onEntityHidden(object sender, GameEventArgs args) => remove(((HideEntityCompleteEventArgs)args).EntityID);
    private void remove(int id)
    {
        GameObject icon;
        if (!mProfiles.TryGetValue(id, out icon))
        {
            return;
        }

        mProfiles.Remove(id);
        if (icon != null)
        {
            Destroy(icon);
        }
    }
    protected override void OnUpdate(float elapsed, float realElapsed)
    {
        base.OnUpdate(elapsed, realElapsed);
        mAge += elapsed;
        float alpha = 1f - Mathf.Clamp01(mAge / 3f);
        Color color = mTitleImage.color;
        color.a = alpha;
        mTitleImage.color = color;
        color = mTitleText.color;
        color.a = alpha;
        mTitleText.color = color;
        mRetired.Clear();
        float width = mMinimap.rect.width * 0.5f;
        foreach (KeyValuePair<int, GameObject> entry in mProfiles)
        {
            UnitLogic unit = LunaSpawn.FindOrNull<UnitLogic>(entry.Key);
            if (unit == null || entry.Value == null)
            {
                mRetired.Add(entry.Key);
                continue;
            }
            float rate = Mathf.InverseLerp(Defined.AllyTowerPosition.x, Defined.EnemyTowerPosition.x, unit.CachedTransform.position.x);
            entry.Value.transform.localPosition = new Vector3(Mathf.Lerp(-width + 10f, width - 19f, rate), 3f, 0f);
            Transform distance = entry.Value.transform.Find("DistanceText");
            if (distance != null)
            {
                distance.GetComponent<Text>().text = Mathf.RoundToInt(50f * rate) + "m";
            }
        }
        foreach (int id in mRetired)
        {
            remove(id);
        }
    }
    protected override void OnClose(bool bShutdown, object userData)
    {
        if (mbSubscribed && mEvents != null)
        {
            mEvents.Unsubscribe(ShowEntitySuccessEventArgs.EVENT_ID, onEntityShown);
            mEvents.Unsubscribe(HideEntityCompleteEventArgs.EVENT_ID, onEntityHidden);
        }
        mbSubscribed = false;
        // UILuna owns generated child cleanup; Unity owns them during teardown.
        mProfiles.Clear();
        mRetired.Clear();
        base.OnClose(bShutdown, userData);
    }
}
