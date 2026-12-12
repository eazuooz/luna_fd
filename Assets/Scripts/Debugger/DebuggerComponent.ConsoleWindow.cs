//------------------------------------------------------------
// Game Framework (YamYamCoding Edition)
// Copyright © 2025 얌얌코딩
// Contains MIT-licensed code. See LICENSE.md.
// Homepage: https://www.yamyamcoding.com/
// Feedback: mailto:eazuooz@gmail.com
//------------------------------------------------------------


using GameFramework;
using GameFramework.Debugger;
using System;
using System.Collections.Generic;
using UnityEngine;

namespace UnityGameFramework.Runtime
{
    public sealed partial class DebuggerComponent : GameFrameworkComponent
    {
        [Serializable]
        private sealed class ConsoleWindow : IDebuggerWindow
        {
            private readonly Queue<LogNode> mLogNodes = new Queue<LogNode>();

            private SettingComponent mSettingComponent = null;
            private Vector2 mLogScrollPosition = Vector2.zero;
            private Vector2 mStackScrollPosition = Vector2.zero;
            private int mInfoCount = 0;
            private int mWarningCount = 0;
            private int mErrorCount = 0;
            private int mFatalCount = 0;
            private LogNode mSelectedNode = null;
            private bool mbLastLockScroll = true;
            private bool mbLastInfoFilter = true;
            private bool mbLastWarningFilter = true;
            private bool mbLastErrorFilter = true;
            private bool mbLastFatalFilter = true;

            [UnityEngine.Serialization.FormerlySerializedAs("mLockScroll")]
            [SerializeField]
            private bool mbLockScroll = true;

            [SerializeField]
            private int mMaxLine = 100;

            [UnityEngine.Serialization.FormerlySerializedAs("mInfoFilter")]
            [SerializeField]
            private bool mbInfoFilter = true;

            [UnityEngine.Serialization.FormerlySerializedAs("mWarningFilter")]
            [SerializeField]
            private bool mbWarningFilter = true;

            [UnityEngine.Serialization.FormerlySerializedAs("mErrorFilter")]
            [SerializeField]
            private bool mbErrorFilter = true;

            [UnityEngine.Serialization.FormerlySerializedAs("mFatalFilter")]
            [SerializeField]
            private bool mbFatalFilter = true;

            [SerializeField]
            private Color32 mInfoColor = Color.white;

            [SerializeField]
            private Color32 mWarningColor = Color.yellow;

            [SerializeField]
            private Color32 mErrorColor = Color.red;

            [SerializeField]
            private Color32 mFatalColor = new Color(0.7f, 0.2f, 0.2f);

            public bool IsScrollLocked
            {
                get
                {
                    return mbLockScroll;
                }
                set
                {
                    mbLockScroll = value;
                }
            }

            public int MaxLine
            {
                get
                {
                    return mMaxLine;
                }
                set
                {
                    mMaxLine = value;
                }
            }

            public bool IsInfoFilterOn
            {
                get
                {
                    return mbInfoFilter;
                }
                set
                {
                    mbInfoFilter = value;
                }
            }

            public bool IsWarningFilterOn
            {
                get
                {
                    return mbWarningFilter;
                }
                set
                {
                    mbWarningFilter = value;
                }
            }

            public bool IsErrorFilterOn
            {
                get
                {
                    return mbErrorFilter;
                }
                set
                {
                    mbErrorFilter = value;
                }
            }

            public bool IsFatalFilterOn
            {
                get
                {
                    return mbFatalFilter;
                }
                set
                {
                    mbFatalFilter = value;
                }
            }

            public int InfoCount
            {
                get
                {
                    return mInfoCount;
                }
            }

            public int WarningCount
            {
                get
                {
                    return mWarningCount;
                }
            }

            public int ErrorCount
            {
                get
                {
                    return mErrorCount;
                }
            }

            public int FatalCount
            {
                get
                {
                    return mFatalCount;
                }
            }

            public Color32 InfoColor
            {
                get
                {
                    return mInfoColor;
                }
                set
                {
                    mInfoColor = value;
                }
            }

            public Color32 WarningColor
            {
                get
                {
                    return mWarningColor;
                }
                set
                {
                    mWarningColor = value;
                }
            }

            public Color32 ErrorColor
            {
                get
                {
                    return mErrorColor;
                }
                set
                {
                    mErrorColor = value;
                }
            }

