using System;
using System.Collections.Generic;
using System.Text;

namespace HavRate.Core.Engine
{
    internal static class Net35Compat
    {
        public static bool IsNullOrWhiteSpace(string value)
        {
            if (value == null) return true;
            for (int i = 0; i < value.Length; i++)
            {
                if (!char.IsWhiteSpace(value[i])) return false;
            }
            return true;
        }

        public static string Join(string separator, IList<string> values)
        {
            if (values == null || values.Count == 0) return string.Empty;
            var arr = new string[values.Count];
            for (int i = 0; i < values.Count; i++) arr[i] = values[i];
            return string.Join(separator, arr);
        }
    }

#if NET35
    /// <summary>
    /// Compact non-negative arbitrary-precision integer for .NET Framework 3.5
    /// (preinstalled on Windows 7 out of the box, before System.Numerics.BigInteger existed).
    /// </summary>
    public struct BigInteger : IEquatable<BigInteger>, IComparable<BigInteger>
    {
        private const uint Base = 1000000000u;
        private readonly uint[] _limbs; // little-endian base 10^9, trimmed (null or empty = 0)

        public static readonly BigInteger Zero = new BigInteger((uint[])null);
        public static readonly BigInteger One = new BigInteger(1L);

        public bool IsZero { get { return _limbs == null || _limbs.Length == 0; } }

        private BigInteger(uint[] limbs)
        {
            _limbs = Trim(limbs);
        }

        public BigInteger(long value)
        {
            if (value < 0) throw new ArgumentOutOfRangeException(nameof(value));
            if (value == 0) { _limbs = null; return; }
            var list = new List<uint>(3);
            ulong v = (ulong)value;
            while (v > 0)
            {
                list.Add((uint)(v % Base));
                v /= Base;
            }
            _limbs = list.ToArray();
        }

        public static implicit operator BigInteger(int value)
        {
            return new BigInteger((long)value);
        }

        private static uint[] Trim(uint[] src)
        {
            if (src == null) return null;
            int len = src.Length;
            while (len > 0 && src[len - 1] == 0) len--;
            if (len == 0) return null;
            if (len == src.Length) return src;
            var res = new uint[len];
            Array.Copy(src, res, len);
            return res;
        }

        public static bool TryParse(string digits, System.Globalization.NumberStyles style, IFormatProvider provider, out BigInteger result)
        {
            result = Zero;
            if (Net35Compat.IsNullOrWhiteSpace(digits)) return false;
            BigInteger acc = Zero;
            BigInteger ten = new BigInteger(10L);
            for (int i = 0; i < digits.Length; i++)
            {
                char c = digits[i];
                if (c < '0' || c > '9') return false;
                acc = (acc * ten) + new BigInteger(c - '0');
            }
            result = acc;
            return true;
        }

        public static BigInteger Pow(BigInteger value, int exponent)
        {
            if (exponent < 0) throw new ArgumentOutOfRangeException(nameof(exponent));
            BigInteger res = One;
            BigInteger b = value;
            int e = exponent;
            while (e > 0)
            {
                if ((e & 1) != 0) res = res * b;
                e >>= 1;
                if (e > 0) b = b * b;
            }
            return res;
        }

        public static BigInteger operator +(BigInteger a, BigInteger b)
        {
            if (a.IsZero) return b;
            if (b.IsZero) return a;
            int n = Math.Max(a._limbs.Length, b._limbs.Length);
            var res = new uint[n + 1];
            ulong carry = 0;
            for (int i = 0; i < n; i++)
            {
                ulong s = carry;
                if (i < a._limbs.Length) s += a._limbs[i];
                if (i < b._limbs.Length) s += b._limbs[i];
                res[i] = (uint)(s % Base);
                carry = s / Base;
            }
            res[n] = (uint)carry;
            return new BigInteger(res);
        }

