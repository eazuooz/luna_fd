//------------------------------------------------------------
// Game Framework (YamYamCoding Edition)
// Copyright © 2025 얌얌코딩
// Contains MIT-licensed code. See LICENSE.md.
// Homepage: https://www.yamyamcoding.com/
// Feedback: mailto:eazuooz@gmail.com
//------------------------------------------------------------


using UnityEngine;

namespace UnityGameFramework.Runtime
{
    public abstract class UIFormLogic : MonoBehaviour
    {
        private bool mbAvailable = false;
        private bool mbVisible = false;
        private UIForm mUIForm = null;
        private Transform mCachedTransform = null;
        private int mOriginalLayer = 0;

        public UIForm UIForm
        {
            get
            {
                return mUIForm;
            }
        }

        public string Name
        {
            get
            {
                return gameObject.name;
            }
            set
            {
                gameObject.name = value;
            }
        }

        public bool IsAvailable
        {
            get
            {
                return mbAvailable;
            }
        }

        public bool IsVisible
        {
            get
            {
                return mbAvailable && mbVisible;
            }
            set
            {
                if (!mbAvailable)
                {
                    Log.Warning("UI form '{0}' is not available.", Name);
                    return;
                }

                if (mbVisible == value)
                {
                    return;
                }

                mbVisible = value;
                InternalSetVisible(value);
            }
        }

        public Transform CachedTransform
        {
            get
            {
                return mCachedTransform;
            }
        }

        protected internal virtual void OnInit(object userData)
        {
            if (mCachedTransform == null)
            {
                mCachedTransform = transform;
            }

            mUIForm = GetComponent<UIForm>();
            mOriginalLayer = gameObject.layer;
        }

        protected internal virtual void OnRecycle()
        {
        }

        protected internal virtual void OnOpen(object userData)
        {
            mbAvailable = true;
            IsVisible = true;
        }

        protected internal virtual void OnClose(bool bShutdown, object userData)
        {
            gameObject.SetLayerRecursively(mOriginalLayer);
            IsVisible = false;
            mbAvailable = false;
        }

        protected internal virtual void OnPause()
        {
            IsVisible = false;
        }

        protected internal virtual void OnResume()
        {
            IsVisible = true;
        }

        protected internal virtual void OnCover()
        {
        }

        protected internal virtual void OnReveal()
        {
        }

        protected internal virtual void OnRefocus(object userData)
        {
        }

        protected internal virtual void OnUpdate(float elapseSeconds, float realElapseSeconds)
        {
        }

        protected internal virtual void OnDepthChanged(int uiGroupDepth, int depthInUIGroup)
        {
        }

        protected virtual void InternalSetVisible(bool bVisible)
        {
            gameObject.SetActive(bVisible);
        }
    }
}
