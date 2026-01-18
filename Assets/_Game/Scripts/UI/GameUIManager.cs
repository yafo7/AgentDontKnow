using UnityEngine;
using TMPro;
using UnityEngine.UI;
using System.Collections;
using System.Collections.Generic;

public class GameUIManager : MonoBehaviour
{
    public static GameUIManager Instance;

    [Header("=== 1. 顶层流程 (Flow Layers) ===")]
    public GameObject Panel_Briefing; // 1_Panel_Briefing
    public GameObject Panel_MainHub;  // 2_Panel_Main_Hub
    public GameObject Panel_Ending;   // 3_Panel_Ending

    [Header("=== 2. Hub 层级 (Home Layer) ===")]
    public GameObject Layer_Hub_Home;      
    public GameObject Layer_Mode_Search;      
    public GameObject Layer_Mode_Interrogate; 
    public GameObject Layer_Mode_Deduce;      

    [Header("=== 3. 全局悬浮 UI ===")]
    public InventoryDrawer InventoryDrawerController; 

    [Header("=== 4. 按钮绑定 ===")]
    public Button Btn_StartMission; // Briefing页的开始按钮

    public Button Btn_Entry_Search;
    public Button Btn_Entry_Talk;     
    public Button Btn_Entry_Think;    

    public Button Btn_Back_Search;
    public Button Btn_Back_Talk;
    public Button Btn_Back_Think;

    [Header("=== 5. 核心组件 ===")]
    public Transform LogContent;
    public GameObject TextPrefab;
    public ScrollRect LogScrollView;
    
    public Transform ContactListRoot; 
    public GameObject ContactButtonPrefab;
    
    public Transform InventoryRoot; 
    public GameObject ClueCardPrefab;
    
    public TMP_InputField PlayerInput;
    public Button SubmitChatBtn;     
    public Button ExecuteSynthesisBtn; 

    [Header("Briefing Specifics")]
    // [新增] 专门用于 Briefing 界面显示剧情的文本框
    // 请在 Unity Inspector 中把 1_Panel_Briefing 下显示的那个 Text 拖进去
    public TMP_Text BriefingText; 

    [Header("Dashboard")]
    public TMP_Text MissionTitleText;
    public TMP_Text MissionDescText;

    // --- 内部状态 ---
    public enum HubState { Home, Search, Interrogate, Deduce }
    public HubState CurrentState = HubState.Home;

    private List<ClueData> selectedClues = new List<ClueData>();
    private Dictionary<string, GameObject> cardMap = new Dictionary<string, GameObject>();

    private string[] agentSillyComments = new string[] {
        "“哇！这个看起来...完全不能吃呢。”",
        "“已记录。数据分类：‘人类的奇怪收藏’。”",
        "“根据我的计算，这个物品的致死率是 0.001%。如果你把它吞下去的话。”",
        "“长官，您确定这也是证据吗？它看起来只是个垃圾。”"
    };

    void Awake()
    {
        Instance = this;

        // 1. 流程开始
        if (Btn_StartMission) 
        {
            Btn_StartMission.onClick.AddListener(StartGameFlow);
            // [关键修改] 初始状态：禁用按钮！
            Btn_StartMission.interactable = false; 
        }

        // 2. Hub 入口
        if (Btn_Entry_Search) Btn_Entry_Search.onClick.AddListener(() => EnterSpecificMode(HubState.Search));
        if (Btn_Entry_Talk)   Btn_Entry_Talk.onClick.AddListener(() => EnterSpecificMode(HubState.Interrogate));
        if (Btn_Entry_Think)  Btn_Entry_Think.onClick.AddListener(() => EnterSpecificMode(HubState.Deduce));

        // 3. 返回按钮
        if (Btn_Back_Search) Btn_Back_Search.onClick.AddListener(BackToHub);
        if (Btn_Back_Talk)   Btn_Back_Talk.onClick.AddListener(BackToHub);
        if (Btn_Back_Think)  Btn_Back_Think.onClick.AddListener(BackToHub);

        // 4. 功能按钮
        if (SubmitChatBtn) SubmitChatBtn.onClick.AddListener(OnSubmitChat);
        if (ExecuteSynthesisBtn) ExecuteSynthesisBtn.onClick.AddListener(OnExecuteSynthesis);
    }

