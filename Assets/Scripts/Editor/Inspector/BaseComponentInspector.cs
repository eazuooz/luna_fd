//------------------------------------------------------------
// Game Framework (YamYamCoding Edition)
// Copyright © 2025 얌얌코딩
// Contains MIT-licensed code. See LICENSE.md.
// Homepage: https://www.yamyamcoding.com/
// Feedback: mailto:eazuooz@gmail.com
//------------------------------------------------------------

using GameFramework;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityGameFramework.Runtime;

namespace UnityGameFramework.Editor
{
    [CustomEditor(typeof(BaseComponent))]
    internal sealed class BaseComponentInspector : GameFrameworkInspector
    {
        private const string NONE_OPTION_NAME = "<None>";
        private static readonly float[] GAME_SPEED = new float[] { 0f, 0.01f, 0.1f, 0.25f, 0.5f, 1f, 1.5f, 2f, 4f, 8f };
        private static readonly string[] GAME_SPEED_FOR_DISPLAY = new string[] { "0x", "0.01x", "0.1x", "0.25x", "0.5x", "1x", "1.5x", "2x", "4x", "8x" };

        private SerializedProperty mEditorResourceMode = null;
        private SerializedProperty mEditorLanguage = null;
        private SerializedProperty mTextHelperTypeName = null;
        private SerializedProperty mVersionHelperTypeName = null;
        private SerializedProperty mLogHelperTypeName = null;
        private SerializedProperty mCompressionHelperTypeName = null;
        private SerializedProperty mJsonHelperTypeName = null;
        private SerializedProperty mFrameRate = null;
        private SerializedProperty mGameSpeed = null;
        private SerializedProperty mRunInBackground = null;
        private SerializedProperty mNeverSleep = null;

        private string[] mTextHelperTypeNames = null;
        private int mTextHelperTypeNameIndex = 0;
        private string[] mVersionHelperTypeNames = null;
        private int mVersionHelperTypeNameIndex = 0;
        private string[] mLogHelperTypeNames = null;
        private int mLogHelperTypeNameIndex = 0;
        private string[] mCompressionHelperTypeNames = null;
        private int mCompressionHelperTypeNameIndex = 0;
        private string[] mJsonHelperTypeNames = null;
        private int mJsonHelperTypeNameIndex = 0;

