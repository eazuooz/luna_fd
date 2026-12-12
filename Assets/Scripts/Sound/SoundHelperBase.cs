//------------------------------------------------------------
// Game Framework (YamYamCoding Edition)
// Copyright © 2025 얌얌코딩
// Contains MIT-licensed code. See LICENSE.md.
// Homepage: https://www.yamyamcoding.com/
// Feedback: mailto:eazuooz@gmail.com
//------------------------------------------------------------


using GameFramework.Sound;
using UnityEngine;

namespace UnityGameFramework.Runtime
{
    public abstract class SoundHelperBase : MonoBehaviour, ISoundHelper
    {
        public abstract void ReleaseSoundAsset(object soundAsset);
    }
}
