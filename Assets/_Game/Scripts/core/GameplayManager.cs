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

    public void HandlePlayerInput(string rawInput)
    {
        if (string.IsNullOrWhiteSpace(rawInput)) return;

        // 保留指令功能，以备不时之需
        if (rawInput.StartsWith("/"))
        {
            ProcessCommand(rawInput);
            return;
        }

        if (CurrentTarget != null)
        {
            GameUIManager.Instance.AddLog($"[致电 {CurrentTarget.Profile.Name}] >> {rawInput}", "#C0C0C0");
            CurrentTarget.ListenToPlayer(rawInput);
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

    // --- [修改] 改为 public，供 UI 按钮调用 ---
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
        }
        else
        {
            Debug.LogError($"无法连接: 找不到 ID {targetID}");
        }
    }

    // --- [新增] 出示线索 ---
    public void PresentClueToCurrentTarget(ClueData clue)
    {
        if (CurrentTarget == null)
        {
            GameUIManager.Instance.AddLog("【提示】请先连接一个目标，再出示证物。", "#FF0000");
            return;
        }

        // 1. 在 UI 上显示动作
        GameUIManager.Instance.AddLog($"[动作] 你向 {CurrentTarget.Profile.Name} 出示了证物：<{clue.Name}>", "#FFA500");

        // 2. 让 NPC 处理
        CurrentTarget.ReceiveClue(clue);
    }
}