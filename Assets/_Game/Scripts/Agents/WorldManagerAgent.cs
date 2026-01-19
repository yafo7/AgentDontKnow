using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using System; // 用于 Action 事件

public class WorldManagerAgent : MonoBehaviour
{
    public static WorldManagerAgent Instance;

    // 事件：当生成完成时触发 (参数：任务标题, 任务/剧情背景)
    public event Action<string, string> OnGenerationFinished;

    [Header("配置")]
    [TextArea(3, 5)] public string WorldSettingNote = "白井智之风格的逻辑推理谜案，剧情参考《象首迷宫》";
    public GameObject NpcPrefab; 
    public Transform NpcRoot;    

    // [核心数据] 存储当前生成的现场数据，供 SearchUIManager 读取
    public SceneSearchData CurrentSceneData;

    void Awake() { if (Instance == null) Instance = this; }
    
    // [修改 1] Start 不再自动执行，而是等待 StartMenu 呼叫
    void Start() { }

    // [修改 2] 公开方法，供 UI 控制器调用并传入用户设定
    public void StartGenerationWithUserPrefs(string userPreferences)
    {
        StartCoroutine(InitChapterOne(userPreferences));
    }

    // [修改 3] 协程增加参数接收用户设定
    IEnumerator InitChapterOne(string userPrefs)
    {
        // 1. 通知 UI 正在加载
        if(GameUIManager.Instance) 
            GameUIManager.Instance.UpdateLoadingStatus("正在根据您的设定构建世界... (Generating World)");

        // --- Prompt 配置 (白井智之风格 - 逻辑流) ---
        string context = @"
[Role]
You are a story-generation agent specializing in extreme honkaku detective fiction (Logic-driven Mystery).
[Core Philosophy]
World rules > characters. Logic closure > realism.
The crime mechanics must rely on institutional blind spots or twisted legal/social rules, NOT coincidences.

[Constraints]
- No fantasy, no supernatural, no future tech.
- Tone: Calm, Clinical, Precise.
";

        // --- 核心 Prompt 升级：集成 Scene Generation + 用户偏好 ---
        // [修改 4] 将 userPrefs 插入到 Prompt 中
        string systemPrompt = $@"You are the Lead Writer.
        [SETTING]: 
        {context}
        
        {userPrefs}

        [TASK]: 
        1. Design a Logic-Driven Mystery based on the SETTING and User Preferences.
        2. Generate **3 distinct NPCs** (Witnesses/Suspects).
        3. Create a **Sequential Detective Mission Chain**.
        4. **GENERATE A CRIME SCENE**:
            - Provide a vivid 'Description' of the location.
            - Create EXACTLY 4 interactable items ('Interactables').
            - **Rule of 4**: 
              * 3 items MUST be Valid Clues (contain 'LootClue').
              * 1 item MUST be a 'Red Herring' (Trap). It is a nonsense/funny item with NO clue. (e.g., 'A cat judging you', 'Empty pizza box').
        
        [OUTPUT REQUIREMENT]: 
        1. **OUTPUT ONLY RAW JSON**. Do not include markdown tags, introduction, or explanations.
        2. Ensure all strings are properly escaped for JSON.
        3. Use SIMPLIFIED CHINESE for all display text.
        
        [JSON FORMAT]:
        {{
            ""chapter_context"": {{ 
                ""SurfaceTitle"": ""(Story Title)"",
                ""SurfaceBackground"": ""(Detailed Case Briefing: What happened? What is the anomaly?)"" 
            }},
            ""crime_scene"": {{
                ""Description"": ""(Atmospheric text of the room, around 50-100 words)"",
                ""Interactables"": [
                    {{
                        ""Name"": ""(Item 1 Name)"",
                        ""IsTrap"": false,
                        ""ResultText"": ""(Description of finding the clue)"",
                        ""LootClue"": {{ ""ID"": ""Scene_Clue_1"", ""Name"": ""..."", ""Description"": ""..."" }}
                    }},
                    {{
                        ""Name"": ""(Item 2 Name)"",
                        ""IsTrap"": false,
                        ""ResultText"": ""..."",
                        ""LootClue"": {{ ""ID"": ""Scene_Clue_2"", ""Name"": ""..."", ""Description"": ""..."" }}
                    }},
                    {{
                        ""Name"": ""(Item 3 Name)"",
                        ""IsTrap"": false,
                        ""ResultText"": ""..."",
                        ""LootClue"": {{ ""ID"": ""Scene_Clue_3"", ""Name"": ""..."", ""Description"": ""..."" }}
                    }},
                    {{
                        ""Name"": ""(The Trap Item)"",
                        ""IsTrap"": true,
                        ""ResultText"": ""(Funny text explaining why this is useless, e.g. 'You stare at the dust bunny.')"",
                        ""LootClue"": null
                    }}
                ]
            }},
            ""new_npcs"": [
                {{ 
                    ""ID"":""NPC_1"", 
                    ""Name"":""..."", 
                    ""Identity"":""..."", 
                    ""SocialClass"":0, 
                    ""Tags"":[""Trait1""], 
                    ""SecretKnowledge"":""..."", 
                    ""RequiredClueID"": """", 
                    ""HeldClue"": {{ ""ID"": ""Clue_NPC_1"", ""Name"": ""..."", ""Description"": ""..."" }}
                }},
                {{ 
                    ""ID"":""NPC_2"", 
                    ""Name"":""..."", 
                    ""Identity"":""..."", 
                    ""SocialClass"":1, 
                    ""Tags"":[""Trait2""], 
                    ""SecretKnowledge"":""..."", 
                    ""RequiredClueID"": ""Clue_NPC_1"", 
                    ""HeldClue"": null
                }},
                {{ 
                    ""ID"":""NPC_3"", 
                    ""Name"":""..."", 
                    ""Identity"":""..."", 
                    ""SocialClass"":2, 
                    ""Tags"":[""Trait3""], 
                    ""SecretKnowledge"":""..."", 
                    ""RequiredClueID"": ""Clue_NPC_1"", 
                    ""HeldClue"": null
                }}
            ],
            ""mission_chain"": [
                {{ ""MissionID"":""M1"", ""Title"":""Initial Investigation"", ""Description"":""Talk to NPC_1"", ""TargetNPC_ID"":""NPC_1"" }}
            ]
        }}";

        DeepSeekService.Instance.SendRequest(systemPrompt, "Start generation.", OnScriptGenerated);
        yield return null;
    }

    void OnScriptGenerated(string rawJson)
    {
        // --- JSON 清洗 ---
        string cleanJson = rawJson;
        int startIndex = rawJson.IndexOf('{');
        int endIndex = rawJson.LastIndexOf('}');

        if (startIndex >= 0 && endIndex > startIndex)
        {
            cleanJson = rawJson.Substring(startIndex, endIndex - startIndex + 1);
        }
        else
        {
            Debug.LogError($"JSON 格式错误: {rawJson}");
            if(GameUIManager.Instance) GameUIManager.Instance.UpdateLoadingStatus("生成失败：数据格式错误");
            return;
        }

        try
        {
            WorldGenerationPackage result = JsonUtility.FromJson<WorldGenerationPackage>(cleanJson);

            // 1. [核心] 存储现场搜证数据
            CurrentSceneData = result.crime_scene;

            // 2. 更新世界数据 (NPC, 任务)
            if (WorldSimSystem.Instance != null)
            {
                var db = WorldSimSystem.Instance.CurrentData;
                db.CurrentChapter = result.chapter_context;
                db.ActiveMissions = result.mission_chain;
                
                if (result.new_npcs != null)
                {
                    db.World.ActiveNPCs.AddRange(result.new_npcs);
                    SpawnNPCs(result.new_npcs);

                    // 通知 UI 生成联系人列表
                    if (GameUIManager.Instance != null)
                    {
                        GameUIManager.Instance.GenerateContactButtons(result.new_npcs);
                    }
                }
            }

            // 3. 通知 UI 生成完成，解锁开始按钮
            string title = result.chapter_context?.SurfaceTitle ?? "未知案件";
            string intro = result.chapter_context?.SurfaceBackground ?? "数据解析中...";
            
            // 触发事件
            OnGenerationFinished?.Invoke(title, intro);
        }
        catch (System.Exception e) 
        { 
            Debug.LogError($"解析失败: {e.Message}");
            if(GameUIManager.Instance) GameUIManager.Instance.UpdateLoadingStatus($"解析异常: {e.Message}");
        }
    }

    // --- [核心交互] 处理搜证请求 ---
    public string InvestigateItem(int index)
    {
        // 安全检查
        if (CurrentSceneData == null || CurrentSceneData.Interactables == null)
            return "这里没有任何值得注意的东西。";
            
        if (index < 0 || index >= CurrentSceneData.Interactables.Count)
            return "无效的目标。";

        var item = CurrentSceneData.Interactables[index];

        if (item.IsTrap)
        {
            // --- 情况 A: 干扰项 (无厘头) ---
            return $"【无发现】\n{item.ResultText}";
        }
        else
        {
            // --- 情况 B: 发现真线索 ---
            if (item.LootClue != null)
            {
                // 调用系统收录线索 (这会把线索加到背包里)
                if (WorldSimSystem.Instance != null)
                {
                    // 检查是否已经拿过了 (可选优化)
                    bool alreadyHas = WorldSimSystem.Instance.CurrentData.Player.Inventory.Exists(x => x.ID == item.LootClue.ID);
                    
                    if (!alreadyHas)
                    {
                        WorldSimSystem.Instance.CollectClue(item.LootClue);
                        return $"【获得线索】\n{item.ResultText}\n\n<color=yellow>(已收录: {item.LootClue.Name})</color>";
                    }
                    else
                    {
                        return $"【已调查】\n{item.ResultText}\n(这个线索你已经有了)";
                    }
                }
            }
            // 防御性代码
            return item.ResultText;
        }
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