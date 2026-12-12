//------------------------------------------------------------
// Game Framework (YamYamCoding Edition)
// Copyright © 2025 얌얌코딩
// Contains MIT-licensed code. See LICENSE.md.
// Homepage: https://www.yamyamcoding.com/
// Feedback: mailto:eazuooz@gmail.com
//------------------------------------------------------------

using UnityEditor;
using UnityGameFramework.Runtime;

namespace UnityGameFramework.Editor
{
    [CustomEditor(typeof(SoundComponent))]
    internal sealed class SoundComponentInspector : GameFrameworkInspector
    {
        private SerializedProperty mEnablePlaySoundUpdateEvent = null;
        private SerializedProperty mEnablePlaySoundDependencyAssetEvent = null;
        private SerializedProperty mInstanceRoot = null;
        private SerializedProperty mAudioMixer = null;
        private SerializedProperty mSoundGroups = null;

        private readonly HelperInfo<SoundHelperBase> mSoundHelperInfo = new HelperInfo<SoundHelperBase>("Sound");
        private readonly HelperInfo<SoundGroupHelperBase> mSoundGroupHelperInfo = new HelperInfo<SoundGroupHelperBase>("SoundGroup");
        private readonly HelperInfo<SoundAgentHelperBase> mSoundAgentHelperInfo = new HelperInfo<SoundAgentHelperBase>("SoundAgent");

        public override void OnInspectorGUI()
        {
            base.OnInspectorGUI();

            serializedObject.Update();

            SoundComponent t = (SoundComponent)target;

            EditorGUI.BeginDisabledGroup(EditorApplication.isPlayingOrWillChangePlaymode);
            {
                PropertyField(mEnablePlaySoundUpdateEvent);
                PropertyField(mEnablePlaySoundDependencyAssetEvent);
                PropertyField(mInstanceRoot);
                PropertyField(mAudioMixer);
                mSoundHelperInfo.Draw();
                mSoundGroupHelperInfo.Draw();
                mSoundAgentHelperInfo.Draw();
                PropertyField(mSoundGroups, true);
            }
            EditorGUI.EndDisabledGroup();

            if (EditorApplication.isPlaying && IsPrefabInHierarchy(t.gameObject))
            {
                EditorGUILayout.LabelField("Sound Group Count", t.SoundGroupCount.ToString());
            }

            serializedObject.ApplyModifiedProperties();

            Repaint();
        }

        protected override void OnCompileComplete()
        {
            base.OnCompileComplete();

            refreshTypeNames();
        }

        private void OnEnable()
        {
            mEnablePlaySoundUpdateEvent = serializedObject.FindProperty("mbEnablePlaySoundUpdateEvent");
            mEnablePlaySoundDependencyAssetEvent = serializedObject.FindProperty("mbEnablePlaySoundDependencyAssetEvent");
            mInstanceRoot = serializedObject.FindProperty("mInstanceRoot");
            mAudioMixer = serializedObject.FindProperty("mAudioMixer");
            mSoundGroups = serializedObject.FindProperty("mSoundGroups");

            mSoundHelperInfo.Init(serializedObject);
            mSoundGroupHelperInfo.Init(serializedObject);
            mSoundAgentHelperInfo.Init(serializedObject);

            refreshTypeNames();
        }

        private void refreshTypeNames()
        {
            mSoundHelperInfo.Refresh();
            mSoundGroupHelperInfo.Refresh();
            mSoundAgentHelperInfo.Refresh();
            serializedObject.ApplyModifiedProperties();
        }
    }
}
