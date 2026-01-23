using UnityEngine;
using System.Collections.Generic;

// 脚本位置: Assets/_Game/Scripts/core/WorldSimSystem.cs
public class WorldSimSystem : MonoBehaviour
{
    public static WorldSimSystem Instance;

    [Header("Core Data")]
    public GameSaveData CurrentData;

    void Awake()
    {
        if (Instance == null) Instance = this;
        else Destroy(gameObject);
        
        // 检查数据完整性
        if (CurrentData == null || CurrentData.World == null || CurrentData.World.Infrastructures.Count == 0) 
        {
            InitTestData();
        }
    }

    void InitTestData()
    {
        CurrentData = new GameSaveData();
        
        // 1. 造几个基础设施
        CurrentData.World.Infrastructures.Add(new InfrastructureModule { 
            ID = "聚变反应堆_Core", Type = "Energy", Integrity = 100, Load = 80 
        });
        CurrentData.World.Infrastructures.Add(new InfrastructureModule { 
            ID = "行星数据链路", Type = "Network", Integrity = 95, Load = 40 
        });

        // 2. 设定初始世界状态
        CurrentData.World.TrueSecurityLevel = 80;
        CurrentData.World.TrueTechLevel = 60;
        
        Debug.Log("【系统】世界初始化完成。");
    }

    // --- 核心逻辑：推进回合 ---
    public void AdvanceTurn()
    {
        CurrentData.TurnCount++;
        int turn = CurrentData.TurnCount;
        
        // 1. 熵增 (Infrastructure Decay)
        foreach (var infra in CurrentData.World.Infrastructures)
        {
            int decay = 1; 
            if (infra.Load > 70) decay += 2;
            if (infra.IsSabotaged) decay += 10;
            
            infra.Integrity -= decay;
            infra.Integrity = Mathf.Clamp(infra.Integrity, 0, 100);
            
            if(infra.Integrity < 50) {
                Debug.LogWarning($"【警告】设施 {infra.ID} 完整度严重下降: {infra.Integrity}%");
            }
        }

        // 2. 计算宏观指标
        CalculateWorldMetrics();

        // 3. 打印回合日志
        if (GameUIManager.Instance != null)
        {
            GameUIManager.Instance.AddLog($"---> 回合 {turn} 结束 <---", "#FFFF00"); // 黄色高亮
            GameUIManager.Instance.AddLog($"当前治安: {CurrentData.World.TrueSecurityLevel} | 设施平均完整度: {GetInfraIntegrity("All")}%", "#AAAAAA");
        }
    }

    void CalculateWorldMetrics()
    {
        int totalInfraHealth = 0;
        foreach (var inf in CurrentData.World.Infrastructures) totalInfraHealth += inf.Integrity;
        int avgHealth = CurrentData.World.Infrastructures.Count > 0 ? totalInfraHealth / CurrentData.World.Infrastructures.Count : 0;
        CurrentData.World.TrueSecurityLevel = avgHealth; 
    }

    public int GetInfraIntegrity(string type)
    {
        int sum = 0; 
        int count = 0;
        foreach(var inf in CurrentData.World.Infrastructures) {
            if(inf.Type == type || type == "All") {
                sum += inf.Integrity;
                count++;
            }
        }
        return count > 0 ? sum / count : 0;
    }

    // --- 任务结算系统 ---
    
    // 1. 结算任务
    public void ReportMissionSuccess(string npcID)
    {
        if (CurrentData.ActiveMissions == null) return;

        // 查找：目标是该NPC，且尚未完成的任务
        var mission = CurrentData.ActiveMissions.Find(m => m.TargetNPC_ID == npcID && !m.IsCompleted);
        
        if (mission != null)
        {
            // 标记完成
            mission.IsCompleted = true;
            Debug.Log($"<color=green>【系统】任务完成: {mission.Title}</color>");
            
            // 提示玩家 (只发Log，不更新Dashboard，因为Dashboard现在是NPC专用的)
            if (GameUIManager.Instance != null)
            {
                GameUIManager.Instance.AddLog($"★ 任务完成：{mission.Title} ★", "#FFFF00"); // 金色高亮
            }
            
            // [修改] 移除了 RefreshMissionDashboard() 调用，因为该方法依赖的 UI 已被移除
        }
    }

    // [修改] 删除了 RefreshMissionDashboard 方法
    // 因为 GameUIManager.UpdateMissionDisplay 已经不存在了

    // --- 线索收集系统 ---
    public void CollectClue(ClueData clue)
    {
        if (clue == null) return;

        // 1. 加入玩家背包
        CurrentData.Player.Inventory.Add(clue);

        // 2. UI 提示日志
        if (GameUIManager.Instance != null)
        {
            GameUIManager.Instance.AddLog("★ 获得关键线索 ★", "#FF00FF");
            GameUIManager.Instance.AddLog($"物品: [{clue.Name}]", "#FF00FF");
            
            // 3. 刷新底部物品栏 UI
            GameUIManager.Instance.RefreshInventoryUI(CurrentData.Player.Inventory);
        }
        
        Debug.Log($"[System] 玩家获得了线索: {clue.Name}");
    }
}