using UnityEngine;

public class InterrogationLayerController : MonoBehaviour
{
    [Header("=== 子面板容器 ===")]
    public GameObject Panel_Selection; // 选人界面 (放 ContactListRoot)
    public GameObject Panel_Room;      // 审讯室界面 (放 Log, Input, Dashboard)

    // [删除] 内部返回按钮相关的代码已移除

    /// <summary>
    /// 进入【选人模式】：显示列表，隐藏对话框
    /// (这个方法会在 GameUIManager 进入 Interrogate 模式时自动调用)
    /// </summary>
    public void ShowSelectionPanel()
    {
        if(Panel_Selection) Panel_Selection.SetActive(true);
        if(Panel_Room) Panel_Room.SetActive(false);
    }

    /// <summary>
    /// 进入【审讯模式】：隐藏列表，显示对话框
    /// (这个方法会在点击 NPC 头像按钮时调用)
    /// </summary>
    public void EnterInterrogationRoom()
    {
        if(Panel_Selection) Panel_Selection.SetActive(false);
        if(Panel_Room) Panel_Room.SetActive(true);
    }
}