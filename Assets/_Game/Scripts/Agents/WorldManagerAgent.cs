using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using System; 

public class WorldManagerAgent : MonoBehaviour
{
    public static WorldManagerAgent Instance;
    public event Action<string, string> OnGenerationFinished;

    [Header("配置")]
    [TextArea(3, 5)] public string WorldSettingNote = "白井智之风格的逻辑推理谜案";
    public GameObject NpcPrefab; 
    public Transform NpcRoot;    

    public List<SceneSearchData> GeneratedScenes = new List<SceneSearchData>();
    public SceneSearchData CurrentSceneData => (GeneratedScenes != null && GeneratedScenes.Count > 0) ? GeneratedScenes[0] : null;

    void Awake() { if (Instance == null) Instance = this; }

    public void StartGenerationWithUserPrefs(string userPreferences)
    {
        StartCoroutine(InitChapterOne(userPreferences));
    }

    IEnumerator InitChapterOne(string userPrefs)
    {
        if(GameUIManager.Instance) 
            GameUIManager.Instance.UpdateLoadingStatus("正在构建逻辑蓝图 (Blueprint Logic)...");

        // --- 精简后的 Prompt：保留核心逻辑，减少 Token 消耗 ---
        string systemPrompt = $@"
[ROLE]
Lead Writer for a honkaku detective game. Create a logic puzzle with a 'Blueprint'.

[USER PREF]: {userPrefs}

[REQUIREMENTS]
1. **Truth**: NPC_1(Innocent/Early), NPC_2(Innocent/Late), NPC_3(Killer/During).
2. **Clues**: Generate 1 Core(Tier:3), 2 High(Tier:2), 4 Low(Tier:1), 5 Trash(Tier:0).
   - **IMPORTANT**: Use INTEGER for 'Tier' (0,1,2,3).
   - Assign unique 'ID' to all items.

3. **Deduction Blueprint** (Strictly follow these 6 formulas using generated IDs):
   - Rule1(NPC_1 Motive): Low + Low
   - Rule2(NPC_2 Motive): High + Low
   - Rule3(Killer Motive): Core + High
   - Rule4(NPC_1 Action): NPC_1_L1 + Low
   - Rule5(NPC_2 Action): NPC_2_L2 + High
   - Rule6(Killer Action): NPC_3_L2 + Core

[OUTPUT JSON ONLY - NO COMMENTARY]
{{
    ""chapter_context"": {{ ""SurfaceTitle"": ""Case Name"", ""SurfaceBackground"": ""Intro..."" }},
    ""new_npcs"": [
        {{ ""ID"":""NPC_1"", ""Name"":""..."", ""Type"": 0, ""Testimony_L1"":""..."", ""Testimony_L2"":""..."", ""SecretKnowledge"":""..."" }},
        {{ ""ID"":""NPC_2"", ""Name"":""..."", ""Type"": 1, ""Testimony_L1"":""..."", ""Testimony_L2"":""..."", ""RequiredClue_L2"":""(ClueID)"" }},
        {{ ""ID"":""NPC_3"", ""Name"":""..."", ""Type"": 2, ""Testimony_L1"":""..."", ""Testimony_L2"":""..."", ""RequiredClue_L1"":""(ClueID)"", ""RequiredClue_L2"":""(CoreID)"" }}
    ],
    ""crime_scenes"": [
        {{
            ""SceneID"": ""Scene_Indoor"", ""SceneTitle"": ""Indoor"", ""Description"": ""..."",
            ""Interactables"": [
                {{ ""Name"":""Item1"", ""IsTrap"":false, ""ResultText"":""..."", ""LootClue"": {{ ""ID"":""C_Core"", ""Name"":""..."", ""Description"":""..."", ""Tier"":3, ""TargetNPC_ID"":""NPC_3"" }} }},
                {{ ""Name"":""Trash1"", ""IsTrap"":true, ""ResultText"":""..."", ""LootClue"": null }}
            ]
        }},
        {{ ""SceneID"": ""Scene_Public"", ""Interactables"":[...] }},
        {{ ""SceneID"": ""Scene_Outdoor"", ""Interactables"":[...] }}
    ],
    ""deduction_rules"": [
        {{ ""InputIDs"": [""C_Low1"", ""C_Low2""], ""ResultType"": ""Motive"", ""ResultText"": ""..."", ""TargetNPC_ID"": ""NPC_1"", ""ResultID"": ""Syn_M1"" }}
    ],
    ""case_truth"": {{
        ""TrueKillerID"": ""NPC_3"",
        ""TrueSequence"": [""NPC1 enters"", ""NPC3 kills"", ""NPC2 enters""],
        ""LieTestimonyID"": ""NPC_3_L2"",
        ""KillerMotiveID"": ""Syn_M3"",
        ""IroncladProofID"": ""C_Core""
    }}
}}";

        DeepSeekService.Instance.SendRequest(systemPrompt, "Generate JSON", OnScriptGenerated);
        yield return null;
    }

