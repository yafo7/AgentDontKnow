using UnityEngine;
using TMPro;
using UnityEngine.UI;

public class LogItemData : MonoBehaviour
{
    // 定义这条消息的类型
    public LogUIManager.LogChannel Channel;

    [Header("UI 组件引用")]
    public TMP_Text NameText;    // 显示名字 (如: [助手])
    public TMP_Text ContentText; // 显示具体内容

    // 初始化方法
    public void Init(LogUIManager.LogChannel channel, string name, string content)
    {
        Channel = channel;

        if (NameText) NameText.text = name;
        if (ContentText) ContentText.text = content;

        // --- 简单的颜色区分 (可选) ---
        if (ContentText)
        {
            switch (channel)
            {
                case LogUIManager.LogChannel.Agent:
                    ContentText.color = new Color(1f, 0.8f, 0.2f); // 黄色
                    break;
                case LogUIManager.LogChannel.Commander: // 任务
                    ContentText.color = new Color(0f, 1f, 1f);     // 青色
                    break;
                case LogUIManager.LogChannel.NPC:
                    ContentText.color = Color.white;               // 白色
                    break;
                default:
                    ContentText.color = Color.gray;                // 系统/其他灰色
                    break;
            }
        }
    }
}