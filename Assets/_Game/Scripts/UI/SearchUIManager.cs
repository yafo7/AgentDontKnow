using UnityEngine;
using TMPro;
using UnityEngine.UI;
using System.Collections.Generic;

public class SearchUIManager : MonoBehaviour
{
    public static SearchUIManager Instance;

    [Header("UI References")]
    // [已废弃] 旧的文本框引用。为了不报错保留了变量，但逻辑中不再使用。
    // 你可以在 Inspector 里把这个变量留空，或者之后删掉。
    public TMP_Text SceneDescriptionText; 
    
    public Image SceneBackgroundImage;    // (预留) 显示场景底图
    
    public Transform ButtonGridRoot;      // 按钮生成的父节点
    public GameObject ActionButtonPrefab; // 按钮预制体

    // [新增] 防止每次切回来都重复发一遍场景描述
    private string lastLoadedDescription = "";

    void Awake()
    {
        Instance = this;
    }

    void OnEnable()
    {
        // 每次打开界面，尝试获取最新数据
        if (WorldManagerAgent.Instance != null && WorldManagerAgent.Instance.CurrentSceneData != null)
        {
            LoadSceneData(WorldManagerAgent.Instance.CurrentSceneData);
        }
        else
        {
            // 数据未就绪时的提示 -> 发送到 Log
            if (LogUIManager.Instance != null)
            {
                LogUIManager.Instance.AddLog(LogUIManager.LogChannel.System, "系统", "正在建立现场连接...");
            }
        }
    }

    // --- 核心逻辑: 加载数据 ---
    public void LoadSceneData(SceneSearchData data)
    {
        // 1. [修改点] 环境描写 -> 发送给 LogUIManager
        // 只有当描述发生变化（新场景）时才发送，避免刷屏
        if (lastLoadedDescription != data.Description)
        {
            // 使用 Commander 频道作为“旁白/环境”描述 (青色字体)
            LogUIManager.Instance.AddLog(LogUIManager.LogChannel.Commander, "现场观察", data.Description);
            lastLoadedDescription = data.Description;
        }
        else
        {
            // 如果是同一个场景，只发一个简短提示 (可选)
            // LogUIManager.Instance.AddLog(LogUIManager.LogChannel.System, "系统", "继续搜查现场...");
        }
        
        // 2. (预留) 切换底图
        // if (SceneBackgroundImage) { ... }

        // 3. 生成按钮
        GenerateButtons(data);
    }

    void GenerateButtons(SceneSearchData data)
    {
        // [修改点] 清理旧按钮 (使用倒序删除，这是最安全的删除子物体方式)
        for (int i = ButtonGridRoot.childCount - 1; i >= 0; i--)
        {
            Transform child = ButtonGridRoot.GetChild(i);
            
            // 确保不误删模板(如果模板不小心放在了Grid下)
            if (ActionButtonPrefab != null && child.gameObject == ActionButtonPrefab)
            {
                child.gameObject.SetActive(false);
                continue;
            }
            Destroy(child.gameObject);
        }

        // 生成新按钮
        if (data.Interactables != null)
        {
            for (int i = 0; i < data.Interactables.Count; i++)
            {
                var item = data.Interactables[i];
                CreateActionButton(item.Name, i);
            }
        }
    }

    void CreateActionButton(string itemName, int index)
    {
        if (!ActionButtonPrefab || !ButtonGridRoot) return;

        GameObject btnObj = Instantiate(ActionButtonPrefab, ButtonGridRoot);
        btnObj.SetActive(true);
        
        // 设置按钮文字
        TMP_Text btnText = btnObj.GetComponentInChildren<TMP_Text>();
        if (btnText) btnText.text = $"🔍 {itemName}";

        // 绑定点击事件
        Button btn = btnObj.GetComponent<Button>();
        if (btn)
        {
            int capturedIndex = index;
            string capturedName = itemName;
            
            btn.onClick.RemoveAllListeners();
            btn.onClick.AddListener(() => OnItemClicked(capturedName, capturedIndex));
        }
    }

    // --- [修改点] 交互反馈 ---
    void OnItemClicked(string itemName, int index)
    {
        string resultText = "没有什么特别的发现。";
        
        // 1. 获取结果
        if (WorldManagerAgent.Instance != null)
        {
            resultText = WorldManagerAgent.Instance.InvestigateItem(index);
        }

        // 2. [修改点] 输出 -> 发送给 LogUIManager
        // 我们使用 Agent (助手) 频道，这样文字是黄色的，感觉像助手在分析给你听
        LogUIManager.Instance.AddLog(LogUIManager.LogChannel.Agent, $"调查: {itemName}", resultText);
    }
}