using UnityEngine;
using System.Collections.Generic;
using System.Text;

public class NPCAgent : MonoBehaviour
{
    public NPCProfile Profile;

    [Header("Runtime")]
    private List<string> chatHistory = new List<string>();
    private const int MaxHistoryLines = 6; 

    void Start()
    {
        // 只有当 Profile 存在 且 ID 不为空时，才允许注册
        if (Profile != null && !string.IsNullOrEmpty(Profile.ID))
        {
            if (GameplayManager.Instance != null)
                GameplayManager.Instance.RegisterAgent(this);
        }
    }

    public void InitializeFromProfile(NPCProfile data)
    {
        Profile = data;
        Profile.DisclosureStage = 0;
        Profile.SeenClueIDs = new List<string>();

        // 初始化完成后，立即主动注册
        if (GameplayManager.Instance != null && !string.IsNullOrEmpty(Profile.ID))
        {
            GameplayManager.Instance.RegisterAgent(this);
        }
    }

    // --- 核心：听觉 (对话) ---
    public void ListenToPlayer(string playerWords)
    {
        // 1. 获取当前应该坚持的“剧本” (根据心防等级决定口供)
        string currentStory = GetCurrentTestimony();

        // 2. 构建不同性格的心态指令
        string moodInstruction = GetMoodInstructionForChat(currentStory);
        
        string narrativeContext = $@"
[对话场景]: 你({Profile.Name})作为案件嫌疑人正在警察局审讯室内接受侦探问询。
[身份]: {Profile.Identity}
[性格类型]: {Profile.Type} (0=直白, 1=沉稳, 2=狡猾)
[当前心防等级]: {Profile.DisclosureStage}/2

[你当前坚持的口供/剧本]:
""{currentStory}""

[你的心态指令]:
{moodInstruction}

[短期记忆]:
{BuildHistoryText()}

[玩家说]: ""{playerWords}""

[回复要求]:
1. 50字以内，口语化。
2. 必须围绕[当前坚持的口供]回答，不要偏离人设。
";
        
        // 发送给 AI
        DeepSeekService.Instance.SendRequest(ConstructSystemPrompt(), narrativeContext, (response) => {
            string finalContent = response;
            bool unlocked = false;

            // --- 聊天破防逻辑判断 ---
            // 只有 Helper (直白型) 允许通过纯聊天完全破防
            // Stoic (沉稳型) 只允许 0->1 通过聊天破防
            // Deceptive (狡猾型) 聊天永远无法破防
            if (response.Contains("[UNLOCK]"))
            {
                if (Profile.Type == NPCPersonalityType.Helper) unlocked = true;
                if (Profile.Type == NPCPersonalityType.Stoic && Profile.DisclosureStage == 0) unlocked = true;
                
                finalContent = finalContent.Replace("[UNLOCK]", "").Trim();
            }

            RecordDialogue("玩家", playerWords);
            RecordDialogue(Profile.Name, finalContent);

            // 执行升级
            if (unlocked)
            {
                TryUpgradeStage();
                Debug.Log($"<color=yellow>【系统】{Profile.Name} 通过对话突破心防！当前: {Profile.DisclosureStage}</color>");
            }

            string color = GetColorByStage(Profile.DisclosureStage);
            if(GameUIManager.Instance) GameUIManager.Instance.AddLog($"[{Profile.Name}]: {finalContent}", color);
        });
    }

    // --- 核心：视觉 (接收证据) ---
    public void ReceiveClue(ClueData clue)
    {
        if (Profile.SeenClueIDs.Contains(clue.ID))
        {
            string msg = Profile.Type == NPCPersonalityType.Deceptive ? "“啧，又是这个？没用的。”" : "“长官，这个我已经解释过了。”";
            GameUIManager.Instance.AddLog($"[{Profile.Name}]: {msg}", "#AAAAAA");
            return;
        }

        Profile.SeenClueIDs.Add(clue.ID);
        int oldStage = Profile.DisclosureStage;
        bool isHit = false;

        // --- 核心逻辑：钥匙匹配系统 (Key & Lock) ---
        
        // 1. Helper (直白型): 只要是线索就有效
        if (Profile.Type == NPCPersonalityType.Helper)
        {
            if (clue.Tier >= ClueTier.Low) isHit = true;
        }
        // 2. Stoic (沉稳型): 
        //    0->1: 任意 Low/High 均可
        //    1->2: 必须是 RequiredClue_L2 (硬锁)
        else if (Profile.Type == NPCPersonalityType.Stoic)
        {
            if (oldStage == 0 && clue.Tier >= ClueTier.Low) isHit = true;
            else if (oldStage == 1 && clue.ID == Profile.RequiredClue_L2) isHit = true;
        }
        // 3. Deceptive (狡猾型): 全程硬锁
        //    0->1: 必须是 RequiredClue_L1
        //    1->2: 必须是 RequiredClue_L2
        else if (Profile.Type == NPCPersonalityType.Deceptive)
        {
            if (oldStage == 0 && clue.ID == Profile.RequiredClue_L1) isHit = true;
            else if (oldStage == 1 && clue.ID == Profile.RequiredClue_L2) isHit = true;
        }

        // 执行升级
        if (isHit) TryUpgradeStage();
        
        // 构建 AI 反应
        string reactionContext = BuildClueReactionContext(clue, oldStage, Profile.DisclosureStage, isHit);

        DeepSeekService.Instance.SendRequest(ConstructSystemPrompt(), reactionContext, (response) => {
            RecordDialogue("玩家", $"*(出示: {clue.Name})*");
            RecordDialogue(Profile.Name, response);

            string color = GetColorByStage(Profile.DisclosureStage);
            if(GameUIManager.Instance) GameUIManager.Instance.AddLog($"[{Profile.Name}]: {response}", color);
        });
    }

