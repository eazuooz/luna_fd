using System.Collections.Generic;
using Luna.Gameplay;
using UnityEngine;
using UnityEngine.UI;
using UnityGameFramework.Runtime;

/// <summary>Native form layout and authored hierarchy restoration between pooled opens.</summary>
[RequireComponent(typeof(Canvas))]
public class UILuna : UIFormLogic
{
    private struct SAuthoredChild
    {
        public Transform Transform;
        public Transform Parent;
        public bool bActive;
        public Vector3 Position;
        public Vector3 Scale;
        public Quaternion Rotation;
        public Vector2 AnchorMin;
        public Vector2 AnchorMax;
        public Vector2 Pivot;
        public Vector2 SizeDelta;
        public Vector3 AnchoredPosition;
    }
    private Canvas mFormCanvas;
    private bool mbApplicationQuitting;
    private readonly List<SAuthoredChild> mAuthored = new List<SAuthoredChild>();
    private readonly HashSet<Transform> mAuthoredSet = new HashSet<Transform>();
    public EUI_TYPE type
    {
        get; private set;
    }
    protected virtual void OnApplicationQuit()
    {
        mbApplicationQuitting = true;
    }
    protected override void OnInit(object userData)
    {
        base.OnInit(userData);
        mFormCanvas = GetComponent<Canvas>();
        foreach (Transform child in GetComponentsInChildren<Transform>(true))
        {
            mAuthoredSet.Add(child);
            if (child != transform)
            {
                SAuthoredChild initializedValue = new SAuthoredChild();
                initializedValue.Transform = child;
                initializedValue.Parent = child.parent;
                initializedValue.bActive = child.gameObject.activeSelf;
                initializedValue.Position = child.localPosition;
                initializedValue.Scale = child.localScale;
                initializedValue.Rotation = child.localRotation;
                SAuthoredChild state = initializedValue;
                if (child is RectTransform rect)
                {
                    state.AnchorMin = rect.anchorMin;
                    state.AnchorMax = rect.anchorMax;
                    state.Pivot = rect.pivot;
                    state.SizeDelta = rect.sizeDelta;
                    state.AnchoredPosition = rect.anchoredPosition3D;
                }
                mAuthored.Add(state);
            }
        }
    }
    protected override void OnOpen(object userData)
    {
        foreach (SAuthoredChild child in mAuthored)
        {
            if (child.Transform == null)
            {
                continue;
            }

            child.Transform.localPosition = child.Position;
            child.Transform.localRotation = child.Rotation;
            child.Transform.localScale = child.Scale;
            if (child.Transform is RectTransform authoredRect)
            {
                authoredRect.anchorMin = child.AnchorMin;
                authoredRect.anchorMax = child.AnchorMax;
                authoredRect.pivot = child.Pivot;
                authoredRect.sizeDelta = child.SizeDelta;
                authoredRect.anchoredPosition3D = child.AnchoredPosition;
            }
            child.Transform.gameObject.SetActive(child.bActive);
        }
        base.OnOpen(userData);
        type = ((LunaUIFormData)userData).Type;
        var rect = (RectTransform)transform;
        rect.SetParent(LunaBootstrap.RootCanvas.transform, false);
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
        rect.localScale = Vector3.one;
        rect.localPosition = Vector3.zero;
        mFormCanvas.overrideSorting = true;
        foreach (Canvas canvas in GetComponentsInChildren<Canvas>(true))
        {
            if (canvas != mFormCanvas)
            {
                canvas.overrideSorting = false;
            }
        }

        LunaUIPresentation.Prepare(this, ((LunaUIFormData)userData).GroupName);
    }
    protected override void OnClose(bool bShutdown, object userData)
    {
        StopAllCoroutines();
        // Unity may already be destroying this hierarchy when native Procedure
        // shutdown closes its forms. There is no pooled reopen to prepare then;
        // reparenting a child during that destruction is illegal.
        if (bShutdown || mbApplicationQuitting || !Application.isPlaying)
        {
            base.OnClose(bShutdown, userData);
            return;
        }
        LunaSpawn.CancelChildren(transform);
        foreach (EntityLogicBase actor in GetComponentsInChildren<EntityLogicBase>(true))
        {
            if (actor != null && !actor.IsHiding)
            {
                actor.SafeHide();
            }
        }
        // Runtime listeners are reattached by each form's OnOpen. Unity preserves inspector bindings.
        foreach (Button button in GetComponentsInChildren<Button>(true))
        {
            button.onClick.RemoveAllListeners();
        }
        // Protect authored children if a form temporarily reparented them beneath a runtime row.
        foreach (SAuthoredChild child in mAuthored)
        {
            if (child.Transform != null && child.Parent != null && child.Transform.parent != child.Parent)
            {
                child.Transform.SetParent(child.Parent, false);
            }
        }

        var runtimeRoots = new List<GameObject>();
        foreach (Transform child in GetComponentsInChildren<Transform>(true))
        {
            if (!mAuthoredSet.Contains(child) && child.parent != null && mAuthoredSet.Contains(child.parent))
            {
                runtimeRoots.Add(child.gameObject);
            }
        }

        foreach (GameObject root in runtimeRoots)
        {
            // Detach immediately so close/open in one frame cannot discover retired rows.
            root.SetActive(false);
            root.transform.SetParent(null, false);
            Destroy(root);
        }
        base.OnClose(bShutdown, userData);
    }
    protected override void OnDepthChanged(int groupDepth, int depth)
    {
        base.OnDepthChanged(groupDepth, depth);
        if (mFormCanvas != null)
        {
            mFormCanvas.sortingOrder = 10000 * groupDepth + 100 * depth;
        }
    }
}
