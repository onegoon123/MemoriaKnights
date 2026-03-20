using UnityEngine;

namespace Extension
{
    /// <summary>
    /// 타입의 객체를 싱글톤화 하는 추상 클래스
    /// </summary>
    /// <typeparam name="T">컴포넌트 타입</typeparam>
    public abstract class AbstractSingleton<T> : MonoBehaviour where T : Component
    {
        public static T Instance { get; private set; }

        protected virtual void Awake()
        {
            if (Instance == null)
            {
                Instance = this as T;
            }
            else
            {
                // 중복 생성 방지 (선택 사항)
                Destroy(gameObject);
            }
        }
    }

    // 확장 메서드 모음
    public static class Extension
    {
        // 컴포넌트가 없으면 추가해서 반환
        public static T GetOrAddComponent<T>(this GameObject go) where T : Component
        {
            T component = go.GetComponent<T>();
            if (component == null)
                component = go.AddComponent<T>();
            return component;
        }

        // 레이어 확인용
        public static bool Contains(this LayerMask layerMask, int layer)
        {
            return (layerMask.value & (1 << layer)) != 0;
        }
    }
}