//------------------------------------------------------------
// Game Framework (YamYamCoding Edition)
// Copyright © 2025 얌얌코딩
// Contains MIT-licensed code. See LICENSE.md.
// Homepage: https://www.yamyamcoding.com/
// Feedback: mailto:eazuooz@gmail.com
//------------------------------------------------------------


namespace UnityGameFramework.Runtime
{
    public enum EDebuggerActiveWindowType : byte
    {
        AlwaysOpen = 0,

        OnlyOpenWhenDevelopment,

        OnlyOpenInEditor,

        AlwaysClose,
    }
}
