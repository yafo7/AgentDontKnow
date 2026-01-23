using UnityEngine;
using TMPro;
using UnityEngine.UI;
using System.Collections;

public class HomeController : MonoBehaviour
{
    // [修改] 删除了顶部状态栏引用，因为 GameUIManager 已经接管了它们
    // [Header("=== 1. 顶部状态栏 ===")] 
    // public TMP_Text text_Time;       
    // public TMP_Text text_ActionPoints; 

    [Header("=== 2. 角色与对话 ===")]
    public GameObject player_Bubble;   // 玩家气泡父物体
    public TMP_Text text_PlayerBubble; // 玩家气泡文字
    
    public GameObject agent_Bubble;    // Agent 气泡父物体
    public TMP_Text text_AgentBubble;  // Agent 气泡文字

    [Header("=== 3. 玩家交互区 ===")]
    public TMP_InputField input_Chat;  // 玩家输入框
    public Button btn_Send;            // 发送按钮

    // [修改] 删除了底部导航按钮引用，GameUIManager 已经统一接管点击事件
    // [Header("=== 4. 底部导航按钮 ===")]
    // public Button btn_Go_Search;   
    // public Button btn_Go_Talk;     
    // public Button btn_Go_Deduce;   

    // [修改] 删除了内部模拟数据，防止覆盖真实数据
    // private int currentAP = 5;
    // private int maxAP = 5;
    // private string currentTime = "09:00 AM";

    void Start()
    {
        // 1. [已移除] 导航按钮绑定
        // 原因：GameUIManager 已经全局绑定了防抖动和扣费逻辑，这里再绑定会导致双重扣费！
        
        // 2. 绑定聊天事件 (这个保留，属于 Home 界面独有的交互)
        if(btn_Send) btn_Send.onClick.AddListener(OnSubmitChat);

        // 3. 初始化界面显示
        // [已移除] UpdateDashboard(); // 绝对不能调用这个，否则会覆盖正确的 Day 1 数据
        
        // 开场白
        AgentSay("长官，今天有什么指示？我们可以先去喝杯咖啡...或者直接开始工作？");
    }

    // --- 交互逻辑 ---

    void OnSubmitChat()
    {
        string content = input_Chat.text;
        if (string.IsNullOrWhiteSpace(content)) return;

        // 1. 玩家气泡上屏
        if(player_Bubble) player_Bubble.SetActive(true);
        if(text_PlayerBubble) text_PlayerBubble.text = content;

        // 清空输入框
        input_Chat.text = "";

        // 2. 呼叫 AssistantAgent 进行处理
        if (AssistantAgent.Instance != null)
        {
            AgentSay("..."); 
            
            AssistantAgent.Instance.Chat(content, (reply) => {
                AgentSay(reply);
            });
        }
        else
        {
            // 如果场景里没有助手，就自己模拟一句（防止报错）
            AgentSay("我在听，长官。");
        }
    }

    public void AgentSay(string text)
    {
        if(agent_Bubble) agent_Bubble.SetActive(true);
        if(text_AgentBubble) text_AgentBubble.text = text;
    }

    // [修改] 删除了 UpdateDashboard 方法
}