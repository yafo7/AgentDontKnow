using UnityEngine;
using System.Collections;
using System.Collections.Generic;

public class AssistantAgent : MonoBehaviour
{
    public static AssistantAgent Instance;

    [Header("Identity")]
    public string AgentName = "Data"; 
    public string Identity = "高性能(?) AI 助手";
    
    [TextArea(5, 10)] 
    public string PersonalityPrompt = @"
[Role]
You are a clumsy, high-energy, but loyal AI Detective Assistant named 'Data'.
You call the player 'Boss' (长官).
You act like a sidekick in a comedy anime.

[Personality]
- High energy, uses exclamation marks!
- Often misunderstands human social norms.
- Breaks the fourth wall occasionally.
- Your goal is to help the player solve the case, even if you are a bit silly.
";

    void Awake()
    {
        if (Instance == null) Instance = this;
        else Destroy(gameObject);
    }

    // 1. 闲聊功能 (通用)
    public void Chat(string playerInput, System.Action<string> onReplyGenerated)
    {
        DeepSeekService.Instance.SendRequest(PersonalityPrompt, playerInput, (response) => {
            onReplyGenerated?.Invoke(response);
        });
    }

    // 2. 搜证时的吐槽 (被 WorldManager 调用)
    public string GetReactionToItem(string itemName, bool isTrap)
    {
        if (isTrap)
        {
            string[] trashTalk = {
                $"哇！是传说中的【{itemName}】！...等等，这好像只是垃圾。",
                $"警报！发现不明物体... 哦，原来是{itemName}。吓死我了。",
                $"长官，虽然我很想把这个{itemName}带走，但背包满了（并没有）。"
            };
            return trashTalk[Random.Range(0, trashTalk.Length)];
        }
        else
        {
            string[] clueTalk = {
                $"好耶！发现关键证据：【{itemName}】！长官你太强了！",
                $"已记录数据：{itemName}。这绝对是破案的关键！",
                $"正在扫描【{itemName}】... 分析完成！只有 1% 的细菌，可以安全放入背包！"
            };
            return clueTalk[Random.Range(0, clueTalk.Length)];
        }
    }

    // 3. [新增] 推理时的吐槽 (被 DeductionManager 调用)
    // 根据推理是否成功，让 Agent 说句骚话
    public void CommentOnDeduction(bool isSuccess, string resultText)
    {
        string prompt = "";
        if (isSuccess)
        {
            prompt = $"Player successfully deduced: '{resultText}'. Congratulate them excitedly!";
        }
        else
        {
            prompt = $"Player failed to combine clues. Comfort them or make a funny excuse why it failed.";
        }

        // 这里为了快速反应，可以用简单的预设库，也可以调用 DeepSeek 生成
        // 为了演示效果，我们这里先用简单的预设，免得等待 HTTP 请求
        if (isSuccess)
        {
            string[] successTalk = {
                "天才！长官你简直是福尔摩斯再世！",
                "逻辑回路过载！这个推论太完美了！",
                "记下来了吗？这就是真相！"
            };
            if(GameUIManager.Instance) GameUIManager.Instance.AddLog($"Agent: “{successTalk[Random.Range(0, successTalk.Length)]}”", "#00FF00");
        }
        else
        {
            string[] failTalk = {
                "呃... 这两个东西好像完全不搭嘎？",
                "长官，你的脑洞太大了，我跟不上...",
                "计算结果：0% 相关性。再试试别的？"
            };
            if(GameUIManager.Instance) GameUIManager.Instance.AddLog($"Agent: “{failTalk[Random.Range(0, failTalk.Length)]}”", "#FF4500");
        }
    }
}