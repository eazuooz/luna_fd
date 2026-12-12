//------------------------------------------------------------
// Game Framework (YamYamCoding Edition)
// Copyright © 2025 얌얌코딩
// Contains MIT-licensed code. See LICENSE.md.
// Homepage: https://www.yamyamcoding.com/
// Feedback: mailto:eazuooz@gmail.com
//------------------------------------------------------------


using System;
using UnityEngine;

namespace UnityGameFramework.Runtime
{
    public sealed partial class SoundComponent : GameFrameworkComponent
    {
        [Serializable]
        private sealed class SoundGroup
        {
            [SerializeField]
            private string mName = null;

            [UnityEngine.Serialization.FormerlySerializedAs("mAvoidBeingReplacedBySamePriority")]
            [SerializeField]
            private bool mbAvoidBeingReplacedBySamePriority = false;

            [UnityEngine.Serialization.FormerlySerializedAs("mMute")]
            [SerializeField]
            private bool mbMute = false;

            [SerializeField, Range(0f, 1f)]
            private float mVolume = 1f;

            [SerializeField]
            private int mAgentHelperCount = 1;

            public string Name
            {
                get
                {
                    return mName;
                }
            }

            public bool ShouldAvoidBeingReplacedBySamePriority
            {
                get
                {
                    return mbAvoidBeingReplacedBySamePriority;
                }
            }

            public bool IsMuted
            {
                get
                {
                    return mbMute;
                }
            }

            public float Volume
            {
                get
                {
                    return mVolume;
                }
            }

            public int AgentHelperCount
            {
                get
                {
                    return mAgentHelperCount;
                }
            }
        }
    }
}
