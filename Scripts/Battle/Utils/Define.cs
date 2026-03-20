public static class Define
{
    // 태그 및 레이어 이름
    public const string Tag_Player = "Player";
    public const string Tag_Enemy = "Enemy";

    // 애니메이션 파라미터 이름
    public const string Anim_Run = "Run";
    public const string Anim_Attack = "Attack";
    public const string Anim_Die = "Die";
    public const string Anim_Hit = "Hit";

    // 씬 이름
    public const string Scene_Game = "GameScene";
}

public enum UnitType
{
    Hero,
    Enemy
}