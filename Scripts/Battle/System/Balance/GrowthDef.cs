using System;
using UnityEngine;

public enum GrowthType
{
    Linear,
    Exponential,
    Polynomial
}

public class GrowthDef
{
    private readonly GrowthType _type;
    private readonly double _baseValue;
    private readonly float _factor;
    private readonly double _constant;

    // 차트 데이터로 초기화
    public GrowthDef(BalanceChartData data)
    {
        if (Enum.TryParse(data.growthType, out GrowthType parsedType))
            _type = parsedType;
        else
            _type = GrowthType.Linear; // 기본값

        _baseValue = data.baseValue;
        _factor = data.factor;
        _constant = data.constant;
    }

    // 기본 Evaluate (밸런스 차트 값 사용)
    public double Evaluate(int level) => Evaluate(level, _baseValue, _factor);

    // Evaluate (캐릭터 Base + 캐릭터 Growth 사용, 공식은 밸런스 차트 따름)
    public double Evaluate(int level, double customBase, float customFactor = 1)
    {
        int x = Mathf.Max(0, level - 1);
        float finalFactor = _factor * customFactor;

        switch (_type)
        {
            case GrowthType.Exponential:
                // Base * (Factor ^ (Lv-1))
                return (customBase * Math.Pow(finalFactor, x)) + _constant;

            case GrowthType.Polynomial:
                // Base + ((Lv-1) ^ Factor)
                return customBase + Math.Pow(x, finalFactor) + _constant;

            case GrowthType.Linear:
            default:
                // Base + ((Lv-1) * Factor)
                return customBase + (x * finalFactor) + _constant;
        }
    }
}