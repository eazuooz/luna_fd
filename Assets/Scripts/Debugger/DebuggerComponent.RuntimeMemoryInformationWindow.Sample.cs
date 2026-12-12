//------------------------------------------------------------
// Game Framework (YamYamCoding Edition)
// Copyright © 2025 얌얌코딩
// Contains MIT-licensed code. See LICENSE.md.
// Homepage: https://www.yamyamcoding.com/
// Feedback: mailto:eazuooz@gmail.com
//------------------------------------------------------------


namespace UnityGameFramework.Runtime
{
    public sealed partial class DebuggerComponent : GameFrameworkComponent
    {
        private sealed partial class RuntimeMemoryInformationWindow<T> : ScrollableDebuggerWindowBase where T : UnityEngine.Object
        {
            private sealed class Sample
            {
                private readonly string mName;
                private readonly string mType;
                private readonly long mSize;
                private bool mbHighlight;

                public Sample(string name, string type, long size)
                {
                    mName = name;
                    mType = type;
                    mSize = size;
                    mbHighlight = false;
                }

                public string Name
                {
                    get
                    {
                        return mName;
                    }
                }

                public string Type
                {
                    get
                    {
                        return mType;
                    }
                }

                public long Size
                {
                    get
                    {
                        return mSize;
                    }
                }

                public bool IsHighlighted
                {
                    get
                    {
                        return mbHighlight;
                    }
                    set
                    {
                        mbHighlight = value;
                    }
                }
            }
        }
    }
}
