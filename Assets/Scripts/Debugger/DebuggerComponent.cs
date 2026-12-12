//------------------------------------------------------------
// Game Framework (YamYamCoding Edition)
// Copyright © 2025 얌얌코딩
// Contains MIT-licensed code. See LICENSE.md.
// Homepage: https://www.yamyamcoding.com/
// Feedback: mailto:eazuooz@gmail.com
//------------------------------------------------------------


using GameFramework;
using GameFramework.Debugger;
using System.Collections.Generic;
using UnityEngine;

namespace UnityGameFramework.Runtime
{
    [DisallowMultipleComponent]
    [AddComponentMenu("Game Framework/Debugger")]
    public sealed partial class DebuggerComponent : GameFrameworkComponent
    {
        internal static readonly Rect DEFAULT_ICON_RECT = new Rect(10f, 10f, 60f, 60f);

        internal static readonly Rect DEFAULT_WINDOW_RECT = new Rect(10f, 10f, 640f, 480f);

        internal static readonly float DEFAULT_WINDOW_SCALE = 1f;

        private static TextEditor mTextEditor;
        private IDebuggerManager mDebuggerManager = null;
        private Rect mDragRect = new Rect(0f, 0f, float.MaxValue, 25f);
        private Rect mIconRect = DEFAULT_ICON_RECT;
        private Rect mWindowRect = DEFAULT_WINDOW_RECT;
        private float mWindowScale = DEFAULT_WINDOW_SCALE;

        [SerializeField]
        private GUISkin mSkin = null;

        [SerializeField]
        private EDebuggerActiveWindowType mActiveWindow = EDebuggerActiveWindowType.AlwaysOpen;

        [UnityEngine.Serialization.FormerlySerializedAs("mShowFullWindow")]
        [SerializeField]
        private bool mbShowFullWindow = false;

        [SerializeField]
        private ConsoleWindow mConsoleWindow = new ConsoleWindow();

        private readonly SystemInformationWindow mSystemInformationWindow = new SystemInformationWindow();
        private readonly EnvironmentInformationWindow mEnvironmentInformationWindow = new EnvironmentInformationWindow();
        private readonly ScreenInformationWindow mScreenInformationWindow = new ScreenInformationWindow();
        private readonly GraphicsInformationWindow mGraphicsInformationWindow = new GraphicsInformationWindow();
        private readonly InputSummaryInformationWindow mInputSummaryInformationWindow = new InputSummaryInformationWindow();
        private readonly InputTouchInformationWindow mInputTouchInformationWindow = new InputTouchInformationWindow();
        private readonly InputLocationInformationWindow mInputLocationInformationWindow = new InputLocationInformationWindow();
        private readonly InputAccelerationInformationWindow mInputAccelerationInformationWindow = new InputAccelerationInformationWindow();
        private readonly InputGyroscopeInformationWindow mInputGyroscopeInformationWindow = new InputGyroscopeInformationWindow();
        private readonly InputCompassInformationWindow mInputCompassInformationWindow = new InputCompassInformationWindow();
        private readonly PathInformationWindow mPathInformationWindow = new PathInformationWindow();
        private readonly SceneInformationWindow mSceneInformationWindow = new SceneInformationWindow();
        private readonly TimeInformationWindow mTimeInformationWindow = new TimeInformationWindow();
        private readonly QualityInformationWindow mQualityInformationWindow = new QualityInformationWindow();
        private readonly ProfilerInformationWindow mProfilerInformationWindow = new ProfilerInformationWindow();
        private readonly WebPlayerInformationWindow mWebPlayerInformationWindow = new WebPlayerInformationWindow();
        private readonly RuntimeMemorySummaryWindow mRuntimeMemorySummaryWindow = new RuntimeMemorySummaryWindow();
        private readonly RuntimeMemoryInformationWindow<Object> mRuntimeMemoryAllInformationWindow = new RuntimeMemoryInformationWindow<Object>();
        private readonly RuntimeMemoryInformationWindow<Texture> mRuntimeMemoryTextureInformationWindow = new RuntimeMemoryInformationWindow<Texture>();
        private readonly RuntimeMemoryInformationWindow<Mesh> mRuntimeMemoryMeshInformationWindow = new RuntimeMemoryInformationWindow<Mesh>();
        private readonly RuntimeMemoryInformationWindow<Material> mRuntimeMemoryMaterialInformationWindow = new RuntimeMemoryInformationWindow<Material>();
        private readonly RuntimeMemoryInformationWindow<Shader> mRuntimeMemoryShaderInformationWindow = new RuntimeMemoryInformationWindow<Shader>();
        private readonly RuntimeMemoryInformationWindow<AnimationClip> mRuntimeMemoryAnimationClipInformationWindow = new RuntimeMemoryInformationWindow<AnimationClip>();
        private readonly RuntimeMemoryInformationWindow<AudioClip> mRuntimeMemoryAudioClipInformationWindow = new RuntimeMemoryInformationWindow<AudioClip>();
        private readonly RuntimeMemoryInformationWindow<Font> mRuntimeMemoryFontInformationWindow = new RuntimeMemoryInformationWindow<Font>();
        private readonly RuntimeMemoryInformationWindow<TextAsset> mRuntimeMemoryTextAssetInformationWindow = new RuntimeMemoryInformationWindow<TextAsset>();
        private readonly RuntimeMemoryInformationWindow<ScriptableObject> mRuntimeMemoryScriptableObjectInformationWindow = new RuntimeMemoryInformationWindow<ScriptableObject>();
        private readonly ObjectPoolInformationWindow mObjectPoolInformationWindow = new ObjectPoolInformationWindow();
        private readonly ReferencePoolInformationWindow mReferencePoolInformationWindow = new ReferencePoolInformationWindow();
        private readonly NetworkInformationWindow mNetworkInformationWindow = new NetworkInformationWindow();
        private readonly SettingsWindow mSettingsWindow = new SettingsWindow();
        private readonly OperationsWindow mOperationsWindow = new OperationsWindow();

