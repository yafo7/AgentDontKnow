using UnityEngine;
using System.Collections.Generic;
using System.Linq; // 需要 Linq 来处理列表

public class AssistantAgent : MonoBehaviour
{
    public static AssistantAgent Instance;

    [Header("Identity")]
    public string AgentName = "逻辑分析终端 V1.0";
    [TextArea] public string PersonalityPrompt = "你是一个绝对理性的逻辑分析程序。你没有常识，不具备外部知识，只负责对输入的数据进行形式逻辑处理。";

    void Awake()
    {
        if (Instance == null) Instance = this;
        else Destroy(gameObject);
    }

    // --- 核心功能：合成线索 (支持任意数量) ---
    public void SynthesizeClues(List<ClueData> inputClues)
    {
        // 1. 基础校验
        if (inputClues == null || inputClues.Count < 2)
        {
            if (GameUIManager.Instance) 
                GameUIManager.Instance.AddLog("【系统】错误：合成至少需要 2 条线索。", "#FF0000");
            return;
        }

        // 2. UI 反馈
        if (GameUIManager.Instance != null)
        {
            GameUIManager.Instance.AddLog($"【系统】正在进行多维关联分析...", "#AAAAAA");
            foreach(var c in inputClues)
            {
                GameUIManager.Instance.AddLog($"  > 载入: [{c.Name}]", "#888888");
            }
        }

        // 3. 构建 Prompt (核心：从多个线索中提炼逻辑)
        string cluesText = "";
        for (int i = 0; i < inputClues.Count; i++)
        {
            cluesText += $"[CLUE #{i+1}]:\nName: {inputClues[i].Name}\nContent: {inputClues[i].Description}\n\n";
        }

        string synthesisContext = $@"
[INPUT DATA BATCH]:
{cluesText}

[TASK]:
Treat the above clues as absolute facts. Analyze their logical relationship using STRICT FORMAL LOGIC.
Determine if combining them leads to a **New Conclusion**, a **Contradiction**, or a **Hypothesis**.

[LOGIC RULES]:
1. **Contradiction**: If Clue A says ""X is true"" and Clue B says ""X is false"", create a new clue titled ""Logic Conflict: [Topic]"".
2. **Causality**: If Clue A is the cause and Clue B is the effect, link them.
3. **Inference**: If Clue A + Clue B implies Fact C, create Fact C.
4. **Validation**: If they describe the exact same thing, merge them.

[CONSTRAINTS]:
- **Do NOT** use external knowledge (e.g., do not assume ""cyanide kills"" unless a clue says so).
- If the clues are completely unrelated, return ""success"": false.
- The output 'Description' must quote the source clues.

[OUTPUT FORMAT]:
Return ONLY raw JSON. No markdown.
{{
    ""success"": true,
    ""relation_type"": ""(Contradiction / Inference / Synthesis)"",
    ""reasoning"": ""(Brief logic explanation)"",
    ""new_clue"": {{
        ""ID"": ""SYN_{System.DateTime.Now.Ticks}"", 
        ""Name"": ""(A short, professional title)"",
        ""Description"": ""(The synthesized conclusion)""
    }}
}}
OR if failed:
{{
    ""success"": false,
    ""reasoning"": ""(Why they are unrelated)""
}}
";

        // 4. 发送请求
        DeepSeekService.Instance.SendRequest(PersonalityPrompt, synthesisContext, OnSynthesisComplete);
    }

    // --- 回调处理 ---
    void OnSynthesisComplete(string rawJson)
    {
        string cleanJson = rawJson;
        // 鲁棒性 JSON 提取
        int startIndex = rawJson.IndexOf('{');
        int endIndex = rawJson.LastIndexOf('}');
        if (startIndex >= 0 && endIndex > startIndex)
        {
            cleanJson = rawJson.Substring(startIndex, endIndex - startIndex + 1);
        }

        try
        {
            SynthesisResult result = JsonUtility.FromJson<SynthesisResult>(cleanJson);

            if (result.success)
            {
                HandleSuccess(result);
            }
            else
            {
                HandleFailure(result.reasoning);
            }
        }
        catch (System.Exception e)
        {
            Debug.LogError($"逻辑模块解析错误: {e.Message}\nRaw: {rawJson}");
            if (GameUIManager.Instance) 
                GameUIManager.Instance.AddLog("【系统错误】逻辑单元无法解析返回数据。", "#FF0000");
        }
    }

    void HandleSuccess(SynthesisResult result)
    {
        if (result.new_clue == null) return;

        // 1. 标记为合成线索 (虽然 ID 已经带了 SYN_ 前缀，但我们可以加个 Tag 如果需要)
        // 2. 加入玩家背包
        if (WorldSimSystem.Instance != null)
        {
            WorldSimSystem.Instance.CollectClue(result.new_clue);
        }

        // 3. UI 提示
        if (GameUIManager.Instance != null)
        {
            GameUIManager.Instance.AddLog("★ 逻辑链构建成功 ★", "#00FF00"); 
            GameUIManager.Instance.AddLog($"生成推论: [{result.new_clue.Name}]", "#00FF00");
            GameUIManager.Instance.AddLog($"{result.new_clue.Description}", "#CCCCCC");
        }
    }

    void HandleFailure(string reason)
    {
        if (GameUIManager.Instance != null)
        {
            GameUIManager.Instance.AddLog("【分析失败】数据间缺乏逻辑关联。", "#FF4500");
            GameUIManager.Instance.AddLog($"Agent反馈: {reason}", "#888888");
        }
    }

    [System.Serializable]
    private class SynthesisResult
    {
        public bool success;
        public string relation_type;
        public string reasoning;
        public ClueData new_clue;
    }
}