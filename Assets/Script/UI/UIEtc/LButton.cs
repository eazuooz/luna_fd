using Luna.Gameplay;
using UnityEngine;
using UnityEngine.EventSystems;

public sealed class LButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler
{
    private int mPressedPlayerID;
    public void OnPointerDown(PointerEventData eventData)
    {
        PlayerLogic player = LunaSession.Current != null ? UnitLogic.From(LunaSession.Current.LunaPlayer) as PlayerLogic : null;
        if (player == null || player.IsHiding || player.stat.Hp <= 0f)
        {
            return;
        }

        mPressedPlayerID = player.ID;
        player.SetMovement(-1);
    }
    public void OnPointerUp(PointerEventData eventData) => release();
    private void OnDisable() => release();
    private void release()
    {
        PlayerLogic player = LunaSpawn.FindOrNull<PlayerLogic>(mPressedPlayerID);
        mPressedPlayerID = 0;
        if (player != null && player.Moving == -1)
        {
            player.SetMovement(0);
        }
    }
}
