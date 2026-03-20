using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class LeaderboardUI : MonoBehaviour
{
    private static LeaderboardUI _instance;
    public static LeaderboardUI Instance
    {
        get
        {
            if (_instance == null)
            {
                _instance = FindFirstObjectByType<LeaderboardUI>();
            }
            return _instance;
        }
    }

    [Header("UI References")]
    [SerializeField] private GameObject windowRoot;
    [SerializeField] private Transform listContent;
    [SerializeField] private GameObject rankItemPrefab;
    [SerializeField] private Button btnClose;
    [SerializeField] private Button btnBack;

    private List<GameObject> _spawnedItems = new List<GameObject>();

    private void Awake()
    {
        _instance = this;
        if (btnClose != null) btnClose.onClick.AddListener(Close);
        if (btnBack != null) btnBack.onClick.AddListener(Close);
    }

    public void Open()
    {
        windowRoot.SetActive(true);
        // [Optimizing] 리더보드 점수는 스테이지 변경 시 GameDataUpdate에서 이미 처리됨. 
        // 여기서 매번 호출하면 비용 낭비.
        Refresh();
    }

    public void Close()
    {
        windowRoot.SetActive(false);
    }

    public void Refresh()
    {
        BackendLeaderboard.Instance.GetLeaderboardList(OnLeaderboardLoaded);
    }

    private void OnLeaderboardLoaded(List<LeaderboardData> list)
    {
        if (list == null) return;

        foreach (var item in _spawnedItems)
        {
            Destroy(item);
        }
        _spawnedItems.Clear();

        foreach (var data in list)
        {
            Debug.Log("리더보드 : " + data);
            if (rankItemPrefab != null)
            {
                GameObject obj = Instantiate(rankItemPrefab, listContent);
                LeaderboardItem item = obj.GetComponent<LeaderboardItem>();
                if (item != null)
                {
                    item.SetData(data);
                }
                _spawnedItems.Add(obj);
            }
        }
    }
}
