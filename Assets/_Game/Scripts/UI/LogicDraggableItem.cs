using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using TMPro;

public class LogicDraggableItem : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
{
    public LogicItemData Data; 
    public TMP_Text TextName;
    
    private Transform originalParent;
    private CanvasGroup canvasGroup;
    public Transform DragLayer; 

    // 标记当前是否在槽位里
    public bool IsInSlot = false;

    void Awake() 
    { 
        canvasGroup = GetComponent<CanvasGroup>(); 
        if(!canvasGroup) canvasGroup = gameObject.AddComponent<CanvasGroup>();
    }

    public void Setup(LogicItemData data, Transform dragLayer, bool inSlot)
    {
        Data = data;
        DragLayer = dragLayer;
        IsInSlot = inSlot;

        if(TextName) TextName.text = data.DisplayName;
        
        var img = GetComponent<Image>();
        if(img)
        {
            switch (data.Type)
            {
                case LogicItemType.Clue: img.color = new Color(0.6f, 0.8f, 1f); break; 
                case LogicItemType.Testimony: img.color = new Color(1f, 0.9f, 0.6f); break; 
                case LogicItemType.Motive: img.color = new Color(0.8f, 0.6f, 1f); break; 
                case LogicItemType.Action: img.color = new Color(0.6f, 1f, 0.6f); break; 
            }
        }
    }

    public void OnBeginDrag(PointerEventData eventData)
    {
        originalParent = transform.parent;
        
        // 提到最上层
        transform.SetParent(DragLayer); 
        canvasGroup.blocksRaycasts = false; 
    }

    public void OnDrag(PointerEventData eventData)
    {
        transform.position = eventData.position;
    }

    public void OnEndDrag(PointerEventData eventData)
    {
        canvasGroup.blocksRaycasts = true;

        // 检查是否落在了有效的接收器上
        // 这里的逻辑很简单：如果没落在 IDropHandler 上，就回老家
        // 因为如果落在了 Slot 或 InventoryArea 上，它们的 OnDrop 已经把父物体改掉了
        // 所以我们只需要检查 "transform.parent 是否还等于 DragLayer"
        
        if (transform.parent == DragLayer)
        {
            // 说明没被人接收，回原位
            transform.SetParent(originalParent);
            
            // 如果原本是在槽位里的，需要重置一下位置铺满
            if (IsInSlot)
            {
                var rt = GetComponent<RectTransform>();
                rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
                rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
            }
        }
    }
}