        private static BigInteger Subtract(BigInteger a, BigInteger b)
        {
            if (b.IsZero) return a;
            var res = new uint[a._limbs.Length];
            long borrow = 0;
            for (int i = 0; i < a._limbs.Length; i++)
            {
                long diff = (long)a._limbs[i] - borrow - (i < b._limbs.Length ? (long)b._limbs[i] : 0L);
                if (diff < 0) { diff += Base; borrow = 1; } else borrow = 0;
                res[i] = (uint)diff;
            }
            return new BigInteger(res);
        }

        public static BigInteger operator *(BigInteger a, BigInteger b)
        {
            if (a.IsZero || b.IsZero) return Zero;
            var res = new uint[a._limbs.Length + b._limbs.Length];
            for (int i = 0; i < a._limbs.Length; i++)
            {
                ulong carry = 0;
                for (int j = 0; j < b._limbs.Length; j++)
                {
                    ulong cur = res[i + j] + (ulong)a._limbs[i] * b._limbs[j] + carry;
                    res[i + j] = (uint)(cur % Base);
                    carry = cur / Base;
                }
                int k = i + b._limbs.Length;
                while (carry > 0)
                {
                    ulong cur = res[k] + carry;
                    res[k] = (uint)(cur % Base);
                    carry = cur / Base;
                    k++;
                }
            }
            return new BigInteger(res);
        }

        public static BigInteger DivRem(BigInteger dividend, BigInteger divisor, out BigInteger remainder)
        {
            if (divisor.IsZero) throw new DivideByZeroException();
            if (dividend.IsZero || dividend.CompareTo(divisor) < 0)
            {
                remainder = dividend;
                return Zero;
            }

            string digits = dividend.ToString(null);
            BigInteger q = Zero;
            BigInteger rem = Zero;
            BigInteger ten = new BigInteger(10L);
            for (int i = 0; i < digits.Length; i++)
            {
                rem = (rem * ten) + new BigInteger(digits[i] - '0');
                int d = 0;
                while (rem.CompareTo(divisor) >= 0)
                {
                    rem = Subtract(rem, divisor);
                    d++;
                }
                q = (q * ten) + new BigInteger(d);
            }
            remainder = rem;
            return q;
        }

        public static bool operator <(BigInteger a, BigInteger b) { return a.CompareTo(b) < 0; }
        public static bool operator >(BigInteger a, BigInteger b) { return a.CompareTo(b) > 0; }
        public static bool operator <=(BigInteger a, BigInteger b) { return a.CompareTo(b) <= 0; }
        public static bool operator >=(BigInteger a, BigInteger b) { return a.CompareTo(b) >= 0; }

        public int CompareTo(BigInteger other)
        {
            int al = _limbs == null ? 0 : _limbs.Length;
            int bl = other._limbs == null ? 0 : other._limbs.Length;
            if (al != bl) return al < bl ? -1 : 1;
            for (int i = al - 1; i >= 0; i--)
            {
                if (_limbs[i] != other._limbs[i]) return _limbs[i] < other._limbs[i] ? -1 : 1;
            }
            return 0;
        }

        public bool Equals(BigInteger other) { return CompareTo(other) == 0; }
        public override bool Equals(object obj) { return obj is BigInteger && Equals((BigInteger)obj); }

        public override int GetHashCode()
        {
            if (IsZero) return 0;
            unchecked
            {
                int h = 17;
                for (int i = 0; i < _limbs.Length; i++) h = (h * 397) ^ (int)_limbs[i];
                return h;
            }
        }

        public string ToString(IFormatProvider provider)
        {
            if (IsZero) return "0";
            var sb = new StringBuilder(_limbs.Length * 9);
            sb.Append(_limbs[_limbs.Length - 1].ToString(System.Globalization.CultureInfo.InvariantCulture));
            for (int i = _limbs.Length - 2; i >= 0; i--)
            {
                sb.Append(_limbs[i].ToString("D9", System.Globalization.CultureInfo.InvariantCulture));
            }
            return sb.ToString();
        }

        public override string ToString() { return ToString(null); }
    }
#endif
}
