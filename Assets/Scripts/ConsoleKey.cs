using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

[RequireComponent(typeof(Button))]
public sealed class ConsoleKey : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, ISelectHandler, IDeselectHandler
{
    public MainMenuManager menu;
    public TMPro.TextMeshProUGUI playLabel;

    // Play is selected on startup for keyboard navigation. Only a pointer
    // inside its hit area should fill the button.
    void Highlight(bool inside)
    {
        if(!playLabel) return;
        menu.play.image.color=inside?menu.play.colors.normalColor:Color.clear;
        playLabel.color=inside?new Color(.012f,.051f,.074f):menu.play.colors.normalColor;
    }
    public void OnPointerEnter(PointerEventData e)
    {
        if(!GetComponent<Button>().IsInteractable()) return;
        Highlight(true);
        menu.Hover();
    }
    public void OnPointerExit(PointerEventData e) => Highlight(false);
    public void OnSelect(BaseEventData e)
    {
        if(playLabel && e is AxisEventData) playLabel.fontStyle=TMPro.FontStyles.Underline;
        menu.Hover();
    }
    public void OnDeselect(BaseEventData e)
    {
        if(playLabel) playLabel.fontStyle=TMPro.FontStyles.Normal;
    }
}
