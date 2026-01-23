using UnityEngine;
using TMPro;
using UnityEngine.UI;

public class StartMenuController : MonoBehaviour
{
    [Header("=== 步骤面板 ===")]
    public GameObject Step1_World;
    public GameObject Step2_Case;
    public GameObject Step3_Name;
    
    // [可选] 如果你不再使用StartMenu自带的Loading，可以不拖这个，
    // 因为我们会切换到 Briefing 面板去显示 Loading
    public GameObject LoadingOverlay; 

    [Header("=== 输入组件 ===")]
    public TMP_InputField Input_World;
    public TMP_InputField Input_Case;
    public TMP_InputField Input_Name;

    // 内部存储数据
    private string _worldSetting = "";
    private string _caseStyle = "";
    private string _playerName = "Detective";

    void Start()
    {
        // 初始化状态：只显示第一步
        ShowStep(1);
    }

    // --- 按钮点击事件 ---

    // 1. 确认世界观 -> 去案件
    public void OnConfirmWorld()
    {
        _worldSetting = Input_World.text;
        if (string.IsNullOrWhiteSpace(_worldSetting)) _worldSetting = "标准逻辑推理世界"; 
        
        Debug.Log($"[StartMenu] 第一步完成: {_worldSetting}");
        ShowStep(2);
    }

    // 2. 确认案件 -> 去名字
    public void OnConfirmCase()
    {
        _caseStyle = Input_Case.text;
        if (string.IsNullOrWhiteSpace(_caseStyle)) _caseStyle = "本格推理"; 
        
        Debug.Log($"[StartMenu] 第二步完成: {_caseStyle}");
        ShowStep(3);
    }

    // 3. [关键] 确认名字并开始游戏
    public void OnConfirmNameAndStart()
    {
        Debug.Log("[StartMenu] >>> 点击了开始生成按钮 <<<");

        // A. 获取名字
        if (Input_Name != null && !string.IsNullOrWhiteSpace(Input_Name.text))
            _playerName = Input_Name.text;

        // B. 组装发给 AI 的需求字符串
        string userRequest = BuildUserRequest();
        Debug.Log($"[StartMenu] 用户需求组装完毕: {userRequest}");

        // C. [核心] 呼叫 WorldManager 开始生成
        if (WorldManagerAgent.Instance != null)
        {
            Debug.Log("[StartMenu] 正在呼叫 WorldManagerAgent...");
            WorldManagerAgent.Instance.StartGenerationWithUserPrefs(userRequest);
        }
        else
        {
            Debug.LogError("【严重错误】场景里找不到 WorldManagerAgent！请检查 _GameManager 物体是否挂载了脚本。");
            return; // 没找到管理器就别继续了
        }

        // D. [UI切换] 关闭自己，打开 Briefing 面板
        // 我们把 Loading 画面交给 BriefingController 管理
        if (GameUIManager.Instance != null)
        {
            Debug.Log("[StartMenu] 正在切换到 Briefing 面板...");
            
            // 1. 打开 Briefing 面板
            if (GameUIManager.Instance.Panel_Briefing)
                GameUIManager.Instance.Panel_Briefing.SetActive(true);
            
            // 2. 让 Briefing 面板显示“生成中”
            if (GameUIManager.Instance.BriefingController)
                GameUIManager.Instance.BriefingController.ShowGenerating();
            
            // 3. 关闭 StartMenu (自己)
            gameObject.SetActive(false);
        }
        else
        {
            Debug.LogError("【错误】GameUIManager 没找到！UI 无法切换。");
        }
    }

    // --- 辅助逻辑 ---

    void ShowStep(int stepIndex)
    {
        if(Step1_World) Step1_World.SetActive(stepIndex == 1);
        if(Step2_Case) Step2_Case.SetActive(stepIndex == 2);
        if(Step3_Name) Step3_Name.SetActive(stepIndex == 3);
        if(LoadingOverlay) LoadingOverlay.SetActive(false);
    }

    string BuildUserRequest()
    {
        return $@"
[User Preferences from Start Menu]
1. World Setting/Tone: {_worldSetting}
2. Case Style/Features: {_caseStyle}
3. Player Name: {_playerName}
[Instruction]: Integrate these preferences into the generated story and world.";
    }
}