        private FpsCounter mFpsCounter = null;

        public bool IsActiveWindow
        {
            get
            {
                return mDebuggerManager.IsActiveWindow;
            }
            set
            {
                mDebuggerManager.IsActiveWindow = value;
                enabled = value;
            }
        }

        public bool ShouldShowFullWindow
        {
            get
            {
                return mbShowFullWindow;
            }
            set
            {
                mbShowFullWindow = value;
            }
        }

        public Rect IconRect
        {
            get
            {
                return mIconRect;
            }
            set
            {
                mIconRect = value;
            }
        }

        public Rect WindowRect
        {
            get
            {
                return mWindowRect;
            }
            set
            {
                mWindowRect = value;
            }
        }

        public float WindowScale
        {
            get
            {
                return mWindowScale;
            }
            set
            {
                mWindowScale = value;
            }
        }

        protected override void Awake()
        {
            base.Awake();

            mDebuggerManager = GameFrameworkEntry.GetModule<IDebuggerManager>();
            if (mDebuggerManager == null)
            {
                Log.Fatal("Debugger manager is invalid.");
                return;
            }

            mFpsCounter = new FpsCounter(0.5f);

            if (mTextEditor == null)
            {
                mTextEditor = new TextEditor();
            }
        }

        private void Start()
        {
            RegisterDebuggerWindow("Console", mConsoleWindow);
            RegisterDebuggerWindow("Information/System", mSystemInformationWindow);
            RegisterDebuggerWindow("Information/Environment", mEnvironmentInformationWindow);
            RegisterDebuggerWindow("Information/Screen", mScreenInformationWindow);
            RegisterDebuggerWindow("Information/Graphics", mGraphicsInformationWindow);
            RegisterDebuggerWindow("Information/Input/Summary", mInputSummaryInformationWindow);
            RegisterDebuggerWindow("Information/Input/Touch", mInputTouchInformationWindow);
            RegisterDebuggerWindow("Information/Input/Location", mInputLocationInformationWindow);
            RegisterDebuggerWindow("Information/Input/Acceleration", mInputAccelerationInformationWindow);
            RegisterDebuggerWindow("Information/Input/Gyroscope", mInputGyroscopeInformationWindow);
            RegisterDebuggerWindow("Information/Input/Compass", mInputCompassInformationWindow);
            RegisterDebuggerWindow("Information/Other/Scene", mSceneInformationWindow);
            RegisterDebuggerWindow("Information/Other/Path", mPathInformationWindow);
            RegisterDebuggerWindow("Information/Other/Time", mTimeInformationWindow);
            RegisterDebuggerWindow("Information/Other/Quality", mQualityInformationWindow);
            RegisterDebuggerWindow("Information/Other/Web Player", mWebPlayerInformationWindow);
            RegisterDebuggerWindow("Profiler/Summary", mProfilerInformationWindow);
            RegisterDebuggerWindow("Profiler/Memory/Summary", mRuntimeMemorySummaryWindow);
            RegisterDebuggerWindow("Profiler/Memory/All", mRuntimeMemoryAllInformationWindow);
            RegisterDebuggerWindow("Profiler/Memory/Texture", mRuntimeMemoryTextureInformationWindow);
            RegisterDebuggerWindow("Profiler/Memory/Mesh", mRuntimeMemoryMeshInformationWindow);
            RegisterDebuggerWindow("Profiler/Memory/Material", mRuntimeMemoryMaterialInformationWindow);
            RegisterDebuggerWindow("Profiler/Memory/Shader", mRuntimeMemoryShaderInformationWindow);
            RegisterDebuggerWindow("Profiler/Memory/AnimationClip", mRuntimeMemoryAnimationClipInformationWindow);
            RegisterDebuggerWindow("Profiler/Memory/AudioClip", mRuntimeMemoryAudioClipInformationWindow);
            RegisterDebuggerWindow("Profiler/Memory/Font", mRuntimeMemoryFontInformationWindow);
            RegisterDebuggerWindow("Profiler/Memory/TextAsset", mRuntimeMemoryTextAssetInformationWindow);
            RegisterDebuggerWindow("Profiler/Memory/ScriptableObject", mRuntimeMemoryScriptableObjectInformationWindow);
            RegisterDebuggerWindow("Profiler/Object Pool", mObjectPoolInformationWindow);
            RegisterDebuggerWindow("Profiler/Reference Pool", mReferencePoolInformationWindow);
            RegisterDebuggerWindow("Profiler/Network", mNetworkInformationWindow);
            RegisterDebuggerWindow("Other/Settings", mSettingsWindow);
            RegisterDebuggerWindow("Other/Operations", mOperationsWindow);

            switch (mActiveWindow)
            {
                case EDebuggerActiveWindowType.AlwaysOpen:
                    IsActiveWindow = true;
                    break;

                case EDebuggerActiveWindowType.OnlyOpenWhenDevelopment:
                    IsActiveWindow = Debug.isDebugBuild;
                    break;

                case EDebuggerActiveWindowType.OnlyOpenInEditor:
                    IsActiveWindow = Application.isEditor;
                    break;

                default:
                    IsActiveWindow = false;
                    break;
            }
        }

