using UnityEngine;
using UnityEngine.EventSystems;

public class LogicInventoryArea : MonoBehaviour, IDropHandler
{
    public DeductionPanelController Controller;

    public void OnDrop(PointerEventData eventData)
    {
        var draggable = eventData.pointerDrag.GetComponent<LogicDraggableItem>();
        
        if (draggable != null)
        {
            // 只有当物品是从别的地方（比如槽位，或者结果框）拖回来时才处理
            // 如果它本来就在这个背包里（比如在格子里换位置），其实不需要特殊处理，Layout Group 会自动排序
            if (draggable.transform.parent != transform)
            {
                // 接纳它
                draggable.transform.SetParent(transform);
                draggable.IsInSlot = false; // 回家了，不在槽里了
                
                // 如果这是一个“新结论”（ID以Syn开头），且还没存进数据里，要存一下
                if (draggable.Data.ID.StartsWith("Syn_"))
                {
                    Controller.CollectConclusion(draggable);
                }
            }
        }
    }
}