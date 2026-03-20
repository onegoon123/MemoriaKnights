using UnityEngine;

public class BackgroundScroller : MonoBehaviour
{
    public static BackgroundScroller Instance;

    [System.Serializable]
    public class Layer
    {
        public Renderer renderer; // MeshRenderer (Quad) 혹은 SpriteRenderer
        public float speedFactor; // 이동 속도 계수 (0.1 ~ 1.0)
    }

    [Header("Layers")]
    public Layer[] Layers; // 0: 배경, 1: 전경, 2: 길(Road) 등
    public float BaseScrollSpeed = 0.5f;

    [Header("State")]
    public bool IsScrolling = true;

    private void Awake() => Instance = this;

    private void Update()
    {
        // 전투 중이거나 멈춤 상태면 스크롤 안 함
        if (!IsScrolling) return;

        // 적이 나타나서 교전 중일 때도 멈춰야 함 (BattleManager의 상태 확인)
        // 적이 살아있으면(교전 중) 배경 정지
        if (BattleManager.Instance.ActiveEnemies.Count > 0) return;

        ScrollLayers();
    }

    private void ScrollLayers()
    {
        float delta = BaseScrollSpeed * Time.deltaTime;

        foreach (var layer in Layers)
        {
            if (layer.renderer != null)
            {
                // 텍스처 오프셋 이동 (재질이 Repeat 속성 이어야 함)
                // 왼쪽으로 흐르게 하기 위해 x값을 증가
                Vector2 offset = layer.renderer.material.mainTextureOffset;
                offset.x += delta * layer.speedFactor;
                layer.renderer.material.mainTextureOffset = offset;
            }
        }
    }

    public void SetScrolling(bool isScrolling)
    {
        IsScrolling = isScrolling;
    }
}