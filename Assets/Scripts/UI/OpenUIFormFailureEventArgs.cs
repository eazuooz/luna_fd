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
    public sealed class OpenUIFormFailureEventArgs : GameEventArgs
    {
        public static readonly int EVENT_ID = typeof(OpenUIFormFailureEventArgs).GetHashCode();

        public OpenUIFormFailureEventArgs()
        {
            SerialID = 0;
            UIFormAssetName = null;
            UIGroupName = null;
            ShouldPauseCoveredUIForm = false;
            ErrorMessage = null;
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

        public string ErrorMessage
        {
            get;
            private set;
        }

        public object UserData
        {
            get;
            private set;
        }

        public static OpenUIFormFailureEventArgs Create(GameFramework.UI.OpenUIFormFailureEventArgs e)
        {
            OpenUIFormFailureEventArgs openUIFormFailureEventArgs = ReferencePool.Acquire<OpenUIFormFailureEventArgs>();
            openUIFormFailureEventArgs.SerialID = e.SerialID;
            openUIFormFailureEventArgs.UIFormAssetName = e.UIFormAssetName;
            openUIFormFailureEventArgs.UIGroupName = e.UIGroupName;
            openUIFormFailureEventArgs.ShouldPauseCoveredUIForm = e.ShouldPauseCoveredUIForm;
            openUIFormFailureEventArgs.ErrorMessage = e.ErrorMessage;
            openUIFormFailureEventArgs.UserData = e.UserData;
            return openUIFormFailureEventArgs;
        }

        public override void Clear()
        {
            SerialID = 0;
            UIFormAssetName = null;
            UIGroupName = null;
            ShouldPauseCoveredUIForm = false;
            ErrorMessage = null;
            UserData = null;
        }
    }
}
