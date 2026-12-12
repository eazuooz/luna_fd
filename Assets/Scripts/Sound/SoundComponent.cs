//------------------------------------------------------------
// Game Framework (YamYamCoding Edition)
// Copyright © 2025 얌얌코딩
// Contains MIT-licensed code. See LICENSE.md.
// Homepage: https://www.yamyamcoding.com/
// Feedback: mailto:eazuooz@gmail.com
//------------------------------------------------------------


using GameFramework;
using GameFramework.Resource;
#if UNITY_5_3
using GameFramework.Scene;
#endif
using GameFramework.Sound;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.SceneManagement;

namespace UnityGameFramework.Runtime
{
    [DisallowMultipleComponent]
    [AddComponentMenu("Game Framework/Sound")]
    public sealed partial class SoundComponent : GameFrameworkComponent
    {
        private const int DEFAULT_PRIORITY = 0;

        private ISoundManager mSoundManager = null;
        private EventComponent mEventComponent = null;
        private AudioListener mAudioListener = null;

        [UnityEngine.Serialization.FormerlySerializedAs("mEnablePlaySoundUpdateEvent")]
        [SerializeField]
        private bool mbEnablePlaySoundUpdateEvent = false;

        [UnityEngine.Serialization.FormerlySerializedAs("mEnablePlaySoundDependencyAssetEvent")]
        [SerializeField]
        private bool mbEnablePlaySoundDependencyAssetEvent = false;

        [SerializeField]
        private Transform mInstanceRoot = null;

        [SerializeField]
        private AudioMixer mAudioMixer = null;

        [SerializeField]
        private string mSoundHelperTypeName = "UnityGameFramework.Runtime.DefaultSoundHelper";

        [SerializeField]
        private SoundHelperBase mCustomSoundHelper = null;

        [SerializeField]
        private string mSoundGroupHelperTypeName = "UnityGameFramework.Runtime.DefaultSoundGroupHelper";

        [SerializeField]
        private SoundGroupHelperBase mCustomSoundGroupHelper = null;

        [SerializeField]
        private string mSoundAgentHelperTypeName = "UnityGameFramework.Runtime.DefaultSoundAgentHelper";

        [SerializeField]
        private SoundAgentHelperBase mCustomSoundAgentHelper = null;

        [SerializeField]
        private SoundGroup[] mSoundGroups = null;

        public int SoundGroupCount
        {
            get
            {
                return mSoundManager.SoundGroupCount;
            }
        }

        public AudioMixer AudioMixer
        {
            get
            {
                return mAudioMixer;
            }
        }

        protected override void Awake()
        {
            base.Awake();

            mSoundManager = GameFrameworkEntry.GetModule<ISoundManager>();
            if (mSoundManager == null)
            {
                Log.Fatal("Sound manager is invalid.");
                return;
            }

            mSoundManager.PlaySoundSuccess += onPlaySoundSuccess;
            mSoundManager.PlaySoundFailure += onPlaySoundFailure;

            if (mbEnablePlaySoundUpdateEvent)
            {
                mSoundManager.PlaySoundUpdate += onPlaySoundUpdate;
            }

            if (mbEnablePlaySoundDependencyAssetEvent)
            {
                mSoundManager.PlaySoundDependencyAsset += onPlaySoundDependencyAsset;
            }

            mAudioListener = gameObject.GetOrAddComponent<AudioListener>();

#if UNITY_5_4_OR_NEWER
            SceneManager.sceneLoaded += onSceneLoaded;
            SceneManager.sceneUnloaded += onSceneUnloaded;
#else
            ISceneManager sceneManager = GameFrameworkEntry.GetModule<ISceneManager>();
            if (sceneManager == null)
            {
                Log.Fatal("Scene manager is invalid.");
                return;
            }

            sceneManager.LoadSceneSuccess += onLoadSceneSuccess;
            sceneManager.LoadSceneFailure += onLoadSceneFailure;
            sceneManager.UnloadSceneSuccess += onUnloadSceneSuccess;
            sceneManager.UnloadSceneFailure += onUnloadSceneFailure;
#endif
        }

