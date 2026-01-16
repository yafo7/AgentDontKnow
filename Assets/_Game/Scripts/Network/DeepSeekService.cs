using System;
using System.Collections;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;

public class DeepSeekService : MonoBehaviour
{
    public static DeepSeekService Instance;

    [Header("Configuration")]
    [SerializeField] private string apiKey = "api"; // 记得填 Key！
    private const string apiUrl = "https://api.deepseek.com/chat/completions";

    // 定义简单的请求和响应结构 (为了JSON序列化)
    [Serializable] private class RequestBody { public string model = "deepseek-chat"; public Message[] messages; public float temperature = 1.0f; }
    [Serializable] public class Message { public string role; public string content; }
    [Serializable] private class ResponseRoot { public Choice[] choices; }
    [Serializable] private class Choice { public Message message; }

    void Awake()
    {
        if (Instance == null) Instance = this;
        else Destroy(gameObject);
    }

    // --- 核心方法：发送请求 ---
    // callback 是一个函数指针，当 AI 回复后，会调用这个函数处理结果
    public void SendRequest(string systemPrompt, string userPrompt, Action<string> callback)
    {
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

        // 2. 发送 Post
        using (UnityWebRequest webRequest = new UnityWebRequest(apiUrl, "POST"))
        {
            byte[] bodyRaw = Encoding.UTF8.GetBytes(json);
            webRequest.uploadHandler = new UploadHandlerRaw(bodyRaw);
            webRequest.downloadHandler = new DownloadHandlerBuffer();
            webRequest.SetRequestHeader("Content-Type", "application/json");
            webRequest.SetRequestHeader("Authorization", "Bearer " + apiKey);

            //Debug.Log($"[Network] 发送请求: {user.Substring(0, Mathf.Min(user.Length, 50))}...");
            yield return webRequest.SendWebRequest();

            if (webRequest.result == UnityWebRequest.Result.Success)
            {
                try {
                    ResponseRoot res = JsonUtility.FromJson<ResponseRoot>(webRequest.downloadHandler.text);
                    string content = res.choices[0].message.content;
                    callback?.Invoke(content); // 成功！把内容传回去
                } catch (Exception e) {
                    Debug.LogError($"[Network] JSON 解析失败: {e.Message}");
                }
            }
            else
            {
                Debug.LogError($"[Network] 网络错误: {webRequest.error}\n{webRequest.downloadHandler.text}");
            }
        }
    }
}