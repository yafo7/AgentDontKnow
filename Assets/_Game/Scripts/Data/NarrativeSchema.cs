using System.Collections.Generic;
using UnityEngine;

// ==========================================
// 脚本: NarrativeSchema.cs
// 作用: 定义 AI 生成内容的数据结构 (DTO) 和交互信号
// ==========================================

// --- 1. 世界管理者数据 (The Script) ---

// 章节上下文 (剧本)
[System.Serializable]
public class StoryChapterContext
{
    public string ChapterID;
    public int TurnDuration;

    [Header("Surface Layer (明线)")]
    public string SurfaceTitle;
    public string SurfaceBackground;
    
    [Header("Shadow Layer (暗线)")]
    public string HiddenTruth;
    public string KeyEvidenceID;
    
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
    public string RelatedTruthClue;
    public bool IsCompleted;
}

// [核心] 世界生成整合包 (World Generation Package)
// 用于一次性接收 AI 返回的 JSON
[System.Serializable]
public class WorldGenerationPackage
{
    // 1. 章节剧本
    public StoryChapterContext chapter_context;
    
    // 2. AI 生成的新 NPC 列表 (引用 WorldSchema 里的 NPCProfile)
    public List<NPCProfile> new_npcs; 
    
    // 3. AI 设计的任务链
    public List<MissionPacket> mission_chain;
}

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
    public MediaNarrative GeneratedNews; // 引用 WorldSchema 里的类
}