        private void Start()
        {
            BaseComponent baseComponent = GameEntry.GetComponentOrNull<BaseComponent>();
            if (baseComponent == null)
            {
                Log.Fatal("Base component is invalid.");
                return;
            }

            mEventComponent = GameEntry.GetComponentOrNull<EventComponent>();
            if (mEventComponent == null)
            {
                Log.Fatal("Event component is invalid.");
                return;
            }

            mSoundManager.SetResourceManager(GameEntry.GetComponentOrNull<ResourceComponent>().ResourceManager);

            SoundHelperBase soundHelper = Helper.CreateHelperOrNull(mSoundHelperTypeName, mCustomSoundHelper);
            if (soundHelper == null)
            {
                Log.Error("Can not create sound helper.");
                return;
            }

            soundHelper.name = "Sound Helper";
            Transform transform = soundHelper.transform;
            transform.SetParent(this.transform);
            transform.localScale = Vector3.one;

            mSoundManager.SetSoundHelper(soundHelper);

            if (mInstanceRoot == null)
            {
                mInstanceRoot = new GameObject("Sound Instances").transform;
                mInstanceRoot.SetParent(gameObject.transform);
                mInstanceRoot.localScale = Vector3.one;
            }

            for (int i = 0; i < mSoundGroups.Length; i++)
            {
                if (!AddSoundGroup(mSoundGroups[i].Name, mSoundGroups[i].ShouldAvoidBeingReplacedBySamePriority, mSoundGroups[i].IsMuted, mSoundGroups[i].Volume, mSoundGroups[i].AgentHelperCount))
                {
                    Log.Warning("Add sound group '{0}' failure.", mSoundGroups[i].Name);
                    continue;
                }
            }
        }

        private void OnDestroy()
        {
#if UNITY_5_4_OR_NEWER
            SceneManager.sceneLoaded -= onSceneLoaded;
            SceneManager.sceneUnloaded -= onSceneUnloaded;
#endif
        }

        public bool HasSoundGroup(string soundGroupName)
        {
            return mSoundManager.HasSoundGroup(soundGroupName);
        }

        public ISoundGroup GetSoundGroupOrNull(string soundGroupName)
        {
            return mSoundManager.GetSoundGroupOrNull(soundGroupName);
        }

        public ISoundGroup[] GetAllSoundGroups()
        {
            return mSoundManager.GetAllSoundGroups();
        }

        public void GetAllSoundGroups(List<ISoundGroup> results)
        {
            mSoundManager.GetAllSoundGroups(results);
        }

        public bool AddSoundGroup(string soundGroupName, int soundAgentHelperCount)
        {
            return AddSoundGroup(soundGroupName, false, false, 1f, soundAgentHelperCount);
        }

        public bool AddSoundGroup(string soundGroupName, bool bSoundGroupAvoidBeingReplacedBySamePriority, bool bSoundGroupMute, float soundGroupVolume, int soundAgentHelperCount)
        {
            if (mSoundManager.HasSoundGroup(soundGroupName))
            {
                return false;
            }

            SoundGroupHelperBase soundGroupHelper = Helper.CreateHelperOrNull(mSoundGroupHelperTypeName, mCustomSoundGroupHelper, SoundGroupCount);
            if (soundGroupHelper == null)
            {
                Log.Error("Can not create sound group helper.");
                return false;
            }

            soundGroupHelper.name = Utility.Text.Format("Sound Group - {0}", soundGroupName);
            Transform transform = soundGroupHelper.transform;
            transform.SetParent(mInstanceRoot);
            transform.localScale = Vector3.one;

            if (mAudioMixer != null)
            {
                AudioMixerGroup[] audioMixerGroups = mAudioMixer.FindMatchingGroups(Utility.Text.Format("Master/{0}", soundGroupName));
                if (audioMixerGroups.Length > 0)
                {
                    soundGroupHelper.AudioMixerGroup = audioMixerGroups[0];
                }
                else
                {
                    soundGroupHelper.AudioMixerGroup = mAudioMixer.FindMatchingGroups("Master")[0];
                }
            }

            if (!mSoundManager.AddSoundGroup(soundGroupName, bSoundGroupAvoidBeingReplacedBySamePriority, bSoundGroupMute, soundGroupVolume, soundGroupHelper))
            {
                return false;
            }

            for (int i = 0; i < soundAgentHelperCount; i++)
            {
                if (!addSoundAgentHelper(soundGroupName, soundGroupHelper, i))
                {
                    return false;
                }
            }

            return true;
        }

