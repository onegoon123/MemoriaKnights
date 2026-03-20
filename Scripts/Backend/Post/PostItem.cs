using Extension.Number;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class PostItem : MonoBehaviour
{
    [Header("UI References")]
    public TextMeshProUGUI titleText;
    public TextMeshProUGUI contentText;
    public Transform rewardContainer;
    public Button receiveButton;
    
    [Header("Prefabs")]
    public GameObject rewardIconPrefab; 

    private Post _post;
    private PostUI _parentUI;

    public void SetData(Post post, PostUI parentUI)
    {
        _post = post;
        _parentUI = parentUI;

        if (titleText != null) titleText.text = post.title;
        if (contentText != null) contentText.text = post.content;

        if (receiveButton != null)
        {
            receiveButton.onClick.RemoveAllListeners();
            receiveButton.onClick.AddListener(OnReceiveClick);
        }

        UpdateRewards(post.postReward);
    }

    private void UpdateRewards(Dictionary<string, int> rewards)
    {
        // Clear existing rewards
        foreach (Transform child in rewardContainer)
        {
            Destroy(child.gameObject);
        }

        if (rewards == null || rewards.Count == 0) return;

        foreach (var kvp in rewards)
        {
            string itemName = kvp.Key;
            int count = kvp.Value;

            if (rewardIconPrefab != null)
            {
                var reward = Instantiate(rewardIconPrefab, rewardContainer).GetComponent<RewardItem>();
                reward.SetItem(itemName, count);
            }
        }
    }

    private void OnReceiveClick()
    {
        if (_post == null || _post.isCanReceive == false) return;

        BackendPost.Instance.PostReceive(_post, (success, msg) =>
        {
            if (success)
            {
                // UI update is handled by BackendPost event, 
                // but we can play a sound or effect here.
                Debug.Log("Post Claimed!");
            }
            else
            {
                // Show error? 
                Debug.LogError(msg);
            }
        });
    }
}