    void Start()
    {
        ShowBriefing();
        
        // 确保背包关闭
        if(InventoryDrawerController) InventoryDrawerController.ForceClose();

        // [关键修改] 订阅 WorldManager 的生成完成事件
        if (WorldManagerAgent.Instance != null)
        {
            WorldManagerAgent.Instance.OnGenerationFinished += OnWorldReady;
        }
        else
        {
            UpdateLoadingStatus("错误：未找到世界管理器");
        }
    }

    void OnDestroy()
    {
        // 养成好习惯，销毁时取消订阅
        if (WorldManagerAgent.Instance != null)
        {
            WorldManagerAgent.Instance.OnGenerationFinished -= OnWorldReady;
        }
    }

    // --- 加载逻辑 ---

    // 供 WorldManager 调用显示进度
    public void UpdateLoadingStatus(string status)
    {
        if (BriefingText) BriefingText.text = $"[SYSTEM]: {status}...";
    }

    // [核心] 当 AI 生成完毕后被调用
    void OnWorldReady(string title, string storyBackground)
    {
        // 1. 更新 Briefing 页面的剧情文本
        if (BriefingText) BriefingText.text = $"【档案编号 X-99】\n\n{storyBackground}\n\n[指令]: 点击下方按钮接入神经网路。";
        
        // 2. 更新游戏内的 Dashboard (可选)
        UpdateMissionDisplay(title, storyBackground);

        // 3. 解锁开始按钮
        if (Btn_StartMission)
        {
            Btn_StartMission.interactable = true;
            // 如果按钮下有 Text 子物体，可以改个颜色或者文字
            var btnText = Btn_StartMission.GetComponentInChildren<TMP_Text>();
            if (btnText) btnText.text = ">>> 接入系统 <<<";
        }
    }

    // --- 流程控制 ---

    public void ShowBriefing()
    {
        if(Panel_Briefing) Panel_Briefing.SetActive(true);
        if(Panel_MainHub) Panel_MainHub.SetActive(false);
        if(Panel_Ending) Panel_Ending.SetActive(false);
    }

    public void StartGameFlow()
    {
        if(Panel_Briefing) Panel_Briefing.SetActive(false);
        if(Panel_MainHub) Panel_MainHub.SetActive(true);
        
        BackToHub();
    }

    // --- 核心状态机逻辑 (Hub/Back) ---

    public void BackToHub()
    {
        CurrentState = HubState.Home;

        if(Layer_Hub_Home) Layer_Hub_Home.SetActive(true);
        
        if(Layer_Mode_Search) Layer_Mode_Search.SetActive(false);
        if(Layer_Mode_Interrogate) Layer_Mode_Interrogate.SetActive(false);
        if(Layer_Mode_Deduce) Layer_Mode_Deduce.SetActive(false);

        if(InventoryDrawerController) InventoryDrawerController.ForceClose();
        ClearSelection();
        
        AddLog("【系统】已中断连接，返回基地。", "#AAAAAA");
    }

    public void EnterSpecificMode(HubState mode)
    {
        CurrentState = mode;

        if(Layer_Hub_Home) Layer_Hub_Home.SetActive(false);

        if(Layer_Mode_Search) Layer_Mode_Search.SetActive(false);
        if(Layer_Mode_Interrogate) Layer_Mode_Interrogate.SetActive(false);
        if(Layer_Mode_Deduce) Layer_Mode_Deduce.SetActive(false);

        switch (mode)
        {
            case HubState.Search:
                if(Layer_Mode_Search) Layer_Mode_Search.SetActive(true);
                AddLog("【系统】已接入现场监控...", "#00FFFF");
                break;

            case HubState.Interrogate:
                if(Layer_Mode_Interrogate) Layer_Mode_Interrogate.SetActive(true);
                AddLog("【系统】加密通讯线路已建立。", "#00FFFF");
                break;

            case HubState.Deduce:
                if(Layer_Mode_Deduce) Layer_Mode_Deduce.SetActive(true);
                AddLog("【系统】思维逻辑模块启动。", "#00FF00");
                break;
        }

        if(InventoryDrawerController) InventoryDrawerController.ForceClose();
    }

