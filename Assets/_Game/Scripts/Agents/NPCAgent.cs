using UnityEngine;
using System.Collections.Generic;
using System.Text;

public class NPCAgent : MonoBehaviour
{
    [Header("Identity")]
    public NPCProfile Profile;

    [Header("Runtime Memory")]
    private List<string> chatHistory = new List<string>();
    private const int MaxHistoryLines = 6; 

    [Header("Debug")]
    [TextArea(5, 10)] public string LastPrompt;
    [TextArea(5, 10)] public string LastResponse;

    void Start()
    {
        if (Profile != null && !string.IsNullOrEmpty(Profile.ID))
        {
            if (GameplayManager.Instance != null)
                GameplayManager.Instance.RegisterAgent(this);
        }
    }

    public void Initialize(string name, SocialStratum stratum, string identity)
    {
        Profile = new NPCProfile();
        Profile.Name = name;
        Profile.SocialClass = stratum;
        Profile.Identity = identity;
        Profile.Tags = new List<string> { "测试员" };
        Profile.SecretKnowledge = "无记忆";
        Profile.DisclosureStage = 0;
    }

    string BuildHistoryText()
    {
        if (chatHistory.Count == 0) return "（暂无过往交谈）";
        StringBuilder sb = new StringBuilder();
        foreach (var line in chatHistory) sb.AppendLine(line);
        return sb.ToString();
    }

    // --- 核心：听觉 (带记忆 + 锁状态判断) ---
    public void ListenToPlayer(string playerWords)
    {
        int stage = Profile.DisclosureStage;
        string historyContext = BuildHistoryText();
        string moodInstruction = "";
        
        if (stage == 0) 
        {
            // [修复点] 只有当 RequiredClueID 不为空时，才执行证据锁逻辑
            // 如果之前已经出示过证据把锁消了，这里就会自动变成"无锁状态"，允许闲聊
            bool hasLock = !string.IsNullOrEmpty(Profile.RequiredClueID);

            if (hasLock)
            {
                moodInstruction = "你现在极度警惕。你发誓除非看到【关键证物】，否则对任何敏感话题都装傻充楞。告诉玩家空口无凭。";
            }
            else
            {
                // 锁已解除（或者原本就没锁），进入正常的防备状态
                moodInstruction = "你很戒备。如果玩家问历史，就否认。但如果玩家非常真诚或逻辑严密，你可能会动摇(动摇时句尾加 [UNLOCK])。";
            }
        }
        else if (stage == 1) 
        {
            moodInstruction = "你开始犹豫了。不要全盘托出，而是暗示当年的惨状。如果玩家继续追问，你的防线可能崩溃(崩溃时句尾加 [UNLOCK])。";
        }
        else 
        {
            moodInstruction = $"你已经豁出去了。你的核心秘密是：【{Profile.SecretKnowledge}】。\n" +
                              "不要像复读机一样重复秘密。就像个真人一样，回答玩家针对秘密的具体疑问，或者抒发感慨。";
        }

        string narrativeContext = $@"
【对话场景】：
你({Profile.Name})正在与玩家对话。

【短期记忆】：
{historyContext}

【你的当前心态】：
{moodInstruction}

【最新事件】：
玩家刚刚对你说：""{playerWords}""

【回复指令】：
1. 优先保持对话的自然流畅性，结合记忆接话。
2. 只有在符合心态且语境合适时，才推动剧情。
3. 50字以内，口语化。
";

        LastPrompt = narrativeContext;
        
        DeepSeekService.Instance.SendRequest(ConstructSystemPrompt(), narrativeContext, (response) => {
            RecordDialogue("玩家", playerWords);
            OnSpeakComplete(response);
        });
    }

    string ConstructSystemPrompt()
    {
        return $@"你是一个沉浸式RPG中的NPC。姓名：{Profile.Name}，身份：{Profile.Identity}。请像真人一样互动。";
    }

    // --- 视觉：接收物品 (带记忆 + 锁消除逻辑) ---
    public void ReceiveClue(ClueData clue)
    {
        // [修复点] 必须是当前的锁，且锁必须存在
        bool isKeyItem = (clue.ID == Profile.RequiredClueID) && !string.IsNullOrEmpty(Profile.RequiredClueID);
        string reactionContext = "";

        if (isKeyItem)
        {
            reactionContext = $@"
【突发事件】：玩家向你出示了关键证物【{clue.Name}】({clue.Description})。
这正是你的软肋。你彻底崩溃了。
请表现出极大的震惊，并承认一切。**必须**在句尾加 [UNLOCK]。";
        }
        else
        {
            // 如果给的是无关物品，或者**已经解锁过的物品**
            reactionContext = $@"
【突发事件】：玩家向你出示了【{clue.Name}】。
但这东西对你来说毫无意义，或者你之前已经看过了。
请表现出困惑或不耐烦，问玩家这是什么意思。";
        }

        DeepSeekService.Instance.SendRequest(ConstructSystemPrompt(), reactionContext, (response) => {
            RecordDialogue("玩家", $"*(出示了 {clue.Name})*");
            OnSpeakComplete(response);
        });
    }

    void RecordDialogue(string speaker, string content)
    {
        chatHistory.Add($"{speaker}: {content}");
        if (chatHistory.Count > MaxHistoryLines) chatHistory.RemoveAt(0);
    }

    // --- 回调：处理回复 ---
    void OnSpeakComplete(string response)
    {
        string finalContent = response;
        bool unlocked = false;

        if (response.Contains("[UNLOCK]"))
        {
            unlocked = true;
            finalContent = finalContent.Replace("**[UNLOCK]**", "").Replace("[UNLOCK]", "").Trim();
        }

        RecordDialogue(Profile.Name, finalContent);
        LastResponse = finalContent;

        // --- 核心修改：升级并销毁锁 ---
        if (unlocked && Profile.DisclosureStage < 2)
        {
            Profile.DisclosureStage++;
            Debug.Log($"<color=yellow>【系统】{Profile.Name} 防线突破！当前阶段: {Profile.DisclosureStage}</color>");

            // [新增] 只要突破了一次，就把当前的锁销毁！
            // 这样下次玩家再对话，或者进入下一阶段，就不会再卡这个证据了
            if (!string.IsNullOrEmpty(Profile.RequiredClueID))
            {
                Profile.RequiredClueID = ""; // 移除锁
                Debug.Log($"<color=green>【系统】{Profile.Name} 的心防已解除，不再需要证物。</color>");
            }
        }

        // 任务与道具结算
        if (Profile.DisclosureStage == 2)
        {
            if (WorldSimSystem.Instance != null)
            {
                WorldSimSystem.Instance.ReportMissionSuccess(Profile.ID);
                if (Profile.HeldClue != null)
                {
                    bool alreadyHas = WorldSimSystem.Instance.CurrentData.Player.Inventory.Exists(c => c.ID == Profile.HeldClue.ID);
                    if (!alreadyHas) WorldSimSystem.Instance.CollectClue(Profile.HeldClue);
                }
            }
        }

        if (GameUIManager.Instance != null)
        {
            string color = "#00FFFF";
            if (Profile.DisclosureStage == 1) color = "#FFA500";
            if (Profile.DisclosureStage == 2) color = "#FF4500";
            GameUIManager.Instance.AddLog($"[{Profile.Name}]: {finalContent}", color);
        }
    }

    public void Think(WorldState objectiveWorld) { }
}