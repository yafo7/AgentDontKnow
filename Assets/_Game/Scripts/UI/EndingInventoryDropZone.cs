using UnityEngine;
using UnityEngine.EventSystems;

// 挂载在 Q1-Q5 的 SourceArea (Grid Layout) 上
// 作用：接收从槽位里拖回来的物品
public class EndingInventoryDropZone : MonoBehaviour, IDropHandler
{
    public void OnDrop(PointerEventData eventData)
    {
        var draggable = eventData.pointerDrag.GetComponent<LogicDraggableItem>();
        if (draggable != null)
        {
            // 找控制器帮忙归位
            var ctrl = FindObjectOfType<EndingPanelController>();
            if(ctrl) ctrl.ReturnItemToInventory(draggable);
        }
    }
}