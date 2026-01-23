using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections; 
using System.Collections.Generic;

public class SearchModeController : MonoBehaviour
{
    [Header("=== 1. 地图选择界面 ===")]
    public GameObject Panel_MapSelect;
    public Button Btn_Loc_A, Btn_Loc_B, Btn_Loc_C;

    [Header("=== 2. 具体搜证界面容器 ===")]
    public GameObject Panel_Scene1;
    public GameObject Panel_Scene2;
    public GameObject Panel_Scene3;

    [Header("=== 3. 运行时自动获取 ===")]
    [SerializeField] private Transform CurrentLogRoot;       
    [SerializeField] private Transform CurrentButtonRoot;    
    private ScrollRect CurrentScrollRect;  

    [Header("=== 4. 资源引用 ===")]
    public GameObject ActionButtonPrefab; 
    public GameObject LogTextPrefab;      
    public Button[] BackButtons;          

    private int _currentLocIndex = 0;

    void Start()
    {
        if(Btn_Loc_A) Btn_Loc_A.onClick.AddListener(() => EnterScene(0));
        if(Btn_Loc_B) Btn_Loc_B.onClick.AddListener(() => EnterScene(1));
        if(Btn_Loc_C) Btn_Loc_C.onClick.AddListener(() => EnterScene(2));

        foreach(var btn in BackButtons) if(btn) btn.onClick.AddListener(BackToMap);

        BackToMap();
    }

    public void BackToMap()
    {
        if(Panel_MapSelect) Panel_MapSelect.SetActive(true);
        if(Panel_Scene1) Panel_Scene1.SetActive(false);
        if(Panel_Scene2) Panel_Scene2.SetActive(false);
        if(Panel_Scene3) Panel_Scene3.SetActive(false);

        if (GameUIManager.Instance != null)
        {
            GameUIManager.Instance.BackToHub();
        }
    }

    void EnterScene(int index)
    {
        _currentLocIndex = index;
        Panel_MapSelect.SetActive(false);

        GameObject targetPanel = null;
        switch (index)
        {
            case 0: targetPanel = Panel_Scene1; break;
            case 1: targetPanel = Panel_Scene2; break;
            case 2: targetPanel = Panel_Scene3; break;
        }

        if (targetPanel != null)
        {
            targetPanel.SetActive(true);

            // 1. 找 ActionArea
            CurrentButtonRoot = targetPanel.transform.Find("ActionArea");
            if (CurrentButtonRoot == null) Debug.LogError($"【错误】{targetPanel.name} 找不到 ActionArea");

            // 2. 找 ScrollAgent
            Transform scrollAgent = targetPanel.transform.Find("ScrollAgent");
            if (scrollAgent != null)
            {
                CurrentScrollRect = scrollAgent.GetComponentInChildren<ScrollRect>();
                
                // 【注意】这里非常容易出错，请确保你的层级路径完全匹配
                // 如果你的结构是 ScrollAgent -> Viewport -> Content，就把 "Scroll View" 去掉
                Transform contentTrans = scrollAgent.Find("Scroll View/Viewport/Content");
                
                // 备用方案：如果上面找不到，尝试直接找 ScrollAgent 下面的深层子物体
                if(contentTrans == null) contentTrans = scrollAgent.GetComponentInChildren<VerticalLayoutGroup>()?.transform;

                if (contentTrans != null)
                {
                    CurrentLogRoot = contentTrans;
                    // 清空旧日志
                    foreach(Transform child in CurrentLogRoot) Destroy(child.gameObject);
                    
                    // 【改色】浅灰色(#AAAAAA)在白底下看不清，改为深灰色(#333333)
                    AddLogToScroll("<color=#333333>终端连接成功... 数据同步中。</color>");
                }
                else
                {
                    Debug.LogError($"【错误】在 {scrollAgent.name} 下找不到 Content！请检查层级路径。");
                }
            }
            else
            {
                Debug.LogError($"【错误】{targetPanel.name} 找不到 ScrollAgent");
            }

            // 3. 加载数据
            LoadDataForScene(index);
        }
    }

    void LoadDataForScene(int index)
    {
        SceneSearchData data = null;
        if (WorldManagerAgent.Instance != null)
        {
            data = WorldManagerAgent.Instance.GetSceneData(index);
        }

        if (data == null)
        {
            // 【改色】橙色改为深红/棕色
            AddLogToScroll("<color=#8B0000>正在等待卫星数据传回...\n(AI生成中...)</color>");
            return;
        }

        // 【改色】核心修改
        // 标题改为深蓝色 (#00008B)
        // 描述内容使用默认黑色 (不加color标签)
        string sceneIntro = $"<size=120%><color=#00008B>【{data.SceneTitle}】</color></size>\n\n<color=#000000>{data.Description}</color>\n--------------------";
        AddLogToScroll(sceneIntro);

        GenerateInteractables(data);
    }

    void GenerateInteractables(SceneSearchData data)
    {
        if (CurrentButtonRoot == null || ActionButtonPrefab == null) return;

        foreach (Transform child in CurrentButtonRoot) Destroy(child.gameObject);

        if (data.Interactables != null)
        {
            for (int i = 0; i < data.Interactables.Count; i++)
            {
                var item = data.Interactables[i];
                GameObject btnObj = Instantiate(ActionButtonPrefab, CurrentButtonRoot);
                
                TMP_Text t = btnObj.GetComponentInChildren<TMP_Text>();
                // 【建议】确保按钮文字也是深色
                if(t) {
                    t.text = item.Name;
                    t.color = Color.black; 
                }

                int captureIndex = i;
                btnObj.GetComponent<Button>().onClick.AddListener(() => {
                    OnInteract(captureIndex, item.Name);
                });
            }
        }
    }

    void OnInteract(int itemIndex, string itemName)
    {
        string result = WorldManagerAgent.Instance.InvestigateItem(_currentLocIndex, itemIndex);
        
        // 【改色】原本的 Yellow 改为 深红 (#8B0000) 或 深绿 (#006400)
        string logContent = $"\n<color=#8B0000>>> 调查 [{itemName}]</color>\n<color=#000000>{result}</color>\n";
        AddLogToScroll(logContent);
    }

    void AddLogToScroll(string content)
    {
        if (!CurrentLogRoot) 
        {
            Debug.LogError("试图添加日志，但 CurrentLogRoot 为空！");
            return;
        }
        if (!LogTextPrefab)
        {
            Debug.LogError("LogTextPrefab 未赋值！");
            return;
        }

        GameObject newLog = Instantiate(LogTextPrefab, CurrentLogRoot);
        
        // 强制确保新生成的物体是激活状态
        newLog.SetActive(true); 
        
        TMP_Text textComp = newLog.GetComponent<TMP_Text>();
        if (textComp) 
        {
            textComp.text = content;
            // 【双重保险】强制设置基础颜色为黑色，防止 Prefab 本身是白色的
            textComp.color = Color.black; 
        }

        StartCoroutine(AutoScroll());
    }

    IEnumerator AutoScroll()
    {
        yield return new WaitForEndOfFrame();
        if(CurrentLogRoot) LayoutRebuilder.ForceRebuildLayoutImmediate(CurrentLogRoot.GetComponent<RectTransform>());
        yield return new WaitForEndOfFrame();
        if(CurrentScrollRect)
        {
            CurrentScrollRect.velocity = Vector2.zero;
            CurrentScrollRect.verticalNormalizedPosition = 0f; 
        }
    }
}