using System.Collections.Generic;
using DataTypes.Deductions;
using Definitions;

namespace DataTypes.Techniques
{
    // Claude: Uniqueness techniques: Unique Rectangles (Types 1, 2, 4) and BUG+1.
    // Claude: These assume the Puzzle has exactly one solution, which is true of any properly made Sudoku.
    // Claude: If four Cells across two rows, two columns, and two squares could only be {X, Y}, the X's and Y's could be swapped
    // Claude: for a second solution, so the Puzzle has to stop that from happening somewhere.
    public partial class AdvancedTechniques
    {
        private bool FindUniqueRectangleType1() => FindUniqueRectangle(1);
        private bool FindUniqueRectangleType2() => FindUniqueRectangle(2);
        private bool FindUniqueRectangleType4() => FindUniqueRectangle(4);

        private bool FindUniqueRectangle(int type)
        {
            int[] corners = new int[4];

            for (int rowA = 0; rowA < 9; ++rowA)
            {
                for (int rowB = rowA + 1; rowB < 9; ++rowB)
                {
                    for (int columnA = 0; columnA < 9; ++columnA)
                    {
                        for (int columnB = columnA + 1; columnB < 9; ++columnB)
                        {
                            // Claude: The rectangle has to span exactly two squares, which means the rows share a band of squares
                            // Claude: or the columns do, but not both. (Was a count of the corners' distinct squares, which is slower.)
                            if ((rowA / 3 == rowB / 3) == (columnA / 3 == columnB / 3))
                            {
                                continue;
                            }

                            corners[0] = CellAt(rowA, columnA);
                            corners[1] = CellAt(rowA, columnB);
                            corners[2] = CellAt(rowB, columnA);
                            corners[3] = CellAt(rowB, columnB);

                            int common = Util.AllValuesMask;
                            int twoValueCornerCount = 0;
                            for (int index = 0; index < 4; ++index)
                            {
                                int candidates = Candidates(corners[index]);
                                common &= candidates;
                                twoValueCornerCount += Util.MaskCount(candidates) == 2 ? 1 : 0;
                            }

                            // Claude: Every corner has to be unsolved and share at least two Values
                            if (Util.MaskCount(common) < 2)
                            {
                                continue;
                            }

                            // Claude: Every type needs at least two corners that are exactly {X, Y}, so skip the rest early
                            if (twoValueCornerCount < 2)
                            {
                                continue;
                            }

                            // Claude: Try each pair of shared Values
                            int[] commonValues = MaskToIndices(common);
                            for (int first = 0; first < commonValues.Length; ++first)
                            {
                                for (int second = first + 1; second < commonValues.Length; ++second)
                                {
                                    int pairMask = (1 << commonValues[first]) | (1 << commonValues[second]);

                                    bool found = type switch
                                    {
                                        1 => TryUniqueRectangleType1(corners, pairMask),
                                        2 => TryUniqueRectangleType2(corners, pairMask),
                                        _ => TryUniqueRectangleType4(corners, pairMask)
                                    };

                                    if (found)
                                    {
                                        return true;
                                    }
                                }
                            }
                        }
                    }
                }
            }

            return false;
        }

        // Claude: Splits the corners into the ones that are exactly {X, Y} and the ones with extra Values
        private void SplitCorners(int[] corners, int pairMask, List<int> exact, List<int> extra)
        {
            for (int index = 0; index < 4; ++index)
            {
                if (Candidates(corners[index]) == pairMask)
                {
                    exact.Add(corners[index]);
                }
                else
                {
                    extra.Add(corners[index]);
                }
            }
        }

        // Claude: Type 1: three corners are exactly {X, Y}, so the fourth can't be X or Y
        private bool TryUniqueRectangleType1(int[] corners, int pairMask)
        {
            List<int> exact = new List<int>(4);
            List<int> extra = new List<int>(4);
            SplitCorners(corners, pairMask, exact, extra);

            if (exact.Count != 3)
            {
                return false;
            }

            List<Elimination> eliminations = new List<Elimination>();
            AddElimination(eliminations, extra[0], pairMask);

            string description = $"Unique Rectangle Type 1 on Values {Util.MaskToString(pairMask)} at {Locations(corners)}";
            return TryEliminate(Technique.UniqueRectangleType1, description, eliminations);
        }

        // Claude: Type 2: two corners in the same row or column both have exactly {X, Y, Z}.
        // Claude: One of them has to be Z, so Z can go from anything that sees both.
        private bool TryUniqueRectangleType2(int[] corners, int pairMask)
        {
            List<int> exact = new List<int>(4);
            List<int> extra = new List<int>(4);
            SplitCorners(corners, pairMask, exact, extra);

            if (exact.Count != 2 || Candidates(extra[0]) != Candidates(extra[1]) || Util.MaskCount(Candidates(extra[0])) != 3)
            {
                return false;
            }

            if (RowOf(extra[0]) != RowOf(extra[1]) && ColumnOf(extra[0]) != ColumnOf(extra[1]))
            {
                return false;
            }

            int zMask = Candidates(extra[0]) & ~pairMask;
            List<Elimination> eliminations = new List<Elimination>();
            AddEliminationsSeenByAll(eliminations, zMask, extra[0], extra[1]);

            string description = $"Unique Rectangle Type 2 on Values {Util.MaskToString(pairMask)} at {Locations(corners)}, where one of {Location(extra[0])}, {Location(extra[1])} has to be {ValueNumber(zMask)}";
            return TryEliminate(Technique.UniqueRectangleType2, description, eliminations);
        }

