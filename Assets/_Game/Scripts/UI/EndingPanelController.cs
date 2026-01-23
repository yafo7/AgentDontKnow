using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections.Generic;

public class EndingPanelController : MonoBehaviour
{
    // [修改] 废弃全局引用，改为运行时动态获取
    // [Header("=== UI 文本容器 ===")]
    // public TMP_Text Text_Agent;         
    // public Button Btn_Confirm;          
    public TMP_Text Text_FinalResult; // 这个如果是独立的结算界面，保留即可
    
    // [新增] 运行时动态获取的当前组件
    private TMP_Text _currentAgentText;
    private Button _currentConfirmBtn;

    [Header("=== 阶段容器 ===")]
    public GameObject Panel_Q1_Sequence; 
    public GameObject Panel_Q2_Lie;      
    public GameObject Panel_Q3_Motive;   
    public GameObject Panel_Q4_Proof;    
    public GameObject Panel_Q5_Killer;   
    public GameObject Panel_FinalResult; 

    [Header("=== Q1 ===")]
    public LogicDropSlot Q1_Slot_Before;
    public LogicDropSlot Q1_Slot_During;
    public LogicDropSlot Q1_Slot_After;
    public Transform Q1_SourceArea; 

    [Header("=== Q2-Q4 ===")]
    public LogicDropSlot Q2_Slot;
    public LogicDropSlot Q3_Slot;
    public LogicDropSlot Q4_Slot;
    public Transform InventorySourceArea; 

    [Header("=== Q5 ===")]
    public LogicDropSlot Q5_Slot_Arrest;   
    public Transform Q5_SourceArea;        

    [Header("=== 资源引用 ===")]
    public GameObject DraggablePrefab;   
    public Transform DragLayer;          
    public GameObject MainUI_LayerHome;  

    private int currentStage = 1;
    private string selectedKillerID = "";

    // 答案记录
    private bool ans_Q1_Correct = false;
    private bool ans_Q2_Correct = false;
    private bool ans_Q3_Correct = false;
    private bool ans_Q4_Correct = false; 
    private bool ans_Q5_Correct = false; 

    void Start()
    {
        // [修改] 这里的绑定移到 ShowStage 里动态绑定
        // if(Btn_Confirm) Btn_Confirm.onClick.AddListener(OnConfirmClicked);
    }
    
    public void StartEndingSequence()
    {
        gameObject.SetActive(true);
        if(MainUI_LayerHome) MainUI_LayerHome.SetActive(false);
        // [修改] 不再控制全局 Text 显隐，而是控制 Panel
        // if(Text_Agent) Text_Agent.gameObject.SetActive(true);
        if(Panel_FinalResult) Panel_FinalResult.SetActive(false);

        currentStage = 1;
        ShowStage(1);
    }

    void ShowStage(int stage)
    {
        // 1. 显隐控制
        if(Panel_Q1_Sequence) Panel_Q1_Sequence.SetActive(false);
        if(Panel_Q2_Lie) Panel_Q2_Lie.SetActive(false);
        if(Panel_Q3_Motive) Panel_Q3_Motive.SetActive(false);
        if(Panel_Q4_Proof) Panel_Q4_Proof.SetActive(false);
        if(Panel_Q5_Killer) Panel_Q5_Killer.SetActive(false);
        if(Panel_FinalResult) Panel_FinalResult.SetActive(false);
        
        // 2. 清理区域 & 挂载接收器
        PrepareSourceArea(Q1_SourceArea);
        PrepareSourceArea(InventorySourceArea);
        PrepareSourceArea(Q5_SourceArea);

        // 3. 处理公共区显隐
        if (InventorySourceArea != null) InventorySourceArea.gameObject.SetActive(stage >= 2 && stage <= 4);

        // 4. 重置槽位
        ResetSlotSafely(Q1_Slot_Before); ResetSlotSafely(Q1_Slot_During); ResetSlotSafely(Q1_Slot_After);
        ResetSlotSafely(Q2_Slot); ResetSlotSafely(Q3_Slot); ResetSlotSafely(Q4_Slot); ResetSlotSafely(Q5_Slot_Arrest);

        GameObject currentPanel = null;
        string questionText = "";

        switch (stage)
        {
            case 1: 
                currentPanel = Panel_Q1_Sequence;
                questionText = "Agent: <b>Q1. 还原时间线</b>\n\n案发当日，真正发生的行为顺序是？";
                GenerateNPC_Draggables(Q1_SourceArea);
                break;
            case 2: 
                currentPanel = Panel_Q2_Lie;
                questionText = "Agent: <b>Q2. 识破谎言</b>\n\n哪一份证词不可能成立？";
                GenerateInventory_Draggables(InventorySourceArea, LogicItemType.Testimony);
                break;
            case 3: 
                currentPanel = Panel_Q3_Motive;
                questionText = "Agent: <b>Q3. 锁定杀机</b>\n\n唯一成立的杀人动机是？";
                GenerateInventory_Draggables(InventorySourceArea, LogicItemType.Motive);
                break;
            case 4: 
                currentPanel = Panel_Q4_Proof;
                questionText = "Agent: <b>Q4. 呈堂证供</b>\n\n让凶手无路可退的铁证是？";
                GenerateInventory_Draggables(InventorySourceArea, LogicItemType.Clue);
                break;
            case 5: 
                currentPanel = Panel_Q5_Killer;
                questionText = "Agent: <b>Q5. 最后的裁决</b>\n\n请将罪犯拖入【逮捕栏】。";
                GenerateNPC_Draggables(Q5_SourceArea);
                break;
            case 6: 
                CalculateAndShowEnding();
                return; // 结束阶段不需要后续的组件查找逻辑
        }

        // =======================================================
        // 【核心修改】动态查找并初始化当前 Panel 内的组件
        // =======================================================
        if (currentPanel != null)
        {
            currentPanel.SetActive(true);

            // 1. 查找文本框 (假设名字叫 "Text_Agent" 或 "InfoArea/Text_Agent")
            Transform textTrans = currentPanel.transform.Find("Text_Agent"); 
            if (textTrans == null) textTrans = currentPanel.transform.Find("InfoArea/Text_Agent"); // 备用路径
            
            if (textTrans != null)
            {
                _currentAgentText = textTrans.GetComponent<TMP_Text>();
                _currentAgentText.text = questionText;
            }
            else
            {
                Debug.LogError($"在 {currentPanel.name} 下找不到 Text_Agent 组件！");
            }

            // 2. 查找确认按钮 (假设名字叫 "Btn_Confirm")
            Transform btnTrans = currentPanel.transform.Find("Btn_Confirm");
            if (btnTrans != null)
            {
                _currentConfirmBtn = btnTrans.GetComponent<Button>();
                // 清除旧监听，绑定新监听
                _currentConfirmBtn.onClick.RemoveAllListeners();
                _currentConfirmBtn.onClick.AddListener(OnConfirmClicked);
                
                // 确保它是显示的
                _currentConfirmBtn.gameObject.SetActive(true);
            }
            else
            {
                Debug.LogError($"在 {currentPanel.name} 下找不到 Btn_Confirm 组件！");
            }
        }
    }