            public Color32 FatalColor
            {
                get
                {
                    return mFatalColor;
                }
                set
                {
                    mFatalColor = value;
                }
            }

            public void Initialize(params object[] args)
            {
                mSettingComponent = GameEntry.GetComponentOrNull<SettingComponent>();
                if (mSettingComponent == null)
                {
                    Log.Fatal("Setting component is invalid.");
                    return;
                }

                Application.logMessageReceived += onLogMessageReceived;
                mbLockScroll = mbLastLockScroll = mSettingComponent.GetBool("Debugger.Console.LockScroll", true);
                mbInfoFilter = mbLastInfoFilter = mSettingComponent.GetBool("Debugger.Console.InfoFilter", true);
                mbWarningFilter = mbLastWarningFilter = mSettingComponent.GetBool("Debugger.Console.WarningFilter", true);
                mbErrorFilter = mbLastErrorFilter = mSettingComponent.GetBool("Debugger.Console.ErrorFilter", true);
                mbFatalFilter = mbLastFatalFilter = mSettingComponent.GetBool("Debugger.Console.FatalFilter", true);
            }

            public void Shutdown()
            {
                Application.logMessageReceived -= onLogMessageReceived;
                clear();
            }

            public void OnEnter()
            {
            }

            public void OnLeave()
            {
            }

            public void OnUpdate(float elapseSeconds, float realElapseSeconds)
            {
                if (mbLastLockScroll != mbLockScroll)
                {
                    mbLastLockScroll = mbLockScroll;
                    mSettingComponent.SetBool("Debugger.Console.LockScroll", mbLockScroll);
                }

                if (mbLastInfoFilter != mbInfoFilter)
                {
                    mbLastInfoFilter = mbInfoFilter;
                    mSettingComponent.SetBool("Debugger.Console.InfoFilter", mbInfoFilter);
                }

                if (mbLastWarningFilter != mbWarningFilter)
                {
                    mbLastWarningFilter = mbWarningFilter;
                    mSettingComponent.SetBool("Debugger.Console.WarningFilter", mbWarningFilter);
                }

                if (mbLastErrorFilter != mbErrorFilter)
                {
                    mbLastErrorFilter = mbErrorFilter;
                    mSettingComponent.SetBool("Debugger.Console.ErrorFilter", mbErrorFilter);
                }

                if (mbLastFatalFilter != mbFatalFilter)
                {
                    mbLastFatalFilter = mbFatalFilter;
                    mSettingComponent.SetBool("Debugger.Console.FatalFilter", mbFatalFilter);
                }
            }

            public void OnDraw()
            {
                RefreshCount();

                GUILayout.BeginHorizontal();
                {
                    if (GUILayout.Button("Clear All", GUILayout.Width(100f)))
                    {
                        clear();
                    }
                    mbLockScroll = GUILayout.Toggle(mbLockScroll, "Lock Scroll", GUILayout.Width(90f));
                    GUILayout.FlexibleSpace();
                    mbInfoFilter = GUILayout.Toggle(mbInfoFilter, Utility.Text.Format("Info ({0})", mInfoCount), GUILayout.Width(90f));
                    mbWarningFilter = GUILayout.Toggle(mbWarningFilter, Utility.Text.Format("Warning ({0})", mWarningCount), GUILayout.Width(90f));
                    mbErrorFilter = GUILayout.Toggle(mbErrorFilter, Utility.Text.Format("Error ({0})", mErrorCount), GUILayout.Width(90f));
                    mbFatalFilter = GUILayout.Toggle(mbFatalFilter, Utility.Text.Format("Fatal ({0})", mFatalCount), GUILayout.Width(90f));
                }
                GUILayout.EndHorizontal();

                GUILayout.BeginVertical("box");
                {
                    if (mbLockScroll)
                    {
                        mLogScrollPosition.y = float.MaxValue;
                    }

                    mLogScrollPosition = GUILayout.BeginScrollView(mLogScrollPosition);
                    {
                        bool bSelected = false;
                        foreach (LogNode logNode in mLogNodes)
                        {
                            switch (logNode.LogType)
                            {
                                case LogType.Log:
                                    if (!mbInfoFilter)
                                    {
                                        continue;
                                    }
                                    break;

                                case LogType.Warning:
                                    if (!mbWarningFilter)
                                    {
                                        continue;
                                    }
                                    break;

                                case LogType.Error:
                                    if (!mbErrorFilter)
                                    {
                                        continue;
                                    }
                                    break;

                                case LogType.Exception:
                                    if (!mbFatalFilter)
                                    {
                                        continue;
                                    }
                                    break;
                                default:
                                    break;
                            }
                            if (GUILayout.Toggle(mSelectedNode == logNode, getLogString(logNode)))
                            {
                                bSelected = true;
                                if (mSelectedNode != logNode)
                                {
                                    mSelectedNode = logNode;
                                    mStackScrollPosition = Vector2.zero;
                                }
                            }
                        }
                        if (!bSelected)
                        {
                            mSelectedNode = null;
                        }
                    }
                    GUILayout.EndScrollView();
                }
                GUILayout.EndVertical();

                GUILayout.BeginVertical("box");
                {
                    mStackScrollPosition = GUILayout.BeginScrollView(mStackScrollPosition, GUILayout.Height(100f));
                    {
                        if (mSelectedNode != null)
                        {
                            Color32 color = GetLogStringColor(mSelectedNode.LogType);
                            if (GUILayout.Button(Utility.Text.Format("<color=#{0:x2}{1:x2}{2:x2}{3:x2}><b>{4}</b></color>{6}{6}{5}", color.r, color.g, color.b, color.a, mSelectedNode.LogMessage, mSelectedNode.StackTrack, Environment.NewLine), "label"))
                            {
                                copyToClipboard(Utility.Text.Format("{0}{2}{2}{1}", mSelectedNode.LogMessage, mSelectedNode.StackTrack, Environment.NewLine));
                            }
                        }
                    }
                    GUILayout.EndScrollView();
                }
                GUILayout.EndVertical();
            }

