using UnityEngine;
using System.Collections;
using System.Collections.Generic;

public class WorldManagerAgent : MonoBehaviour
{
    public static WorldManagerAgent Instance;

    [Header("配置")]
    [TextArea(3, 5)] public string WorldSettingNote = "Enrt/Pea 历史悬疑";
    public GameObject NpcPrefab; 
    public Transform NpcRoot;    

    void Awake() { if (Instance == null) Instance = this; }
    void Start() { StartCoroutine(InitChapterOne()); }

IEnumerator InitChapterOne()
    {
        var ui = GameUIManager.Instance;
        if(ui) ui.AddLog("【系统】正在重构历史档案...", "#FFD700");

        string context = @"
        [Background]
        The country was founded by Enrt. General Pea took power via a coup.
        Official history deleted the truth.
        [Conflict]
        Player found Enrt's diary. Player needs to ask witnesses about the 'Year of the Coup'.
        ";

        // --- [核心修改] Prompt 逻辑升级 ---
        string systemPrompt = $@"You are the Lead Writer.
        [SETTING]: {context}
        
        [TASK]: 
        1. Generate **3 distinct NPCs** who were witnesses to the coup 
        2. Create a **Sequential Detective Story** with 3 NPCS.
        3. Assign a unique 'SecretKnowledge' to each NPC.
        4. **CRITICAL: Generate a Mission Chain containing EXACTLY 3 Missions.**
           - You MUST create one specific mission for EACH generated NPC.
           - The player must interview NPC A, then NPC B, then NPC C.
           - Ensure 'TargetNPC_ID' matches the ID of the generated NPCs perfectly.
        5. Create a unique 'HeldClue' item for EACH NPC.** - This clue validates their secret (e.g., a photo, a diary page, a badge).

        [LOGIC CHAIN]:
        1. **NPC_1 (The Guide)**: 
            - Easily gives up 'Clue_1'.
            - 'RequiredClueID': """" (None).
        2. **NPC_2 (The Skeptic)**: 
            - Refuses to speak until shown 'Clue_1'.
            - 'RequiredClueID': ""Clue_1"".
            - Gives 'Clue_2' after unlock.
        3. **NPC_3 (The Gatekeeper)**: 
            - Refuses to speak until shown 'Clue_2'.
            - 'RequiredClueID': ""Clue_2"".

        [OUTPUT]: JSON matching 'WorldGenerationPackage'.
        1. All display text in SIMPLIFIED CHINESE.
        2. Format:
        {{
            ""chapter_context"": {{ ... }},
            ""new_npcs"": [
                {{ 
                    ""ID"":""NPC_1"", 
                    ""Name"":""..."", 
                    ""RequiredClueID"": """", 
                    ""HeldClue"": {{ ""ID"": ""Clue_1"", ... }},
                    ...
                }},
                {{ 
                    ""ID"":""NPC_2"", 
                    ""Name"":""..."", 
                    ""RequiredClueID"": ""Clue_1"", 
                    ""HeldClue"": {{ ""ID"": ""Clue_2"", ... }},
                    ...
                }},
                {{ 
                    ""ID"":""NPC_3"", 
                    ""Name"":""..."", 
                    ""RequiredClueID"": ""Clue_2"", 
                    ...
                }}
            ],
            ""mission_chain"": [ ... ]
        }}";

        DeepSeekService.Instance.SendRequest(systemPrompt, "Start generation.", OnScriptGenerated);
        yield return null;
    }

    void OnScriptGenerated(string rawJson)
    {
        string cleanJson = rawJson.Replace("```json", "").Replace("```", "").Trim();
        try
        {
            WorldGenerationPackage result = JsonUtility.FromJson<WorldGenerationPackage>(cleanJson);

            if (WorldSimSystem.Instance != null)
            {
                var db = WorldSimSystem.Instance.CurrentData;
                db.CurrentChapter = result.chapter_context;
                db.ActiveMissions = result.mission_chain;
                
                if (result.new_npcs != null)
                {
                    db.World.ActiveNPCs.AddRange(result.new_npcs);
                    SpawnNPCs(result.new_npcs);

                    // 1. 在场景里生成 NPC
                    SpawnNPCs(result.new_npcs);

                    // 2. [新增] 在 UI 上生成通讯录按钮！
                    if (GameUIManager.Instance != null)
                    {
                        GameUIManager.Instance.GenerateContactButtons(result.new_npcs);
                    }
                }
            }

            // [修改] 更新 UI 显示任务
            var ui = GameUIManager.Instance;
            if (ui && result.mission_chain.Count > 0)
            {
                var m = result.mission_chain[0];
                ui.UpdateMissionDisplay(m.Title, m.Description);
                ui.AddLog($"【任务更新】{m.Title}", "#00FF00");
            }
        }
        catch (System.Exception e) { Debug.LogError($"解析失败: {e.Message}"); }
    }

    void SpawnNPCs(List<NPCProfile> profiles)
    {
        if (!NpcPrefab) return;
        foreach (var data in profiles)
        {
            GameObject newObj = Instantiate(NpcPrefab, NpcRoot);
            newObj.name = data.ID;
            var agent = newObj.GetComponent<NPCAgent>();
            if (agent) agent.Profile = data;
        }
    }
}