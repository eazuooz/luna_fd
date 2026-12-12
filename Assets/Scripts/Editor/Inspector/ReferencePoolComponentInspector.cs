//------------------------------------------------------------
// Game Framework (YamYamCoding Edition)
// Copyright © 2025 얌얌코딩
// Contains MIT-licensed code. See LICENSE.md.
// Homepage: https://www.yamyamcoding.com/
// Feedback: mailto:eazuooz@gmail.com
//------------------------------------------------------------

using GameFramework;
using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityGameFramework.Runtime;

namespace UnityGameFramework.Editor
{
    [CustomEditor(typeof(ReferencePoolComponent))]
    internal sealed class ReferencePoolComponentInspector : GameFrameworkInspector
    {
        private readonly Dictionary<string, List<SReferencePoolInfo>> mReferencePoolInfos = new Dictionary<string, List<SReferencePoolInfo>>(StringComparer.Ordinal);
        private readonly HashSet<string> mOpenedItems = new HashSet<string>();

        private SerializedProperty mEnableStrictCheck = null;

        private bool mbShowFullClassName = false;

        public override void OnInspectorGUI()
        {
            base.OnInspectorGUI();

            serializedObject.Update();

            ReferencePoolComponent t = (ReferencePoolComponent)target;

            if (EditorApplication.isPlaying && IsPrefabInHierarchy(t.gameObject))
            {
                bool bEnableStrictCheck = EditorGUILayout.Toggle("Enable Strict Check", t.IsStrictCheckEnabled);
                if (bEnableStrictCheck != t.IsStrictCheckEnabled)
                {
                    t.IsStrictCheckEnabled = bEnableStrictCheck;
                }

                EditorGUILayout.LabelField("Reference Pool Count", ReferencePool.Count.ToString());
                mbShowFullClassName = EditorGUILayout.Toggle("Show Full Class Name", mbShowFullClassName);
                mReferencePoolInfos.Clear();
                SReferencePoolInfo[] referencePoolInfos = ReferencePool.GetAllReferencePoolInfos();
                foreach (SReferencePoolInfo referencePoolInfo in referencePoolInfos)
                {
                    string assemblyName = referencePoolInfo.Type.Assembly.GetName().Name;
                    List<SReferencePoolInfo> results = null;
                    if (!mReferencePoolInfos.TryGetValue(assemblyName, out results))
                    {
                        results = new List<SReferencePoolInfo>();
                        mReferencePoolInfos.Add(assemblyName, results);
                    }

                    results.Add(referencePoolInfo);
                }

                foreach (KeyValuePair<string, List<SReferencePoolInfo>> assemblyReferencePoolInfo in mReferencePoolInfos)
                {
                    bool bLastState = mOpenedItems.Contains(assemblyReferencePoolInfo.Key);
                    bool bCurrentState = EditorGUILayout.Foldout(bLastState, assemblyReferencePoolInfo.Key);
                    if (bCurrentState != bLastState)
                    {
                        if (bCurrentState)
                        {
                            mOpenedItems.Add(assemblyReferencePoolInfo.Key);
                        }
                        else
                        {
                            mOpenedItems.Remove(assemblyReferencePoolInfo.Key);
                        }
                    }

                    if (bCurrentState)
                    {
                        EditorGUILayout.BeginVertical("box");
                        {
                            EditorGUILayout.LabelField(mbShowFullClassName ? "Full Class Name" : "Class Name", "Unused\tUsing\tAcquire\tRelease\tAdd\tRemove");
                            assemblyReferencePoolInfo.Value.Sort(comparison);
                            foreach (SReferencePoolInfo referencePoolInfo in assemblyReferencePoolInfo.Value)
                            {
                                drawReferencePoolInfo(referencePoolInfo);
                            }

                            if (GUILayout.Button("Export CSV Data"))
                            {
                                string exportFileName = EditorUtility.SaveFilePanel("Export CSV Data", string.Empty, Utility.Text.Format("Reference Pool Data - {0}.csv", assemblyReferencePoolInfo.Key), string.Empty);
                                if (!string.IsNullOrEmpty(exportFileName))
                                {
                                    try
                                    {
                                        int index = 0;
                                        string[] data = new string[assemblyReferencePoolInfo.Value.Count + 1];
                                        data[index++] = "Class Name,Full Class Name,Unused,Using,Acquire,Release,Add,Remove";
                                        foreach (SReferencePoolInfo referencePoolInfo in assemblyReferencePoolInfo.Value)
                                        {
                                            data[index++] = Utility.Text.Format("{0},{1},{2},{3},{4},{5},{6},{7}", referencePoolInfo.Type.Name, referencePoolInfo.Type.FullName, referencePoolInfo.UnusedReferenceCount, referencePoolInfo.UsingReferenceCount, referencePoolInfo.AcquireReferenceCount, referencePoolInfo.ReleaseReferenceCount, referencePoolInfo.AddReferenceCount, referencePoolInfo.RemoveReferenceCount);
                                        }

                                        File.WriteAllLines(exportFileName, data, Encoding.UTF8);
                                        Debug.Log(Utility.Text.Format("Export reference pool CSV data to '{0}' success.", exportFileName));
                                    }
                                    catch (Exception exception)
                                    {
                                        Debug.LogError(Utility.Text.Format("Export reference pool CSV data to '{0}' failure, exception is '{1}'.", exportFileName, exception));
                                    }
                                }
                            }
                        }
                        EditorGUILayout.EndVertical();

                        EditorGUILayout.Separator();
                    }
                }
            }
            else
            {
                PropertyField(mEnableStrictCheck);
            }

            serializedObject.ApplyModifiedProperties();

            Repaint();
        }

        private void OnEnable()
        {
            mEnableStrictCheck = serializedObject.FindProperty("mEnableStrictCheck");
        }

        private void drawReferencePoolInfo(SReferencePoolInfo referencePoolInfo)
        {
            EditorGUILayout.LabelField(mbShowFullClassName ? referencePoolInfo.Type.FullName : referencePoolInfo.Type.Name, Utility.Text.Format("{0}\t{1}\t{2}\t{3}\t{4}\t{5}", referencePoolInfo.UnusedReferenceCount, referencePoolInfo.UsingReferenceCount, referencePoolInfo.AcquireReferenceCount, referencePoolInfo.ReleaseReferenceCount, referencePoolInfo.AddReferenceCount, referencePoolInfo.RemoveReferenceCount));
        }

        private int comparison(SReferencePoolInfo a, SReferencePoolInfo b)
        {
            if (mbShowFullClassName)
            {
                return a.Type.FullName.CompareTo(b.Type.FullName);
            }
            else
            {
                return a.Type.Name.CompareTo(b.Type.Name);
            }
        }
    }
}
