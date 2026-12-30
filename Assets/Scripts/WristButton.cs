using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// A pointer press also selects the Button. Only directional navigation
// should count as a second way to enter it.
public sealed class WristButton : MonoBehaviour, IPointerEnterHandler, ISelectHandler
{
    Button button;
    WristDisplay display;

    public void Bind(WristDisplay owner,Button target)
    {
        display=owner;
        button=target;
    }

    void Focus()
    {
        if(button.isActiveAndEnabled && button.IsInteractable()) display.FocusWristButton();
    }

    public void OnPointerEnter(PointerEventData data)
    {
        if(!data.dragging) Focus();
    }

    public void OnSelect(BaseEventData data)
    {
        if(data is AxisEventData) Focus();
    }
}