        public override void OnInspectorGUI()
        {
            base.OnInspectorGUI();

            serializedObject.Update();

            BaseComponent t = (BaseComponent)target;

            EditorGUI.BeginDisabledGroup(EditorApplication.isPlayingOrWillChangePlaymode);
            {
                mEditorResourceMode.boolValue = EditorGUILayout.BeginToggleGroup("Editor Resource Mode", mEditorResourceMode.boolValue);
                {
                    EditorGUILayout.HelpBox("Editor resource mode option is only for editor mode. Game Framework will use editor resource files, which you should validate first.", MessageType.Warning);
                    PropertyField(mEditorLanguage);
                    EditorGUILayout.HelpBox("Editor language option is only use for localization test in editor mode.", MessageType.Info);
                }
                EditorGUILayout.EndToggleGroup();

                EditorGUILayout.BeginVertical("box");
                {
                    EditorGUILayout.LabelField("Global Helpers", EditorStyles.boldLabel);

                    int textHelperSelectedIndex = EditorGUILayout.Popup("Text Helper", mTextHelperTypeNameIndex, mTextHelperTypeNames);
                    if (textHelperSelectedIndex != mTextHelperTypeNameIndex)
                    {
                        mTextHelperTypeNameIndex = textHelperSelectedIndex;
                        mTextHelperTypeName.stringValue = textHelperSelectedIndex <= 0 ? null : mTextHelperTypeNames[textHelperSelectedIndex];
                    }

                    int versionHelperSelectedIndex = EditorGUILayout.Popup("Version Helper", mVersionHelperTypeNameIndex, mVersionHelperTypeNames);
                    if (versionHelperSelectedIndex != mVersionHelperTypeNameIndex)
                    {
                        mVersionHelperTypeNameIndex = versionHelperSelectedIndex;
                        mVersionHelperTypeName.stringValue = versionHelperSelectedIndex <= 0 ? null : mVersionHelperTypeNames[versionHelperSelectedIndex];
                    }

                    int logHelperSelectedIndex = EditorGUILayout.Popup("Log Helper", mLogHelperTypeNameIndex, mLogHelperTypeNames);
                    if (logHelperSelectedIndex != mLogHelperTypeNameIndex)
                    {
                        mLogHelperTypeNameIndex = logHelperSelectedIndex;
                        mLogHelperTypeName.stringValue = logHelperSelectedIndex <= 0 ? null : mLogHelperTypeNames[logHelperSelectedIndex];
                    }

                    int compressionHelperSelectedIndex = EditorGUILayout.Popup("Compression Helper", mCompressionHelperTypeNameIndex, mCompressionHelperTypeNames);
                    if (compressionHelperSelectedIndex != mCompressionHelperTypeNameIndex)
                    {
                        mCompressionHelperTypeNameIndex = compressionHelperSelectedIndex;
                        mCompressionHelperTypeName.stringValue = compressionHelperSelectedIndex <= 0 ? null : mCompressionHelperTypeNames[compressionHelperSelectedIndex];
                    }

                    int jsonHelperSelectedIndex = EditorGUILayout.Popup("JSON Helper", mJsonHelperTypeNameIndex, mJsonHelperTypeNames);
                    if (jsonHelperSelectedIndex != mJsonHelperTypeNameIndex)
                    {
                        mJsonHelperTypeNameIndex = jsonHelperSelectedIndex;
                        mJsonHelperTypeName.stringValue = jsonHelperSelectedIndex <= 0 ? null : mJsonHelperTypeNames[jsonHelperSelectedIndex];
                    }
                }
                EditorGUILayout.EndVertical();
            }
            EditorGUI.EndDisabledGroup();

            int frameRate = EditorGUILayout.IntSlider("Frame Rate", mFrameRate.intValue, 1, 120);
            if (frameRate != mFrameRate.intValue)
            {
                if (EditorApplication.isPlaying)
                {
                    t.FrameRate = frameRate;
                }
                else
                {
                    mFrameRate.intValue = frameRate;
                }
            }

            EditorGUILayout.BeginVertical("box");
            {
                float gameSpeed = EditorGUILayout.Slider("Game Speed", mGameSpeed.floatValue, 0f, 8f);
                int selectedGameSpeed = GUILayout.SelectionGrid(getSelectedGameSpeed(gameSpeed), GAME_SPEED_FOR_DISPLAY, 5);
                if (selectedGameSpeed >= 0)
                {
                    gameSpeed = getGameSpeed(selectedGameSpeed);
                }

                if (gameSpeed != mGameSpeed.floatValue)
                {
                    if (EditorApplication.isPlaying)
                    {
                        t.GameSpeed = gameSpeed;
                    }
                    else
                    {
                        mGameSpeed.floatValue = gameSpeed;
                    }
                }
            }
            EditorGUILayout.EndVertical();

            bool bRunInBackground = EditorGUILayout.Toggle("Run in Background", mRunInBackground.boolValue);
            if (bRunInBackground != mRunInBackground.boolValue)
            {
                if (EditorApplication.isPlaying)
                {
                    t.ShouldRunInBackground = bRunInBackground;
                }
                else
                {
                    mRunInBackground.boolValue = bRunInBackground;
                }
            }

            bool bNeverSleep = EditorGUILayout.Toggle("Never Sleep", mNeverSleep.boolValue);
            if (bNeverSleep != mNeverSleep.boolValue)
            {
                if (EditorApplication.isPlaying)
                {
                    t.IsNeverSleep = bNeverSleep;
                }
                else
                {
                    mNeverSleep.boolValue = bNeverSleep;
                }
            }

            serializedObject.ApplyModifiedProperties();
        }

        protected override void OnCompileComplete()
        {
            base.OnCompileComplete();

            refreshTypeNames();
        }

        private void OnEnable()
        {
            mEditorResourceMode = serializedObject.FindProperty("mbEditorResourceMode");
            mEditorLanguage = serializedObject.FindProperty("mEditorLanguage");
            mTextHelperTypeName = serializedObject.FindProperty("mTextHelperTypeName");
            mVersionHelperTypeName = serializedObject.FindProperty("mVersionHelperTypeName");
            mLogHelperTypeName = serializedObject.FindProperty("mLogHelperTypeName");
            mCompressionHelperTypeName = serializedObject.FindProperty("mCompressionHelperTypeName");
            mJsonHelperTypeName = serializedObject.FindProperty("mJsonHelperTypeName");
            mFrameRate = serializedObject.FindProperty("mFrameRate");
            mGameSpeed = serializedObject.FindProperty("mGameSpeed");
            mRunInBackground = serializedObject.FindProperty("mbRunInBackground");
            mNeverSleep = serializedObject.FindProperty("mbNeverSleep");

            refreshTypeNames();
        }

