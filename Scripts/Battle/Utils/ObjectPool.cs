using System.Collections.Generic;
using UnityEngine;
using Cysharp.Threading.Tasks;
using System.Threading;

public class ObjectPool : MonoBehaviour
{
    public static ObjectPool Instance;

    // 풀 아이템 정보
    [System.Serializable]
    public struct PoolItem
    {
        public string tag;             // 호출할 때 쓸 이름 (Key)
        public GameObject prefab;      // 프리팹
        public int size;               // 초기 생성 개수
        public Transform customParent; // (옵션) 특정 부모 밑에 생성
    }

    // 카테고리 클래스 추가 (Inspector 정리용 래퍼)
    [System.Serializable]
    public class PoolCategory
    {
        public string categoryName;    // 인스펙터에서 볼 카테고리 이름 (예: "Effect", "UI")
        public float autoReturnTime = 0f; // 카테고리의 자동 반납 시간 (0이면 자동 반납 안함)
        public List<PoolItem> items;   // 해당 카테고리에 속한 아이템들
    }

    // 인스펙터에 노출될 변수 변경 (List<PoolItem> -> List<PoolCategory>)
    public List<PoolCategory> poolCategories;

    // 내부 동작용 변수
    private Dictionary<string, Queue<GameObject>> _poolDict;
    private Dictionary<string, PoolItem> _itemInfoDict;
    private Dictionary<string, float> _tagToLifeTime;

    private void Awake()
    {
        Instance = this;
        InitializePool();
    }

    private void InitializePool()
    {
        _poolDict = new Dictionary<string, Queue<GameObject>>();
        _itemInfoDict = new Dictionary<string, PoolItem>();
        _tagToLifeTime = new Dictionary<string, float>();

        // [4] 이중 반복문으로 데이터 등록
        // 카테고리는 인스펙터 정리용일 뿐, 실제 딕셔너리는 태그(Tag) 기준으로 평탄화(Flatten)해서 저장합니다.
        foreach (var category in poolCategories)
        {
            foreach (var item in category.items)
            {
                // 태그 중복 체크 (실수 방지)
                if (_poolDict.ContainsKey(item.tag))
                {
                    Debug.LogError($"[ObjectPool] 중복된 태그 발견: {item.tag} (카테고리: {category.categoryName})");
                    continue;
                }

                _itemInfoDict[item.tag] = item;
                _poolDict[item.tag] = new Queue<GameObject>();
                _tagToLifeTime[item.tag] = category.autoReturnTime;

                // 초기 오브젝트 생성
                for (int i = 0; i < item.size; i++)
                {
                    CreateInstance(item.tag);
                }
            }
        }
    }

    private GameObject CreateInstance(string tag)
    {
        var info = _itemInfoDict[tag];
        Transform parent = info.customParent ? info.customParent : transform;

        GameObject obj = Instantiate(info.prefab, parent);
        obj.name = tag;
        obj.SetActive(false);

        _poolDict[tag].Enqueue(obj);
        return obj;
    }

    public GameObject SpawnFromPool(string tag, Vector3 pos, Quaternion rot)
    {
        if (!_poolDict.ContainsKey(tag))
        {
            Debug.LogWarning($"[ObjectPool] No pool for: {tag}");
            return null;
        }

        if (_poolDict[tag].Count == 0) CreateInstance(tag);

        GameObject obj = _poolDict[tag].Dequeue();
        obj.transform.SetPositionAndRotation(pos, rot);
        obj.SetActive(true);

        if (_tagToLifeTime.TryGetValue(tag, out float time) && time > 0f)
        {
            AutoReturnRoutine(tag, obj, time).Forget();
        }

        return obj;
    }

    private async UniTaskVoid AutoReturnRoutine(string tag, GameObject obj, float duration)
    {
        // obj가 Destroy되었거나 비활성화 되었는지 체크하기 위한 CancellationToken
        var token = obj.GetCancellationTokenOnDestroy();
        await UniTask.Delay((int)(duration * 1000), cancellationToken: token);

        if (obj != null && obj.activeSelf)
        {
            ReturnToPool(tag, obj);
        }
    }

    public void ReturnToPool(string tag, GameObject obj)
    {
        if (!_poolDict.ContainsKey(tag))
        {
            Destroy(obj);
            return;
        }

        if (!obj.activeSelf) return;
        obj.SetActive(false);

        Transform parent = _itemInfoDict[tag].customParent ? _itemInfoDict[tag].customParent : transform;
        obj.transform.SetParent(parent);

        _poolDict[tag].Enqueue(obj);
    }
}