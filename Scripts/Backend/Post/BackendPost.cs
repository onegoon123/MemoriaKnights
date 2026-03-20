using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using BackEnd;
using LitJson;
using System;
using Utils;

public class Post
{
    public bool isCanReceive = false;
    public string title;
    public string content;
    public string inDate;
    public PostType type;

    // Key: ItemName, Value: Count
    public Dictionary<string, int> postReward = new Dictionary<string, int>();

    public override string ToString()
    {
        string result = string.Empty;
        result += $"type: {type}\n";
        result += $"title : {title}\n";
        result += $"content : {content}\n";
        result += $"inDate : {inDate}\n";

        if (isCanReceive)
        {
            result += "Rewards:\n";
            foreach (var itemKey in postReward.Keys)
            {
                result += $"| {itemKey} : {postReward[itemKey]}\n";
            }
        }
        else
        {
            result += "Support Only / No Reward\n";
        }

        return result;
    }
}

public class BackendPost
{
    private static BackendPost _instance = null;

    public static BackendPost Instance
    {
        get
        {
            if (_instance == null)
            {
                _instance = new BackendPost();
            }
            return _instance;
        }
    }

    private List<Post> _postList = new List<Post>();
    public List<Post> PostList => _postList;

    // 유저 로컬 인벤토리에 아이템 저장
    public void SavePostToLocal(JsonData item)
    {
        foreach (JsonData itemJson in item)
        {
            if (itemJson["item"].ContainsKey("itemId"))
            {
                string itemId = itemJson["item"]["itemId"].ToString();
                int itemCount = int.Parse(itemJson["itemCount"].ToString());

                if (itemId == "Gold")
                {
                    BackendGameData.userData.gold += itemCount;
                    Debug.Log($"골드 수령: {itemCount}개");
                    continue;
                }
                else if (itemId == "Diamond")
                {
                    BackendGameData.userData.diamond += itemCount;
                    Debug.Log($"다이아 수령: {itemCount}개");
                    continue;
                }
                else if (itemId == "ChatEnergy")
                {
                    ChatEnergyManager.AddEnergy(itemCount, (s, b) => { if (s) BackendGameData.userData.chatEnergy = b; });
                    Debug.Log($"챗 에너지 수령: {itemCount}개");
                    continue;
                }

                Debug.Log($"아이템 수령: {itemId} - {itemCount}개");
            }
            else
            {
                Debug.LogError("우편 아이템 형식이 잘못되었습니다.");
            }
        }
    }

    // 모든 우편 리스트 불러오기
    public void GetPostListAll(Action onComplete = null)
    {
        _postList.Clear();
        Debug.Log("모든 우편 리스트 갱신 중...");

        // Admin 우편을 불러옵니다.
        GetPostList(PostType.Admin, () =>
        {
            PostUI.Instance.UpdateList(_postList);
            onComplete?.Invoke();
        });
    }

    public void GetPostList(PostType postType, Action onComplete = null)
    {
        Backend.UPost.GetPostList(postType, bro =>
        {
            if (bro.IsSuccess() == false)
            {
                Debug.LogError($"{postType} 우편 불러오기 실패: {bro}");
                onComplete?.Invoke();
                return;
            }

            Debug.Log($"{postType} 우편 불러오기 성공");

            JsonData json = bro.GetFlattenJSON();
            if (json["postList"].Count > 0)
            {
                foreach (JsonData postListJson in json["postList"])
                {
                    Post post = new Post();
                    post.type = postType;
                    post.title = postListJson["title"].ToString();
                    post.content = postListJson["content"].ToString();
                    post.inDate = postListJson["inDate"].ToString();

                    foreach (JsonData itemJson in postListJson["items"])
                    {
                        string itemId = itemJson["item"]["itemId"].ToString();
                        int itemCount = int.Parse(itemJson["itemCount"].ToString());

                        if (post.postReward.ContainsKey(itemId))
                        {
                            post.postReward[itemId] += itemCount;
                        }
                        else
                        {
                            post.postReward.Add(itemId, itemCount);
                        }
                        post.isCanReceive = true;
                    }

                    _postList.Add(post);
                }
            }

            onComplete?.Invoke();
        });
    }

    public void PostReceive(Post post, Action<bool, string> callback = null)
    {
        if (post == null) return;

        Debug.Log($"우편 수령 시도: {post.title} ({post.inDate})");

        Backend.UPost.ReceivePostItem(post.type, post.inDate, bro =>
        {
            if (bro.IsSuccess())
            {
                Debug.Log($"우편 수령 완료: {post.title}");
                _postList.Remove(post);


                if (bro.GetFlattenJSON()["postItems"].Count > 0)
                {
                    SavePostToLocal(bro.GetFlattenJSON()["postItems"]);
                }

                BackendGameData.Instance.UpdateUserData();
                PostUI.Instance.UpdateList(_postList);
                callback?.Invoke(true, LocalizationUtils.Get("MSG_POST_CLAIM_SUCCESS"));
            }
            else
            {
                string msg = bro.GetMessage();
                if (msg.Contains("404") || msg.Contains("Gone"))
                {
                    _postList.Remove(post);
                    PostUI.Instance.UpdateList(_postList);
                }

                Debug.LogError($"우편 수령 실패: {bro}");
                callback?.Invoke(false, msg);
            }
        });
    }

    public void PostReceiveAll(Action<bool, string> callback = null)
    {
        if (_postList.Count <= 0)
        {
            callback?.Invoke(false, LocalizationUtils.Get("MSG_POST_NO_MAIL_TO_CLAIM"));
            return;
        }

        Backend.UPost.ReceivePostItemAll(PostType.Admin, bro =>
        {
            if (bro.IsSuccess())
            {
                Debug.Log("관리자 우편 전체 수령 성공");
                _postList.RemoveAll(p => p.type == PostType.Admin);

                if (bro.GetFlattenJSON()["postItems"].Count > 0)
                {
                    foreach (JsonData postItemsJson in bro.GetFlattenJSON()["postItems"])
                    {
                        SavePostToLocal(postItemsJson);
                    }
                }

                BackendGameData.Instance.UpdateUserData();
                PostUI.Instance.UpdateList(_postList);
                callback?.Invoke(true, LocalizationUtils.Get("MSG_POST_ALL_CLAIM_SUCCESS"));
            }
            else
            {
                Debug.LogError("전체 수령 실패: " + bro);
                callback?.Invoke(false, bro.GetMessage());
            }
        });
    }
}