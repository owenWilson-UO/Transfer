using System;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// Mouse and controller share one selection, including the detail strip.
public sealed class UpgradeNode : Button
{
    public Action Focused, Blurred;

    public override void OnDeselect(BaseEventData data)
    {
        base.OnDeselect(data);
        Blurred?.Invoke();
    }

    public override void OnPointerEnter(PointerEventData data)
    {
        base.OnPointerEnter(data);
        if(IsInteractable() && EventSystem.current.currentSelectedGameObject!=gameObject)
            Select();
    }

    public override void OnSelect(BaseEventData data)
    {
        base.OnSelect(data);
        Focused?.Invoke();
    }
}
