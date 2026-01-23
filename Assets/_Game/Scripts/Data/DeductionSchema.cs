using UnityEngine;

// ==========================================
// 脚本: DeductionSchema.cs
// 作用: 定义推理系统专用的数据类型
// ==========================================

// 推理物品的类型
public enum LogicItemType
{
    Clue,       // 物理线索 (蓝色)
    Testimony,  // NPC口供 (黄色)
    Motive,     // [生成的] 杀人动机 (紫色) - 通过融合得出
    Action      // [生成的] 具体行为 (绿色) - 通过融合得出
}

// 统一的 UI 数据包 (用于在 UI 上拖拽)
[System.Serializable]
public class LogicItemData
{
    public string ID;           // 唯一ID
    public string DisplayName;  // 显示的名字
    public string Description;  // 详细描述 (发给AI看的内容)
    public LogicItemType Type;  // 类型
    
    public LogicItemData(string id, string name, string desc, LogicItemType type)
    {
        ID = id;
        DisplayName = name;
        Description = desc;
        Type = type;
    }
}

// AI 返回的推理结果包
[System.Serializable]
public class DeductionResultPacket
{
    public bool isSuccess;      // 是否成功
    public string resultType;   // AI返回的字符串: "Motive", "Action", "Valid", "Contradiction"
    public string resultText;   // 具体的结论文本
    public string reasoning;    // Agent 的思考过程
    
    // [可选] 如果成功，这里携带新生成的物品ID (对应 DeductionRule.ResultID)
    public string generatedID; 
}