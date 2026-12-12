using System.Collections.Generic;
using UnityEngine;

namespace Luna.Gameplay
{
    public enum ETurretKind
    {
        None, Arrow, Fire, Ice
    }

    public sealed class TowerData : UnitData
    {
        public ETurretKind Turret;
        public GameObject TurretProjectile;
        public AudioClip TurretSound;
        public float TurretRange;
        public float TurretDamage;
        public float TurretInterval;
        public float TurretStun;

        public new static TowerData CreateFrom(UnitView view, Vector3 position)
        {
            TowerData data = LunaEntityData.Create<TowerData>();
            FillFrom(data, view, position);
            var available = new List<ETurretKind>();
            if (view.GetPrefabOrNull("TurretArrow") != null)
            {
                available.Add(ETurretKind.Arrow);
            }

            if (view.GetPrefabOrNull("TurretFire") != null)
            {
                available.Add(ETurretKind.Fire);
            }

            if (view.GetPrefabOrNull("TurretIce") != null)
            {
                available.Add(ETurretKind.Ice);
            }

            if (available.Count == 0)
            {
                return data;
            }

            data.Turret = available[Random.Range(0, available.Count)];
            string key = data.Turret.ToString();
            data.TurretProjectile = view.GetPrefabOrNull("Turret" + key);
            data.TurretSound = view.GetSoundOrNull(key + "Sound");
            data.TurretRange = view.GetFloat(key + "Distance", data.Turret == ETurretKind.Arrow ? 6f : 7f);
            data.TurretDamage = view.GetFloat(key + "Power", data.Turret == ETurretKind.Arrow ? 100f : 300f);
            data.TurretInterval = Mathf.Max(0.05f, view.GetFloat(key + "Term", data.Turret == ETurretKind.Arrow ? 1.5f : data.Turret == ETurretKind.Fire ? 2.5f : 3.5f));
            data.TurretStun = data.Turret == ETurretKind.Ice ? 2f : 0f;
            return data;
        }

        public override void Clear()
        {
            base.Clear();
            Turret = ETurretKind.None;
            TurretProjectile = null;
            TurretSound = null;
            TurretRange = TurretDamage = TurretInterval = TurretStun = 0f;
        }
    }
}
