using System.Collections.Generic;
using UnityEngine;
using BackEnd;
using BackEnd.Content;
using System.Collections.ObjectModel;

public class CharacterChartData
{
    public string name;
    public int rarity;
    public int hpBase;
    public float hpGrowth;
    public int atkBase;
    public float atkGrowth;
    public int atkspeedBase;
    public float atkspeedGrowth;

    public string partyBuffType;
}

public class WeaponChartData
{
    public string name;
    public int rarity;
    public float atkBase;
    public float atkGrowth;
    public float atkspeedBase;
    public float atkspeedGrowth;
}

public class BalanceChartData
{
    public string key;
    public string growthType;
    public double baseValue;
    public float factor;
    public double constant;
}

public class ShopChartData
{
    public string shopId;
    public string category;
    public string name;
    public string itemId;
    public double itemNum;
    public string costType;
    public double costNum;
}

public class QuestChartData
{
    public string questType;
    public int targetCount;
    public string rewardItem;
    public int rewardAmount;
    public string description;
}

public class ShopCollection : KeyedCollection<string, ShopChartData>
{
    protected override string GetKeyForItem(ShopChartData item)
    {
        return item.shopId;
    }
}

public class DataTable
{
    private static Dictionary<string, CharacterChartData> characters = null;
    private static Dictionary<string, WeaponChartData> weapons = null;
    private static Dictionary<string, BalanceChartData> balances = null;
    private static Dictionary<string, QuestChartData> quests = null;
    private static ShopCollection shop = null;

    public static IReadOnlyDictionary<string, CharacterChartData> Characters
    {
        get
        {
            if (characters == null) Initialize();
            return characters;
        }
    }
    public static IReadOnlyDictionary<string, WeaponChartData> Weapons
    {
        get
        {
            if (weapons == null) Initialize();
            return weapons;
        }
    }
    public static ShopCollection Shop
    {
        get
        {
            if (shop == null) Initialize();
            return shop;
        }
    }

    public static IReadOnlyDictionary<string, BalanceChartData> Balances
    {
        get
        {
            if (balances == null) Initialize();
            return balances;
        }
    }

    public static IReadOnlyDictionary<string, QuestChartData> Quests
    {
        get
        {
            if (quests == null) Initialize();
            return quests;
        }
    }

    public static void Initialize()
    {
        // 1단계: 차트 테이블 목록 조회
        Debug.Log("차트 테이블 목록을 불러옵니다.");
        var tableCallback = Backend.CDN.Content.Table.Get();

        if (tableCallback.IsSuccess() == false)
        {
            Debug.LogError("차트 테이블 목록 조회 실패: " + tableCallback);
            return;
        }

        // 2단계: 차트 내용 조회
        Debug.Log("차트 내용을 불러옵니다.");
        var contentCallback = Backend.CDN.Content.Get(tableCallback.GetContentTableItemList());

        if (contentCallback.IsSuccess() == false)
        {
            Debug.LogError("차트 내용 조회 실패: " + contentCallback);
            return;
        }

        Debug.Log("차트 로드 완료.");

        // 3단계: 파싱
        var tables = contentCallback.GetContentDictionarySortByChartId();

        foreach (string chartId in tables.Keys)
        {
            ContentItem item = tables[chartId];
            Debug.Log($"차트명: {item.chartName}, ID: {chartId}");

            if (item.chartName == "캐릭터 차트") // Multilingual fallback
            {
                LitJson.JsonData json = item.contentJson;
                characters = new Dictionary<string, CharacterChartData>(json.Count);

                foreach (LitJson.JsonData row in json)
                {
                    CharacterChartData data = new CharacterChartData();
                    data.name = row.ContainsKey("name") ? row["name"].ToString() : "Unknown";
                    data.rarity = row.ContainsKey("rarity") ? int.Parse(row["rarity"].ToString()) : 1;
                    data.hpBase = row.ContainsKey("hpBase") ? int.Parse(row["hpBase"].ToString()) : 100;
                    data.hpGrowth = row.ContainsKey("hpGrowth") ? float.Parse(row["hpGrowth"].ToString()) : 10f;
                    data.atkBase = row.ContainsKey("atkBase") ? int.Parse(row["atkBase"].ToString()) : 10;
                    data.atkGrowth = row.ContainsKey("atkGrowth") ? float.Parse(row["atkGrowth"].ToString()) : 1f;
                    data.atkspeedBase = row.ContainsKey("atkspeedBase") ? int.Parse(row["atkspeedBase"].ToString()) : 1;
                    data.atkspeedGrowth = row.ContainsKey("atkspeedGrowth") ? float.Parse(row["atkspeedGrowth"].ToString()) : 0;
                    data.partyBuffType = row.ContainsKey("partyBuffType") ? row["partyBuffType"].ToString() : "None";

                    characters.Add(row["characterID"].ToString(), data);
                }
            }
            else if (item.chartName == "무기 차트")
            {
                LitJson.JsonData json = item.contentJson;
                weapons = new Dictionary<string, WeaponChartData>(json.Count);

                foreach (LitJson.JsonData row in json)
                {
                    WeaponChartData data = new WeaponChartData();
                    data.name = row["name"].ToString();
                    data.rarity = int.Parse(row["rarity"].ToString());
                    data.atkBase = float.Parse(row["atkBase"].ToString());
                    data.atkGrowth = float.Parse(row["atkGrowth"].ToString());
                    data.atkspeedBase = float.Parse(row["atkspeedBase"].ToString());
                    data.atkspeedGrowth = float.Parse(row["atkspeedGrowth"].ToString());

                    weapons.Add(row["weaponID"].ToString(), data);
                }
            }
            else if (item.chartName == "밸런싱 차트")
            {
                LitJson.JsonData json = item.contentJson;
                balances = new Dictionary<string, BalanceChartData>(json.Count);

                foreach (LitJson.JsonData row in json)
                {
                    BalanceChartData data = new BalanceChartData();
                    data.growthType = row["Type"].ToString();
                    data.baseValue = double.Parse(row["BaseValue"].ToString());
                    data.factor = float.Parse(row["Factor"].ToString());
                    data.constant = double.Parse(row["Constant"].ToString());

                    balances.Add(row["Key"].ToString(), data);
                }
            }
            else if (item.chartName == "상점 차트")
            {
                LitJson.JsonData json = item.contentJson;
                shop = new ShopCollection();

                foreach (LitJson.JsonData row in json)
                {
                    ShopChartData data = new ShopChartData();
                    data.shopId = row["shopId"].ToString();
                    data.category = row["category"].ToString();
                    data.name = row["name"].ToString();
                    data.itemId = row["itemId"].ToString();
                    data.itemNum = double.Parse(row["itemNum"].ToString());
                    data.costType = row["costType"].ToString();
                    data.costNum = double.Parse(row["costNum"].ToString());
                    shop.Add(data);
                }
            }
            if (item.chartName == "퀘스트 차트")
            {
                LitJson.JsonData json = item.contentJson;
                quests = new Dictionary<string, QuestChartData>(json.Count);

                foreach (LitJson.JsonData row in json)
                {
                    QuestChartData data = new QuestChartData();
                    data.questType = row["questType"].ToString();
                    data.targetCount = int.Parse(row["targetCount"].ToString());
                    data.rewardItem = row["rewardItem"].ToString();
                    data.rewardAmount = int.Parse(row["rewardAmount"].ToString());
                    data.description = row.ContainsKey("description") ? row["description"].ToString() : "";
                    quests.Add(data.questType, data);
                }
            }
        }
    }
}