    // 物品归位逻辑
    public void ReturnItemToInventory(LogicDraggableItem item)
    {
        Transform target = null;
        if (currentStage == 1) target = Q1_SourceArea;
        else if (currentStage >= 2 && currentStage <= 4) target = InventorySourceArea;
        else if (currentStage == 5) target = Q5_SourceArea;

        if (target != null)
        {
            item.transform.SetParent(target);
            item.IsInSlot = false;
        }
    }

    void PrepareSourceArea(Transform area)
    {
        if (area == null) return;
        ClearChildren(area);
        if (area.GetComponent<EndingInventoryDropZone>() == null)
            area.gameObject.AddComponent<EndingInventoryDropZone>();
    }

    void OnConfirmClicked()
    {
        if (!ValidateCurrentStage()) 
        {
            // [修改] 使用当前动态获取的 Text 组件
            if (_currentAgentText != null)
            {
                string originalText = _currentAgentText.text;
                if (!originalText.Contains("请先完成"))
                    _currentAgentText.text = originalText + "\n<color=red>(Agent: 请先完成当前的推理填空，框内不能为空！)</color>";
            }
            return; 
        }
        RecordAnswer(currentStage); 
        currentStage++;
        ShowStage(currentStage);
    }

    bool ValidateCurrentStage()
    {
        switch (currentStage)
        {
            case 1: return CheckSlot(Q1_Slot_Before) && CheckSlot(Q1_Slot_During) && CheckSlot(Q1_Slot_After);
            case 2: return CheckSlot(Q2_Slot);
            case 3: return CheckSlot(Q3_Slot);
            case 4: return CheckSlot(Q4_Slot);
            case 5: return CheckSlot(Q5_Slot_Arrest);
        }
        return true;
    }
    
    bool CheckSlot(LogicDropSlot slot) { return slot != null && slot.CurrentItem != null && slot.transform.childCount > 0; }

    void RecordAnswer(int stage)
    {
        if (WorldSimSystem.Instance == null) return;
        var truth = WorldSimSystem.Instance.CurrentData.CaseTruth;
        var npcs = WorldSimSystem.Instance.CurrentData.World.ActiveNPCs;

        switch (stage)
        {
            case 1: 
                string id_Type0 = npcs.Find(n => n.Type == NPCPersonalityType.Helper)?.ID;
                string id_Type1 = npcs.Find(n => n.Type == NPCPersonalityType.Stoic)?.ID;
                string id_Type2 = npcs.Find(n => n.Type == NPCPersonalityType.Deceptive)?.ID;
                bool p1 = Q1_Slot_Before.CurrentItem.ID == id_Type0;
                bool p2 = Q1_Slot_During.CurrentItem.ID == id_Type2;
                bool p3 = Q1_Slot_After.CurrentItem.ID == id_Type1;
                ans_Q1_Correct = (p1 && p2 && p3);
                break;
            case 2: ans_Q2_Correct = (Q2_Slot.CurrentItem.ID == truth.LieTestimonyID); break;
            case 3: ans_Q3_Correct = (Q3_Slot.CurrentItem.ID == truth.KillerMotiveID); break;
            case 4: ans_Q4_Correct = (Q4_Slot.CurrentItem.ID == truth.IroncladProofID); break;
            case 5: 
                if (Q5_Slot_Arrest.CurrentItem != null) selectedKillerID = Q5_Slot_Arrest.CurrentItem.ID;
                ans_Q5_Correct = (selectedKillerID == truth.TrueKillerID); 
                break;
        }
    }

