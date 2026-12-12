using Luna.Gameplay;
using UnityEngine;
using UnityEngine.UI;

public class UILoading : UILuna
{
    private Image mTapToStartImage;
    private bool mbContinueRequested;
    protected override void OnOpen(object userData)
    {
        base.OnOpen(userData);
        mbContinueRequested = false;
        Transform tapToStart = transform.Find("TabToStart");
        if (tapToStart != null)
        {
            mTapToStartImage = tapToStart.GetComponent<Image>();
        }
    }
    protected override void OnUpdate(float elapsed, float realElapsed)
    {
        base.OnUpdate(elapsed, realElapsed);
        if (mTapToStartImage != null)
        {
            Color color = mTapToStartImage.color;
            color.a = Mathf.Clamp01(Mathf.Abs(Mathf.Sin(Time.unscaledTime) * 2f));
            mTapToStartImage.color = color;
        }
        if (Input.GetMouseButtonDown(0))
        {
            ContinueToLobby();
        }
    }
    public void ContinueToLobby()
    {
        if (mbContinueRequested || !LunaBootstrap.IsReady || LunaScenes.IsTransitioning)
        {
            return;
        }

        mbContinueRequested = true;
        LunaScenes.FadeIn(1f, () => LunaScenes.Load("Lobby"));
    }
}
