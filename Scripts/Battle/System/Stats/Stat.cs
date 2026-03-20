using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public class Stat
{
    [SerializeField]
    private double _baseValue; 

    // BaseValue 값이 바뀌면 _isDirty를 true로 만들어야 재계산
    public double BaseValue 
    {
        get => _baseValue;
        set 
        {
            if (_baseValue != value)
            {
                _baseValue = value;
                _isDirty = true;
            }
        }
    }

    private bool _isDirty = true;
    private double _value;

    private readonly List<StatModifier> _modifiers = new List<StatModifier>();

    public Stat(double baseValue = 0)
    {
        _baseValue = baseValue;
    }

    public double Value
    {
        get
        {
            if (_isDirty)
            {
                _value = CalculateFinalValue();
                _isDirty = false;
            }
            return _value;
        }
    }

    public void AddModifier(StatModifier mod)
    {
        _isDirty = true;
        _modifiers.Add(mod);
    }

    public bool RemoveModifier(StatModifier mod)
    {
        if (_modifiers.Remove(mod))
        {
            _isDirty = true;
            return true;
        }
        return false;
    }

    public void ClearModifiers()
    {
        _modifiers.Clear();
        _isDirty = true;
    }

    // float -> double로 변경하여 정밀도 확보
    private double CalculateFinalValue()
    {
        double finalValue = BaseValue;
        double sumPercentAdd = 0;

        for (int i = 0; i < _modifiers.Count; i++)
        {
            if (_modifiers[i].Type == StatModType.Flat)
                finalValue += _modifiers[i].Value;
            else if (_modifiers[i].Type == StatModType.PercentAdd)
                sumPercentAdd += _modifiers[i].Value;
        }

        finalValue *= 1 + sumPercentAdd;

        for (int i = 0; i < _modifiers.Count; i++)
        {
            if (_modifiers[i].Type == StatModType.PercentMult)
                finalValue *= _modifiers[i].Value;
        }

        // 소수점 4자리 반올림
        return Math.Round(finalValue, 4);
    }
}