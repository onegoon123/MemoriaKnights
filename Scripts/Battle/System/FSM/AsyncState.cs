using Cysharp.Threading.Tasks;

public abstract class AsyncState : IState
{
    protected BaseCharacter _owner;
    protected AsyncStateMachine _stateMachine;

    public AsyncState(BaseCharacter owner, AsyncStateMachine stateMachine)
    {
        _owner = owner;
        _stateMachine = stateMachine;
    }

    public virtual async UniTask Enter() { await UniTask.CompletedTask; }
    public virtual async UniTask Execute() { await UniTask.CompletedTask; }
    public virtual async UniTask Exit() { await UniTask.CompletedTask; }
}