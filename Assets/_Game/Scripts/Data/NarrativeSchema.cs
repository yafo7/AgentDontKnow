using System.Collections.Generic;
using UnityEngine;

// ==========================================
// 脚本: NarrativeSchema.cs
// 作用: 定义 AI 生成内容的数据结构 (DTO) 和交互信号
// ==========================================

// --- [核心] NPC 性格类型枚举 ---
public enum NPCPersonalityType
{
    Helper = 0,    // 简单/直白
    Stoic = 1,     // 沉稳
    Deceptive = 2  // 狡猾
}

// --- [新增] 推理合成规则 (The Blueprint) ---
// 这是 AI 在生成阶段预设好的“正确公式”，用于 DeduceManager 本地查表
[System.Serializable]
public class DeductionRule
{
    // 输入条件 (例如 ["Clue_Raincoat", "Clue_Mud"])
    public List<string> InputIDs; 
    
    // 输出结果类型 ("Motive" 或 "Action")
    public string ResultType; 
    
    // 输出的结论文本 (标准答案)
    public string ResultText;
    
    // 生成的合成线索 ID (例如 "Syn_Motive_NPC2") -> 对应结局 Q3 的答案
    public string ResultID;

    // 指向哪个 NPC (用于辅助判断)
    public string TargetNPC_ID;
}

// --- [新增] 案件真相数据 (The Absolute Truth) ---
// 用于结局阶段 (EndingPanel) 的 5 题判分
[System.Serializable]
public class CaseTruthData
{
    // Q5: 真凶是谁
    public string TrueKillerID; 
    
    // Q1: 正确的行为时间线 (顺序：[NPC_A行为, NPC_B行为, NPC_C行为])
    public List<string> TrueSequence; 
    
    // Q2: 哪份口供是谎言 (Testimony ID)
    public string LieTestimonyID; 
    
    // Q3: 唯一成立的杀人动机 (Synthetic Clue ID)
    public string KillerMotiveID; 
    
    // Q4: 铁证/核心线索 (Core Clue ID)
    public string IroncladProofID; 
}

// --- 1. 世界管理者数据 (The Script) ---

// 章节上下文
[System.Serializable]
public class StoryChapterContext
{
    public string ChapterID;
    public int TurnDuration;

    [Header("Surface Layer (明线)")]
    public string SurfaceTitle;
    [TextArea] public string SurfaceBackground; 
    
    [Header("Shadow Layer (暗线)")]
    public string HiddenTruth;
    public string CoreTrickDescription; 
    
    [Header("Atmosphere")]
    public string WorldAmbience;
}

// 任务包
[System.Serializable]
public class MissionPacket
{
    public string MissionID;
    public string TargetNPC_ID; 
    public string Title;
    [TextArea] public string Description;
    public string RequiredAction; 
    public bool IsCompleted;
}

// 搜证交互单项
[System.Serializable]
public class SceneItem
{
    public string Name;        // 按钮文字
    [TextArea] public string ResultText;  // 反馈文本
    public bool IsTrap;        // 是否是干扰项
    public ClueData LootClue;  // 掉落的线索
}

// 犯罪现场数据包
[System.Serializable]
public class SceneSearchData
{
    public string SceneID;     
    public string SceneTitle;  
    [TextArea] public string Description; 
    public List<SceneItem> Interactables; 
}

// [核心] 世界生成整合包 (World Generation Package)
[System.Serializable]
public class WorldGenerationPackage
{
    public StoryChapterContext chapter_context;
    
    // 生成的 NPC 列表
    public List<NPCProfile> new_npcs; 
    
    // 任务链
    public List<MissionPacket> mission_chain;

    // 犯罪现场列表
    public List<SceneSearchData> crime_scenes; 

    // [新增] 预设的推理蓝图 (配方表)
    public List<DeductionRule> deduction_rules;

    // [新增] 结局判定的真相数据
    public CaseTruthData case_truth;
}

// --- 辅助类 ---
[System.Serializable]
public class TruthEvaluationResult
{
    public bool IsCorrect;
    public int Score;
    public string ManagerFeedback;
    public string ConsequenceID;
}

// --- 2. 玩家接口数据 (The Interface) ---
public enum PlayerIntentType { Chat, Move, Investigate, SubmitTheory, SystemCommand }

[System.Serializable]
public class PlayerActionSignal
{
    public PlayerIntentType Intent;
    public string TargetObj;
    public string Content;
    public long Timestamp;
}

[System.Serializable]
public class InvestigationReport
{
    public string TargetEventID;
    [TextArea] public string PlayerTheory;
    public List<string> CitedEvidenceIDs;
}

// --- 3. NPC 认知数据 (The Mind) ---
[System.Serializable]
public class NPCMemoryFragment
{
    public string MemoryID;
    public string RelatedEventID;
    public string DistortedFact;
    public bool IsSecret;
    public float EmotionalImpact;
}

// --- 4. 世界演化数据 (The Consequence) ---
[System.Serializable]
public class WorldEventTrigger
{
    public string TriggerID;
    public string Description;
    public int SecurityImpact;
    public int EnergyImpact;
    public MediaNarrative GeneratedNews; 
}