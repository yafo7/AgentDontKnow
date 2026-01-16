using UnityEngine;
using TMPro;
using UnityEngine.UI;
using System.Collections;
using System.Collections.Generic;

public class GameUIManager : MonoBehaviour
{
    public static GameUIManager Instance;

    [Header("Panels")]
    public Transform LogContent;     
    public GameObject TextPrefab;    
    public ScrollRect LogScrollView; 

    [Header("Contact List (通讯录)")] 
    // [新增] 按钮生成的父节点 (建议用 VerticalLayoutGroup)
    public Transform ContactListRoot; 
    // [新增] 按钮预制体
    public GameObject ContactButtonPrefab;

    [Header("Inventory (物品栏)")] // [新增]
    public Transform InventoryRoot; // 线索卡片的父节点
    public GameObject ClueCardPrefab; // 线索卡片预制体

    [Header("Input")]
    public TMP_InputField PlayerInput;
    public Button SubmitBtn;

    [Header("Mission Dashboard")] 
    // 请在 Unity Inspector 中重新拖拽赋值这两个变量！
    public TMP_Text MissionTitleText; 
    public TMP_Text MissionDescText;  

    // --- [新增] 动态生成联系人按钮 ---
    public void GenerateContactButtons(List<NPCProfile> npcs)
    {
        // 1. 先清空旧按钮 (防止重复生成)
        foreach (Transform child in ContactListRoot)
        {
            Destroy(child.gameObject);
        }

        // 2. 遍历 NPC 列表生成新按钮
        foreach (var npc in npcs)
        {
            if(ContactButtonPrefab == null) return;

            GameObject btnObj = Instantiate(ContactButtonPrefab, ContactListRoot);
            
            // 设置按钮文字 (假设按钮下有个 TextMeshPro 组件)
            // 显示格式： "王爷爷 (老农)"
            TMP_Text btnText = btnObj.GetComponentInChildren<TMP_Text>();
            if (btnText) btnText.text = $"{npc.Name}\n<size=70%>{npc.Identity}</size>";

            // 绑定点击事件
            Button btn = btnObj.GetComponent<Button>();
            if (btn)
            {
                // 这里的闭包写法确保每个按钮记住自己的 ID
                string targetID = npc.ID; 
                btn.onClick.AddListener(() => {
                    GameplayManager.Instance.SwitchConnection(targetID);
                });
            }
        }
    }

    void Start() 
    {
        // 游戏启动时，让 WorldSimSystem 自己去算该显示哪个任务
        // 这样逻辑就统一了
        if (WorldSimSystem.Instance != null)
        {
            WorldSimSystem.Instance.RefreshMissionDashboard();

            RefreshInventoryUI(WorldSimSystem.Instance.CurrentData.Player.Inventory);
        }
    }

    void Awake()
    {
        Instance = this;
        SubmitBtn.onClick.AddListener(OnSubmit);
    }

    // --- [新增] 刷新物品栏显示 ---
    public void RefreshInventoryUI(List<ClueData> inventory)
    {
        if (InventoryRoot == null || ClueCardPrefab == null) return;

        // 1. 清空旧卡片
        foreach (Transform child in InventoryRoot) Destroy(child.gameObject);

        // 2. 生成新卡片
        foreach (var clue in inventory)
        {
            GameObject card = Instantiate(ClueCardPrefab, InventoryRoot);
            
            // 显示线索名字 (假设预制体上有个 TextMeshPro)
            TMP_Text text = card.GetComponentInChildren<TMP_Text>();
            if (text) text.text = clue.Name;

            // 点击卡片查看详情
            Button btn = card.GetComponent<Button>();
            if (btn)
            {
                // 闭包捕获
                var c = clue; 
                btn.onClick.AddListener(() => {
                    if (GameplayManager.Instance.CurrentTarget != null)
                    {
                    GameplayManager.Instance.PresentClueToCurrentTarget(c);
                    }
                    else
                    {
                    AddLog($"=== 线索详情: {c.Name} ===", "#FF00FF");
                    AddLog($"{c.Description}", "#AAAAAA");
                    AddLog("【提示】连接 NPC 后点击此卡片可出示证物。", "#FFFF00");
                    }
                });
            }
        }
    }

    // --- 核心：刷新右上角任务 ---
    public void UpdateMissionDisplay(string title, string desc)
    {
        if (MissionTitleText) MissionTitleText.text = $"【当前任务】\n{title}";
        if (MissionDescText) MissionDescText.text = desc;
    }

    // --- 日志系统 ---
    public void AddLog(string text, string color = "white")
    {
        if (!TextPrefab) return;

        GameObject newLog = Instantiate(TextPrefab, LogContent);
        TMP_Text tmp = newLog.GetComponent<TMP_Text>();
        tmp.text = $"<color={color}>{text}</color>";

        StartCoroutine(AutoScroll());
    }

    IEnumerator AutoScroll()
    {
        yield return new WaitForEndOfFrame();
        LayoutRebuilder.ForceRebuildLayoutImmediate(LogContent.GetComponent<RectTransform>());
        yield return new WaitForEndOfFrame();
        LogScrollView.velocity = Vector2.zero;
        LogScrollView.verticalNormalizedPosition = 0f;
    }

    void OnSubmit()
    {
        string content = PlayerInput.text;
        if (string.IsNullOrWhiteSpace(content)) return;
        GameplayManager.Instance.HandlePlayerInput(content); 
        PlayerInput.text = "";
        PlayerInput.ActivateInputField(); 
    }
}