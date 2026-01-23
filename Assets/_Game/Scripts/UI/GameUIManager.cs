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

    [Header("=== 3. 问询模式专用控制器 ===")]
    public InterrogationLayerController InterrogationController; 

    [Header("=== 4. 时间系统 ===")]
    public int MaxAP = 2;               
    public TMP_Text Text_DayCount;      
    public TMP_Text Text_APCount;       
    public GameObject Panel_DayTransition; 
    public TMP_Text Text_TransitionDay;    
    
    [Header("=== 5. Home 入口按钮 ===")]
    public Button Btn_Open_Search;
    public Button Btn_Open_Interrogate;
    public Button Btn_Open_Deduce;
    
    // 结局按钮引用
    public Button Btn_StartEnding; 

    [Header("=== 6. 全局悬浮 UI ===")]
    public InventoryDrawer InventoryDrawerController; 

    [Header("=== 7. 其他按钮绑定 ===")]
    public Button Btn_StartMission; 

    public Button Btn_Back_Search;
    public Button Btn_Back_Talk; 
    public Button Btn_Back_Think; 

    [Header("=== 8. 核心组件 ===")]
    public Transform LogContent;
    public GameObject TextPrefab;
    public ScrollRect LogScrollView;
    
    public Transform ContactListRoot; 
    public GameObject ContactButtonPrefab;
    
    public Transform InventoryRoot; 
    public GameObject ClueCardPrefab;
    
    public TMP_InputField PlayerInput;
    public Button SubmitChatBtn;     

    [Header("Briefing Specifics")]
    public BriefingController BriefingController; 

    [Header("Dashboard (用于显示NPC状态)")]
    // 拖入 Dashboard 里的 Title 文本 (显示身份+心理)
    public TMP_Text MissionTitleText; 
    // 拖入 Dashboard 里的 Desc 文本 (显示证词)
    public TMP_Text MissionDescText;  

    // --- 内部状态 ---
    public enum HubState { Home, Search, Interrogate, Deduce }
    public HubState CurrentState = HubState.Home;

    private int _currentDay = 1;
    private int _currentAP = 2;

    void Awake()
    {
        Instance = this;

        if (Btn_StartMission) 
        {
            Btn_StartMission.onClick.AddListener(StartGameFlow);
            Btn_StartMission.interactable = false; 
        }

        if (Btn_Back_Search) Btn_Back_Search.onClick.AddListener(BackToHub);
        if (Btn_Back_Talk)   Btn_Back_Talk.onClick.AddListener(BackToHub);
        if (Btn_Back_Think)  Btn_Back_Think.onClick.AddListener(BackToHub);

        // 自动绑定入口按钮 (含防抖)
        if (Btn_Open_Search)      Btn_Open_Search.onClick.AddListener(() => EnterSpecificMode(HubState.Search));
        if (Btn_Open_Interrogate) Btn_Open_Interrogate.onClick.AddListener(() => EnterSpecificMode(HubState.Interrogate));
        if (Btn_Open_Deduce)      Btn_Open_Deduce.onClick.AddListener(() => EnterSpecificMode(HubState.Deduce));

        if (SubmitChatBtn) SubmitChatBtn.onClick.AddListener(OnSubmitChat);
    }

    void Start()
    {
        if (Panel_StartMenu) Panel_StartMenu.SetActive(true);
        if (Panel_Briefing) Panel_Briefing.SetActive(false);
        if (Panel_MainHub) Panel_MainHub.SetActive(false);
        if (Panel_Ending) Panel_Ending.SetActive(false);
        if (Panel_DayTransition) Panel_DayTransition.SetActive(false);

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

    public void StartGameFlow()
    {
        if(Panel_Briefing) Panel_Briefing.SetActive(false);
        if(Panel_MainHub) Panel_MainHub.SetActive(true);
        
        _currentDay = 1;
        _currentAP = MaxAP;
        
        BackToHub(); 
        RefreshHomeState(); 
    }

    public void BackToHub()
    {
        if (CurrentState == HubState.Deduce && _currentAP <= 0)
        {
            StartCoroutine(Routine_NextDay());
            return; 
        }

        CurrentState = HubState.Home;

        if(Layer_Hub_Home) Layer_Hub_Home.SetActive(true);
        
        if(Layer_Mode_Search) Layer_Mode_Search.SetActive(false);
        if(Layer_Mode_Interrogate) Layer_Mode_Interrogate.SetActive(false);
        if(Layer_Mode_Deduce) Layer_Mode_Deduce.SetActive(false);

        if(InventoryDrawerController) InventoryDrawerController.ForceClose();

        RefreshHomeState();
    }

    void RefreshHomeState()
    {
        if (Text_DayCount) Text_DayCount.text = $"Day {_currentDay}";
        if (Text_APCount)  Text_APCount.text = $"行动点数: {_currentAP} / {MaxAP}";

        bool canAct = _currentAP > 0;
        
        if(Btn_Open_Search) Btn_Open_Search.interactable = canAct;
        if(Btn_Open_Interrogate) Btn_Open_Interrogate.interactable = canAct;
        if(Btn_Open_Deduce) Btn_Open_Deduce.interactable = true;

        if (Btn_StartEnding)
        {
            Btn_StartEnding.gameObject.SetActive(_currentDay >= 4);
        }
    }

    public void EnterSpecificMode(HubState mode)
    {
        if (CurrentState == mode) return;

        if (mode == HubState.Search || mode == HubState.Interrogate)
        {
            if (_currentAP > 0)
            {
                _currentAP--; 
            }
            else
            {
                Debug.LogWarning("行动点不足，无法行动！");
                return; 
            }
        }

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
                if(Layer_Mode_Interrogate) 
                {
                    Layer_Mode_Interrogate.SetActive(true);
                    if(InterrogationController) InterrogationController.ShowSelectionPanel();
                }
                AddLog("【系统】加密通讯线路已建立。", "#00FFFF");
                break;

            case HubState.Deduce:
                if(Layer_Mode_Deduce) 
                {
                    Layer_Mode_Deduce.SetActive(true);
                    var controller = Layer_Mode_Deduce.GetComponent<DeductionPanelController>();
                    if (controller) controller.OpenPanel();
                }
                AddLog("【系统】思维逻辑模块启动。", "#00FF00");
                break;
        }

        if(InventoryDrawerController) InventoryDrawerController.ForceClose();
        
        if (Text_APCount) Text_APCount.text = $"行动点数: {_currentAP} / {MaxAP}";
    }

    IEnumerator Routine_NextDay()
    {
        if (Panel_DayTransition) 
        {
            Panel_DayTransition.SetActive(true);
            if(Text_TransitionDay) Text_TransitionDay.text = $"Day {_currentDay + 1}";
        }

        _currentDay++;
        _currentAP = MaxAP;

        yield return new WaitForSeconds(2.0f);

        if (Panel_DayTransition) Panel_DayTransition.SetActive(false);
        
        CurrentState = HubState.Home;
        if(Layer_Hub_Home) Layer_Hub_Home.SetActive(true);
        if(Layer_Mode_Deduce) Layer_Mode_Deduce.SetActive(false); 
        
        RefreshHomeState(); 
        
        AddLog($"【系统】日期变更。当前为 Day {_currentDay}。", "#FFFF00");
    }

    // ========================================================================
    // [核心修改] Dashboard 更新逻辑
    // ========================================================================
    
    // 【新增】供外部调用的实时刷新接口
    // 你可以在 NPCAgent.cs 或 GameplayManager.cs 中调用它来实时刷新 UI
    public void RefreshCurrentTargetDashboard()
    {
        if (GameplayManager.Instance != null && GameplayManager.Instance.CurrentTarget != null)
        {
            UpdateNPCDashboard(GameplayManager.Instance.CurrentTarget.Profile.ID);
        }
    }

    public void UpdateNPCDashboard(string npcID)
    {
        if (WorldSimSystem.Instance == null) return;

        // 1. 查找 NPC 数据
        var npcData = WorldSimSystem.Instance.CurrentData.World.ActiveNPCs.Find(x => x.ID == npcID);
        
        if (npcData == null)
        {
            Debug.LogError($"找不到 ID 为 {npcID} 的 NPC 数据");
            return;
        }

        // 2. 更新 TMP 1 (Title): 身份信息 + 心理状态
        if (MissionTitleText)
        {
            string psychState = "平稳"; 
            if (npcData.DisclosureStage == 1) psychState = "警惕"; 
            else if (npcData.DisclosureStage >= 2) psychState = "动摇 / 破防";

            MissionTitleText.text = $"<color=black>身份: {npcData.Identity}\n心理状态: {psychState}</color>";
        }

        // 3. 更新 TMP 2 (Desc): 证词 (L1 或 L2)，全黑色
        if (MissionDescText)
        {
            string testimonyContent = "（暂无有效供词）";

            // 优先显示高级证词 L2
            if (npcData.DisclosureStage >= 2 && !string.IsNullOrEmpty(npcData.Testimony_L2))
            {
                testimonyContent = $"【核心证词】\n{npcData.Testimony_L2}";
            }
            // 其次显示初级证词 L1
            else if (npcData.DisclosureStage >= 1 && !string.IsNullOrEmpty(npcData.Testimony_L1))
            {
                testimonyContent = $"【初步供词】\n{npcData.Testimony_L1}";
            }

            MissionDescText.text = $"<color=black>{testimonyContent}</color>";
        }
    }

    // --- 辅助方法 ---
    public void OnClueCardClicked(ClueData clue)
    {
        switch (CurrentState)
        {
            case HubState.Search:
                AddLog($"=== 物品详情: {clue.Name} ===", "#FFFFFF");
                AddLog($"{clue.Description}", "#AAAAAA");
                break;
            case HubState.Interrogate:
                if (GameplayManager.Instance.CurrentTarget != null)
                {
                    GameplayManager.Instance.PresentClueToCurrentTarget(clue);
                    
                    // 【核心】出示证物后，立即尝试刷新 Dashboard，以便实时显示心理状态变化
                    RefreshCurrentTargetDashboard();
                }
                break;
            case HubState.Deduce:
                AddLog($"[提示] 请将 {clue.Name} 拖入推理槽位。", "#CCCCCC");
                break;
        }
    }

    public void RefreshInventoryUI(List<ClueData> inventory)
    {
        if (InventoryRoot == null || ClueCardPrefab == null) return;
        foreach (Transform child in InventoryRoot) Destroy(child.gameObject);
        
        foreach (var clue in inventory)
        {
            GameObject card = Instantiate(ClueCardPrefab, InventoryRoot);
            TMP_Text text = card.GetComponentInChildren<TMP_Text>();
            if (text) text.text = clue.Name;
            
            Button btn = card.GetComponent<Button>();
            if (btn) { var c = clue; btn.onClick.AddListener(() => OnClueCardClicked(c)); }
        }
    }

    void OnSubmitChat()
    {
        string content = PlayerInput.text;
        if (string.IsNullOrWhiteSpace(content)) return;
        GameplayManager.Instance.HandlePlayerInput(content);
        
        // 【核心】发送聊天后，也尝试刷新 Dashboard (万一对话导致了状态变更)
        RefreshCurrentTargetDashboard();
        
        PlayerInput.text = "";
        PlayerInput.ActivateInputField();
    }
    
    // 生成 NPC 按钮
    public void GenerateContactButtons(List<NPCProfile> npcs) {
        foreach (Transform child in ContactListRoot) Destroy(child.gameObject);
        foreach (var npc in npcs) {
            if (string.IsNullOrEmpty(npc.ID)) continue;

            GameObject btnObj = Instantiate(ContactButtonPrefab, ContactListRoot);
            TMP_Text btnText = btnObj.GetComponentInChildren<TMP_Text>();
            if (btnText) btnText.text = npc.Name; 
            
            Button btn = btnObj.GetComponent<Button>();
            if (btn) { 
                string id = npc.ID; 
                btn.onClick.AddListener(() => {
                    GameplayManager.Instance.SwitchConnection(id);
                    // 刷新 Dashboard
                    UpdateNPCDashboard(id);
                    if(InterrogationController) InterrogationController.EnterInterrogationRoom();
                }); 
            }
        }
    }

    public void AddLog(string text, string color = "white") {
        if (!TextPrefab) return;
        GameObject newLog = Instantiate(TextPrefab, LogContent);
        newLog.GetComponent<TMP_Text>().text = $"<color={color}>{text}</color>";
        StartCoroutine(AutoScroll());
    }

    IEnumerator AutoScroll()
    {
        yield return new WaitForEndOfFrame();
        if(LogContent) LayoutRebuilder.ForceRebuildLayoutImmediate(LogContent.GetComponent<RectTransform>());
        yield return new WaitForEndOfFrame();
        if(LogScrollView) {
            LogScrollView.velocity = Vector2.zero;
            LogScrollView.verticalNormalizedPosition = 0f;
        }
    }
}