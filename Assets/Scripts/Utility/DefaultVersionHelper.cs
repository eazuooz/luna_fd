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
    public class DefaultVersionHelper : Version.IVersionHelper
    {
        public string GameVersion
        {
            get
            {
                return Application.version;
            }
        }

        public int InternalGameVersion
        {
            get
            {
                return 0;
            }
        }
    }
}
