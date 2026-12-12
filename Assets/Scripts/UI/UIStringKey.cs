//------------------------------------------------------------
// Game Framework (YamYamCoding Edition)
// Copyright © 2025 얌얌코딩
// Contains MIT-licensed code. See LICENSE.md.
// Homepage: https://www.yamyamcoding.com/
// Feedback: mailto:eazuooz@gmail.com
//------------------------------------------------------------


using UnityEngine;

namespace UnityGameFramework.Runtime
{
    public sealed class UIStringKey : MonoBehaviour
    {
        [SerializeField]
        private string mKey = null;

        public string Key
        {
            get
            {
                return (mKey != null ? mKey : string.Empty);
            }
            set
            {
                mKey = value;
            }
        }
    }
}
