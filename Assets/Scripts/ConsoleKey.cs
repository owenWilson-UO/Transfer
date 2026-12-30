using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

[RequireComponent(typeof(Button))]
public sealed class ConsoleKey : MonoBehaviour, IPointerEnterHandler, ISelectHandler
{
    public MainMenuManager menu;
    public void OnPointerEnter(PointerEventData e)
    {
        if(GetComponent<Button>().IsInteractable()) menu.Hover();
    }
    public void OnSelect(BaseEventData e) => menu.Hover();
}
