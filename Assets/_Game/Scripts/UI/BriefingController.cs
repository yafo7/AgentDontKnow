using UnityEngine;
using TMPro;
using UnityEngine.UI;
using System.Collections;

public class BriefingController : MonoBehaviour
{
    [Header("=== 状态面板 ===")]
    public GameObject state_Generating; 
    public GameObject state_Dialogue;   
    public GameObject state_CaseFile;   

    [Header("=== 角色立绘 ===")]
    public Image img_Commander; 
    public Image img_Agent;     
    public Button btn_SayHello;
    
    // [新增] 引用按钮上的文字，以便修改它
    public TMP_Text text_BtnHello; 

    [Header("=== 气泡组件 ===")]
    public GameObject bubbleObj_Commander; 
    public TMP_Text bubbleText_Commander;  
    public GameObject bubbleObj_Agent;     
    public TMP_Text bubbleText_Agent;      

    [Header("=== 档案组件 ===")]
    public TMP_Text text_CaseDetail; 

    private string _cacheTitle;
    private string _cacheBackground;
    
    // [新增] 内部状态标记：是否已经打过招呼了
    private bool _hasSaidHello = false;

    void Awake()
    {
        state_Generating.SetActive(true);
        state_Dialogue.SetActive(false);
        state_CaseFile.SetActive(false);
        
        if(btn_SayHello) btn_SayHello.gameObject.SetActive(false);
        if(btn_SayHello) btn_SayHello.onClick.AddListener(OnHelloClicked);
    }

    public void ShowGenerating()
    {
        gameObject.SetActive(true);
        state_Generating.SetActive(true);
        state_Dialogue.SetActive(false);
        state_CaseFile.SetActive(false);
    }

    public void StartBriefingSequence(string title, string background)
    {
        _cacheTitle = title;
        _cacheBackground = background;
        
        // 重置状态
        _hasSaidHello = false; 
        if(text_BtnHello) text_BtnHello.text = "Hello?"; // 重置按钮文字

        state_Generating.SetActive(false);
        state_Dialogue.SetActive(true);

        if(bubbleObj_Commander) bubbleObj_Commander.SetActive(false);
        if(bubbleObj_Agent) bubbleObj_Agent.SetActive(false);

        StartCoroutine(PlayDialogueRoutine());
    }

    IEnumerator PlayDialogueRoutine()
    {
        // === Step A: 长官说话 ===
        HighlightCharacter(true); 

        ShowBubble(true, $"“听着，新来的。这里有一起棘手的案件——《{_cacheTitle}》。你必须立刻去处理。”");
        yield return WaitForInput();

        ShowBubble(true, "“但我必须警告你，这次行动你不能直接干涉现实。我已经给你指派了一个搭档……”");
        yield return WaitForInput();

        ShowBubble(true, "“虽然这家伙是个笨蛋 AI，但你必须通过它来查明真相。这是规矩。”");
        yield return WaitForInput();

        // === Step B: Agent 说话 ===
        HighlightCharacter(false); 

        ShowBubble(false, "“诶？是在叫我吗？长官你刚才是不是说‘笨蛋’了？”");
        yield return WaitForInput();

        ShowBubble(false, "“咳咳... 你好呀人类！我是你的搭档！虽然我不知道要做什么，但我们会配合得很完美的，对吧？”");
        yield return WaitForInput();

        // === Step C: 结束对话，出现按钮 ===
        // 注意：这里不要关掉 Agent 的气泡，因为点击 Hello 后它还要说话
        if(bubbleObj_Commander) bubbleObj_Commander.SetActive(false);
        // if(bubbleObj_Agent) bubbleObj_Agent.SetActive(false); <--- 注释掉这行，让气泡留着
        
        btn_SayHello.gameObject.SetActive(true);
    }

    IEnumerator WaitForInput()
    {
        yield return null; 
        while (!Input.GetMouseButtonDown(0))
        {
            yield return null;
        }
    }

    // [核心修改] 处理按钮点击逻辑
    void OnHelloClicked()
    {
        if (!_hasSaidHello)
        {
            // --- 第一阶段：打招呼 ---
            
            // 1. Agent 开心回复
            ShowBubble(false, "“哇！你好呀！(开心扭动) 看来我们要开始大干一场了！”");
            
            // 2. 按钮文字变更
            if(text_BtnHello) text_BtnHello.text = "开始调查";
            
            // 3. 标记状态，下次点击就是进档案了
            _hasSaidHello = true;
        }
        else
        {
            // --- 第二阶段：进入案件档案 ---
            
            state_Dialogue.SetActive(false);
            state_CaseFile.SetActive(true);

            if(text_CaseDetail) 
                text_CaseDetail.text = $"【案件档案：{_cacheTitle}】\n\n{_cacheBackground}";
        }
    }

    void ShowBubble(bool isCommander, string content)
    {
        if(bubbleObj_Commander) bubbleObj_Commander.SetActive(isCommander);
        if(bubbleObj_Agent) bubbleObj_Agent.SetActive(!isCommander);

        if (isCommander && bubbleText_Commander) bubbleText_Commander.text = content;
        else if (!isCommander && bubbleText_Agent) bubbleText_Agent.text = content;
    }

    void HighlightCharacter(bool isCommander)
    {
        if(img_Commander) img_Commander.color = isCommander ? Color.white : Color.gray;
        if(img_Agent) img_Agent.color = isCommander ? Color.gray : Color.white;
    }
}