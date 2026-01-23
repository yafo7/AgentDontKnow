using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections.Generic;

public class DeductionPanelController : MonoBehaviour
{
    [Header("=== 1. 顶部功能区 ===")]
    public Button Btn_Back;
    public TMP_Text Text_AgentThought;
    
    [Header("=== 2. 合成区域 ===")]
    public LogicDropSlot SlotA;
    public LogicDropSlot SlotB;
    public Transform ResultSlotRoot;
    public Button Btn_Analyze;
    public Button Btn_ClearResult;

    [Header("=== 3. 底部列表区 ===")]
    public Transform CluesArea;
    public Transform TestimoniesArea;
    public Transform InferenceArea;

    [Header("=== 4. 资源引用 ===")]
    public GameObject DraggablePrefab;
    public GameObject MainInventoryBtn; 
    public Transform DragLayer;

    private LogicItemData _currentResultData;

    void Start()
    {
        if(Btn_Back) Btn_Back.onClick.AddListener(ClosePanel);
        if(Btn_Analyze) Btn_Analyze.onClick.AddListener(StartAnalysis);
        if(Btn_ClearResult) Btn_ClearResult.onClick.AddListener(ClearResult);

        // 变量名修正
        if(SlotA) SlotA.DeductionController = this;
        if(SlotB) SlotB.DeductionController = this;
        
        SetupDropArea(CluesArea);
        SetupDropArea(TestimoniesArea);
        SetupDropArea(InferenceArea);

        if(Btn_ClearResult) Btn_ClearResult.gameObject.SetActive(false);
    }

    void SetupDropArea(Transform area)
    {
        if (area == null) return;
        var drop = area.GetComponent<LogicInventoryArea>();
        if (drop == null) drop = area.gameObject.AddComponent<LogicInventoryArea>();
        drop.Controller = this;
    }

    public void OpenPanel()
    {
        gameObject.SetActive(true);
        if (MainInventoryBtn) MainInventoryBtn.SetActive(false);

        // 【修复逻辑顺序】防止 UI 重复
        // 1. 先把槽位里的东西“踢”回下方区域
        ReturnSlotItemToInventory(SlotA);
        ReturnSlotItemToInventory(SlotB);

        // 2. 再统一刷新背包（RefreshInventory 会先 ClearChildren，把刚才踢回来的旧图标删掉，只生成最新的）
        RefreshInventory();
        
        ClearResult();
        
        UpdateAgentText("Agent: 拖拽线索进行合成，不想用了可以拖回背包。");
    }

    public void ClosePanel()
    {
        ReturnSlotItemToInventory(SlotA);
        ReturnSlotItemToInventory(SlotB);
        
        gameObject.SetActive(false);
        if (MainInventoryBtn) MainInventoryBtn.SetActive(true);
    }

    void ReturnSlotItemToInventory(LogicDropSlot slot)
    {
        if (slot == null || slot.transform.childCount == 0) return;
        
        var item = slot.transform.GetChild(0).GetComponent<LogicDraggableItem>();
        if (item != null)
        {
            ReturnItemToInventory(item);
        }
        slot.CurrentItem = null;
    }

    public void ReturnItemToInventory(LogicDraggableItem item)
    {
        Transform targetParent = null;

        switch (item.Data.Type)
        {
            case LogicItemType.Clue: targetParent = CluesArea; break;
            case LogicItemType.Testimony: targetParent = TestimoniesArea; break;
            case LogicItemType.Motive:
            case LogicItemType.Action: targetParent = InferenceArea; break;
        }

        if (targetParent != null)
        {
            item.transform.SetParent(targetParent);
            item.IsInSlot = false; 
            item.transform.localScale = Vector3.one;
            
            // 确保归位后射线开启，否则可能下次拖不动
            var group = item.GetComponent<CanvasGroup>();
            if(group) group.blocksRaycasts = true;
        }
        else
        {
            SafeDestroy(item.gameObject);
        }
    }

    void RefreshInventory()
    {
        ClearChildren(CluesArea);
        ClearChildren(TestimoniesArea);
        ClearChildren(InferenceArea);

        if (WorldSimSystem.Instance == null) return;

        HashSet<string> spawnedIDs = new HashSet<string>();

        // 1. 生成线索 & 推论 (保持不变)
        foreach (var clue in WorldSimSystem.Instance.CurrentData.Player.Inventory)
        {
            if (spawnedIDs.Contains(clue.ID)) continue;
            spawnedIDs.Add(clue.ID);

            bool isInference = clue.ID.StartsWith("Syn_");
            if (isInference)
            {
                LogicItemType type = clue.Name.Contains("杀机") ? LogicItemType.Motive : LogicItemType.Action;
                SpawnDraggable(new LogicItemData(clue.ID, clue.Name, clue.Description, type), InferenceArea);
            }
            else
            {
                SpawnDraggable(new LogicItemData(clue.ID, clue.Name, clue.Description, LogicItemType.Clue), CluesArea);
            }
        }

        // 2. 生成证词 (核心修改：互斥逻辑)
        foreach (var npc in WorldSimSystem.Instance.CurrentData.World.ActiveNPCs)
        {
            // === 修改开始 ===
            // 优先检查是否有 L2 (里/真心话)
            if (npc.DisclosureStage >= 2 && !string.IsNullOrEmpty(npc.Testimony_L2))
            {
                string id = npc.ID + "_L2";
                if (!spawnedIDs.Contains(id))
                {
                    spawnedIDs.Add(id);
                    // 只要显示了 L2，就不用再看 L1 了，直接处理下一个 NPC
                    SpawnDraggable(new LogicItemData(id, $"{npc.Name}\n(里)", npc.Testimony_L2, LogicItemType.Testimony), TestimoniesArea);
                }
            }
            // 如果没有 L2，再检查是否有 L1 (表/谎言)
            else if (npc.DisclosureStage >= 1 && !string.IsNullOrEmpty(npc.Testimony_L1))
            {
                string id = npc.ID + "_L1";
                if (!spawnedIDs.Contains(id))
                {
                    spawnedIDs.Add(id);
                    SpawnDraggable(new LogicItemData(id, $"{npc.Name}\n(表)", npc.Testimony_L1, LogicItemType.Testimony), TestimoniesArea);
                }
            }
            // === 修改结束 ===
        }
    }