        // Claude: Type 4: two corners sharing a row or column have extra Values, and in an Area they share, X only fits in those two.
        // Claude: One of them has to be X, so neither can be Y (or it would complete the deadly pattern).
        private bool TryUniqueRectangleType4(int[] corners, int pairMask)
        {
            List<int> exact = new List<int>(4);
            List<int> extra = new List<int>(4);
            SplitCorners(corners, pairMask, exact, extra);

            if (exact.Count != 2)
            {
                return false;
            }

            int cellA = extra[0];
            int cellB = extra[1];
            if (RowOf(cellA) != RowOf(cellB) && ColumnOf(cellA) != ColumnOf(cellB))
            {
                return false;
            }

            int lowMask = pairMask & -pairMask;
            for (int choice = 0; choice < 2; ++choice)
            {
                int xMask = choice == 0 ? lowMask : pairMask & ~lowMask;
                int yMask = pairMask & ~xMask;

                if (!IsConfinedToPair(xMask, cellA, cellB))
                {
                    continue;
                }

                List<Elimination> eliminations = new List<Elimination>();
                AddElimination(eliminations, cellA, yMask);
                AddElimination(eliminations, cellB, yMask);

                string description = $"Unique Rectangle Type 4 on Values {Util.MaskToString(pairMask)} at {Locations(corners)}, where Value {ValueNumber(xMask)} only fits in {Location(cellA)}, {Location(cellB)} within an Area they share";
                if (TryEliminate(Technique.UniqueRectangleType4, description, eliminations))
                {
                    return true;
                }
            }

            return false;
        }

        // Claude: Whether some Area containing both Cells has the Value only in those two Cells
        private bool IsConfinedToPair(int valueMask, int cellA, int cellB)
        {
            CellArea[] sharedAreas =
            {
                RowOf(cellA) == RowOf(cellB) ? _rows[RowOf(cellA)] : null,
                ColumnOf(cellA) == ColumnOf(cellB) ? _columns[ColumnOf(cellA)] : null,
                SquareOf(cellA) == SquareOf(cellB) ? _squares[SquareOf(cellA)] : null
            };

            for (int areaIndex = 0; areaIndex < sharedAreas.Length; ++areaIndex)
            {
                if (sharedAreas[areaIndex] != null && Util.MaskCount(GetLocationsInUnit(sharedAreas[areaIndex], valueMask)) == 2)
                {
                    return true;
                }
            }

            return false;
        }

        // Claude: BUG+1 (Bivalue Universal Grave): every unsolved Cell has two possibilities except one Cell with three.
        // Claude: If that Cell weren't the Value that shows up three times in its row, the Puzzle would have two solutions,
        // Claude: so its other two possibilities can be removed.
        private bool FindBUGPlusOne()
        {
            int extraCell = -1;

            for (int cellIndex = 0; cellIndex < 81; ++cellIndex)
            {
                int candidates = Candidates(cellIndex);
                if (candidates == 0)
                {
                    continue;
                }

                int count = Util.MaskCount(candidates);
                if (count == 2)
                {
                    continue;
                }

                if (count != 3 || extraCell != -1)
                {
                    return false;
                }

                extraCell = cellIndex;
            }

            if (extraCell == -1)
            {
                return false;
            }

            // Claude: Find the Value that appears three times in the Cell's row (every other Value appears twice)
            CellArea row = _rows[RowOf(extraCell)];
            int extraValues = Candidates(extraCell);
            int bugValue = 0;

            for (int valueIndex = 0; valueIndex < 9; ++valueIndex)
            {
                int valueMask = 1 << valueIndex;
                if ((extraValues & valueMask) != 0 && Util.MaskCount(GetLocationsInUnit(row, valueMask)) == 3)
                {
                    if (bugValue != 0)
                    {
                        return false;
                    }

                    bugValue = valueMask;
                }
            }

            if (bugValue == 0)
            {
                return false;
            }

            List<Elimination> eliminations = new List<Elimination>();
            AddElimination(eliminations, extraCell, extraValues & ~bugValue);

            string description = $"BUG+1: every unsolved Cell has two possibilities except {Location(extraCell)}, and Value {ValueNumber(bugValue)} appears three times in its Row, so it has to go there";
            return TryEliminate(Technique.BUGPlusOne, description, eliminations);
        }
    }
}
