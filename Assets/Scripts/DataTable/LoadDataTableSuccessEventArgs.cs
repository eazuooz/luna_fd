//------------------------------------------------------------
// Game Framework (YamYamCoding Edition)
// Copyright © 2025 얌얌코딩
// Contains MIT-licensed code. See LICENSE.md.
// Homepage: https://www.yamyamcoding.com/
// Feedback: mailto:eazuooz@gmail.com
//------------------------------------------------------------


using GameFramework;
using GameFramework.Event;

namespace UnityGameFramework.Runtime
{
    public sealed class LoadDataTableSuccessEventArgs : GameEventArgs
    {
        public static readonly int EVENT_ID = typeof(LoadDataTableSuccessEventArgs).GetHashCode();

        public LoadDataTableSuccessEventArgs()
        {
            DataTableAssetName = null;
            Duration = 0f;
            UserData = null;
        }

        public override int ID
        {
            get
            {
                return EVENT_ID;
            }
        }

        public string DataTableAssetName
        {
            get;
            private set;
        }

        public float Duration
        {
            get;
            private set;
        }

        public object UserData
        {
            get;
            private set;
        }

        public static LoadDataTableSuccessEventArgs Create(ReadDataSuccessEventArgs e)
        {
            LoadDataTableSuccessEventArgs loadDataTableSuccessEventArgs = ReferencePool.Acquire<LoadDataTableSuccessEventArgs>();
            loadDataTableSuccessEventArgs.DataTableAssetName = e.DataAssetName;
            loadDataTableSuccessEventArgs.Duration = e.Duration;
            loadDataTableSuccessEventArgs.UserData = e.UserData;
            return loadDataTableSuccessEventArgs;
        }

        public override void Clear()
        {
            DataTableAssetName = null;
            Duration = 0f;
            UserData = null;
        }
    }
}
