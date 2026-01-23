using System.Collections.Generic;
using UnityEngine;
using System;

// ==========================================
// 脚本: WorldSchema.cs
// 作用: 定义世界的物理规则、静态结构和最终存档容器
// ==========================================

// --- 0. 核心枚举 ---
public enum CausalityType { Explicit, Ambiguous, Unknown, Chaos }

public enum SocialStratum 
{ 
    Underground = 0, 
    Surface = 1,     
    Elite = 2,       
    DeepState = 3    
}

// 线索等级枚举
public enum ClueTier
{
    Trash = 0, // 无关线索
    Low = 1,   // 初级线索
    High = 2,  // 高级线索
    Core = 3   // 核心线索
}

// --- 1. 世界状态层 ---
[System.Serializable]
public class WorldState
{
    public int TrueSecurityLevel = 50; 
    public int TrueTechLevel = 10;    
    public int TrueHope = 50;          
    public List<InfrastructureModule> Infrastructures = new List<InfrastructureModule>();
    public SerializableDictionary<string, int> PsychoClimate = new SerializableDictionary<string, int>();
    public List<Institution> Institutions = new List<Institution>();
    public List<string> CulturalTaboos = new List<string>();
    
    // 活着的 NPC 实体
    public List<NPCProfile> ActiveNPCs = new List<NPCProfile>();
}

[System.Serializable]
public class InfrastructureModule
{
    public string ID;
    public string Type;
    public int Integrity;
    public int Load;
    public bool IsSabotaged;
}

[System.Serializable]
public class Institution
{
    public string Name;
    public int Efficiency;
    public int Corruption;
}

// --- 2. 历史与解释层 ---
[System.Serializable]
public class HistoricalEvent
{
    public string EventID;
    public int TurnIndex;
    public string RawFact;
    public CausalityType Causality; 
    public string MaterialCost;
}

[System.Serializable]
public class NarrativeMatrix
{
    public List<EventNarrativeWrapper> MediaCoverage = new List<EventNarrativeWrapper>();
}

[System.Serializable]
public class EventNarrativeWrapper
{
    public string EventID;
    public List<MediaNarrative> Narratives = new List<MediaNarrative>();
}

[System.Serializable]
public class MediaNarrative
{
    public string ChannelType;
    public string Narrative;
    public int TrustLevel;
}

// --- 3. 角色档案层 ---

[System.Serializable]
public class ClueData
{
    public string ID;
    public string Name;
    [TextArea] public string Description;
    public ClueTier Tier; 
    public string TargetNPC_ID; 
}

[System.Serializable]
public class NPCProfile
{
    public string ID;
    public string Name;
    public string Identity;
    public NPCPersonalityType Type; 
    public SocialStratum SocialClass; 
    public List<string> TrustedChannels;
    public int MaterialNeeds = 50; 
    public string CurrentState = "Idle";
    public int PerceivedSecurity = 50;
    public string LongTermGoal; 
    public string ShortTermGoal; 
    public List<string> Tags = new List<string>();

    [TextArea] public string SecretKnowledge; 

    public int DisclosureStage = 0;
    public List<string> SeenClueIDs = new List<string>();

    [TextArea] public string Testimony_L1; 
    [TextArea] public string Testimony_L2; 

    public string RequiredClue_L1; 
    public string RequiredClue_L2; 
}

[System.Serializable]
public class PlayerProfile
{
    public int HP = 100;
    public int SAN = 100;
    public int Authority = 20;
    public SocialStratum CurrentClass = SocialStratum.Surface; 
    public List<string> Tags = new List<string>();
    public List<ClueData> Inventory = new List<ClueData>();
}

// --- 4. 导演与潜伏层 ---
[System.Serializable]
public class LatentEntity
{
    public string ID;
    public bool IsActive;
    public string ActivationLogic;
    public string ResultEventPayload;
}

[System.Serializable]
public class NarrativeDirector
{
    public string CurrentChapterTheme = "迷茫与傲慢";
    public List<string> KeyMilestones = new List<string>();
}

// --- 5. 终极存档容器 (The Save File) ---
[System.Serializable]
public class GameSaveData
{
    public int TurnCount = 0;
    
    // 静态/物理数据
    public WorldState World = new WorldState();
    public List<HistoricalEvent> HistoryArchive = new List<HistoricalEvent>();
    public NarrativeMatrix PublicNarrative = new NarrativeMatrix();
    public PlayerProfile Player = new PlayerProfile();
    public List<LatentEntity> DormantSeeds = new List<LatentEntity>();
    public NarrativeDirector Director = new NarrativeDirector();
    
    // 动态/叙事数据
    public StoryChapterContext CurrentChapter = new StoryChapterContext();
    public List<MissionPacket> ActiveMissions = new List<MissionPacket>(); 
    public List<InvestigationReport> PlayerReports = new List<InvestigationReport>();

    // --- [新增] 推理系统核心数据 ---
    // 1. 推理蓝图 (A+B=C 的正确公式表)
    public List<DeductionRule> DeductionRules = new List<DeductionRule>();
    
    // 2. 结局真相 (用于最后判分)
    public CaseTruthData CaseTruth = new CaseTruthData();
}

// --- 工具类 ---
[System.Serializable]
public class SerializableDictionary<TKey, TValue> : Dictionary<TKey, TValue>, ISerializationCallbackReceiver
{
    [SerializeField] private List<TKey> keys = new List<TKey>();
    [SerializeField] private List<TValue> values = new List<TValue>();

    public void OnBeforeSerialize()
    {
        keys.Clear();
        values.Clear();
        foreach (KeyValuePair<TKey, TValue> pair in this)
        {
            keys.Add(pair.Key);
            values.Add(pair.Value);
        }
    }

    public void OnAfterDeserialize()
    {
        this.Clear();
        if (keys.Count != values.Count) return;
        for (int i = 0; i < keys.Count; i++)
            this[keys[i]] = values[i];
    }
}