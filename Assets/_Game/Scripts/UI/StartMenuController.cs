using UnityEngine;
using TMPro;
using UnityEngine.UI;

public class StartMenuController : MonoBehaviour
{
    [Header("=== 步骤面板 ===")]
    public GameObject Step1_World;
    public GameObject Step2_Case;
    public GameObject Step3_Name;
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
        if (string.IsNullOrWhiteSpace(_worldSetting)) _worldSetting = "标准逻辑推理世界"; // 默认值
        ShowStep(2);
    }

    // 2. 确认案件 -> 去名字
    public void OnConfirmCase()
    {
        _caseStyle = Input_Case.text;
        if (string.IsNullOrWhiteSpace(_caseStyle)) _caseStyle = "本格推理"; // 默认值
        ShowStep(3);
    }

    public void OnConfirmNameAndStart()
        {
            if (!string.IsNullOrWhiteSpace(Input_Name.text))
                _playerName = Input_Name.text;

            // [修改核心逻辑] 
            // 1. 关闭当前的 StartMenu
            gameObject.SetActive(false); 

            // 2. 打开 Briefing 面板，并显示"生成中"状态
            if (GameUIManager.Instance && GameUIManager.Instance.BriefingController)
            {
                // 确保父物体是开着的
                GameUIManager.Instance.Panel_Briefing.SetActive(true);
                // 调用控制器显示 Loading 界面
                GameUIManager.Instance.BriefingController.ShowGenerating();
            }

            // 3. 组装 Prompt 并呼叫 WorldManager (保持不变)
            string userRequest = BuildUserRequest();
            if (WorldManagerAgent.Instance != null)
            {
                WorldManagerAgent.Instance.StartGenerationWithUserPrefs(userRequest);
            }
        }

    // --- 辅助逻辑 ---

    void ShowStep(int stepIndex)
    {
        Step1_World.SetActive(stepIndex == 1);
        Step2_Case.SetActive(stepIndex == 2);
        Step3_Name.SetActive(stepIndex == 3);
        LoadingOverlay.SetActive(false);
    }

    string BuildUserRequest()
    {
        // 这里生成的文本会直接插入到 System Prompt 中
        return $@"
[User Preferences from Start Menu]
1. World Setting/Tone: {_worldSetting}
2. Case Style/Features: {_caseStyle}
3. Player Name: {_playerName}
[Instruction]: Integrate these preferences into the generated story and world.";
    }
}