    // --- 辅助：升级处理 ---
    void TryUpgradeStage()
    {
        if (Profile.DisclosureStage < 2)
        {
            Profile.DisclosureStage++;
            // 可以在这里播放音效或特效
        }
    }

    // --- 辅助：获取当前生效的口供 ---
    string GetCurrentTestimony()
    {
        if (Profile.DisclosureStage == 0) return "（无关紧要的闲聊，否认与案件有关，或者在这个时间点在做别的事）";
        if (Profile.DisclosureStage == 1) return string.IsNullOrEmpty(Profile.Testimony_L1) ? "（沉默）" : Profile.Testimony_L1;
        if (Profile.DisclosureStage == 2) return string.IsNullOrEmpty(Profile.Testimony_L2) ? "（沉默）" : Profile.Testimony_L2;
        return "";
    }

    // --- 辅助：根据性格和阶段获取心态指令 ---
    string GetMoodInstructionForChat(string currentStory)
    {
        int stage = Profile.DisclosureStage;
        
        switch (Profile.Type)
        {
            case NPCPersonalityType.Helper: // 直白
                if (stage == 2) return "你已经信任玩家。请诚实地复述你的[口供]，并表现出配合。";
                return "你有点紧张，但本性诚实。如果玩家问得紧，你可以透露一些信息（句尾加 [UNLOCK]）。";

            case NPCPersonalityType.Stoic: // 沉稳
                if (stage == 0) return "你非常冷静。除非玩家说得非常有道理，否则保持沉默。如果被说服进入下一阶段，句尾加 [UNLOCK]。";
                if (stage == 1) return "你已经承认了一部分，但对于核心秘密（Testimony_L2）必须守口如瓶。**绝对不要**通过对话透露第二版口供，告诉玩家'除非你有更硬的证据'。";
                return "你已经全盘托出。保持冷静，复述你的真实口供。";

            case NPCPersonalityType.Deceptive: // 狡猾
                if (stage == 0) return "你是个骗子。用圆滑的语言搪塞玩家，**绝对不要**承认任何事。";
                if (stage == 1) return "你被逼无奈说出了第一版口供（Testimony_L1），但那依然是谎言。坚持这个谎言，不要松口。";
                return "你被核心证据击溃了，不得不说出第二版口供（Testimony_L2）。**注意**：虽然这是你的'最终口供'，但对于你这种人来说，这依然是一个编造得更完美的谎言（高阶谎言）。请表现得像是'终于说出了真话'的样子来欺骗玩家。";
        }
        return "";
    }

    string BuildClueReactionContext(ClueData clue, int oldStage, int newStage, bool isHit)
    {
        string baseInfo = $"玩家出示了【{clue.Name}】(Tier:{clue.Tier})。\n描述：{clue.Description}\n";
        
        if (isHit && newStage > oldStage)
        {
            // 成功破防
            string nextStory = GetCurrentTestimony();
            if (newStage == 2)
            {
                if (Profile.Type == NPCPersonalityType.Deceptive)
                    return baseInfo + $"你彻底慌了！这个证据直接戳穿了你的谎言。你必须抛出你的备用剧本（Testimony_L2）来圆场。\n新口供内容：{nextStory}\n表现：惊恐、冷汗直流，然后假装坦白。";
                else
                    return baseInfo + $"证据确凿！你叹了口气，放弃抵抗。请说出真相（Testimony_L2）。\n新口供内容：{nextStory}\n表现：如释重负或懊悔。";
            }
            else // Stage 1
            {
                 return baseInfo + $"这个证据让你动摇了。你决定透露一点东西（Testimony_L1）。\n新口供内容：{nextStory}\n表现：犹豫、吞吞吐吐。";
            }
        }
        else
        {
            // 无效打击 (或已被锁住)
            if (Profile.Type == NPCPersonalityType.Stoic && oldStage == 1)
                return baseInfo + "这个证据还不够分量。你心里藏着更大的秘密，除非有决定性的证据（Tier 2/3），否则你不会开口。请冷淡地回绝玩家。";
            
            if (Profile.Type == NPCPersonalityType.Deceptive)
                return baseInfo + "这对你来说不痛不痒。请用狡猾的语言嘲讽玩家，或者编个借口糊弄过去。";

            return baseInfo + "你看了看这个东西，觉得说明不了什么问题。表现出困惑。";
        }
    }

    void RecordDialogue(string speaker, string content)
    {
        chatHistory.Add($"{speaker}: {content}");
        if (chatHistory.Count > MaxHistoryLines) chatHistory.RemoveAt(0);
    }

    string ConstructSystemPrompt()
    {
        return $"你是一个RPG游戏中的NPC。姓名:{Profile.Name}，身份:{Profile.Identity}。请根据你的性格设定({Profile.Type})进行回应。";
    }

    string BuildHistoryText()
    {
        StringBuilder sb = new StringBuilder();
        foreach (var line in chatHistory) sb.AppendLine(line);
        return sb.ToString();
    }
    
    string GetColorByStage(int stage)
    {
        if (stage == 0) return "#00FFFF"; // 蓝
        if (stage == 1) return "#FFA500"; // 橙
        return "#FF4500"; // 红
    }
}