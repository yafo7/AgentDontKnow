using System;
using System.Collections;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;

public class DeepSeekService : MonoBehaviour
{
    public static DeepSeekService Instance;

    [Header("Configuration")]
    [SerializeField] private string apiKey = "sk-d1d24ca84a61465baa5c82db22c42ea9"; // 务必在 Inspector 检查这个值！
    private const string apiUrl = "https://api.deepseek.com/chat/completions";

    [Serializable] private class RequestBody { public string model = "deepseek-chat"; public Message[] messages; public float temperature = 1.0f; }
    [Serializable] public class Message { public string role; public string content; }
    [Serializable] private class ResponseRoot { public Choice[] choices; }
    [Serializable] private class Choice { public Message message; }

    void Awake()
    {
        if (Instance == null) Instance = this;
        else Destroy(gameObject);
    }

    public void SendRequest(string systemPrompt, string userPrompt, Action<string> callback)
    {
        // 检查 Key 是否忘记填了
        if (apiKey == "api" || string.IsNullOrEmpty(apiKey))
        {
            Debug.LogError("【严重错误】DeepSeek API Key 未配置！请在 Inspector 面板填写。");
            return; 
        }

        StartCoroutine(PostRoutine(systemPrompt, userPrompt, callback));
    }

    IEnumerator PostRoutine(string system, string user, Action<string> callback)
    {
        // 1. 构建 JSON
        RequestBody body = new RequestBody();
        body.messages = new Message[] {
            new Message { role = "system", content = system },
            new Message { role = "user", content = user }
        };
        string json = JsonUtility.ToJson(body);

        Debug.Log($"[DeepSeek] 正在发送请求... (长度: {json.Length})"); // <--- 调试点 A

        // 2. 发送 Post
        using (UnityWebRequest webRequest = new UnityWebRequest(apiUrl, "POST"))
        {
            byte[] bodyRaw = Encoding.UTF8.GetBytes(json);
            webRequest.uploadHandler = new UploadHandlerRaw(bodyRaw);
            webRequest.downloadHandler = new DownloadHandlerBuffer();
            webRequest.SetRequestHeader("Content-Type", "application/json");
            webRequest.SetRequestHeader("Authorization", "Bearer " + apiKey);
            webRequest.timeout = 300; // 设置超时时间 300秒

            yield return webRequest.SendWebRequest();

            if (webRequest.result == UnityWebRequest.Result.Success)
            {
                Debug.Log("[DeepSeek] 请求成功！正在解析..."); // <--- 调试点 B
                try {
                    ResponseRoot res = JsonUtility.FromJson<ResponseRoot>(webRequest.downloadHandler.text);
                    
                    // 安全检查：防止返回空数据
                    if (res != null && res.choices != null && res.choices.Length > 0)
                    {
                        string content = res.choices[0].message.content;
                        callback?.Invoke(content); 
                    }
                    else
                    {
                        Debug.LogError($"[DeepSeek] 返回结构异常: {webRequest.downloadHandler.text}");
                    }
                } catch (Exception e) {
                    Debug.LogError($"[DeepSeek] JSON 解析失败: {e.Message}\n原始内容: {webRequest.downloadHandler.text}");
                }
            }
            else
            {
                // --- 这里是之前导致卡死的地方 ---
                // 打印详细错误码，帮助定位问题
                Debug.LogError($"[DeepSeek] 网络请求失败: {webRequest.error}");
                Debug.LogError($"[服务器返回]: {webRequest.downloadHandler.text}");
                
                // 如果是 401，说明 Key 错了
                if (webRequest.responseCode == 401)
                {
                    Debug.LogError(">>> 请检查 API Key 是否正确！ <<<");
                }
            }
        }
    }
}