using UnityEngine;
using UnityGameFramework.Runtime;
using Luna.Gameplay;

public sealed class LunaMouse : GameFrameworkComponent
{
    private void Update()
    {
        if (LunaScenes.CurrentScene != "Lobby" || !Input.GetMouseButtonDown(0))
        {
            return;
        }

        if (LunaUI.IsTop(EUI_TYPE.CHARACTERLIST) || LunaUI.IsTop(EUI_TYPE.CHARACTERINFO) ||
            LunaUI.IsTop(EUI_TYPE.UPGRADE) || LunaUI.IsTop(EUI_TYPE.SELECTSTAGE) ||
            LunaUI.IsTop(EUI_TYPE.INVENTORY) || LunaUI.IsTop(EUI_TYPE.GAMESHOP) ||
            LunaUI.IsTop(EUI_TYPE.STAGEINFO) || LunaUI.IsTop(EUI_TYPE.DUNGEONINFO))
        {
            return;
        }

        Camera camera = LunaBootstrap.GameplayCamera;
        if (camera == null)
        {
            return;
        }

        RaycastHit2D hit = Physics2D.Raycast(camera.ScreenToWorldPoint(Input.mousePosition), Vector2.zero);
        UnitLogic unit = hit.collider != null ? UnitLogic.From(hit.collider.gameObject) : null;
        if (unit == null || unit.IsHiding)
        {
            return;
        }

        if (unit.objectData.TypeLunaPlayer)
        {
            LunaUI.Open(EUI_TYPE.UPGRADE);
        }
        else
        {
            LunaSession.Current.PickingGameObject = unit.gameObject;
            LunaUI.Open(EUI_TYPE.CHARACTERLIST);
        }
    }
    public Vector3 GetClickedWorldPosition() => LunaBootstrap.GameplayCamera != null
        ? LunaBootstrap.GameplayCamera.ScreenToWorldPoint(Input.mousePosition) : Vector3.zero;
    public Vector3 GetClickedScreenPosition() => Input.mousePosition;
}
