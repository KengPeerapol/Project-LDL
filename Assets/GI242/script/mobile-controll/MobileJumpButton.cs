using UnityEngine;
using UnityEngine.EventSystems;

public class MobileJumpButton : MonoBehaviour,
    IPointerDownHandler,
    IPointerUpHandler,
    IPointerExitHandler
{
    public PlayerControllerTest player;

    public void OnPointerDown(PointerEventData eventData)
    {
        if (player != null)
            player.SetMobileJumpHeld(true);
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        ReleaseJump();
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        ReleaseJump();
    }

    private void ReleaseJump()
    {
        if (player != null)
            player.SetMobileJumpHeld(false);
    }

    private void OnDisable()
    {
        ReleaseJump();
    }
}