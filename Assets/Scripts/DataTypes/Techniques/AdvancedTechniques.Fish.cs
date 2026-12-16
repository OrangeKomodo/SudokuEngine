using System.Collections.Generic;
using DataTypes.Deductions;
using Definitions;

namespace DataTypes.Techniques
{
    // Claude: Fish: X-Wing (2), Swordfish (3), and Jellyfish (4), plus their finned versions.
    // Claude: If a Value is confined to the same N columns across N rows, one of those rows has to supply the Value to each column,
    // Claude: so it can be removed from those columns everywhere else (and the same with rows and columns swapped).
    public partial class AdvancedTechniques
    {
        private bool FindXWing() => FindFish(2, false, Technique.XWing);
        private bool FindSwordfish() => FindFish(3, false, Technique.Swordfish);
        private bool FindJellyfish() => FindFish(4, false, Technique.Jellyfish);
        private bool FindFinnedXWing() => FindFish(2, true, Technique.FinnedXWing);
        private bool FindFinnedSwordfish() => FindFish(3, true, Technique.FinnedSwordfish);
        private bool FindFinnedJellyfish() => FindFish(4, true, Technique.FinnedJellyfish);

        private bool FindFish(int size, bool finned, Technique technique)
        {
            int[] lineMasks = new int[9];
            int[] baseLines = new int[9];
            List<int> fins = finned ? new List<int>(9) : null; // Claude: Shared by every cover combination below, since most are thrown away

            for (int valueIndex = 0; valueIndex < 9; MarkNothingFound(technique, valueIndex++)) // Claude: Was ++valueIndex. Runs on continue too, but not when something was found
            {
                // Claude: Nothing can have changed for this Value since this technique last came up empty on it
                if (IsUnchangedSinceNothingFound(technique, valueIndex))
                {
                    continue;
                }

                int valueMask = 1 << valueIndex;

                // Claude: Orientation 0 uses rows as the base lines and columns as the cover lines; orientation 1 is the reverse
                for (int orientation = 0; orientation < 2; ++orientation)
                {
                    bool rowBased = orientation == 0;
                    int baseLineCount = 0;

                    for (int line = 0; line < 9; ++line)
                    {
                        CellArea baseArea = rowBased ? _rows[line] : _columns[line];
                        lineMasks[line] = GetLocationsInUnit(baseArea, valueMask);

                        // Claude: A finned base line can carry up to 3 extra fin Cells
                        int count = Util.MaskCount(lineMasks[line]);
                        if (count >= 2 && count <= (finned ? size + 3 : size))
                        {
                            baseLines[baseLineCount++] = line;
                        }
                    }

                    if (baseLineCount < size)
                    {
                        continue;
                    }

                    bool found = ForEachCombination(baseLines, baseLineCount, size, combination =>
                    {
                        int union = 0;
                        int baseMask = 0;
                        for (int index = 0; index < size; ++index)
                        {
                            union |= lineMasks[combination[index]];
                            baseMask |= 1 << combination[index];
                        }

                        int unionCount = Util.MaskCount(union);

                        if (!finned)
                        {
                            return unionCount == size && TryFish(technique, valueMask, rowBased, combination, baseMask, union, -1, null);
                        }

                        // Claude: A finned fish has a few extra Cells (fins) outside the cover lines, all in one square
                        if (unionCount <= size || unionCount > size + 3)
                        {
                            return false;
                        }

                        int[] crossLines = MaskToIndices(union);
                        return ForEachCombination(crossLines, crossLines.Length, size, coverCombination =>
                        {
                            int coverMask = 0;
                            for (int index = 0; index < size; ++index)
                            {
                                coverMask |= 1 << coverCombination[index];
                            }

                            // Claude: Find the fins and make sure they all share a square
                            fins.Clear(); // Claude: Was a new List for every cover combination
                            int finSquare = -1;
                            for (int index = 0; index < size; ++index)
                            {
                                int baseLine = combination[index];
                                int finMask = lineMasks[baseLine] & ~coverMask;

                                for (int cross = 0; cross < 9; ++cross)
                                {
                                    if ((finMask & (1 << cross)) == 0)
                                    {
                                        continue;
                                    }

                                    int finCell = rowBased ? CellAt(baseLine, cross) : CellAt(cross, baseLine);
                                    if (finSquare == -1)
                                    {
                                        finSquare = SquareOf(finCell);
                                    }
                                    else if (SquareOf(finCell) != finSquare)
                                    {
                                        return false;
                                    }

                                    fins.Add(finCell);
                                }
                            }

                            return TryFish(technique, valueMask, rowBased, combination, baseMask, coverMask, finSquare, fins);
                        });
                    });

                    if (found)
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        // Claude: Removes the Value from the cover lines outside the base lines (only inside the fins' square, if there are fins)
        private bool TryFish(Technique technique, int valueMask, bool rowBased, int[] baseLines, int baseMask, int coverMask, int finSquare, List<int> fins)
        {
            List<Elimination> eliminations = new List<Elimination>();

            for (int cover = 0; cover < 9; ++cover)
            {
                if ((coverMask & (1 << cover)) == 0)
                {
                    continue;
                }

                for (int line = 0; line < 9; ++line)
                {
                    if ((baseMask & (1 << line)) != 0)
                    {
                        continue;
                    }

                    int target = rowBased ? CellAt(line, cover) : CellAt(cover, line);

                    if (finSquare != -1 && SquareOf(target) != finSquare)
                    {
                        continue;
                    }

                    AddElimination(eliminations, target, valueMask);
                }
            }

            if (eliminations.Count == 0)
            {
                return false;
            }

            string baseWord = rowBased ? "Rows" : "Columns";
            string coverWord = rowBased ? "Columns" : "Rows";
            string description = $"{TechniqueDefinitions.GetName(technique)} on Value {ValueNumber(valueMask)} was found in {baseWord} {Indices(baseLines)} covering {coverWord} {Indices(MaskToIndices(coverMask))}";

            if (fins != null)
            {
                description += $" with fins at {Locations(fins)}";
            }

            return TryEliminate(technique, description, eliminations);
        }

        private static int[] MaskToIndices(int mask)
        {
            int[] indices = new int[Util.MaskCount(mask)];
            int count = 0;

            for (int bit = 0; bit < 9; ++bit)
            {
                if ((mask & (1 << bit)) != 0)
                {
                    indices[count++] = bit;
                }
            }

            return indices;
        }
    }
}