    void OnScriptGenerated(string rawJson)
    {
        // [新增] 打印原始 JSON，方便排查错误
        Debug.Log($"<color=cyan>【AI 返回数据】:</color> {rawJson}");

        string cleanJson = rawJson;
        int startIndex = rawJson.IndexOf('{');
        int endIndex = rawJson.LastIndexOf('}');

        if (startIndex >= 0 && endIndex > startIndex)
            cleanJson = rawJson.Substring(startIndex, endIndex - startIndex + 1);
        else
        {
            Debug.LogError($"JSON 格式错误 (找不到大括号): {rawJson}");
            FallbackWithDebugData(); // [新增] 失败时加载兜底数据
            return;
        }

        try
        {
            WorldGenerationPackage result = JsonUtility.FromJson<WorldGenerationPackage>(cleanJson);

            // 检查解析结果是否为空 (关键检查)
            if (result == null || result.crime_scenes == null || result.crime_scenes.Count == 0)
            {
                Debug.LogError("JSON 解析成功但数据为空，可能是字段名不匹配或枚举解析失败！");
                FallbackWithDebugData();
                return;
            }

            // 1. NPC ID 补全
            if (result.new_npcs != null)
            {
                for (int i = 0; i < result.new_npcs.Count; i++)
                    if (string.IsNullOrEmpty(result.new_npcs[i].ID)) result.new_npcs[i].ID = $"NPC_{i}";
            }

            // 2. 场景数据赋值
            GeneratedScenes = result.crime_scenes;

            // 3. 存入 WorldSimSystem
            if (WorldSimSystem.Instance != null)
            {
                var db = WorldSimSystem.Instance.CurrentData;
                db.CurrentChapter = result.chapter_context;
                db.ActiveMissions = result.mission_chain;
                db.DeductionRules = result.deduction_rules ?? new List<DeductionRule>();
                db.CaseTruth = result.case_truth ?? new CaseTruthData();
                
                if (result.new_npcs != null)
                {
                    db.World.ActiveNPCs.AddRange(result.new_npcs);
                    SpawnNPCs(result.new_npcs);
                    if (GameUIManager.Instance != null)
                        GameUIManager.Instance.GenerateContactButtons(result.new_npcs);
                }
            }

            string title = result.chapter_context?.SurfaceTitle ?? "加载完成";
            string intro = result.chapter_context?.SurfaceBackground ?? "点击进入搜查...";
            OnGenerationFinished?.Invoke(title, intro);
        }
        catch (System.Exception e) 
        { 
            Debug.LogError($"JSON 解析异常: {e.Message}");
            FallbackWithDebugData();
        }
    }

    // [新增] 兜底数据，保证 UI 不会白板，方便调试
    void FallbackWithDebugData()
    {
        if(GameUIManager.Instance) GameUIManager.Instance.UpdateLoadingStatus("生成异常，加载调试数据...");
        
        GeneratedScenes = new List<SceneSearchData>();
        var debugScene = new SceneSearchData { 
            SceneTitle = "调试现场", 
            Description = "AI 生成失败，这是本地备用数据。", 
            Interactables = new List<SceneItem>() 
        };
        debugScene.Interactables.Add(new SceneItem { 
            Name = "调试线索", 
            ResultText = "这是一个测试线索。", 
            LootClue = new ClueData { ID="Debug_1", Name="DebugItem", Tier=ClueTier.Low } 
        });
        GeneratedScenes.Add(debugScene);
        
        OnGenerationFinished?.Invoke("调试模式", "AI 数据生成失败，已加载本地备份。请检查 Console 日志。");
    }

    // 下面保持不变 ...
    public SceneSearchData GetSceneData(int index) {
        if (GeneratedScenes != null && index >= 0 && index < GeneratedScenes.Count) return GeneratedScenes[index];
        return null;
    }
    
    public string InvestigateItem(int sceneIndex, int itemIndex) {
        // ... (保持原样，略) ...
        // 为了节省篇幅，请保留你原来的 InvestigateItem 代码，这里没有改动
        SceneSearchData targetScene = GetSceneData(sceneIndex);
        if (targetScene == null || targetScene.Interactables == null) return "无效数据";
        if (itemIndex < 0 || itemIndex >= targetScene.Interactables.Count) return "无效目标";
        var item = targetScene.Interactables[itemIndex];
        string agentComment = AssistantAgent.Instance != null ? AssistantAgent.Instance.GetReactionToItem(item.Name, item.IsTrap) : "";
        if (item.IsTrap || item.LootClue == null || item.LootClue.Tier == ClueTier.Trash)
            return $"<color=#FF00FF><b>Agent:</b> {agentComment}</color>\n\n{item.ResultText}\n<size=80%>(无价值的发现)</size>";
        else {
            if (item.LootClue != null && WorldSimSystem.Instance != null) {
                bool alreadyHas = WorldSimSystem.Instance.CurrentData.Player.Inventory.Exists(x => x.ID == item.LootClue.ID);
                if (!alreadyHas) {
                    WorldSimSystem.Instance.CollectClue(item.LootClue);
                    return $"<color=#00FF00><b>Agent:</b> {agentComment}</color>\n\n【调查结果】\n{item.ResultText}\n\n<color=yellow>已收录: {item.LootClue.Name}</color>";
                }
                return $"<color=#00FF00><b>Agent:</b> “长官，这个我们拿过了。”</color>\n\n{item.ResultText}";
            }
            return item.ResultText;
        }
    }

    void SpawnNPCs(List<NPCProfile> profiles) {
        if (!NpcPrefab) return;
        foreach (Transform child in NpcRoot) Destroy(child.gameObject);
        foreach (var data in profiles) {
            if (string.IsNullOrEmpty(data.ID)) continue; 
            GameObject newObj = Instantiate(NpcPrefab, NpcRoot);
            newObj.name = data.ID;
            var agent = newObj.GetComponent<NPCAgent>();
            if (agent) agent.InitializeFromProfile(data); 
        }
    }
}