        public int[] GetAllLoadingSoundSerialIds()
        {
            return mSoundManager.GetAllLoadingSoundSerialIds();
        }

        public void GetAllLoadingSoundSerialIds(List<int> results)
        {
            mSoundManager.GetAllLoadingSoundSerialIds(results);
        }

        public bool IsLoadingSound(int serialID)
        {
            return mSoundManager.IsLoadingSound(serialID);
        }

        public int PlaySound(string soundAssetName, string soundGroupName)
        {
            return PlaySound(soundAssetName, soundGroupName, DEFAULT_PRIORITY, null, null, null);
        }

        public int PlaySound(string soundAssetName, string soundGroupName, int priority)
        {
            return PlaySound(soundAssetName, soundGroupName, priority, null, null, null);
        }

        public int PlaySound(string soundAssetName, string soundGroupName, PlaySoundParams playSoundParams)
        {
            return PlaySound(soundAssetName, soundGroupName, DEFAULT_PRIORITY, playSoundParams, null, null);
        }

        public int PlaySound(string soundAssetName, string soundGroupName, Entity bindingEntity)
        {
            return PlaySound(soundAssetName, soundGroupName, DEFAULT_PRIORITY, null, bindingEntity, null);
        }

        public int PlaySound(string soundAssetName, string soundGroupName, Vector3 worldPosition)
        {
            return PlaySound(soundAssetName, soundGroupName, DEFAULT_PRIORITY, null, worldPosition, null);
        }

        public int PlaySound(string soundAssetName, string soundGroupName, object userData)
        {
            return PlaySound(soundAssetName, soundGroupName, DEFAULT_PRIORITY, null, null, userData);
        }

        public int PlaySound(string soundAssetName, string soundGroupName, int priority, PlaySoundParams playSoundParams)
        {
            return PlaySound(soundAssetName, soundGroupName, priority, playSoundParams, null, null);
        }

        public int PlaySound(string soundAssetName, string soundGroupName, int priority, PlaySoundParams playSoundParams, object userData)
        {
            return PlaySound(soundAssetName, soundGroupName, priority, playSoundParams, null, userData);
        }

        public int PlaySound(string soundAssetName, string soundGroupName, int priority, PlaySoundParams playSoundParams, Entity bindingEntity)
        {
            return PlaySound(soundAssetName, soundGroupName, priority, playSoundParams, bindingEntity, null);
        }

        public int PlaySound(string soundAssetName, string soundGroupName, int priority, PlaySoundParams playSoundParams, Entity bindingEntity, object userData)
        {
            return mSoundManager.PlaySound(soundAssetName, soundGroupName, priority, playSoundParams, PlaySoundInfo.Create(bindingEntity, Vector3.zero, userData));
        }

        public int PlaySound(string soundAssetName, string soundGroupName, int priority, PlaySoundParams playSoundParams, Vector3 worldPosition)
        {
            return PlaySound(soundAssetName, soundGroupName, priority, playSoundParams, worldPosition, null);
        }

        public int PlaySound(string soundAssetName, string soundGroupName, int priority, PlaySoundParams playSoundParams, Vector3 worldPosition, object userData)
        {
            return mSoundManager.PlaySound(soundAssetName, soundGroupName, priority, playSoundParams, PlaySoundInfo.Create(null, worldPosition, userData));
        }

        public bool StopSound(int serialID)
        {
            return mSoundManager.StopSound(serialID);
        }

        public bool StopSound(int serialID, float fadeOutSeconds)
        {
            return mSoundManager.StopSound(serialID, fadeOutSeconds);
        }

        public void StopAllLoadedSounds()
        {
            mSoundManager.StopAllLoadedSounds();
        }

        public void StopAllLoadedSounds(float fadeOutSeconds)
        {
            mSoundManager.StopAllLoadedSounds(fadeOutSeconds);
        }

        public void StopAllLoadingSounds()
        {
            mSoundManager.StopAllLoadingSounds();
        }

        public void PauseSound(int serialID)
        {
            mSoundManager.PauseSound(serialID);
        }

        public void PauseSound(int serialID, float fadeOutSeconds)
        {
            mSoundManager.PauseSound(serialID, fadeOutSeconds);
        }

        public void ResumeSound(int serialID)
        {
            mSoundManager.ResumeSound(serialID);
        }

