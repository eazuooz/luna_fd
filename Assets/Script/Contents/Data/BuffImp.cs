using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Luna.Gameplay;

/// <summary>Timed icon presentation owned by one native unit; combat effects retain their own exact deltas.</summary>
public class BuffImp
{
    private readonly Dictionary<EBuffType, int> mIcons = new Dictionary<EBuffType, int>();
    public GameObject UnitGameObject
    {
        get; set;
    }
    public System.Action OnEventBuffIcons
    {
        get; set;
    }
    public List<Buff> Buffs { get; set; } = new List<Buff>();
    public float IconHeight
    {
        get; set;
    }
    public void BuffIconInit()
    {
        BuffIconOff();
        Buffs = new List<Buff>();
        IconHeight = 1.5f;
        RectTransform canvas = UnitGameObject != null ? UnitGameObject.transform.Find("Canvas") as RectTransform : null;
        if (canvas != null)
        {
            var corners = new Vector3[4];
            canvas.GetWorldCorners(corners);
            IconHeight = Mathf.Max(corners[1].y, corners[2].y) - UnitGameObject.transform.position.y;
        }
    }
    public void AddBuff(EBuffType type, float duration)
    {
        UnitLogic owner = UnitLogic.From(UnitGameObject);
        if (owner == null || duration <= 0f)
        {
            return;
        }

        foreach (Buff existing in Buffs)
        {
            if (existing.BuffType == type)
            {
                existing.BuffLeftTime = Mathf.Max(existing.BuffLeftTime, duration);
                return;
            }
        }

        var buff = new Buff(type, duration);
        Buffs.Add(buff);
        List<GameObject> prefabs = owner.GetLunaAssetBundle().BuffIcons;
        if ((int)type < prefabs.Count && prefabs[(int)type] != null)
        {
            BuffIconData data = BuffIconData.Create(owner.ID, type, owner.Data.RoundID);
            mIcons[type] = LunaSpawn.Show<BuffIconLogic>(prefabs[(int)type], data);
        }
        OnEventBuffIcons?.Invoke();
    }
    public void Tick(float elapsed)
    {
        for (int i = Buffs.Count - 1; i >= 0; i--)
        {
            Buffs[i].BuffLeftTime -= elapsed;
            if (Buffs[i].BuffLeftTime > 0f)
            {
                continue;
            }

            int id;
            if (mIcons.TryGetValue(Buffs[i].BuffType, out id))
            {
                LunaSpawn.Cancel(id);
                mIcons.Remove(Buffs[i].BuffType);
            }
            Buffs.RemoveAt(i);
            OnEventBuffIcons?.Invoke();
        }
    }
    public IEnumerator UpdateBuffs()
    {
        while (true)
        {
            Tick(Time.deltaTime);
            yield return null;
        }
    }
    public void BuffIconOff()
    {
        foreach (int id in mIcons.Values)
        {
            LunaSpawn.Cancel(id);
        }

        mIcons.Clear();
        Buffs.Clear();
    }
}
