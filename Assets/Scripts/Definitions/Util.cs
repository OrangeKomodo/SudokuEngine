using System.Text;
using UnityEngine;

namespace Definitions
{
    public static class Util
    {
        public static Color StarterCharColor = new Color(0f, 0f, 0f, 1f);
        public static Color SolvedCharColor = new Color(0.4f, 0.4f, 0.4f, 1f);
        public static Color UncertainCharColor = new Color(0.8f, 0.8f, 0.8f, 1f);

        // Claude: Colors for the solve log, one per kind of search (Unity's Console reads these as rich text)
        public const string SinglesLogColor = "#3A9AD9";
        public const string PointersLogColor = "#D9901A";
        public const string GroupsLogColor = "#3AAA5C";
        public const string GroupResolutionLogColor = "#B565D9";
        public const string GeneralLogColor = "#8C8C8C";

        // Claude: Possibilities, Values, and Locations are now stored as 9-bit masks instead of bool[9].
        // Claude: Bit 0 is Value One (or the first Cell of an Area), up to bit 8 for Value Nine (or the ninth Cell).
        // Claude: Or, And, and Not are just |, &, and ~ now, so their bool[] versions were removed.
        public const int AllValuesMask = 0b111111111;

        // Claude: Lookup table for the number of bits set in every possible mask, so counting is a single read
        private static readonly int[] MaskCounts = CreateMaskCounts();

        private static int[] CreateMaskCounts()
        {
            int[] counts = new int[AllValuesMask + 1];

            for (int mask = 1; mask <= AllValuesMask; ++mask)
            {
                counts[mask] = counts[mask >> 1] + (mask & 1);
            }

            return counts;
        }

        public static int ValueToMask(Value value) => 1 << ((int)value - 1);
        
        public static bool MaskContains(int mask, int bitIndex) => (mask & (1 << bitIndex)) != 0;

        // Claude: Replaces BoolArrayCount
        public static int MaskCount(int mask) => MaskCounts[mask & AllValuesMask];

        // Claude: Returns the Value of the lowest bit in the mask, or Value.None if it's empty
        public static Value MaskToValue(int mask)
        {
            for (int bitIndex = 0; bitIndex < 9; ++bitIndex)
            {
                if (MaskContains(mask, bitIndex))
                {
                    return (Value)(bitIndex + 1);
                }
            }

            return Value.None;
        }

        // Claude: Replaces BoolArrayToString
        public static string MaskToString(int mask, string separator = ", ")
        {
            StringBuilder stringBuilder = new StringBuilder();

            for (int bitIndex = 0; bitIndex < 9; ++bitIndex)
            {
                if (MaskContains(mask, bitIndex))
                {
                    stringBuilder.Append(bitIndex + 1);
                    stringBuilder.Append(separator);
                }
            }
            
            // Claude: Guard against an empty mask, which would've made Remove throw
            if (stringBuilder.Length >= separator.Length)
            {
                stringBuilder.Remove(stringBuilder.Length - separator.Length, separator.Length);
            }
            
            return stringBuilder.ToString();
        }
    }
}