    // --- 线索点击 & 辅助方法 (保持不变) ---
    public void OnClueCardClicked(ClueData clue)
    {
        switch (CurrentState)
        {
            case HubState.Home:
                string sillyComment = agentSillyComments[Random.Range(0, agentSillyComments.Length)];
                AddLog($"你向 Agent 展示了 [{clue.Name}]...", "#FFFF00");
                AddLog($"Agent: {sillyComment}", "#00FF00");
                break;

            case HubState.Search:
                AddLog($"=== 物品详情: {clue.Name} ===", "#FFFFFF");
                AddLog($"{clue.Description}", "#AAAAAA");
                break;

            case HubState.Interrogate:
                if (GameplayManager.Instance.CurrentTarget != null)
                    GameplayManager.Instance.PresentClueToCurrentTarget(clue);
                else
                    AddLog("【提示】请先连接一个目标再出示。", "#FF0000");
                break;

            case HubState.Deduce:
                if (selectedClues.Contains(clue)) {
                    selectedClues.Remove(clue);
                    UpdateCardOverlay(clue.ID, false);
                } else {
                    selectedClues.Add(clue);
                    UpdateCardOverlay(clue.ID, true);
                }
                break;
        }
    }

    // ... (RefreshInventoryUI, AddLog, OnExecuteSynthesis 等保持原样) ...
    public void RefreshInventoryUI(List<ClueData> inventory)
    {
        if (InventoryRoot == null || ClueCardPrefab == null) return;
        foreach (Transform child in InventoryRoot) Destroy(child.gameObject);
        cardMap.Clear();
        foreach (var clue in inventory)
        {
            GameObject card = Instantiate(ClueCardPrefab, InventoryRoot);
            cardMap[clue.ID] = card;
            TMP_Text text = card.GetComponentInChildren<TMP_Text>();
            if (text) text.text = clue.Name;
            UpdateCardOverlay(clue.ID, false);
            Button btn = card.GetComponent<Button>();
            if (btn) { var c = clue; btn.onClick.AddListener(() => OnClueCardClicked(c)); }
        }
    }

    void UpdateCardOverlay(string clueID, bool isSelected)
    {
        if (cardMap.ContainsKey(clueID)) {
            Transform overlay = cardMap[clueID].transform.Find("SelectionOverlay");
            if (overlay) overlay.gameObject.SetActive(isSelected);
        }
    }

    void OnExecuteSynthesis()
    {
        if (selectedClues.Count < 2) {
            AddLog("【提示】至少需要选择 2 条线索。", "#FF0000");
            return;
        }
        AssistantAgent.Instance.SynthesizeClues(new List<ClueData>(selectedClues));
        ClearSelection();
    }

    void OnSubmitChat()
    {
        string content = PlayerInput.text;
        if (string.IsNullOrWhiteSpace(content)) return;
        GameplayManager.Instance.HandlePlayerInput(content);
        PlayerInput.text = "";
        PlayerInput.ActivateInputField();
    }

    void ClearSelection()
    {
        selectedClues.Clear();
        foreach (var kvp in cardMap) UpdateCardOverlay(kvp.Key, false);
    }
    
    public void GenerateContactButtons(List<NPCProfile> npcs) {
        foreach (Transform child in ContactListRoot) Destroy(child.gameObject);
        foreach (var npc in npcs) {
            GameObject btnObj = Instantiate(ContactButtonPrefab, ContactListRoot);
            TMP_Text btnText = btnObj.GetComponentInChildren<TMP_Text>();
            if (btnText) btnText.text = $"{npc.Name}\n<size=70%>{npc.Identity}</size>";
            Button btn = btnObj.GetComponent<Button>();
            if (btn) { string id = npc.ID; btn.onClick.AddListener(() => GameplayManager.Instance.SwitchConnection(id)); }
        }
    }

    public void AddLog(string text, string color = "white") {
        if (!TextPrefab) return;
        GameObject newLog = Instantiate(TextPrefab, LogContent);
        newLog.GetComponent<TMP_Text>().text = $"<color={color}>{text}</color>";
        StartCoroutine(AutoScroll());
    }

    IEnumerator AutoScroll() {
        yield return new WaitForEndOfFrame();
        LayoutRebuilder.ForceRebuildLayoutImmediate(LogContent.GetComponent<RectTransform>());
        yield return new WaitForEndOfFrame();
        LogScrollView.velocity = Vector2.zero;
        LogScrollView.verticalNormalizedPosition = 0f;
    }

    public void UpdateMissionDisplay(string title, string desc) {
        if (MissionTitleText) MissionTitleText.text = $"【当前任务】\n{title}";
        if (MissionDescText) MissionDescText.text = desc;
    }
}