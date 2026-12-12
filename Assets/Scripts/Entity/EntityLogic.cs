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
    public abstract class EntityLogic : MonoBehaviour
    {
        private bool mbAvailable = false;
        private bool mbVisible = false;
        private Entity mEntity = null;
        private Transform mCachedTransform = null;
        private int mOriginalLayer = 0;
        private Transform mOriginalTransform = null;

        public Entity Entity
        {
            get
            {
                return mEntity;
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
                    Log.Warning("Entity '{0}' is not available.", Name);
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

            mEntity = GetComponent<Entity>();
            mOriginalLayer = gameObject.layer;
            mOriginalTransform = CachedTransform.parent;
        }

        protected internal virtual void OnRecycle()
        {
        }

        protected internal virtual void OnShow(object userData)
        {
            mbAvailable = true;
            IsVisible = true;
        }

        protected internal virtual void OnHide(bool bShutdown, object userData)
        {
            gameObject.SetLayerRecursively(mOriginalLayer);
            IsVisible = false;
            mbAvailable = false;
        }

        protected internal virtual void OnAttached(EntityLogic childEntity, Transform parentTransform, object userData)
        {
        }

        protected internal virtual void OnDetached(EntityLogic childEntity, object userData)
        {
        }

        protected internal virtual void OnAttachTo(EntityLogic parentEntity, Transform parentTransform, object userData)
        {
            CachedTransform.SetParent(parentTransform);
        }

        protected internal virtual void OnDetachFrom(EntityLogic parentEntity, object userData)
        {
            CachedTransform.SetParent(mOriginalTransform);
        }

        protected internal virtual void OnUpdate(float elapseSeconds, float realElapseSeconds)
        {
        }

        protected virtual void InternalSetVisible(bool bVisible)
        {
            gameObject.SetActive(bVisible);
        }
    }
}
