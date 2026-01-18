using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections;
using System.Collections.Generic;

public class LogUIManager : MonoBehaviour
{
    public static LogUIManager Instance;

    // [修复点 1] 在这里补上了 System
    public enum LogChannel 
    { 
        All,        // 全部
        Commander,  // 任务
        NPC,        // NPC对话
        Agent,      // 助手吐槽
        System      // 系统消息 <--- 补上这个
    }

    [Header("=== 动画设置 ===")]
    public float SlideDuration = 0.3f;
    public float PanelHeight = 500f; 

    private float ClosedY = 0f;
    private float OpenedY; 

    [Header("=== 按钮引用 ===")]
    public Button Btn_Toggle;    
    public Button Btn_Mission;   
    public Button Btn_NPC;       
    public Button Btn_Agent;     
    public Button Btn_All;       

    [Header("=== 内容容器 ===")]
    public ScrollRect LogScrollRect; 
    public Transform LogContentRoot; 
    public GameObject LogItemPrefab; 

    // 默认开启状态
    private bool isOpen = true; 
    private RectTransform rectTransform;
    private Coroutine currentAnim;
    private LogChannel currentChannel = LogChannel.All;
    private List<LogItemData> allLogs = new List<LogItemData>();

    void Awake()
    {
        Instance = this;
        rectTransform = GetComponent<RectTransform>();
        
        OpenedY = -PanelHeight; 
        
        // 初始位置设为打开
        rectTransform.anchoredPosition = new Vector2(rectTransform.anchoredPosition.x, OpenedY);
        isOpen = true; 

        // 初始化按钮文字
        if (Btn_Toggle)
        {
            var btnText = Btn_Toggle.GetComponentInChildren<TMP_Text>();
            if (btnText) btnText.text = "∧"; 
            Btn_Toggle.onClick.AddListener(() => TogglePanel(!isOpen));
        }

        if(Btn_Mission) Btn_Mission.onClick.AddListener(() => OnTabClicked(LogChannel.Commander));
        if(Btn_NPC)     Btn_NPC.onClick.AddListener(() => OnTabClicked(LogChannel.NPC));
        if(Btn_Agent)   Btn_Agent.onClick.AddListener(() => OnTabClicked(LogChannel.Agent));
        if(Btn_All)     Btn_All.onClick.AddListener(() => OnTabClicked(LogChannel.All));
    }

    public void AutoOpen(LogChannel defaultChannel)
    {
        SwitchFilter(defaultChannel);
        if (!isOpen) TogglePanel(true);
    }

    public void AddLog(LogChannel channel, string senderName, string content)
    {
        if (!LogItemPrefab || !LogContentRoot) return;

        GameObject newObj = Instantiate(LogItemPrefab, LogContentRoot);
        LogItemData itemData = newObj.GetComponent<LogItemData>();
        if (itemData == null) itemData = newObj.AddComponent<LogItemData>();
        
        itemData.Init(channel, senderName, content);
        allLogs.Add(itemData);

        // [修复点 2] 处理 Commander 和 System 的显示逻辑
        // 如果当前选的是 Commander 频道，同时也显示 System 消息
        bool shouldShow = false;
        if (currentChannel == LogChannel.All) 
        {
            shouldShow = true;
        }
        else if (currentChannel == LogChannel.Commander) 
        {
            // 任务频道同时也显示系统消息
            shouldShow = (channel == LogChannel.Commander || channel == LogChannel.System);
        }
        else 
        {
            shouldShow = (currentChannel == channel);
        }

        newObj.SetActive(shouldShow);

        if (isOpen && shouldShow) StartCoroutine(AutoScrollBottom());
    }

    void OnTabClicked(LogChannel channel)
    {
        if (!isOpen) TogglePanel(true);
        SwitchFilter(channel);
    }

    void SwitchFilter(LogChannel channel)
    {
        currentChannel = channel;
        foreach (var item in allLogs)
        {
            bool show = false;
            if (channel == LogChannel.All) 
            {
                show = true;
            }
            else if (channel == LogChannel.Commander) 
            {
                // 任务频道同时也显示系统消息
                show = (item.Channel == LogChannel.Commander || item.Channel == LogChannel.System);
            }
            else 
            {
                show = (item.Channel == channel);
            }
            
            item.gameObject.SetActive(show);
        }
        StartCoroutine(AutoScrollBottom());
    }

    void TogglePanel(bool open)
    {
        isOpen = open;
        if (currentAnim != null) StopCoroutine(currentAnim);
        currentAnim = StartCoroutine(SlideRoutine(open));
        
        var btnText = Btn_Toggle.GetComponentInChildren<TMP_Text>();
        if (btnText) btnText.text = open ? "∧" : "∨"; 
    }

    IEnumerator SlideRoutine(bool open)
    {
        float targetY = open ? OpenedY : ClosedY;
        Vector2 startPos = rectTransform.anchoredPosition;
        Vector2 endPos = new Vector2(startPos.x, targetY);

        float time = 0;
        while (time < SlideDuration)
        {
            time += Time.deltaTime;
            float t = Mathf.SmoothStep(0, 1, time / SlideDuration);
            rectTransform.anchoredPosition = Vector2.Lerp(startPos, endPos, t);
            yield return null;
        }
        rectTransform.anchoredPosition = endPos;
    }

    IEnumerator AutoScrollBottom()
    {
        yield return new WaitForEndOfFrame();
        if (LogScrollRect)
        {
            LayoutRebuilder.ForceRebuildLayoutImmediate(LogContentRoot.GetComponent<RectTransform>());
            yield return new WaitForEndOfFrame();
            LogScrollRect.verticalNormalizedPosition = 0f; 
        }
    }
}