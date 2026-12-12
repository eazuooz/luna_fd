//------------------------------------------------------------
// Game Framework (YamYamCoding Edition)
// Copyright © 2025 얌얌코딩
// Contains MIT-licensed code. See LICENSE.md.
// Homepage: https://www.yamyamcoding.com/
// Feedback: mailto:eazuooz@gmail.com
//------------------------------------------------------------

using UnityEditor;
using UnityEngine;
using UnityGameFramework.Runtime;

namespace UnityGameFramework.Editor
{
    [CustomEditor(typeof(DebuggerComponent))]
    internal sealed class DebuggerComponentInspector : GameFrameworkInspector
    {
        private SerializedProperty mSkin = null;
        private SerializedProperty mActiveWindow = null;
        private SerializedProperty mShowFullWindow = null;
        private SerializedProperty mConsoleWindow = null;

        public override void OnInspectorGUI()
        {
            base.OnInspectorGUI();

            serializedObject.Update();

            DebuggerComponent t = (DebuggerComponent)target;

            PropertyField(mSkin);

            if (EditorApplication.isPlaying && IsPrefabInHierarchy(t.gameObject))
            {
                bool bActiveWindow = EditorGUILayout.Toggle("Active Window", t.IsActiveWindow);
                if (bActiveWindow != t.IsActiveWindow)
                {
                    t.IsActiveWindow = bActiveWindow;
                }
            }
            else
            {
                PropertyField(mActiveWindow);
            }

            PropertyField(mShowFullWindow);

            if (EditorApplication.isPlaying)
            {
                if (GUILayout.Button("Reset Layout"))
                {
                    t.ResetLayout();
                }
            }

            PropertyField(mConsoleWindow, true);

            serializedObject.ApplyModifiedProperties();
        }

        private void OnEnable()
        {
            mSkin = serializedObject.FindProperty("mSkin");
            mActiveWindow = serializedObject.FindProperty("mActiveWindow");
            mShowFullWindow = serializedObject.FindProperty("mbShowFullWindow");
            mConsoleWindow = serializedObject.FindProperty("mConsoleWindow");
        }
    }
}
