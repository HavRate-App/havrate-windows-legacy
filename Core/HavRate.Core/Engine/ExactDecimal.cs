using System;
using System.Globalization;
#if !NET35
using System.Numerics;
#endif
using HavRate.Core.Enums;

namespace HavRate.Core.Engine
{
    public struct ExactDecimal : IEquatable<ExactDecimal>, IComparable<ExactDecimal>
    {
        public const int MaxAllowedDigits = 64;

        public static readonly ExactDecimal Zero = new ExactDecimal(BigInteger.Zero, 0);

        public BigInteger UnscaledValue { get; private set; }
        public int Scale { get; private set; }

        public bool IsZero { get { return UnscaledValue.IsZero; } }
        public bool IsPositive { get { return UnscaledValue > BigInteger.Zero; } }

        public ExactDecimal(BigInteger unscaledValue, int scale) : this()
        {
            if (unscaledValue < BigInteger.Zero)
                throw new ArgumentOutOfRangeException(nameof(unscaledValue));
            if (scale < 0)
                throw new ArgumentOutOfRangeException(nameof(scale));

            if (unscaledValue.IsZero)
            {
                UnscaledValue = BigInteger.Zero;
                Scale = 0;
                return;
            }

            while (scale > 0)
            {
                BigInteger rem;
                BigInteger next = BigInteger.DivRem(unscaledValue, 10, out rem);
                if (!rem.IsZero) break;
                unscaledValue = next;
                scale--;
            }

            UnscaledValue = unscaledValue;
            Scale = scale;
        }

        public static ExactDecimal FromInt64(long value)
        {
            if (value < 0) throw new ArgumentOutOfRangeException(nameof(value));
            return new ExactDecimal(new BigInteger(value), 0);
        }

        public static bool TryParse(string raw, out ExactDecimal result)
        {
            result = Zero;
            if (Net35Compat.IsNullOrWhiteSpace(raw)) return false;

            string trimmed = raw.Trim();
            if (trimmed.Length == 0 || trimmed.Length > MaxAllowedDigits + 1) return false;

            bool hasDigit = false;
            bool hasDot = false;
            int scale = 0;
            var digitChars = new char[trimmed.Length];
            int digitLen = 0;

            for (int i = 0; i < trimmed.Length; i++)
            {
                char ch = trimmed[i];
                if (ch >= '0' && ch <= '9')
                {
                    hasDigit = true;
                    digitChars[digitLen++] = ch;
                    if (hasDot) scale++;
                }
                else if (ch == '.' && !hasDot)
                {
                    hasDot = true;
                }
                else
                {
                    return false;
                }
            }

            if (!hasDigit || digitLen > MaxAllowedDigits) return false;

            string digitsOnly = new string(digitChars, 0, digitLen);
            BigInteger unscaled;
            if (!BigInteger.TryParse(digitsOnly, NumberStyles.None, CultureInfo.InvariantCulture, out unscaled))
            {
                return false;
            }

            result = new ExactDecimal(unscaled, scale);
            return true;
        }

        public static ExactDecimal Add(ExactDecimal left, ExactDecimal right)
        {
            if (left.IsZero) return right;
            if (right.IsZero) return left;

            if (left.Scale == right.Scale)
            {
                return new ExactDecimal(left.UnscaledValue + right.UnscaledValue, left.Scale);
            }

            if (left.Scale < right.Scale)
            {
                BigInteger scaledLeft = left.UnscaledValue * BigInteger.Pow(10, right.Scale - left.Scale);
                return new ExactDecimal(scaledLeft + right.UnscaledValue, right.Scale);
            }
            else
            {
                BigInteger scaledRight = right.UnscaledValue * BigInteger.Pow(10, left.Scale - right.Scale);
                return new ExactDecimal(left.UnscaledValue + scaledRight, left.Scale);
            }
        }

        public static ExactDecimal Multiply(ExactDecimal left, ExactDecimal right)
        {
            if (left.IsZero || right.IsZero) return Zero;
            return new ExactDecimal(left.UnscaledValue * right.UnscaledValue, left.Scale + right.Scale);
        }

        public static ExactDecimal operator +(ExactDecimal left, ExactDecimal right) { return Add(left, right); }
        public static ExactDecimal operator *(ExactDecimal left, ExactDecimal right) { return Multiply(left, right); }

        public static string DivideAndFormat(
            ExactDecimal numerator,
            ExactDecimal denominator,
            int targetScale,
            AmountRounding rounding)
        {
            if (!denominator.IsPositive)
                throw new DivideByZeroException("Denominator must be positive.");
            if (targetScale < 0)
                throw new ArgumentOutOfRangeException(nameof(targetScale));

            if (numerator.IsZero)
            {
                return FormatScaledInteger(BigInteger.Zero, targetScale);
            }

            int shift = denominator.Scale + targetScale - numerator.Scale;
            BigInteger p;
            BigInteger q;
            if (shift >= 0)
            {
                p = numerator.UnscaledValue * BigInteger.Pow(10, shift);
                q = denominator.UnscaledValue;
            }
            else
            {
                p = numerator.UnscaledValue;
                q = denominator.UnscaledValue * BigInteger.Pow(10, -shift);
            }

            BigInteger remainder;
            BigInteger quotient = BigInteger.DivRem(p, q, out remainder);
            if (!remainder.IsZero)
            {
                switch (rounding)
                {
                    case AmountRounding.Ceiling:
                        quotient += BigInteger.One;
                        break;
                    case AmountRounding.HalfUp:
                        if ((remainder * 2) >= q)
                        {
                            quotient += BigInteger.One;
                        }
                        break;
                    case AmountRounding.Floor:
                    default:
                        break;
                }
            }

            return FormatScaledInteger(quotient, targetScale);
        }

        public string ToCleanString()
        {
            if (IsZero) return "0";
            if (Scale == 0) return UnscaledValue.ToString(CultureInfo.InvariantCulture);

            string digits = UnscaledValue.ToString(CultureInfo.InvariantCulture);
            if (digits.Length <= Scale)
            {
                return "0." + new string('0', Scale - digits.Length) + digits;
            }
            return digits.Insert(digits.Length - Scale, ".");
        }

        private static string FormatScaledInteger(BigInteger scaledInteger, int scale)
        {
            if (scale == 0)
            {
                return scaledInteger.ToString(CultureInfo.InvariantCulture);
            }

            string digits = scaledInteger.ToString(CultureInfo.InvariantCulture);
            if (digits.Length <= scale)
            {
                return "0." + new string('0', scale - digits.Length) + digits;
            }
            return digits.Insert(digits.Length - scale, ".");
        }

        public int CompareTo(ExactDecimal other)
        {
            if (Scale == other.Scale) return UnscaledValue.CompareTo(other.UnscaledValue);
            if (Scale < other.Scale)
            {
                return (UnscaledValue * BigInteger.Pow(10, other.Scale - Scale)).CompareTo(other.UnscaledValue);
            }
            return UnscaledValue.CompareTo(other.UnscaledValue * BigInteger.Pow(10, Scale - other.Scale));
        }

        public bool Equals(ExactDecimal other)
        {
            return Scale == other.Scale && UnscaledValue.Equals(other.UnscaledValue);
        }

        public override bool Equals(object obj)
        {
            return obj is ExactDecimal && Equals((ExactDecimal)obj);
        }

        public override int GetHashCode()
        {
            unchecked
            {
                return (UnscaledValue.GetHashCode() * 397) ^ Scale;
            }
        }

        public override string ToString()
        {
            return ToCleanString();
        }
    }
}
