using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using System; 
using System.Linq; // 需要用到 Linq 来比较列表

public class DeductionManager : MonoBehaviour
{
    public static DeductionManager Instance;
    void Awake() { Instance = this; }

    // 回调：(结果包)
    public void AnalyzeInputs(LogicItemData itemA, LogicItemData itemB, Action<DeductionResultPacket> onComplete)
    {
        if (itemA == null || itemB == null) return;

        // ========================================================================
        // 步骤 1: 查本地蓝图 (The Blueprint Check)
        // ========================================================================
        var matchedRule = FindMatchingRule(itemA.ID, itemB.ID);

        if (matchedRule != null)
        {
            Debug.Log($"<color=green>【逻辑命中】找到预设蓝图: {matchedRule.ResultID}</color>");
            
            // 命中预设规则！直接返回 100% 正确的标准答案
            DeductionResultPacket successPacket = new DeductionResultPacket
            {
                isSuccess = true,
                resultType = matchedRule.ResultType, // Motive 或 Action
                resultText = matchedRule.ResultText, // 预设好的正确文本
                reasoning = "逻辑链闭合。所有碎片都拼上了...", // Agent 的自信发言
                generatedID = matchedRule.ResultID   // 【关键】返回预设的 ID (如 Syn_Motive_Killer)
            };

            // 模拟一点点延迟，让玩家觉得在计算 (可选)
            StartCoroutine(SimulateDelay(successPacket, onComplete));
            return;
        }

        // ========================================================================
        // 步骤 2: AI 自由推理 (The Hallucination / Fallback)
        // ========================================================================
        Debug.Log("<color=yellow>【逻辑未命中】进入 AI 自由推理模式 (生成误导项)...</color>");
        
        string prompt = BuildFreeDeductionPrompt(itemA, itemB);
        
        DeepSeekService.Instance.SendRequest("You are a detective logic engine.", prompt, (jsonResponse) => {
            var result = ParseAIResponse(jsonResponse);
            
            // AI 生成的属于“误导项”或“普通推论”，它没有预设 ID
            // generatedID 留空，UI 层会自动生成一个随机 ID (例如 Syn_Guid...)
            // 这样在结局判定时，因为它不是预设的 TrueID，所以会被判定为错误。
            result.generatedID = ""; 
            
            onComplete?.Invoke(result);
        });
    }

    // --- 辅助：查找匹配规则 ---
    DeductionRule FindMatchingRule(string idA, string idB)
    {
        if (WorldSimSystem.Instance == null || WorldSimSystem.Instance.CurrentData.DeductionRules == null)
            return null;

        // 遍历所有预设规则
        foreach (var rule in WorldSimSystem.Instance.CurrentData.DeductionRules)
        {
            if (rule.InputIDs == null || rule.InputIDs.Count != 2) continue;

            // 比较 ID 是否匹配 (不分顺序)
            bool containsA = rule.InputIDs.Contains(idA);
            bool containsB = rule.InputIDs.Contains(idB);

            if (containsA && containsB)
            {
                return rule;
            }
        }
        return null;
    }

    // --- 辅助：构建 AI 自由推理 Prompt ---
    string BuildFreeDeductionPrompt(LogicItemData a, LogicItemData b)
    {
        return $@"
[TASK]: 
The player is trying to combine two items in a detective game.
These two items are **NOT** part of the official solution (the Blueprint).
However, you must generate a **Plausible but Likely Incorrect** inference to entertain the player.

[ITEM A]: {a.DisplayName} ({a.Type}) - {a.Description}
[ITEM B]: {b.DisplayName} ({b.Type}) - {b.Description}

[INSTRUCTION]:
1. Analyze if A and B have *any* vague connection.
2. If they are completely unrelated (e.g., Apple + Gun), return `isSuccess: false`.
3. If they *could* be related (even barely), return `isSuccess: true` and invent a **New Hypothesis**.
   - Determine if the result is a 'Motive' (Why?) or 'Action' (What happened?).
   - The `resultText` should sound logical but might be a red herring.

[OUTPUT FORMAT - JSON ONLY]:
{{
    ""isSuccess"": true,
    ""resultType"": ""Motive"" OR ""Action"", 
    ""resultText"": ""(A short, plausible hypothesis created from A and B)"",
    ""reasoning"": ""(Agent's comment: e.g., 'It's a possibility, though a bit of a stretch...')""
}}
OR
{{
    ""isSuccess"": false,
    ""reasoning"": ""(Why these two cannot be combined)""
}}
";
    }

    DeductionResultPacket ParseAIResponse(string json)
    {
        try
        {
            int start = json.IndexOf('{');
            int end = json.LastIndexOf('}');
            if (start >= 0 && end > start) json = json.Substring(start, end - start + 1);
            return JsonUtility.FromJson<DeductionResultPacket>(json);
        }
        catch
        {
            return new DeductionResultPacket { 
                isSuccess = false, 
                reasoning = "思维殿堂似乎被迷雾笼罩了... (解析错误)" 
            };
        }
    }

    IEnumerator SimulateDelay(DeductionResultPacket packet, Action<DeductionResultPacket> callback)
    {
        yield return new WaitForSeconds(0.5f); // 0.5秒假装思考
        callback?.Invoke(packet);
    }
}