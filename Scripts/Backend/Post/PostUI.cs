using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using BackEnd;

public class PostUI : MonoBehaviour
{
    private static PostUI _instance;
    public static PostUI Instance
    {
        get
        {
            if (_instance == null)
            {
                _instance = FindFirstObjectByType<PostUI>();
            }
            return _instance;
        }
    }

    [System.Serializable]
    public struct RewardIconData
    {
        public string itemName;
        public Sprite icon;
    }

    [Header("UI References")]
    public GameObject windowRoot; // The root GameObject of the popup
    public Transform listContent; // Transform where items will be spawned (Scroll View Content)
    public GameObject postItemPrefab; // Prefab for PostItem
    public Button receiveAllButton;
    public Button closeButton;

    public Sprite defaultIcon;

    public Sprite GetRewardIcon(string itemName)
    {
        Sprite sprite = Resources.Load<Sprite>(itemName);
        if (sprite == null) return defaultIcon;
        return sprite;
    }

    private List<GameObject> _spawnedItems = new List<GameObject>();

    public GameObject notificationBadge; // 우편 알림 배지 (Red Dot)

    private void Start()
    {
        _instance = this;
        if (receiveAllButton != null) receiveAllButton.onClick.AddListener(OnReceiveAllClick);
        if (closeButton != null) closeButton.onClick.AddListener(Close);

        // 게임 시작(로그인 후 데이터 로드 완료) 시 우편 확인
        BackendGameData.AddUserDataInitializedEvent(CheckPostNotification);

        gameObject.SetActive(false);
    }

    public void CheckPostNotification()
    {
        // 백그라운드에서 우편 리스트 갱신 후 배지 상태 업데이트
        BackendPost.Instance.GetPostList(PostType.Admin, () =>
        {
            UpdateNotificationBadge();
        });
    }

    public void UpdateNotificationBadge()
    {
        if (notificationBadge != null)
        {
            bool hasMail = BackendPost.Instance.PostList.Count > 0;
            notificationBadge.SetActive(hasMail);
        }
    }

    public void Open()
    {
        if (windowRoot != null) windowRoot.SetActive(true);
        Refresh();
    }

    public void Close()
    {
        if (windowRoot != null) windowRoot.SetActive(false);
        CheckPostNotification(); // 닫을 때도 다시 체크 (수령했을 수 있으므로)
    }

    public void Refresh()
    {
        BackendPost.Instance.GetPostListAll(() =>
        {
            UpdateNotificationBadge();
        });
    }

    private void OnReceiveAllClick()
    {
        BackendPost.Instance.PostReceiveAll((success, msg) =>
        {
            if (!success)
            {
                // Show message via TitleUIManager or internal
                Debug.LogWarning("Receive All Failed: " + msg);
            }
        });
    }

    public void UpdateList(List<Post> posts)
    {
        // Clear current list
        foreach (var item in _spawnedItems)
        {
            Destroy(item);
        }
        _spawnedItems.Clear();

        if (posts == null || posts.Count == 0)
        {
            // Show "No Post" text if you have one
            return;
        }

        foreach (var post in posts)
        {
            if (postItemPrefab != null)
            {
                GameObject obj = Instantiate(postItemPrefab, listContent);
                PostItem item = obj.GetComponent<PostItem>();
                if (item != null)
                {
                    item.SetData(post, this);
                }
                _spawnedItems.Add(obj);
            }
        }
    }
}
