using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using Luna.Gameplay;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;

public class UISelectPopup : UILuna
{

    private readonly GameObject mMainTextObj;
    private readonly string mMainText;
    protected override void OnOpen(object userData)
    {
        base.OnOpen(userData);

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

    public void PushPopupUI()
    {
        LunaUI.Open(type);
    }

    public void ReleaseThisUI()
    {
        LunaUI.Close(type);
    }

    public void OnClickEscape()
    {
        LunaUI.Close(type);
        LunaUI.Close(EUI_TYPE.SKILL);
        LunaUI.Close(EUI_TYPE.PLAYER);
        LunaUI.Close(EUI_TYPE.PROGRESSBAR);

        IdentifyFunc.PickingUnits((unit) =>
        {
            unit.GetComponent<UnitLogic>().unitState.bIsLobbyMove = true;
            unit.GetComponent<UnitLogic>().unitState.bIsLobbyBackMove = true;
        }, IdentifyFunc.IsAlly, IdentifyFunc.IsNotTower);

        LunaScenes.FadeIn(1.5f, () =>
        {
            LunaScenes.Load("Lobby");
        });
    }
}
