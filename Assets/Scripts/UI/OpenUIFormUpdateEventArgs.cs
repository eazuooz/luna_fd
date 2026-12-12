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
    public sealed class OpenUIFormUpdateEventArgs : GameEventArgs
    {
        public static readonly int EVENT_ID = typeof(OpenUIFormUpdateEventArgs).GetHashCode();

        public OpenUIFormUpdateEventArgs()
        {
            SerialID = 0;
            UIFormAssetName = null;
            UIGroupName = null;
            ShouldPauseCoveredUIForm = false;
            Progress = 0f;
            UserData = null;
        }

        public override int ID
        {
            get
            {
                return EVENT_ID;
            }
        }

        public int SerialID
        {
            get;
            private set;
        }

        public string UIFormAssetName
        {
            get;
            private set;
        }

        public string UIGroupName
        {
            get;
            private set;
        }

        public bool ShouldPauseCoveredUIForm
        {
            get;
            private set;
        }

        public float Progress
        {
            get;
            private set;
        }

        public object UserData
        {
            get;
            private set;
        }

        public static OpenUIFormUpdateEventArgs Create(GameFramework.UI.OpenUIFormUpdateEventArgs e)
        {
            OpenUIFormUpdateEventArgs openUIFormUpdateEventArgs = ReferencePool.Acquire<OpenUIFormUpdateEventArgs>();
            openUIFormUpdateEventArgs.SerialID = e.SerialID;
            openUIFormUpdateEventArgs.UIFormAssetName = e.UIFormAssetName;
            openUIFormUpdateEventArgs.UIGroupName = e.UIGroupName;
            openUIFormUpdateEventArgs.ShouldPauseCoveredUIForm = e.ShouldPauseCoveredUIForm;
            openUIFormUpdateEventArgs.Progress = e.Progress;
            openUIFormUpdateEventArgs.UserData = e.UserData;
            return openUIFormUpdateEventArgs;
        }

        public override void Clear()
        {
            SerialID = 0;
            UIFormAssetName = null;
            UIGroupName = null;
            ShouldPauseCoveredUIForm = false;
            Progress = 0f;
            UserData = null;
        }
    }
}