            private void clear()
            {
                mLogNodes.Clear();
            }

            public void RefreshCount()
            {
                mInfoCount = 0;
                mWarningCount = 0;
                mErrorCount = 0;
                mFatalCount = 0;
                foreach (LogNode logNode in mLogNodes)
                {
                    switch (logNode.LogType)
                    {
                        case LogType.Log:
                            mInfoCount++;
                            break;

                        case LogType.Warning:
                            mWarningCount++;
                            break;

                        case LogType.Error:
                            mErrorCount++;
                            break;

                        case LogType.Exception:
                            mFatalCount++;
                            break;
                        default:
                            break;
                    }
                }
            }

            public void GetRecentLogs(List<LogNode> results)
            {
                if (results == null)
                {
                    Log.Error("Results is invalid.");
                    return;
                }

                results.Clear();
                foreach (LogNode logNode in mLogNodes)
                {
                    results.Add(logNode);
                }
            }

            public void GetRecentLogs(List<LogNode> results, int count)
            {
                if (results == null)
                {
                    Log.Error("Results is invalid.");
                    return;
                }

                if (count <= 0)
                {
                    Log.Error("Count is invalid.");
                    return;
                }

                int position = mLogNodes.Count - count;
                if (position < 0)
                {
                    position = 0;
                }

                int index = 0;
                results.Clear();
                foreach (LogNode logNode in mLogNodes)
                {
                    if (index++ < position)
                    {
                        continue;
                    }

                    results.Add(logNode);
                }
            }

            private void onLogMessageReceived(string logMessage, string stackTrace, LogType logType)
            {
                if (logType == LogType.Assert)
                {
                    logType = LogType.Error;
                }

                mLogNodes.Enqueue(LogNode.Create(logType, logMessage, stackTrace));
                while (mLogNodes.Count > mMaxLine)
                {
                    ReferencePool.Release(mLogNodes.Dequeue());
                }
            }

            private string getLogString(LogNode logNode)
            {
                Color32 color = GetLogStringColor(logNode.LogType);
                return Utility.Text.Format("<color=#{0:x2}{1:x2}{2:x2}{3:x2}>[{4:HH:mm:ss.fff}][{5}] {6}</color>", color.r, color.g, color.b, color.a, logNode.LogTime.ToLocalTime(), logNode.LogFrameCount, logNode.LogMessage);
            }

            internal Color32 GetLogStringColor(LogType logType)
            {
                Color32 color = Color.white;
                switch (logType)
                {
                    case LogType.Log:
                        color = mInfoColor;
                        break;

                    case LogType.Warning:
                        color = mWarningColor;
                        break;

                    case LogType.Error:
                        color = mErrorColor;
                        break;

                    case LogType.Exception:
                        color = mFatalColor;
                        break;
                    default:
                        break;
                }

                return color;
            }
        }
    }
}
