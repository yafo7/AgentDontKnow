using UnityEngine;
using TMPro;
using UnityEngine.UI;
using System.Collections.Generic;

public class SearchUIManager : MonoBehaviour
{
    public static SearchUIManager Instance;

    [Header("UI References")]
    // [已恢复] 现在它是核心输出组件！
    // 请务必在 Inspector 里把界面上那个显示描述的 Text (TMP) 拖进去
    public TMP_Text SceneDescriptionText; 
    
    public Image SceneBackgroundImage;    // (预留) 显示场景底图
    
    public Transform ButtonGridRoot;      // 按钮生成的父节点
    public GameObject ActionButtonPrefab; // 按钮预制体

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
            // [修复] 不再发给Log，而是直接显示在文本框里
            if (SceneDescriptionText)
            {
                SceneDescriptionText.text = "正在连接现场数据...\n(AI 生成中，请稍候...)";
            }
        }
    }

    // --- 核心逻辑: 加载数据 ---
    public void LoadSceneData(SceneSearchData data)
    {
        // [修复] 1. 环境描写 -> 直接覆盖显示到文本框
        if (SceneDescriptionText)
        {
            SceneDescriptionText.text = data.Description;
        }
        
        // 2. (预留) 切换底图
        // if (SceneBackgroundImage) { ... }

        // 3. 生成按钮 (逻辑不变)
        GenerateButtons(data);
    }

    void GenerateButtons(SceneSearchData data)
    {
        // 清理旧按钮 (倒序删除)
        for (int i = ButtonGridRoot.childCount - 1; i >= 0; i--)
        {
            Transform child = ButtonGridRoot.GetChild(i);
            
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
        
        TMP_Text btnText = btnObj.GetComponentInChildren<TMP_Text>();
        if (btnText) btnText.text = $" {itemName}";

        Button btn = btnObj.GetComponent<Button>();
        if (btn)
        {
            int capturedIndex = index;
            string capturedName = itemName;
            
            btn.onClick.RemoveAllListeners();
            btn.onClick.AddListener(() => OnItemClicked(capturedName, capturedIndex));
        }
    }

    // --- [修复] 交互反馈 ---
    void OnItemClicked(string itemName, int index)
    {
        string resultText = "没有什么特别的发现。";
        
        // 1. 获取结果
        if (WorldManagerAgent.Instance != null)
        {
            resultText = WorldManagerAgent.Instance.InvestigateItem(index);
        }

        // 2. [修复] 输出 -> 追加显示到文本框底部
        if (SceneDescriptionText)
        {
            // 格式：换两行，显示黄色的操作提示，然后显示结果
            SceneDescriptionText.text += $"\n\n<color=#FFFF00>> 调查 [{itemName}]:</color>\n{resultText}";
            
            // 如果你想做成每次清空只显示结果，可以用下面这行代替上面那行：
            // SceneDescriptionText.text = $"<color=#FFFF00>> 调查 [{itemName}]:</color>\n{resultText}";
        }
    }
}