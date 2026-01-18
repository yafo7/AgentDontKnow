using UnityEngine;
using System.Collections.Generic;

public class TestSynthesis : MonoBehaviour
{
    // 按 T 键测试
    void Update()
    {
        if (Input.GetKeyDown(KeyCode.T))
        {
            // 模拟 3 个线索：构造一个典型的逻辑矛盾
            ClueData c1 = new ClueData { ID="1", Name="A的证词", Description="我看见B手里拿着枪。" };
            ClueData c2 = new ClueData { ID="2", Name="B的证词", Description="我当时根本不在场，我在买菜。" };
            ClueData c3 = new ClueData { ID="3", Name="超市小票", Description="上面印着B买菜的时间，确实是案发时间。" };

            // 构造列表
            List<ClueData> testList = new List<ClueData> { c1, c2, c3 };

            // 发送给助手
            Debug.Log("开始测试 3 线索融合...");
            AssistantAgent.Instance.SynthesizeClues(testList);
        }
    }
}