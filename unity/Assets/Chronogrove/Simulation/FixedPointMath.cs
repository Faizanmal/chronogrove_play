using System;

namespace Chronogrove.Simulation
{
    public static class FixedPointMath
    {
        public const int SCALE = 1000;

        public static int AddChecked(int a, int b)
        {
            long sum = (long)a + b;
            if (sum < int.MinValue || sum > int.MaxValue)
            {
                throw new OverflowException($"int32 overflow in AddChecked({a}, {b})");
            }
            return (int)sum;
        }

        public static int SubChecked(int a, int b)
        {
            long diff = (long)a - b;
            if (diff < int.MinValue || diff > int.MaxValue)
            {
                throw new OverflowException($"int32 overflow in SubChecked({a}, {b})");
            }
            return (int)diff;
        }

        public static int MulChecked(int a, int b)
        {
            long prod = (long)a * b;
            if (prod < int.MinValue || prod > int.MaxValue)
            {
                throw new OverflowException($"int32 overflow in MulChecked({a}, {b})");
            }
            return (int)prod;
        }

        public static int DivTrunc(int dividend, int divisor)
        {
            if (divisor == 0)
            {
                throw new DivideByZeroException("Division by zero in DivTrunc");
            }
            if (dividend == int.MinValue && divisor == -1)
            {
                throw new OverflowException("int32 overflow in DivTrunc(int.MinValue, -1)");
            }
            return dividend / divisor;
        }

        public static int MulDiv(int a, int b, int divisor)
        {
            if (divisor == 0)
            {
                throw new DivideByZeroException("Division by zero in MulDiv");
            }
            long result = ((long)a * b) / divisor;
            if (result < int.MinValue || result > int.MaxValue)
            {
                throw new OverflowException($"int32 overflow in MulDiv({a}, {b}, {divisor})");
            }
            return (int)result;
        }

        public static int Clamp(int value, int min, int max)
        {
            if (min > max)
            {
                throw new ArgumentOutOfRangeException(nameof(min), $"Invalid clamp range [{min}, {max}]");
            }
            if (value < min) return min;
            if (value > max) return max;
            return value;
        }

        public static int Abs(int value)
        {
            if (value == int.MinValue)
            {
                throw new OverflowException("int32 overflow in Abs(int.MinValue)");
            }
            return value < 0 ? -value : value;
        }
    }
}
