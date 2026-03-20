using Cysharp.Threading.Tasks;

public interface IState
{
    UniTask Enter();
    UniTask Execute(); // 메인 루프
    UniTask Exit();
}