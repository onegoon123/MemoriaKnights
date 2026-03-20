// Copyright (c) 2024 DarkNaku
// MIT License

using System;
using System.Text; // StringBuilder 사용을 위해 필수
using UnityEngine;

namespace Extension.Number
{
    [Serializable]
    public struct Number : IEquatable<Number>, IComparable<Number>
    {
        public static readonly Number Zero = new Number(0, 0);
        public static readonly Number One = new Number(1, 0);

        private const double EXPONENT_UNIT = 1000d;
        private const double REVERSE_EXPONENT_UNIT = 0.001d;

        private const int ALPHABET_COUNT = 26;
        private const int CHAR_A = 65; // 'A' ASCII Code

        [SerializeField] public double _value;
        [SerializeField] public uint _exponent;

        public double Value => _value;
        public uint Exponent => _exponent;

        public Number(double value, uint exponent = 0)
        {
            _value = value;
            _exponent = exponent;
            Align();
        }

        public Number(Number source)
        {
            _value = source.Value;
            _exponent = source.Exponent;
            Align();
        }

        private void Align()
        {
            if (_value == 0)
            {
                _exponent = 0;
                return;
            }

            var isNegative = _value < 0;
            _value = Math.Abs(_value);

            while (_value >= EXPONENT_UNIT)
            {
                _value *= REVERSE_EXPONENT_UNIT;
                _exponent++;
            }

            while (_value < 1d && _exponent > 0)
            {
                _value *= EXPONENT_UNIT;
                _exponent--;
            }

            if (_exponent > 10000) _exponent = 10000;

            if (isNegative) _value *= -1;
        }

        private void Align(uint toExponent)
        {
            while (_exponent < toExponent)
            {
                _value *= REVERSE_EXPONENT_UNIT;
                _exponent++;
            }
        }

        private static void Align(ref Number a, ref Number b)
        {
            if (a.Exponent > b.Exponent) b.Align(a.Exponent);
            else if (b.Exponent > a.Exponent) a.Align(b.Exponent);
        }

        // --- 인터페이스 구현 ---
        public override bool Equals(object obj) => obj is Number num && Equals(num);
        public override int GetHashCode() => HashCode.Combine(_value, _exponent);

        public bool Equals(Number other)
        {
            Number a = this; Number b = other;
            Align(ref a, ref b);
            return a.Value.Equals(b.Value);
        }

        public int CompareTo(Number other)
        {
            Number a = this; Number b = other;
            if (a.Value < 0 && b.Value > 0) return -1;
            if (a.Value > 0 && b.Value < 0) return 1;

            if (a.Value >= 0)
            {
                if (a.Exponent > b.Exponent) return 1;
                if (a.Exponent < b.Exponent) return -1;
            }
            else
            {
                if (a.Exponent > b.Exponent) return -1;
                if (a.Exponent < b.Exponent) return 1;
            }
            return a.Value.CompareTo(b.Value);
        }

        // --- 연산자 오버로딩 ---
        public static bool operator ==(Number a, Number b) => a.Equals(b);
        public static bool operator !=(Number a, Number b) => !a.Equals(b);
        public static bool operator <(Number a, Number b) => a.CompareTo(b) < 0;
        public static bool operator >(Number a, Number b) => a.CompareTo(b) > 0;
        public static bool operator <=(Number a, Number b) => a.CompareTo(b) <= 0;
        public static bool operator >=(Number a, Number b) => a.CompareTo(b) >= 0;

        public static Number operator +(Number a, Number b) { Align(ref a, ref b); return new Number(a.Value + b.Value, a.Exponent); }
        public static Number operator -(Number a, Number b) { Align(ref a, ref b); return new Number(a.Value - b.Value, a.Exponent); }
        public static Number operator *(Number a, Number b) => new Number(a.Value * b.Value, a.Exponent + b.Exponent);
        public static Number operator /(Number a, Number b) => new Number(a.Value / b.Value, a.Exponent - b.Exponent);

        public static implicit operator Number(int i) => new Number(i);
        public static implicit operator Number(float f) => new Number(f);
        public static implicit operator Number(double d) => new Number(d);
        public static implicit operator Number(long l) => new Number(l);

        public override string ToString()
        {
            // 0인 경우
            if (_value == 0 && _exponent == 0) return "0";

            // 1000 미만 (단위 없음)
            if (_exponent == 0)
            {
                return Math.Floor(_value).ToString("0");
            }

            // 1000 이상 (단위 있음) -> 소수점 2자리 + 단위
            string formattedValue = _value.ToString("0.##");
            string unit = GetUnit(_exponent);

            return $"{formattedValue}{unit}";
        }

        /// <summary>
        /// 내부에서 사용하는 단위 변환 헬퍼 함수
        /// </summary>
        private static string GetUnit(uint exponent)
        {
            if (exponent == 0) return "";

            StringBuilder sb = new StringBuilder();
            uint current = exponent;

            while (current > 0)
            {
                current--; // 1-based index 보정
                uint remainder = current % ALPHABET_COUNT;
                char c = (char)(CHAR_A + remainder);
                sb.Insert(0, c);
                current /= ALPHABET_COUNT;
            }

            return sb.ToString();
        }
    }
}