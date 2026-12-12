using System;
using UnityEngine;

namespace Luna.Gameplay
{
    /// <summary>Authored asset bindings. No runtime stats, AI, skill execution or update loop lives here.</summary>
    public sealed class UnitView : MonoBehaviour
    {
        public ObjectData Definition;
        public ObjectData Data => LunaRuntimeData.ResolveObjectData(Definition);
        public GameObject Projectile;
        public GameObject AttackEffectPrefab;
        public AudioClip AttackSoundClip;
        public int AttackSoundType = -1;
        public string ParameterKey;
        public SPrefabBinding[] Prefabs = Array.Empty<SPrefabBinding>();
        public SSoundBinding[] Sounds = Array.Empty<SSoundBinding>();
        public SNumberBinding[] Numbers = Array.Empty<SNumberBinding>();
        public STextBinding[] Texts = Array.Empty<STextBinding>();
        public GameObject GetPrefabOrNull(string key)
        {
            foreach (SPrefabBinding entry in Prefabs)
            {
                if (entry.Name == key)
                {
                    return entry.Value;
                }
            }

            return null;
        }
        public AudioClip GetSoundOrNull(string key)
        {
            foreach (SSoundBinding entry in Sounds)
            {
                if (entry.Name == key)
                {
                    return entry.Value;
                }
            }

            return null;
        }
        public float GetFloat(string key, float fallback = 0f)
        {
            foreach (SNumberBinding entry in Numbers)
            {
                if (entry.Name == key)
                {
                    return entry.Value;
                }
            }

            return LunaEntityParameters.Get(ParameterKey, key, fallback);
        }
        public bool GetBool(string key, bool bFallback = false) => GetFloat(key, bFallback ? 1f : 0f) != 0f;
        public string GetText(string key, string fallback = "")
        {
            foreach (STextBinding entry in Texts)
            {
                if (entry.Name == key)
                {
                    return entry.Value;
                }
            }

            return fallback;
        }
    }
    [Serializable]
    public struct SPrefabBinding
    {
        public string Name; public GameObject Value;
    }
    [Serializable]
    public struct SSoundBinding
    {
        public string Name; public AudioClip Value;
    }
    [Serializable]
    public struct SNumberBinding
    {
        public string Name; public float Value;
    }
    [Serializable]
    public struct STextBinding
    {
        public string Name; public string Value;
    }
}