        private void refreshTypeNames()
        {
            List<string> textHelperTypeNames = new List<string>
            {
                NONE_OPTION_NAME
            };

            textHelperTypeNames.AddRange(Type.GetRuntimeTypeNames(typeof(Utility.Text.ITextHelper)));
            mTextHelperTypeNames = textHelperTypeNames.ToArray();
            mTextHelperTypeNameIndex = 0;
            if (!string.IsNullOrEmpty(mTextHelperTypeName.stringValue))
            {
                mTextHelperTypeNameIndex = textHelperTypeNames.IndexOf(mTextHelperTypeName.stringValue);
                if (mTextHelperTypeNameIndex <= 0)
                {
                    mTextHelperTypeNameIndex = 0;
                    mTextHelperTypeName.stringValue = null;
                }
            }

            List<string> versionHelperTypeNames = new List<string>
            {
                NONE_OPTION_NAME
            };

            versionHelperTypeNames.AddRange(Type.GetRuntimeTypeNames(typeof(Version.IVersionHelper)));
            mVersionHelperTypeNames = versionHelperTypeNames.ToArray();
            mVersionHelperTypeNameIndex = 0;
            if (!string.IsNullOrEmpty(mVersionHelperTypeName.stringValue))
            {
                mVersionHelperTypeNameIndex = versionHelperTypeNames.IndexOf(mVersionHelperTypeName.stringValue);
                if (mVersionHelperTypeNameIndex <= 0)
                {
                    mVersionHelperTypeNameIndex = 0;
                    mVersionHelperTypeName.stringValue = null;
                }
            }

            List<string> logHelperTypeNames = new List<string>
            {
                NONE_OPTION_NAME
            };

            logHelperTypeNames.AddRange(Type.GetRuntimeTypeNames(typeof(GameFrameworkLog.ILogHelper)));
            mLogHelperTypeNames = logHelperTypeNames.ToArray();
            mLogHelperTypeNameIndex = 0;
            if (!string.IsNullOrEmpty(mLogHelperTypeName.stringValue))
            {
                mLogHelperTypeNameIndex = logHelperTypeNames.IndexOf(mLogHelperTypeName.stringValue);
                if (mLogHelperTypeNameIndex <= 0)
                {
                    mLogHelperTypeNameIndex = 0;
                    mLogHelperTypeName.stringValue = null;
                }
            }

            List<string> compressionHelperTypeNames = new List<string>
            {
                NONE_OPTION_NAME
            };

            compressionHelperTypeNames.AddRange(Type.GetRuntimeTypeNames(typeof(Utility.Compression.ICompressionHelper)));
            mCompressionHelperTypeNames = compressionHelperTypeNames.ToArray();
            mCompressionHelperTypeNameIndex = 0;
            if (!string.IsNullOrEmpty(mCompressionHelperTypeName.stringValue))
            {
                mCompressionHelperTypeNameIndex = compressionHelperTypeNames.IndexOf(mCompressionHelperTypeName.stringValue);
                if (mCompressionHelperTypeNameIndex <= 0)
                {
                    mCompressionHelperTypeNameIndex = 0;
                    mCompressionHelperTypeName.stringValue = null;
                }
            }

            List<string> jsonHelperTypeNames = new List<string>
            {
                NONE_OPTION_NAME
            };

            jsonHelperTypeNames.AddRange(Type.GetRuntimeTypeNames(typeof(Utility.Json.IJsonHelper)));
            mJsonHelperTypeNames = jsonHelperTypeNames.ToArray();
            mJsonHelperTypeNameIndex = 0;
            if (!string.IsNullOrEmpty(mJsonHelperTypeName.stringValue))
            {
                mJsonHelperTypeNameIndex = jsonHelperTypeNames.IndexOf(mJsonHelperTypeName.stringValue);
                if (mJsonHelperTypeNameIndex <= 0)
                {
                    mJsonHelperTypeNameIndex = 0;
                    mJsonHelperTypeName.stringValue = null;
                }
            }

            serializedObject.ApplyModifiedProperties();
        }

        private float getGameSpeed(int selectedGameSpeed)
        {
            if (selectedGameSpeed < 0)
            {
                return GAME_SPEED[0];
            }

            if (selectedGameSpeed >= GAME_SPEED.Length)
            {
                return GAME_SPEED[GAME_SPEED.Length - 1];
            }

            return GAME_SPEED[selectedGameSpeed];
        }

        private int getSelectedGameSpeed(float gameSpeed)
        {
            for (int i = 0; i < GAME_SPEED.Length; i++)
            {
                if (gameSpeed == GAME_SPEED[i])
                {
                    return i;
                }
            }

            return -1;
        }
    }
}