        private void Update()
        {
            mFpsCounter.Update(Time.deltaTime, Time.unscaledDeltaTime);
        }

        private void OnGUI()
        {
            if (mDebuggerManager == null || !mDebuggerManager.IsActiveWindow)
            {
                return;
            }

            GUISkin cachedGuiSkin = GUI.skin;
            Matrix4x4 cachedMatrix = GUI.matrix;

            GUI.skin = mSkin;
            GUI.matrix = Matrix4x4.Scale(new Vector3(mWindowScale, mWindowScale, 1f));

            bool bShowFullWindow = mbShowFullWindow;
            if (bShowFullWindow)
            {
                mWindowRect = GUILayout.Window(0, mWindowRect, drawWindow, "<b>GAME FRAMEWORK DEBUGGER</b>");
            }
            else
            {
                mIconRect = GUILayout.Window(0, mIconRect, drawDebuggerWindowIcon, "<b>DEBUGGER</b>");
            }

            GUI.matrix = cachedMatrix;
            GUI.skin = cachedGuiSkin;
        }

        public void RegisterDebuggerWindow(string path, IDebuggerWindow debuggerWindow, params object[] args)
        {
            mDebuggerManager.RegisterDebuggerWindow(path, debuggerWindow, args);
        }

        public bool UnregisterDebuggerWindow(string path)
        {
            return mDebuggerManager.UnregisterDebuggerWindow(path);
        }