        public void ResumeSound(int serialID, float fadeInSeconds)
        {
            mSoundManager.ResumeSound(serialID, fadeInSeconds);
        }

        private bool addSoundAgentHelper(string soundGroupName, SoundGroupHelperBase soundGroupHelper, int index)
        {
            SoundAgentHelperBase soundAgentHelper = Helper.CreateHelperOrNull(mSoundAgentHelperTypeName, mCustomSoundAgentHelper, index);
            if (soundAgentHelper == null)
            {
                Log.Error("Can not create sound agent helper.");
                return false;
            }

            soundAgentHelper.name = Utility.Text.Format("Sound Agent Helper - {0} - {1}", soundGroupName, index);
            Transform transform = soundAgentHelper.transform;
            transform.SetParent(soundGroupHelper.transform);
            transform.localScale = Vector3.one;

            if (mAudioMixer != null)
            {
                AudioMixerGroup[] audioMixerGroups = mAudioMixer.FindMatchingGroups(Utility.Text.Format("Master/{0}/{1}", soundGroupName, index));
                if (audioMixerGroups.Length > 0)
                {
                    soundAgentHelper.AudioMixerGroup = audioMixerGroups[0];
                }
                else
                {
                    soundAgentHelper.AudioMixerGroup = soundGroupHelper.AudioMixerGroup;
                }
            }

            mSoundManager.AddSoundAgentHelper(soundGroupName, soundAgentHelper);

            return true;
        }

        private void onPlaySoundSuccess(object sender, GameFramework.Sound.PlaySoundSuccessEventArgs e)
        {
            PlaySoundInfo playSoundInfo = (PlaySoundInfo)e.UserData;
            if (playSoundInfo != null)
            {
                SoundAgentHelperBase soundAgentHelper = (SoundAgentHelperBase)e.SoundAgent.Helper;
                if (playSoundInfo.BindingEntity != null)
                {
                    soundAgentHelper.SetBindingEntity(playSoundInfo.BindingEntity);
                }
                else
                {
                    soundAgentHelper.SetWorldPosition(playSoundInfo.WorldPosition);
                }
            }

            mEventComponent.Fire(this, PlaySoundSuccessEventArgs.Create(e));
        }

        private void onPlaySoundFailure(object sender, GameFramework.Sound.PlaySoundFailureEventArgs e)
        {
            string logMessage = Utility.Text.Format("Play sound failure, asset name '{0}', sound group name '{1}', error code '{2}', error message '{3}'.", e.SoundAssetName, e.SoundGroupName, e.ErrorCode, e.ErrorMessage);
            if (e.ErrorCode == EPlaySoundErrorCode.IgnoredDueToLowPriority)
            {
                Log.Info(logMessage);
            }
            else
            {
                Log.Warning(logMessage);
            }

            mEventComponent.Fire(this, PlaySoundFailureEventArgs.Create(e));
        }

        private void onPlaySoundUpdate(object sender, GameFramework.Sound.PlaySoundUpdateEventArgs e)
        {
            mEventComponent.Fire(this, PlaySoundUpdateEventArgs.Create(e));
        }

        private void onPlaySoundDependencyAsset(object sender, GameFramework.Sound.PlaySoundDependencyAssetEventArgs e)
        {
            mEventComponent.Fire(this, PlaySoundDependencyAssetEventArgs.Create(e));
        }

        private void onLoadSceneSuccess(object sender, GameFramework.Scene.LoadSceneSuccessEventArgs e)
        {
            refreshAudioListener();
        }

        private void onLoadSceneFailure(object sender, GameFramework.Scene.LoadSceneFailureEventArgs e)
        {
            refreshAudioListener();
        }

        private void onUnloadSceneSuccess(object sender, GameFramework.Scene.UnloadSceneSuccessEventArgs e)
        {
            refreshAudioListener();
        }

        private void onUnloadSceneFailure(object sender, GameFramework.Scene.UnloadSceneFailureEventArgs e)
        {
            refreshAudioListener();
        }

        private void onSceneLoaded(Scene scene, LoadSceneMode loadSceneMode)
        {
            refreshAudioListener();
        }

        private void onSceneUnloaded(Scene scene)
        {
            refreshAudioListener();
        }

        private void refreshAudioListener()
        {
            mAudioListener.enabled = FindObjectsByType<AudioListener>().Length <= 1;
        }
    }
}
