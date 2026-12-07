
using UnityEngine;
using UnityEngine.EventSystems;

public class MobileAttackJoystick : MonoBehaviour,
    IPointerDownHandler,
    IPointerUpHandler,
    IDragHandler
{
    [Header("Joystick")]
    public RectTransform background;
    public RectTransform handle;

    public float handleRange = 60f;
    public float deadZone = 0.15f;

    public Vector2 Direction { get; private set; }
    public bool IsHeld { get; private set; }

    private int activePointerId = int.MinValue;

    public void OnPointerDown(PointerEventData eventData)
    {
        // ป้องกันการรับนิ้วอื่นแทรก
        if (IsHeld) return;

        activePointerId = eventData.pointerId;
        IsHeld = true;

        Direction = Vector2.zero;

        OnDrag(eventData);
    }

    public void OnDrag(PointerEventData eventData)
    {
        if (!IsHeld) return;

        // รับเฉพาะนิ้วที่เริ่มกด Joystick
        if (eventData.pointerId != activePointerId) return;

        if (background == null || handle == null) return;

        Vector2 position;

        bool converted =
            RectTransformUtility.ScreenPointToLocalPointInRectangle(
                background,
                eventData.position,
                eventData.pressEventCamera,
                out position
            );

        if (!converted) return;

        Vector2 radius = background.rect.size * 0.5f;

        if (radius.x <= 0 || radius.y <= 0) return;

        Vector2 input = new Vector2(
            position.x / radius.x,
            position.y / radius.y
        );

        input = Vector2.ClampMagnitude(input, 1f);

        // Dead Zone
        if (input.magnitude < deadZone)
        {
            Direction = Vector2.zero;
        }
        else
        {
            Direction = input.normalized;
        }

        handle.anchoredPosition = input * handleRange;
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        if (eventData.pointerId != activePointerId) return;

        ReleaseJoystick();
    }

    private void ReleaseJoystick()
    {
        IsHeld = false;
        activePointerId = int.MinValue;

        Direction = Vector2.zero;

        if (handle != null)
        {
            handle.anchoredPosition = Vector2.zero;
        }
    }

    private void OnDisable()
    {
        ReleaseJoystick();
    }
}
