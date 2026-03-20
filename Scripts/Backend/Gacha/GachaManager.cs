using BackEnd;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Utils;

[System.Serializable]
public class GachaProbabilityItem
{
    public string id;
    public string name;
    public int rarity;
    public string percent;

    public override string ToString()
    {
        return $"{id} : {name}, 레어도 : {rarity}, 확률 : {percent} ";
    }
}

[System.Serializable]
public class GachaResultItem
{
    public string id;
    public string name;
    public int rarity;
    public bool isNewItem = false;

    public override string ToString()
    {
        return $"[결과] {id} : {name} ({rarity})";
    }
}

public enum GachaType
{
    Character,
    Weapon
}

public class GachaManager : MonoBehaviour
{
    public event System.Action<List<GachaResultItem>> OnGachaPulled;

    // 확률표 ID
    private const string CharacterProbabilityFileID = "18347";
    private const string WeaponProbabilityFileID = "18346";

    // 1회 뽑기 비용
    public const int SinglePullCost = 100;
    public int GetSinglePullCost() { return SinglePullCost; }

    // 10회 뽑기 시도
    public void TryTenPull(GachaType type)
    {
        RequestGachaPull(10, type);
    }
    // N회 뽑기 시도 (최대 30회)
    public void TryNPull(GachaType type)
    {
        double currentDiamond = BackendGameData.userData.diamond;
        int maxPulls = (int)currentDiamond / SinglePullCost;

        // 최대 30회 제한
        int count = Mathf.Min(maxPulls, 30);

        if (count == 0)
        {
            Debug.Log("뽑기를 할 수 있는 다이아몬드가 부족합니다.");
            return;
        }

        RequestGachaPull(count, type);
    }

    // 실제 뽑기 요청 함수
    public void RequestGachaPull(int count, GachaType type)
    {
        // 비용 계산
        int totalCost = count * SinglePullCost;

        // 재화 확인
        if (BackendGameData.userData.diamond < totalCost)
        {
            BattleUIManager.Instance.ShowResourceShortagePopup("다아이몬드");
            return;
        }

        Debug.Log($"Requesting {type} Gacha Pull: {count} (Cost: {totalCost})");

        // 재화 소모
        BackendGameData.userData.diamond -= totalCost;
        GameEvents.OnGemUsed?.Invoke(totalCost);

        // Backend SDK 호출
        string fileID = (type == GachaType.Character) ? CharacterProbabilityFileID : WeaponProbabilityFileID;
        var bro = Backend.Probability.GetProbabilitys(fileID, count);

        if (!bro.IsSuccess())
        {
            Debug.LogError($"Gacha Pull Failed: {bro}");
            // 실패 시 재화 복구
            BackendGameData.userData.diamond += totalCost;
            Debug.Log($"[Gacha Error] Refunded {totalCost} Diamonds.");
            // 복구 후 저장은 선택 사항이나, 안전을 위해 로컬 값 롤백이 중요함.
            // 서버 저장은 다음 자동 저장 시점에 맞춰지거나, 즉시 저장을 해도 되지만
            // 이미 서버 실패 상황이므로 일단 로컬 값만 확실히 복구합니다.

            // 팝업 안내
            TitleUIManager.Instance?.ShowMessagePopup(LocalizationUtils.Get("MSG_SERVER_CONNECT_FAIL"), null);
            return;
        }

        LitJson.JsonData json = bro.GetFlattenJSON()["elements"];
        List<GachaResultItem> resultList = new List<GachaResultItem>();

        for (int i = 0; i < json.Count; i++)
        {
            GachaResultItem item = new GachaResultItem();

            item.id = json[i]["gachaID"].ToString();
            item.name = json[i]["name"].ToString();
            item.rarity = int.Parse(json[i]["rarity"].ToString());


            // 획득 정보 저장 (캐릭터 or 무기)
            string itemId = item.id;
            if (!string.IsNullOrEmpty(itemId))
            {
                if (type == GachaType.Character)
                {
                    if (BackendGameData.userData.characters.ContainsKey(itemId))
                        BackendGameData.userData.characters[itemId].pieceAmount++;
                    else
                    {
                        BackendGameData.userData.characters.Add(itemId, new CharacterData());
                        item.isNewItem = true;
                    }
                }
                else if (type == GachaType.Weapon)
                {
                    if (BackendGameData.userData.weapons.ContainsKey(itemId))
                        BackendGameData.userData.weapons[itemId].pieceAmount++;
                    else
                    {
                        BackendGameData.userData.weapons.Add(itemId, new WeaponData());
                        item.isNewItem = true;
                    }
                }
            }

            resultList.Add(item);
        }

        // 획득 정보 저장 (통합 저장)
        BackendGameData.Instance.GameDataUpdate((success, msg) =>
        {
            if (!success) Debug.LogError($"Failed to save gacha data: {msg}");
        });

        OnGachaPulled?.Invoke(resultList);

        // Chat Event Logs
        foreach (var item in resultList)
        {
            if (item.rarity >= 4)
            {
                ChatState.AddEventLog($"Obtained SSR [{item.name}]! Amazing!", 1, $"Gacha_SSR_{item.id}_{System.DateTime.Now.Ticks}");
            }
        }

        string gachaName = (type == GachaType.Character) ? "Character" : "Weapon";
        ChatState.AddEventLog($"{gachaName} Gacha x{count} Completed.", 4, $"Gacha_{type}_{System.DateTime.Now.Ticks}");
    }


    // ------가챠 확률 정보 출력---------

    public void GetProbabilityAsync(GachaType type)
    {
        string tableName = (type == GachaType.Character) ? "캐릭터 뽑기" : "무기 뽑기";
        StartCoroutine(GetProbabilityAsyncIEnumerator(tableName));
    }

    IEnumerator GetProbabilityAsyncIEnumerator(string tableName)
    {
        BackEnd.ProbabilityContent.BackendProbabilityTableReturnObject callback = null;

        Backend.CDN.Probability.Table.Get(bro =>
        {
            callback = bro;
        });

        yield return new WaitUntil(() => callback != null);

        if (callback.IsSuccess() == false)
        {
            Debug.LogError(callback);
            yield break;
        }

        BackEnd.ProbabilityContent.BackendProbabilityContentReturnObject callback2 = null;

        Backend.CDN.Probability.Get(callback.GetProbabilityTableItemList(), GetProgress, bro =>
        {
            callback2 = bro;
        });

        yield return new WaitUntil(() => callback2 != null);

        if (callback2.IsSuccess() == false)
        {
            Debug.LogError("GetContents : Fail : " + callback2);
            yield break;
        }

        Dictionary<string, BackEnd.ProbabilityContent.ProbabilityContentItem> dic = callback2.GetProbabilityContentDictionarySortByProbabilityName();

        if (dic.ContainsKey(tableName))
        {
            LitJson.JsonData json = dic[tableName].contentJson;

            List<GachaProbabilityItem> allItems = new List<GachaProbabilityItem>();

            foreach (LitJson.JsonData item in json)
            {
                GachaProbabilityItem probabilityItem = new GachaProbabilityItem();

                probabilityItem.id = item["gachaID"].ToString();
                probabilityItem.name = item["name"].ToString();
                probabilityItem.rarity = int.Parse(item["rarity"].ToString());
                probabilityItem.percent = item["percent"].ToString();

                allItems.Add(probabilityItem);
            }

            GachaUI.Instance.ShowProbability(allItems);
        }
        else
        {
            Debug.LogError($"TableName '{tableName}' not found in probability table.");
        }
    }

    private void GetProgress(int totalCount, int remainCount, string fileName)
    {

    }
}
