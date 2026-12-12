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
    public sealed class UIIntKey : MonoBehaviour
    {
        [SerializeField]
        private int mKey = 0;

        public int Key
        {
            get
            {
                return mKey;
            }
            set
            {
                mKey = value;
            }
        }
    }
}