    void CalculateAndShowEnding()
    {
        if(Panel_FinalResult) Panel_FinalResult.SetActive(true);
        // 这里不需要隐藏当前按钮，因为 Panel_Q5 已经整个隐藏了
        if(InventorySourceArea) InventorySourceArea.gameObject.SetActive(false);

        int endingID = 3; 
        if (!ans_Q5_Correct) endingID = 3; 
        else if (!ans_Q4_Correct) endingID = 1; 
        else if (ans_Q1_Correct && ans_Q2_Correct && ans_Q3_Correct) endingID = 0; 
        else endingID = 2; 

        GenerateEndingNarration(endingID);
    }

    void GenerateEndingNarration(int endingID)
    {
        if(Text_FinalResult) Text_FinalResult.text = "Agent: 正在整理最终结案报告...";
        
        var truth = WorldSimSystem.Instance.CurrentData.CaseTruth;
        string endingTitle = "";
        string endingDesc = "";

        switch(endingID)
        {
            case 0: endingTitle = "结局 0 [完美破案]"; endingDesc = "凶手伏法，逻辑链完美闭合。"; break;
            case 1: endingTitle = "结局 1 [无力的真相]"; endingDesc = "找到了凶手，但缺乏铁证。"; break;
            case 2: endingTitle = "结局 2 [迷雾中的正义]"; endingDesc = "凶手被抓，但推理过程存在漏洞。"; break;
            case 3: endingTitle = "结局 3 [错误的牺牲]"; endingDesc = "抓错了人，真凶逍遥法外。"; break;
        }

        string prompt = $@"
[TASK]
Write a short, dramatic ending narration (max 150 words) for a detective game.
User: Agent Data (You).
Outcome: {endingTitle}
Context: {endingDesc}
True Killer: {truth.TrueKillerID}

[OUTPUT]
Just the narration text in Chinese.
";
        DeepSeekService.Instance.SendRequest("You are the Narrator.", prompt, (response) => {
             if(Text_FinalResult) Text_FinalResult.text = $"<size=150%><b>{endingTitle}</b></size>\n\n<line-height=150%>{response}</line-height>";
        });
    }

    void GenerateNPC_Draggables(Transform root)
    {
        foreach(var npc in WorldSimSystem.Instance.CurrentData.World.ActiveNPCs)
            SpawnDraggable(new LogicItemData(npc.ID, npc.Name, npc.Identity, LogicItemType.Action), root);
    }

    void GenerateInventory_Draggables(Transform root, LogicItemType filterType)
    {
        var inventory = WorldSimSystem.Instance.CurrentData.Player.Inventory;
        foreach(var item in inventory)
        {
            bool show = false;
            LogicItemType myType = LogicItemType.Clue;
            if (item.ID.StartsWith("Syn_")) myType = item.Name.Contains("杀机") ? LogicItemType.Motive : LogicItemType.Action;
            if (filterType == LogicItemType.Clue && !item.ID.StartsWith("Syn_")) show = true;
            if (filterType == LogicItemType.Motive && myType == LogicItemType.Motive) show = true;
            if (show) SpawnDraggable(new LogicItemData(item.ID, item.Name, item.Description, myType), root);
        }
        if (filterType == LogicItemType.Testimony)
        {
            foreach(var npc in WorldSimSystem.Instance.CurrentData.World.ActiveNPCs)
            {
                if (!string.IsNullOrEmpty(npc.Testimony_L1)) SpawnDraggable(new LogicItemData(npc.ID+"_L1", npc.Name+"(L1)", npc.Testimony_L1, LogicItemType.Testimony), root);
                if (!string.IsNullOrEmpty(npc.Testimony_L2)) SpawnDraggable(new LogicItemData(npc.ID+"_L2", npc.Name+"(L2)", npc.Testimony_L2, LogicItemType.Testimony), root);
            }
        }
    }

    void SpawnDraggable(LogicItemData data, Transform parent)
    {
        if(DraggablePrefab == null) return;
        var obj = Instantiate(DraggablePrefab, parent);
        var item = obj.GetComponent<LogicDraggableItem>();
        if(item) {
            item.Setup(data, DragLayer, false);
            var group = obj.GetComponent<CanvasGroup>();
            if(group) group.blocksRaycasts = true;
        }
    }

    void ClearChildren(Transform t) { if(t) foreach(Transform child in t) Destroy(child.gameObject); }
    void ResetSlotSafely(LogicDropSlot slot) { if(slot) slot.ResetSlot(); }
}