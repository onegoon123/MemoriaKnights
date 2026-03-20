public enum StatModType
{
    Flat = 100,  // 고정 수치 합산 (예: 공격력 +10)
    PercentAdd = 200, // 퍼센트 합산 (예: 공격력 +10%)
    PercentMult = 300 // 최종 곱연산 (예: 최종 데미지 2배)
}

public class StatModifier
{
    public readonly double Value;
    public readonly StatModType Type;
    public readonly object Source; // 누가 이 버프를 걸었나 (디버깅용)

    public StatModifier(double value, StatModType type, object source = null)
    {
        Value = value;
        Type = type;
        Source = source;
    }
}