        public IDebuggerWindow GetDebuggerWindowOrNull(string path)
        {
            return mDebuggerManager.GetDebuggerWindowOrNull(path);
        }

        public bool SelectDebuggerWindow(string path)
        {
            return mDebuggerManager.SelectDebuggerWindow(path);
        }

        public void ResetLayout()
        {
            IconRect = DEFAULT_ICON_RECT;
            WindowRect = DEFAULT_WINDOW_RECT;
            WindowScale = DEFAULT_WINDOW_SCALE;
        }

        public void GetRecentLogs(List<LogNode> results)
        {
            mConsoleWindow.GetRecentLogs(results);
        }

        public void GetRecentLogs(List<LogNode> results, int count)
        {
            mConsoleWindow.GetRecentLogs(results, count);
        }

        private void drawWindow(int windowID)
        {
            GUI.DragWindow(mDragRect);
            drawDebuggerWindowGroupRecursive(mDebuggerManager.DebuggerWindowRoot);
        }

        private void drawDebuggerWindowGroupRecursive(IDebuggerWindowGroup debuggerWindowGroup)
        {
            if (debuggerWindowGroup == null)
            {
                return;
            }

            List<string> names = new List<string>();
            string[] debuggerWindowNames = debuggerWindowGroup.GetDebuggerWindowNames();
            for (int i = 0; i < debuggerWindowNames.Length; i++)
            {
                names.Add(Utility.Text.Format("<b>{0}</b>", debuggerWindowNames[i]));
            }

            if (debuggerWindowGroup == mDebuggerManager.DebuggerWindowRoot)
            {
                names.Add("<b>Close</b>");
            }

            int toolbarIndex = GUILayout.Toolbar(debuggerWindowGroup.SelectedIndex, names.ToArray(), GUILayout.Height(30f), GUILayout.MaxWidth(Screen.width));
            if (toolbarIndex >= debuggerWindowGroup.DebuggerWindowCount)
            {
                mbShowFullWindow = false;
                return;
            }

            if (debuggerWindowGroup.SelectedWindow == null)
            {
                return;
            }

            if (debuggerWindowGroup.SelectedIndex != toolbarIndex)
            {
                debuggerWindowGroup.SelectedWindow.OnLeave();
                debuggerWindowGroup.SelectedIndex = toolbarIndex;
                debuggerWindowGroup.SelectedWindow.OnEnter();
            }

            IDebuggerWindowGroup subDebuggerWindowGroup = debuggerWindowGroup.SelectedWindow as IDebuggerWindowGroup;
            if (subDebuggerWindowGroup != null)
            {
                drawDebuggerWindowGroupRecursive(subDebuggerWindowGroup);
            }

            debuggerWindowGroup.SelectedWindow.OnDraw();
        }

        private void drawDebuggerWindowIcon(int windowID)
        {
            GUI.DragWindow(mDragRect);
            GUILayout.Space(5);
            Color32 color = Color.white;
            mConsoleWindow.RefreshCount();
            if (mConsoleWindow.FatalCount > 0)
            {
                color = mConsoleWindow.GetLogStringColor(LogType.Exception);
            }
            else if (mConsoleWindow.ErrorCount > 0)
            {
                color = mConsoleWindow.GetLogStringColor(LogType.Error);
            }
            else if (mConsoleWindow.WarningCount > 0)
            {
                color = mConsoleWindow.GetLogStringColor(LogType.Warning);
            }
            else
            {
                color = mConsoleWindow.GetLogStringColor(LogType.Log);
            }

            string title = Utility.Text.Format("<color=#{0:x2}{1:x2}{2:x2}{3:x2}><b>FPS: {4:F2}</b></color>", color.r, color.g, color.b, color.a, mFpsCounter.CurrentFps);
            if (GUILayout.Button(title, GUILayout.Width(100f), GUILayout.Height(40f)))
            {
                mbShowFullWindow = true;
            }
        }

        private static void copyToClipboard(string content)
        {
            mTextEditor.text = content;
            mTextEditor.OnFocus();
            mTextEditor.Copy();
            mTextEditor.text = string.Empty;
        }
    }
}
