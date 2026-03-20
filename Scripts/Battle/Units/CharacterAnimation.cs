using UnityEngine;
using DG.Tweening;

public class CharacterAnimation : MonoBehaviour
{
    private Transform _visualTransform;
    private SpriteRenderer _spriteRenderer;
    private Material _material; // 인스턴싱된 머티리얼
    private Sequence _runSequence;

    // --- 초기 상태 저장 ---
    private Vector3 _initialPos;
    private Vector3 _initialScale;
    private Quaternion _initialRot;

    // --- 설정 ---
    [Header("Animation Settings")]
    [SerializeField] private float _runDuration = 0.3f;
    [SerializeField] private float _attackDuration = 0.2f;
    [SerializeField] private float _hitDuration = 0.2f;

    [Header("Flash Settings")]
    [SerializeField] private Color _flashColor = Color.white;
    [SerializeField] private float _flashDuration = 0.15f; // 깜빡임 지속 시간

    // --- 최적화: 쉐이더 프로퍼티 ID 캐싱 ---
    private static readonly int HashFlashAmount = Shader.PropertyToID("_FlashAmount");
    private static readonly int HashFlashColor = Shader.PropertyToID("_FlashColor");

    // --- 방향 계수 ---
    private float _rotDir = 1f;
    private float _moveDir = 1f;

    private void Awake()
    {
        Animator anim = GetComponentInChildren<Animator>();
        _spriteRenderer = GetComponentInChildren<SpriteRenderer>();
        _visualTransform = anim.transform;
        _material = _spriteRenderer.material;

        if (_material.HasProperty(HashFlashColor))
            _material.SetColor(HashFlashColor, _flashColor);

        _initialPos = _visualTransform.localPosition;
        _initialScale = _visualTransform.localScale;
        _initialRot = _visualTransform.localRotation;

        // 내가 적인지 영웅인지 판별
        if (GetComponent<Enemy>() != null || GetComponentInParent<Enemy>() != null)
        {
            _rotDir = -1f;
            _moveDir = -1f;
        }
    }

    private void OnDestroy()
    {
        _visualTransform.DOKill();
    }
    
    private void OnDisable()
    {
        if (_runSequence != null)
        {
            _runSequence.Kill();
            _runSequence = null;
        }
        
        _visualTransform.DOKill();
        ResetVisual();
    }

    private void ResetVisual()
    {
        _visualTransform.localPosition = _initialPos;
        _visualTransform.localScale = _initialScale;
        _visualTransform.localRotation = _initialRot;
        _material.SetFloat(HashFlashAmount, 0f);
    }

    private void SpawnRunEffect()
    {
        if (ObjectPool.Instance == null) return;

        Vector3 spawnPos = transform.position; 
        Quaternion spawnRot = (_moveDir < 0) ? Quaternion.Euler(0, 180f, 0) : Quaternion.identity;
        ObjectPool.Instance.SpawnFromPool("FX_Dust", spawnPos, spawnRot);
    }
    
    public void PlayRun(bool isRunning)
    {
        if (isRunning)
        {
            if (_runSequence != null && _runSequence.IsActive() && _runSequence.IsPlaying())
                return;

            _visualTransform.DOKill();
            ResetVisual();

            _runSequence = DOTween.Sequence();

            _runSequence.Append(_visualTransform.DOLocalMoveY(_initialPos.y + 3, _runDuration * 0.5f).SetEase(Ease.OutQuad));
            _runSequence.Join(_visualTransform.DOScaleY(_initialScale.y * 0.95f, _runDuration * 0.5f));
            _runSequence.Join(_visualTransform.DOScaleX(_initialScale.x * 1.05f, _runDuration * 0.5f));

            _runSequence.Append(_visualTransform.DOLocalMoveY(_initialPos.y, _runDuration * 0.5f).SetEase(Ease.InQuad));
            _runSequence.Join(_visualTransform.DOScaleY(_initialScale.y * 1.02f, _runDuration * 0.5f));
            _runSequence.Join(_visualTransform.DOScaleX(_initialScale.x * 0.98f, _runDuration * 0.5f));

            _runSequence.AppendCallback(SpawnRunEffect);
            
            _runSequence.SetLoops(-1, LoopType.Yoyo);
        }
        else
        {
            if (_runSequence != null) _runSequence.Kill();
            _visualTransform.DOKill();

            _visualTransform.DOLocalMove(_initialPos, 0.1f);
            _visualTransform.DOScale(_initialScale, 0.1f);
            _visualTransform.DOLocalRotateQuaternion(_initialRot, 0.1f);
        }
    }

    public void PlayAttack()
    {
        if (_runSequence != null) _runSequence.Kill();
        _visualTransform.DOKill();
        ResetVisual();

        Sequence seq = DOTween.Sequence();

        seq.Append(_visualTransform.DOLocalMoveX(_initialPos.x + (1.5f * _moveDir), _attackDuration * 0.3f).SetEase(Ease.OutBounce));
        seq.Join(_visualTransform.DOLocalRotate(new Vector3(0, 0, -15f * _rotDir), _attackDuration * 0.3f));
        seq.Join(_visualTransform.DOScaleY(_initialScale.y * 1.1f, _attackDuration * 0.3f));
        seq.Join(_visualTransform.DOScaleX(_initialScale.x * 0.9f, _attackDuration * 0.3f));

        // 복귀
        seq.Append(_visualTransform.DOLocalMove(_initialPos, _attackDuration * 0.7f).SetEase(Ease.OutQuad));
        seq.Join(_visualTransform.DOLocalRotateQuaternion(_initialRot, _attackDuration * 0.7f));
        seq.Join(_visualTransform.DOScale(_initialScale, _attackDuration * 0.7f));
    }

    public void PlayHit()
    {
        if (_runSequence != null) _runSequence.Kill();
        _visualTransform.DOKill();
        _material.DOKill();
        ResetVisual();

        Sequence seq = DOTween.Sequence();

        seq.Append(_visualTransform.DOLocalRotate(new Vector3(0, 0, 15f * _rotDir), _hitDuration * 0.2f));
        seq.Join(_visualTransform.DOScaleY(_initialScale.y * 0.9f, _hitDuration * 0.2f));
        seq.Join(_visualTransform.DOScaleX(_initialScale.x * 1.1f, _hitDuration * 0.2f));

        seq.Append(_visualTransform.DOScale(_initialScale, _hitDuration * 0.8f).SetEase(Ease.OutElastic));
        seq.Join(_visualTransform.DOLocalRotateQuaternion(_initialRot, _hitDuration * 0.8f));

        // A. 플래시 효과
        _material.SetFloat(HashFlashAmount, 1f);
        _material.DOFloat(0f, HashFlashAmount, _flashDuration)
                 .SetEase(Ease.Linear); // 선형적으로 색이 빠짐
    }

    public void PlayDie()
    {
        _visualTransform.DOKill();
    }
}