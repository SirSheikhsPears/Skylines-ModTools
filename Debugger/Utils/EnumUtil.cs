namespace ModTools.Utils
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Text;

    public static class EnumUtil
    {
        public static bool IsPow2(ulong x) => x != 0 && (x & (x - 1)) == 0;

        /// <summary>
        /// Converts any integer (including long) based enum to ulong .
        /// </summary>
        public static ulong ToUInt64(this Enum value)
        {
            return ToUInt64(value, Enum.GetUnderlyingType(value.GetType()).IsSignedInteger());
        }

        internal static ulong ToUInt64(IConvertible value, bool signed, ulong mask = ulong.MaxValue)
        {
            ulong raw = signed ? unchecked((ulong)value.ToInt64(null)) : value.ToUInt64(null);
            return raw & mask;
        }

        internal static int HexDigits(Type storage)
        {
            if (storage == typeof(byte) || storage == typeof(sbyte)) return 2;
            if (storage == typeof(ushort) || storage == typeof(short)) return 4;
            if (storage == typeof(uint) || storage == typeof(int)) return 8;
            return 16;
        }

        internal static ulong FullMask(int digits) => ulong.MaxValue >> (64 - 4 * digits);
    }
}
