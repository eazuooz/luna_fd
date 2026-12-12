using Luna.Gameplay;
using GameFramework;
using GameFramework.Setting;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class UIGameOption : UILuna
{

    public Sprite soundX;
    private bool mbSoundOnOff;
    private Image mSoundButtonImage;
    private Sprite mSoundOnSprite;

    protected override void OnOpen(object userData)
    {
        base.OnOpen(userData);
        if (mSoundButtonImage == null)
        {
            mSoundButtonImage = transform.Find("ButtonSound").GetComponent<Image>();
            mSoundOnSprite = mSoundButtonImage.sprite;
        }
        mbSoundOnOff = GameFrameworkEntry.GetModule<ISettingManager>().GetBool("Luna.Sound.Enabled", true);
        applySoundState();
    }



    protected override void OnUpdate(float elapsed, float realElapsed)
    {
        base.OnUpdate(elapsed, realElapsed);
    }

    protected override void OnClose(bool bShutdown, object userData)
    {
        try
        {
        }
        finally { base.OnClose(bShutdown, userData); }
    }

    public void OnClickGameOption()
    {
        string scene = SceneManager.GetActiveScene().name;
        if (scene == "Lobby")
        {
            LunaUI.Open(EUI_TYPE.QUITPOPUP);
        }
        else if (scene == "Game" || scene == "Dungeon")
        {
            LunaUI.Open(EUI_TYPE.SELECTPOPUP);
        }
    }

    public void OnClickSoundOnOff()
    {
        mbSoundOnOff = !mbSoundOnOff;
        applySoundState();
        GameFrameworkEntry.GetModule<ISettingManager>().SetBool("Luna.Sound.Enabled", mbSoundOnOff);
        LunaRuntimeData.SaveNow();
    }

    private void applySoundState()
    {
        AudioListener.volume = mbSoundOnOff ? 1f : 0f;
        mSoundButtonImage.sprite = mbSoundOnOff ? mSoundOnSprite : soundX;
    }
}
