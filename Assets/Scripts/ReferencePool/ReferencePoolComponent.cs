//------------------------------------------------------------
// Game Framework (YamYamCoding Edition)
// Copyright © 2025 얌얌코딩
// Contains MIT-licensed code. See LICENSE.md.
// Homepage: https://www.yamyamcoding.com/
// Feedback: mailto:eazuooz@gmail.com
//------------------------------------------------------------


using GameFramework;
using UnityEngine;

namespace UnityGameFramework.Runtime
{
    [DisallowMultipleComponent]
    [AddComponentMenu("Game Framework/ReferencePool")]
    public sealed class ReferencePoolComponent : GameFrameworkComponent
    {
        [SerializeField]
        private EReferenceStrictCheckType mEnableStrictCheck = EReferenceStrictCheckType.AlwaysEnable;

        public bool IsStrictCheckEnabled
        {
            get
            {
                return ReferencePool.IsStrictCheckEnabled;
            }
            set
            {
                ReferencePool.IsStrictCheckEnabled = value;
                if (value)
                {
                    Log.Info("Strict checking is enabled for the Reference Pool. It will drastically affect the performance.");
                }
            }
        }

        protected override void Awake()
        {
            base.Awake();
        }

        private void Start()
        {
            switch (mEnableStrictCheck)
            {
                case EReferenceStrictCheckType.AlwaysEnable:
                    IsStrictCheckEnabled = true;
                    break;

                case EReferenceStrictCheckType.OnlyEnableWhenDevelopment:
                    IsStrictCheckEnabled = Debug.isDebugBuild;
                    break;

                case EReferenceStrictCheckType.OnlyEnableInEditor:
                    IsStrictCheckEnabled = Application.isEditor;
                    break;

                default:
                    IsStrictCheckEnabled = false;
                    break;
            }
        }
    }
}
