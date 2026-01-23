using UnityEngine;
using System.Collections.Generic;

public class GameplayManager : MonoBehaviour
{
    public static GameplayManager Instance;

    [Header("Runtime State")]
    public NPCAgent CurrentTarget; 
    private Dictionary<string, NPCAgent> agentRegistry = new Dictionary<string, NPCAgent>();

    void Awake()
    {
        Instance = this;
    }

    void Start()
    {
        GameUIManager.Instance.AddLog("【系统】Wechat已就绪...", "#00FF00");
    }

    public void RegisterAgent(NPCAgent agent)
    {
        if (!agentRegistry.ContainsKey(agent.Profile.ID))
        {
            agentRegistry.Add(agent.Profile.ID, agent);
        }
    }

    // --- 核心交互逻辑 ---

    public void HandlePlayerInput(string rawInput)
    {
        if (string.IsNullOrWhiteSpace(rawInput)) return;

        // 保留指令功能
        if (rawInput.StartsWith("/"))
        {
            ProcessCommand(rawInput);
            return;
        }

        if (CurrentTarget != null)
        {
            GameUIManager.Instance.AddLog($"[致电 {CurrentTarget.Profile.Name}] >> {rawInput}", "#C0C0C0");
            
            // 1. 发送给 NPC (AI 处理)
            CurrentTarget.ListenToPlayer(rawInput);

            // 2. 【核心新增】
            // 每次玩家发言后，也刷新一次 Dashboard。
            // 虽然此时 NPC 还没回复，但如果是“即时状态”变动，这里可以兜底。
            // 更重要的是：当 AI 回复的回调回来修改了数据后，
            // 理想情况下 AI 脚本内部也会触发刷新，但在这里加一次调用是安全的双重保险。
            RefreshUIDashboard();
        }
        else
        {
            GameUIManager.Instance.AddLog("【错误】请先在左侧通讯录选择联络人。", "#FF0000");
        }
    }

    void ProcessCommand(string input)
    {
        string[] parts = input.Split(' ');
        if (parts[0] == "/connect" && parts.Length > 1) SwitchConnection(parts[1]);
    }

    // --- 切换联络人 ---
    public void SwitchConnection(string targetID)
    {
        if (agentRegistry.ContainsKey(targetID))
        {
            CurrentTarget = agentRegistry[targetID];
            
            // 切换成功，发条系统提示
            GameUIManager.Instance.AddLog($"--------------------------------", "#00FFFF");
            GameUIManager.Instance.AddLog($"已接入加密信道: {CurrentTarget.Profile.Name}", "#00FFFF");
            GameUIManager.Instance.AddLog($"身份: {CurrentTarget.Profile.Identity}", "#AAAAAA");
            GameUIManager.Instance.AddLog($"--------------------------------", "#00FFFF");

            // 【注意】切换连接时的 UI 刷新，已经在 GameUIManager.GenerateContactButtons 里
            // 通过调用 GameUIManager.UpdateNPCDashboard 处理了，这里不需要重复调用
        }
        else
        {
            Debug.LogError($"无法连接: 找不到 ID {targetID}");
        }
    }

    // --- 出示线索 ---
    public void PresentClueToCurrentTarget(ClueData clue)
    {
        if (CurrentTarget == null)
        {
            GameUIManager.Instance.AddLog("【提示】请先连接一个目标，再出示证物。", "#FF0000");
            return;
        }

        // 1. 在 UI 上显示动作日志
        GameUIManager.Instance.AddLog($"★ [动作] 你向 {CurrentTarget.Profile.Name} 出示了证物：<{clue.Name}>", "#FFA500");

        // 2. 让 NPC 处理逻辑 (可能会导致破防、状态变更)
        CurrentTarget.ReceiveClue(clue);

        // 3. 【核心新增】强制刷新 Dashboard
        // 因为出示证物极大概率会改变 NPC 的心理状态（警惕 -> 破防）
        // 这里必须调用，才能让右上角的心理状态文字瞬间变成红色
        RefreshUIDashboard();
    }

    // --- 辅助方法 ---
    
    // 统一的刷新入口，方便以后扩展
    private void RefreshUIDashboard()
    {
        if (GameUIManager.Instance != null)
        {
            GameUIManager.Instance.RefreshCurrentTargetDashboard();
        }
    }
}