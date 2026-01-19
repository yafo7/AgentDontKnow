using UnityEngine;
using TMPro;
using UnityEngine.UI;
using System.Collections;
using System.Collections.Generic;

public class GameUIManager : MonoBehaviour
{
    public static GameUIManager Instance;

    [Header("=== 1. 顶层流程 (Flow Layers) ===")]
    public GameObject Panel_StartMenu; 
    public GameObject Panel_Briefing;  
    public GameObject Panel_MainHub;   
    public GameObject Panel_Ending;    

    [Header("=== 2. Hub 层级 (Home Layer) ===")]
    public GameObject Layer_Hub_Home;      
    public GameObject Layer_Mode_Search;      
    public GameObject Layer_Mode_Interrogate; 
    public GameObject Layer_Mode_Deduce;      

    [Header("=== 3. 全局悬浮 UI ===")]
    public InventoryDrawer InventoryDrawerController; 

    [Header("=== 4. 按钮绑定 ===")]
    public Button Btn_StartMission; // 位于 2_State_CaseFile 中的开始按钮

    // [删除] 原来的 Btn_Entry_Search 等按钮引用已移除
    // 因为现在由 HomeController 接管了
    
    // 返回按钮依然保留，因为它们位于各个子 Layer 中，属于全局管理的范畴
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
    public BriefingController BriefingController; 

    [Header("Dashboard")]
    public TMP_Text MissionTitleText;
    public TMP_Text MissionDescText;

    // --- 内部状态 ---
    public enum HubState { Home, Search, Interrogate, Deduce }
    public HubState CurrentState = HubState.Home;

    private List<ClueData> selectedClues = new List<ClueData>();
    private Dictionary<string, GameObject> cardMap = new Dictionary<string, GameObject>();

    // Agent 吐槽仍然保留，用于 ClueCard 点击时的反馈
    private string[] agentSillyComments = new string[] {
        "“哇！这个看起来...完全不能吃呢。”",
        "“已记录。数据分类：‘人类的奇怪收藏’。”",
        "“根据我的计算，这个物品的致死率是 0.001%。如果你把它吞下去的话。”",
        "“长官，您确定这也是证据吗？它看起来只是个垃圾。”"
    };

    void Awake()
    {
        Instance = this;

        // 1. 流程开始按钮
        if (Btn_StartMission) 
        {
            Btn_StartMission.onClick.AddListener(StartGameFlow);
            Btn_StartMission.interactable = false; 
        }

        // [删除] 移除了 Btn_Entry_xxx 的绑定代码
        // 现在这些绑定逻辑在 HomeController.Start() 里

        // 2. 返回按钮
        if (Btn_Back_Search) Btn_Back_Search.onClick.AddListener(BackToHub);
        if (Btn_Back_Talk)   Btn_Back_Talk.onClick.AddListener(BackToHub);
        if (Btn_Back_Think)  Btn_Back_Think.onClick.AddListener(BackToHub);

        // 3. 功能按钮
        if (SubmitChatBtn) SubmitChatBtn.onClick.AddListener(OnSubmitChat);
        if (ExecuteSynthesisBtn) ExecuteSynthesisBtn.onClick.AddListener(OnExecuteSynthesis);
    }

    void Start()
    {
        if (Panel_StartMenu) Panel_StartMenu.SetActive(true);
        if (Panel_Briefing) Panel_Briefing.SetActive(false);
        if (Panel_MainHub) Panel_MainHub.SetActive(false);
        if (Panel_Ending) Panel_Ending.SetActive(false);
        
        if(InventoryDrawerController) InventoryDrawerController.ForceClose();

        if (WorldManagerAgent.Instance != null)
        {
            WorldManagerAgent.Instance.OnGenerationFinished += OnWorldReady;
        }
    }

    void OnDestroy()
    {
        if (WorldManagerAgent.Instance != null)
        {
            WorldManagerAgent.Instance.OnGenerationFinished -= OnWorldReady;
        }
    }

    public void UpdateLoadingStatus(string status)
    {
        Debug.Log($"[SYSTEM LOADING]: {status}");
    }

    void OnWorldReady(string title, string storyBackground)
    {
        if (BriefingController) BriefingController.StartBriefingSequence(title, storyBackground);
        UpdateMissionDisplay(title, storyBackground);

        if (Panel_StartMenu) Panel_StartMenu.SetActive(false);
        if (Panel_Briefing) Panel_Briefing.SetActive(true);

        if (Btn_StartMission)
        {
            Btn_StartMission.interactable = true;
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

    public void BackToHub()
    {
        CurrentState = HubState.Home;

        if(Layer_Hub_Home) Layer_Hub_Home.SetActive(true);
        
        if(Layer_Mode_Search) Layer_Mode_Search.SetActive(false);
        if(Layer_Mode_Interrogate) Layer_Mode_Interrogate.SetActive(false);
        if(Layer_Mode_Deduce) Layer_Mode_Deduce.SetActive(false);

        if(InventoryDrawerController) InventoryDrawerController.ForceClose();
        ClearSelection();
        
        // 可以在这里调用 HomeController 更新状态，例如:
        // Layer_Hub_Home.GetComponent<HomeController>().AgentSay("欢迎回来，长官。");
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

    // --- 辅助方法 (保持不变) ---
    public void OnClueCardClicked(ClueData clue)
    {
        // 只有在非 Home 模式下才处理点击（Home 模式下点击可能是为了看大图，后续可扩展）
        switch (CurrentState)
        {
            case HubState.Search:
                AddLog($"=== 物品详情: {clue.Name} ===", "#FFFFFF");
                AddLog($"{clue.Description}", "#AAAAAA");
                break;
            case HubState.Interrogate:
                if (GameplayManager.Instance.CurrentTarget != null)
                    GameplayManager.Instance.PresentClueToCurrentTarget(clue);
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