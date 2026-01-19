using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections;

public class InventoryDrawer : MonoBehaviour
{
    [Header("Settings")]
    public float SlideDuration = 0.3f; // 滑动时间
    public float PanelWidth = 300f;    // 面板宽度 (必须和 Inspector 里的一样)

    [Header("References")]
    public Button ToggleBtn;
    public TMP_Text BtnText; // 按钮上的文字

    private RectTransform rectTransform;
    private bool isOpen = false;
    private Coroutine currentCoroutine;

    void Awake()
    {
        rectTransform = GetComponent<RectTransform>();
        
        // --- [修改点 1] 初始化位置 (右侧模式) ---
        // 右侧抽屉：Pivot(1, 0.5), Anchor(Middle Right)
        // 关闭状态 = 向右移出屏幕 = X 轴为正的宽度
        rectTransform.anchoredPosition = new Vector2(PanelWidth, 0); 
        
        UpdateVisuals(false);

        if (ToggleBtn) ToggleBtn.onClick.AddListener(ToggleState);
    }

    public void ToggleState()
    {
        isOpen = !isOpen;
        
        if (currentCoroutine != null) StopCoroutine(currentCoroutine);
        currentCoroutine = StartCoroutine(SlideRoutine(isOpen));
        
        UpdateVisuals(isOpen);
    }

    public void ForceClose()
    {
        if (isOpen)
        {
            isOpen = false;
            if (currentCoroutine != null) StopCoroutine(currentCoroutine);
            currentCoroutine = StartCoroutine(SlideRoutine(false));
            UpdateVisuals(false);
        }
    }

    IEnumerator SlideRoutine(bool open)
    {
        Vector2 startPos = rectTransform.anchoredPosition;
        
        // --- [修改点 2] 目标位置计算 (右侧模式) ---
        // 打开：X = 0 (回到屏幕内，贴着右边缘)
        // 关闭：X = PanelWidth (向右完全藏到屏幕外)
        Vector2 targetPos = open ? new Vector2(0, 0) : new Vector2(PanelWidth, 0);

        float time = 0;
        while (time < SlideDuration)
        {
            time += Time.deltaTime;
            float t = Mathf.SmoothStep(0, 1, time / SlideDuration);
            rectTransform.anchoredPosition = Vector2.Lerp(startPos, targetPos, t);
            yield return null;
        }
        rectTransform.anchoredPosition = targetPos;
    }

    void UpdateVisuals(bool open)
    {
        if (BtnText)
        {
            // --- [修改点 3] 箭头方向调整 ---
            // 抽屉在右边：
            // 打开时(Open)，需要向右收起，箭头朝右 ">>"
            // 关闭时(Close)，需要向左拉出，箭头朝左 "<<"
            BtnText.text = open ? ">>" : "<<背包"; 
        }
    }
}