using Cysharp.Threading.Tasks;
using System.Threading;
using Unity.VisualScripting.Antlr3.Runtime;

public class AsyncStateMachine
{
    public IState CurrentState { get; private set; }

    // 상태 머신을 소유한 오브젝트의 생명주기 토큰
    private CancellationToken _ownerToken;
    private CancellationTokenSource _loopCts;

    public void Initialize(IState startState, CancellationToken token)
    {
        _ownerToken = token;
        ChangeState(startState).Forget();
    }

    public async UniTask ChangeState(IState newState)
    {
        // 1. 이미 파괴된 캐릭터면 무시
        if (_ownerToken.IsCancellationRequested) return;

        // 2. [핵심] 이전 상태 루프 강제 종료
        if (_loopCts != null)
        {
            _loopCts.Cancel();
            _loopCts.Dispose();
        }
        // 새 루프용 토큰 생성
        _loopCts = CancellationTokenSource.CreateLinkedTokenSource(_ownerToken);

        // 3. 이전 상태 Exit
        if (CurrentState != null)
        {
            await CurrentState.Exit();
        }

        // 4. 새 상태 Enter
        CurrentState = newState;
        if (CurrentState != null)
        {
            await CurrentState.Enter();

            // 새 루프 시작 (새 토큰 전달)
            RunStateLoop(_loopCts.Token).Forget();
        }
    }

    private async UniTaskVoid RunStateLoop(CancellationToken loopToken)
    {
        // [핵심] 이 루프 토큰이 취소되면 즉시 while문이 깨짐
        while (CurrentState != null && !loopToken.IsCancellationRequested)
        {
            await CurrentState.Execute();

            // 대기 중에도 루프 토큰 감시
            await UniTask.Yield(PlayerLoopTiming.Update, cancellationToken: loopToken);
        }
    }

    public void Stop()
    {
        if (_loopCts != null) _loopCts.Cancel();
    }
}