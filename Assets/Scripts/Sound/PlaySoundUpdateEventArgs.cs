//------------------------------------------------------------
// Game Framework (YamYamCoding Edition)
// Copyright © 2025 얌얌코딩
// Contains MIT-licensed code. See LICENSE.md.
// Homepage: https://www.yamyamcoding.com/
// Feedback: mailto:eazuooz@gmail.com
//------------------------------------------------------------


using GameFramework;
using GameFramework.Event;
using GameFramework.Sound;

namespace UnityGameFramework.Runtime
{
    public sealed class PlaySoundUpdateEventArgs : GameEventArgs
    {
        public static readonly int EVENT_ID = typeof(PlaySoundUpdateEventArgs).GetHashCode();

        public PlaySoundUpdateEventArgs()
        {
            SerialID = 0;
            SoundAssetName = null;
            SoundGroupName = null;
            PlaySoundParams = null;
            Progress = 0f;
            BindingEntity = null;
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

        public string SoundAssetName
        {
            get;
            private set;
        }

        public string SoundGroupName
        {
            get;
            private set;
        }

        public PlaySoundParams PlaySoundParams
        {
            get;
            private set;
        }

        public float Progress
        {
            get;
            private set;
        }

        public Entity BindingEntity
        {
            get;
            private set;
        }

        public object UserData
        {
            get;
            private set;
        }

        public static PlaySoundUpdateEventArgs Create(GameFramework.Sound.PlaySoundUpdateEventArgs e)
        {
            PlaySoundInfo playSoundInfo = (PlaySoundInfo)e.UserData;
            PlaySoundUpdateEventArgs playSoundUpdateEventArgs = ReferencePool.Acquire<PlaySoundUpdateEventArgs>();
            playSoundUpdateEventArgs.SerialID = e.SerialID;
            playSoundUpdateEventArgs.SoundAssetName = e.SoundAssetName;
            playSoundUpdateEventArgs.SoundGroupName = e.SoundGroupName;
            playSoundUpdateEventArgs.PlaySoundParams = e.PlaySoundParams;
            playSoundUpdateEventArgs.Progress = e.Progress;
            playSoundUpdateEventArgs.BindingEntity = playSoundInfo.BindingEntity;
            playSoundUpdateEventArgs.UserData = playSoundInfo.UserData;
            return playSoundUpdateEventArgs;
        }

        public override void Clear()
        {
            SerialID = 0;
            SoundAssetName = null;
            SoundGroupName = null;
            PlaySoundParams = null;
            Progress = 0f;
            BindingEntity = null;
            UserData = null;
        }
    }
}
