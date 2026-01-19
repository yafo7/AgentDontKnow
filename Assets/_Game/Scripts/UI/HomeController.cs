using UnityEngine;
using TMPro;
using UnityEngine.UI;
using System.Collections;

public class HomeController : MonoBehaviour
{
    [Header("=== 1. 顶部状态栏 ===")]
    public TMP_Text text_Time;         // 显示 "TIME: 11:45 PM"
    public TMP_Text text_ActionPoints; // 显示 "ACTIONS: 3 / 5"

    [Header("=== 2. 角色与对话 ===")]
    public GameObject player_Bubble;   // 玩家气泡父物体 (可选)
    public TMP_Text text_PlayerBubble; // 玩家气泡文字
    
    public GameObject agent_Bubble;    // Agent 气泡父物体
    public TMP_Text text_AgentBubble;  // Agent 气泡文字

    [Header("=== 3. 玩家交互区 (新) ===")]
    public TMP_InputField input_Chat;  // 玩家输入框
    public Button btn_Send;            // 发送按钮

    [Header("=== 4. 底部导航按钮 ===")]
    public Button btn_Go_Search;   // 去搜查
    public Button btn_Go_Talk;     // 去问询
    public Button btn_Go_Deduce;   // 去推理

    // 内部数据模拟 (暂时)
    private int currentAP = 5;
    private int maxAP = 5;
    private string currentTime = "09:00 AM";

    void Start()
    {
        // 1. 绑定导航按钮事件
        // 注意：这里调用 GameUIManager 的单例方法来切换状态
        if(btn_Go_Search) btn_Go_Search.onClick.AddListener(() => GameUIManager.Instance.EnterSpecificMode(GameUIManager.HubState.Search));
        if(btn_Go_Talk)   btn_Go_Talk.onClick.AddListener(() => GameUIManager.Instance.EnterSpecificMode(GameUIManager.HubState.Interrogate));
        if(btn_Go_Deduce) btn_Go_Deduce.onClick.AddListener(() => GameUIManager.Instance.EnterSpecificMode(GameUIManager.HubState.Deduce));

        // 2. 绑定聊天事件
        if(btn_Send) btn_Send.onClick.AddListener(OnSubmitChat);

        // 3. 初始化界面显示
        UpdateDashboard();
        AgentSay("长官，今天有什么指示？我们可以先去喝杯咖啡...或者直接开始工作？");
    }

    // --- 交互逻辑 ---

    void OnSubmitChat()
    {
        string content = input_Chat.text;
        if (string.IsNullOrWhiteSpace(content)) return;

        // 1. 显示玩家说的话 (可选，如果你想让玩家头顶冒气泡)
        if(player_Bubble) player_Bubble.SetActive(true);
        if(text_PlayerBubble) text_PlayerBubble.text = content;

        // 2. 清空输入框
        input_Chat.text = "";

        // 3. 触发 Agent 回复 (简单的模拟逻辑)
        // 未来这里可以接入 DeepSeek API 进行闲聊
        StartCoroutine(SimulateAgentResponse(content));
    }

    IEnumerator SimulateAgentResponse(string playerWords)
    {
        // 假装思考一会
        yield return new WaitForSeconds(0.5f);
        
        string reply = "已收到指令：\"" + playerWords + "\"。但我建议我们还是先看一眼案卷吧。";
        
        // 如果包含特定关键词的彩蛋
        if(playerWords.Contains("笨蛋")) reply = "我听到了！我真的听到了！禁止职场霸凌！";
        if(playerWords.Contains("你好")) reply = "你好长官！今天发型不错。";

        AgentSay(reply);
    }

    public void AgentSay(string text)
    {
        if(agent_Bubble) agent_Bubble.SetActive(true);
        if(text_AgentBubble) text_AgentBubble.text = text;
    }

    // --- 状态更新逻辑 (供外部调用) ---

    public void UpdateDashboard()
    {
        if(text_Time) text_Time.text = $"TIME: {currentTime}";
        if(text_ActionPoints) text_ActionPoints.text = $"ACTIONS: {currentAP} / {maxAP}";
    }
}