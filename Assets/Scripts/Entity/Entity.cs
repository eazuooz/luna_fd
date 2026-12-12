//------------------------------------------------------------
// Game Framework (YamYamCoding Edition)
// Copyright © 2025 얌얌코딩
// Contains MIT-licensed code. See LICENSE.md.
// Homepage: https://www.yamyamcoding.com/
// Feedback: mailto:eazuooz@gmail.com
//------------------------------------------------------------


using GameFramework;
using GameFramework.Entity;
using System;
using UnityEngine;

namespace UnityGameFramework.Runtime
{
    public sealed class Entity : MonoBehaviour, IEntity
    {
        private int mID;
        // The pool needs the managed key even after Unity destroys the native object.
        private GameObject mHandle;
        private string mEntityAssetName;
        private IEntityGroup mEntityGroup;
        private EntityLogic mEntityLogic;

        // The native spawn completion handler distinguishes a caught failure from a successful spawn.
        public string InitializationError { get; private set; }

        public int ID
        {
            get
            {
                return mID;
            }
        }

        public string EntityAssetName
        {
            get
            {
                return mEntityAssetName;
            }
        }

        public object Handle
        {
            get
            {
                return mHandle;
            }
        }

        public IEntityGroup EntityGroup
        {
            get
            {
                return mEntityGroup;
            }
        }

        public EntityLogic Logic
        {
            get
            {
                return mEntityLogic;
            }
        }

        public void OnInit(int entityID, string entityAssetName, IEntityGroup entityGroup, bool bNewInstance, object userData)
        {
            InitializationError = null;
            mID = entityID;
            mHandle = gameObject;
            mEntityAssetName = entityAssetName;
            if (bNewInstance)
            {
                mEntityGroup = entityGroup;
            }
            else if (mEntityGroup != entityGroup)
            {
                Log.Error("Entity group is inconsistent for non-new-instance entity.");
                return;
            }

            ShowEntityInfo showEntityInfo = (ShowEntityInfo)userData;
            Type entityLogicType = showEntityInfo.EntityLogicType;
            if (entityLogicType == null)
            {
                Log.Error("Entity logic type is invalid.");
                return;
            }

            if (mEntityLogic != null)
            {
                if (mEntityLogic.GetType() == entityLogicType)
                {
                    mEntityLogic.enabled = true;
                    return;
                }

                Destroy(mEntityLogic);
                mEntityLogic = null;
            }

            mEntityLogic = gameObject.AddComponent(entityLogicType) as EntityLogic;
            if (mEntityLogic == null)
            {
                Log.Error("Entity '{0}' can not add entity logic.", entityAssetName);
                return;
            }

            try
            {
                mEntityLogic.OnInit(showEntityInfo.UserData);
            }
            catch (Exception exception)
            {
                InitializationError = exception.ToString();
                Log.Error("Entity '[{0}]{1}' OnInit with exception '{2}'.", mID, mEntityAssetName, exception);
            }
        }

        public void OnRecycle()
        {
            try
            {
                // Unity can destroy the adopted hierarchy before the Core pool returns its managed key.
                if (mEntityLogic != null)
                {
                    mEntityLogic.OnRecycle();
                    mEntityLogic.enabled = false;
                }
            }
            catch (Exception exception)
            {
                Log.Error("Entity '[{0}]{1}' OnRecycle with exception '{2}'.", mID, mEntityAssetName, exception);
            }

            mID = 0;
        }

        public void OnShow(object userData)
        {
            if (!string.IsNullOrEmpty(InitializationError))
            {
                return;
            }

            ShowEntityInfo showEntityInfo = (ShowEntityInfo)userData;
            try
            {
                mEntityLogic.OnShow(showEntityInfo.UserData);
            }
            catch (Exception exception)
            {
                InitializationError = exception.ToString();
                Log.Error("Entity '[{0}]{1}' OnShow with exception '{2}'.", mID, mEntityAssetName, exception);
            }
        }

        public void OnHide(bool bShutdown, object userData)
        {
            try
            {
                mEntityLogic.OnHide(bShutdown, userData);
            }
            catch (Exception exception)
            {
                Log.Error("Entity '[{0}]{1}' OnHide with exception '{2}'.", mID, mEntityAssetName, exception);
            }
        }

        public void OnAttached(IEntity childEntity, object userData)
        {
            AttachEntityInfo attachEntityInfo = (AttachEntityInfo)userData;
            try
            {
                mEntityLogic.OnAttached(((Entity)childEntity).Logic, attachEntityInfo.ParentTransform, attachEntityInfo.UserData);
            }
            catch (Exception exception)
            {
                Log.Error("Entity '[{0}]{1}' OnAttached with exception '{2}'.", mID, mEntityAssetName, exception);
            }
        }

        public void OnDetached(IEntity childEntity, object userData)
        {
            try
            {
                mEntityLogic.OnDetached(((Entity)childEntity).Logic, userData);
            }
            catch (Exception exception)
            {
                Log.Error("Entity '[{0}]{1}' OnDetached with exception '{2}'.", mID, mEntityAssetName, exception);
            }
        }

        public void OnAttachTo(IEntity parentEntity, object userData)
        {
            AttachEntityInfo attachEntityInfo = (AttachEntityInfo)userData;
            try
            {
                mEntityLogic.OnAttachTo(((Entity)parentEntity).Logic, attachEntityInfo.ParentTransform, attachEntityInfo.UserData);
            }
            catch (Exception exception)
            {
                Log.Error("Entity '[{0}]{1}' OnAttachTo with exception '{2}'.", mID, mEntityAssetName, exception);
            }

            ReferencePool.Release(attachEntityInfo);
        }

        public void OnDetachFrom(IEntity parentEntity, object userData)
        {
            try
            {
                mEntityLogic.OnDetachFrom(((Entity)parentEntity).Logic, userData);
            }
            catch (Exception exception)
            {
                Log.Error("Entity '[{0}]{1}' OnDetachFrom with exception '{2}'.", mID, mEntityAssetName, exception);
            }
        }

        public void OnUpdate(float elapseSeconds, float realElapseSeconds)
        {
            try
            {
                mEntityLogic.OnUpdate(elapseSeconds, realElapseSeconds);
            }
            catch (Exception exception)
            {
                Log.Error("Entity '[{0}]{1}' OnUpdate with exception '{2}'.", mID, mEntityAssetName, exception);
            }
        }
    }
}
