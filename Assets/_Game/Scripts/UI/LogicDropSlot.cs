using UnityEngine;
using UnityEngine.EventSystems;

public class LogicDropSlot : MonoBehaviour, IDropHandler
{
    public LogicItemData CurrentItem; 

    public DeductionPanelController DeductionController; 
    private EndingPanelController _endingController;

    void Update()
    {
        // 实时同步数据：如果子物体没了，说明被拖走了，数据也要清空
        if (CurrentItem != null && transform.childCount == 0)
        {
            CurrentItem = null;
        }
    }

    public void OnDrop(PointerEventData eventData)
    {
        var draggable = eventData.pointerDrag.GetComponent<LogicDraggableItem>();
        if (draggable != null)
        {
            // --- 统一的移动逻辑 (不再区分面板) ---
            
            // 1. 检查有没有旧物品，有的话踢回背包
            if (transform.childCount > 0)
            {
                var oldItem = transform.GetChild(0).GetComponent<LogicDraggableItem>();
                if (oldItem != null)
                {
                    // 尝试找结局控制器
                    if (_endingController == null) _endingController = FindObjectOfType<EndingPanelController>();
                    
                    if (_endingController != null && _endingController.gameObject.activeInHierarchy)
                    {
                        _endingController.ReturnItemToInventory(oldItem);
                    }
                    else if (DeductionController != null)
                    {
                        DeductionController.ReturnItemToInventory(oldItem);
                    }
                    // 如果都没找到，旧物品会被挤掉销毁（或你可以选择不做处理）
                }
            }

            // 2. 实体进驻 (SetParent)
            draggable.transform.SetParent(transform);
            draggable.IsInSlot = true; 

            // 3. 归位 UI
            var rt = draggable.GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
            
            // 4. 确保射线开启 (防止进槽后死锁)
            var group = draggable.GetComponent<CanvasGroup>();
            if (group) group.blocksRaycasts = true;

            // 5. 更新数据
            CurrentItem = draggable.Data;
        }
    }
    
    public void ResetSlot()
    {
        CurrentItem = null;
        foreach(Transform child in transform) Destroy(child.gameObject);
    }
}