    void SpawnDraggable(LogicItemData data, Transform parent)
    {
        if (DraggablePrefab == null || parent == null) return;
        var obj = Instantiate(DraggablePrefab, parent);
        var item = obj.GetComponent<LogicDraggableItem>();
        if(item) item.Setup(data, DragLayer, false); 
    }

    void StartAnalysis()
    {
        var itemA = SlotA.GetComponentInChildren<LogicDraggableItem>();
        var itemB = SlotB.GetComponentInChildren<LogicDraggableItem>();

        if (itemA == null || itemB == null)
        {
            UpdateAgentText("Agent: 请放入两个条件！");
            return;
        }

        UpdateAgentText("Agent: 正在构建逻辑链...");
        if(Btn_Analyze) Btn_Analyze.interactable = false;

        if (DeductionManager.Instance == null)
        {
            Debug.LogError("场景中缺少 [GameManager] 物体或 DeductionManager 组件！");
            return;
        }

        DeductionManager.Instance.AnalyzeInputs(itemA.Data, itemB.Data, (result) => {
            if(Btn_Analyze) Btn_Analyze.interactable = true;
            
            if(AssistantAgent.Instance) AssistantAgent.Instance.CommentOnDeduction(result.isSuccess, result.resultText);

            if (result.isSuccess)
            {
                UpdateAgentText($"Agent: {result.reasoning}");
                CreateResultItem(result);
            }
            else
            {
                UpdateAgentText($"Agent: 推导失败。{result.reasoning}");
            }
        });
    }

    void CreateResultItem(DeductionResultPacket result)
    {
        ClearResult();
        if(Btn_ClearResult) Btn_ClearResult.gameObject.SetActive(true);

        LogicItemType newType = LogicItemType.Action; 
        if (result.resultType == "Motive") newType = LogicItemType.Motive;

        _currentResultData = new LogicItemData(
            // 如果 AI 返回了固定 ID 就用固定的，否则生成新的
            !string.IsNullOrEmpty(result.generatedID) ? result.generatedID : $"Syn_{System.Guid.NewGuid().ToString().Substring(0,8)}", 
            result.resultType == "Motive" ? "推论:杀机" : "推论:行为",
            result.resultText,
            newType
        );

        SpawnDraggable(_currentResultData, ResultSlotRoot);
        
        var item = ResultSlotRoot.GetComponentInChildren<LogicDraggableItem>();
        if (item)
        {
            var rt = item.GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
        }
    }

    public void CollectConclusion(LogicDraggableItem item)
    {
        if (WorldSimSystem.Instance != null)
        {
            var inventory = WorldSimSystem.Instance.CurrentData.Player.Inventory;

            // 【新增】双重查重：既检查 ID，也检查内容（Name + Description）
            // 这样即使 AI 生成了不同 ID 的相同推论，也不会被存两遍
            bool idExists = inventory.Exists(x => x.ID == item.Data.ID);
            bool contentExists = inventory.Exists(x => x.Name == item.Data.DisplayName && x.Description == item.Data.Description);

            if(!idExists && !contentExists)
            {
                ClueData newClue = new ClueData();
                newClue.ID = item.Data.ID;
                newClue.Name = item.Data.DisplayName;
                newClue.Description = item.Data.Description;
                newClue.Tier = ClueTier.High; 
                
                WorldSimSystem.Instance.CollectClue(newClue);
                UpdateAgentText("Agent: 推论已存档！");
                
                ClearResult(); 
                RefreshInventory(); 
            }
            else
            {
                // 如果已经存在了
                UpdateAgentText("Agent: 这种推论我们已经记录过了，不需要重复存档。");
                ClearResult(); // 清空合成结果槽，允许玩家进行下一次合成
            }
        }
        item.IsInSlot = false;
    }

    void ClearResult()
    {
        ClearChildren(ResultSlotRoot);
        if(Btn_ClearResult) Btn_ClearResult.gameObject.SetActive(false);
        _currentResultData = null;
    }
    
    void ClearChildren(Transform t)
    {
        if (t == null) return;
        foreach(Transform child in t)
        {
            SafeDestroy(child.gameObject);
        }
    }

    void SafeDestroy(GameObject obj)
    {
#if UNITY_EDITOR
        if (UnityEditor.Selection.activeGameObject == obj)
        {
            UnityEditor.Selection.activeGameObject = null;
        }
#endif
        Destroy(obj);
    }

    void UpdateAgentText(string text)
    {
        if(Text_AgentThought) Text_AgentThought.text = text;
    }
}