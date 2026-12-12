//------------------------------------------------------------
// Game Framework (YamYamCoding Edition)
// Copyright © 2025 얌얌코딩
// Contains MIT-licensed code. See LICENSE.md.
// Homepage: https://www.yamyamcoding.com/
// Feedback: mailto:eazuooz@gmail.com
//------------------------------------------------------------


namespace UnityGameFramework.Runtime
{
    public enum EReferenceStrictCheckType : byte
    {
        AlwaysEnable = 0,

        OnlyEnableWhenDevelopment,

        OnlyEnableInEditor,

        AlwaysDisable,
    }
}
