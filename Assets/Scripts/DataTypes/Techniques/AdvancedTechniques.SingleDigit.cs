using System.Collections.Generic;
using DataTypes.Deductions;
using Definitions;

namespace DataTypes.Techniques
{
    // Claude: Patterns that only look at one Value at a time: Skyscraper, 2-String Kite, Empty Rectangle, and Simple Coloring.
    // Claude: Most of them are built from conjugate pairs: an Area where the Value only fits in two Cells, so one of them has to be it.
    public partial class AdvancedTechniques
    {
        private struct ConjugatePair
        {
            public int UnitIndex; // Claude: 0-8 rows, 9-17 columns, 18-26 squares
            public int CellA;
            public int CellB;
        }

        private List<ConjugatePair> GetConjugatePairs(int valueMask)
        {
            List<ConjugatePair> pairs = new List<ConjugatePair>();

            for (int unitIndex = 0; unitIndex < _units.Length; ++unitIndex)
            {
                CellArea unit = _units[unitIndex];
                int locations = GetLocationsInUnit(unit, valueMask);

                if (Util.MaskCount(locations) != 2)
                {
                    continue;
                }

                int[] positions = MaskToIndices(locations);
                pairs.Add(new ConjugatePair
                {
                    UnitIndex = unitIndex,
                    CellA = unit.Cells[positions[0]].CellIndex,
                    CellB = unit.Cells[positions[1]].CellIndex
                });
            }

            return pairs;
        }

        // Claude: Two rows (or columns) where the Value fits in two Cells each, lined up at one end (the base) but not the other (the tops).
        // Claude: Only one base Cell can be the Value, so one of the tops has to be, and anything that sees both tops can't.
        private bool FindSkyscraper()
        {
            for (int valueIndex = 0; valueIndex < 9; MarkNothingFound(Technique.Skyscraper, valueIndex++)) // Claude: Was ++valueIndex. Runs on continue too, but not when something was found
            {
                // Claude: Nothing can have changed for this Value since this technique last came up empty on it
                if (IsUnchangedSinceNothingFound(Technique.Skyscraper, valueIndex))
                {
                    continue;
                }

                int valueMask = 1 << valueIndex;
                List<ConjugatePair> pairs = GetConjugatePairs(valueMask);

                for (int firstIndex = 0; firstIndex < pairs.Count; ++firstIndex)
                {
                    ConjugatePair first = pairs[firstIndex];
                    bool firstIsRow = first.UnitIndex < 9;
                    bool firstIsColumn = first.UnitIndex >= 9 && first.UnitIndex < 18;

                    if (!firstIsRow && !firstIsColumn)
                    {
                        continue;
                    }

                    for (int secondIndex = firstIndex + 1; secondIndex < pairs.Count; ++secondIndex)
                    {
                        ConjugatePair second = pairs[secondIndex];
                        bool sameKind = firstIsRow ? second.UnitIndex < 9 : second.UnitIndex >= 9 && second.UnitIndex < 18;

                        if (!sameKind)
                        {
                            continue;
                        }

                        // Claude: Try each end of each pair as the base
                        for (int ends = 0; ends < 4; ++ends)
                        {
                            int baseA = (ends & 1) == 0 ? first.CellA : first.CellB;
                            int topA = (ends & 1) == 0 ? first.CellB : first.CellA;
                            int baseB = (ends & 2) == 0 ? second.CellA : second.CellB;
                            int topB = (ends & 2) == 0 ? second.CellB : second.CellA;

                            bool basesAligned = firstIsRow ? ColumnOf(baseA) == ColumnOf(baseB) : RowOf(baseA) == RowOf(baseB);
                            bool topsAligned = firstIsRow ? ColumnOf(topA) == ColumnOf(topB) : RowOf(topA) == RowOf(topB);

                            // Claude: If both ends line up, it's an X-Wing instead
                            if (!basesAligned || topsAligned)
                            {
                                continue;
                            }

                            List<Elimination> eliminations = new List<Elimination>();
                            AddEliminationsSeenByAll(eliminations, valueMask, topA, topB);

                            string description = $"Skyscraper on Value {valueIndex + 1} with base {Location(baseA)}, {Location(baseB)} and tops {Location(topA)}, {Location(topB)}";
                            if (TryEliminate(Technique.Skyscraper, description, eliminations))
                            {
                                return true;
                            }
                        }
                    }
                }
            }

            return false;
        }

        // Claude: A row pair and a column pair with one end of each in the same square. Those two ends can't both be the Value,
        // Claude: so one of the far ends has to be, and anything that sees both far ends can't.
        private bool FindTwoStringKite()
        {
            for (int valueIndex = 0; valueIndex < 9; MarkNothingFound(Technique.TwoStringKite, valueIndex++)) // Claude: Was ++valueIndex. Runs on continue too, but not when something was found
            {
                // Claude: Nothing can have changed for this Value since this technique last came up empty on it
                if (IsUnchangedSinceNothingFound(Technique.TwoStringKite, valueIndex))
                {
                    continue;
                }

                int valueMask = 1 << valueIndex;
                List<ConjugatePair> pairs = GetConjugatePairs(valueMask);

                for (int rowPairIndex = 0; rowPairIndex < pairs.Count; ++rowPairIndex)
                {
                    ConjugatePair rowPair = pairs[rowPairIndex];
                    if (rowPair.UnitIndex >= 9)
                    {
                        continue;
                    }

                    for (int columnPairIndex = 0; columnPairIndex < pairs.Count; ++columnPairIndex)
                    {
                        ConjugatePair columnPair = pairs[columnPairIndex];
                        if (columnPair.UnitIndex < 9 || columnPair.UnitIndex >= 18)
                        {
                            continue;
                        }

                        for (int ends = 0; ends < 4; ++ends)
                        {
                            int rowNear = (ends & 1) == 0 ? rowPair.CellA : rowPair.CellB;
                            int rowFar = (ends & 1) == 0 ? rowPair.CellB : rowPair.CellA;
                            int columnNear = (ends & 2) == 0 ? columnPair.CellA : columnPair.CellB;
                            int columnFar = (ends & 2) == 0 ? columnPair.CellB : columnPair.CellA;

                            // Claude: All four Cells have to be different, with the near ends sharing a square
                            if (rowNear == columnNear || rowNear == columnFar || rowFar == columnNear || rowFar == columnFar ||
                                SquareOf(rowNear) != SquareOf(columnNear))
                            {
                                continue;
                            }

                            List<Elimination> eliminations = new List<Elimination>();
                            AddEliminationsSeenByAll(eliminations, valueMask, rowFar, columnFar);

                            string description = $"2-String Kite on Value {valueIndex + 1} with row ends {Location(rowNear)}, {Location(rowFar)} and column ends {Location(columnNear)}, {Location(columnFar)}";
                            if (TryEliminate(Technique.TwoStringKite, description, eliminations))
                            {
                                return true;
                            }
                        }
                    }
                }
            }

            return false;
        }

        // Claude: A square where the Value only fits along one row and one column of it (a cross shape).
        // Claude: Combined with a conjugate pair that has one end on the cross's row (or column), the Cell where the pair's other end
        // Claude: meets the cross's column (or row) can't be the Value, since either way the square would run out of places for it.
        private bool FindEmptyRectangle()
        {
            for (int valueIndex = 0; valueIndex < 9; MarkNothingFound(Technique.EmptyRectangle, valueIndex++)) // Claude: Was ++valueIndex. Runs on continue too, but not when something was found
            {
                // Claude: Nothing can have changed for this Value since this technique last came up empty on it
                if (IsUnchangedSinceNothingFound(Technique.EmptyRectangle, valueIndex))
                {
                    continue;
                }

                int valueMask = 1 << valueIndex;
                List<ConjugatePair> pairs = null;

                for (int squareIndex = 0; squareIndex < 9; ++squareIndex)
                {
                    Cell[] squareCells = _squares[squareIndex].Cells;
                    List<int> squareCandidates = new List<int>();

                    for (int position = 0; position < squareCells.Length; ++position)
                    {
                        if ((Candidates(squareCells[position].CellIndex) & valueMask) != 0)
                        {
                            squareCandidates.Add(squareCells[position].CellIndex);
                        }
                    }

                    if (squareCandidates.Count < 2)
                    {
                        continue;
                    }

                    // Claude: Try each row and column of the square as the cross
                    for (int rowPosition = 0; rowPosition < 3; ++rowPosition)
                    {
                        for (int columnPosition = 0; columnPosition < 3; ++columnPosition)
                        {
                            int crossRow = RowOf(squareCells[rowPosition * 3].CellIndex);
                            int crossColumn = ColumnOf(squareCells[columnPosition].CellIndex);
                            bool hasRowPart = false;
                            bool hasColumnPart = false;
                            bool fits = true;

                            for (int index = 0; index < squareCandidates.Count; ++index)
                            {
                                int candidate = squareCandidates[index];
                                bool onRow = RowOf(candidate) == crossRow;
                                bool onColumn = ColumnOf(candidate) == crossColumn;

                                fits &= onRow || onColumn;
                                hasRowPart |= onRow && !onColumn;
                                hasColumnPart |= onColumn && !onRow;
                            }

                            // Claude: If everything is along one line, it's a pointer instead, which is already handled
                            if (!fits || !hasRowPart || !hasColumnPart)
                            {
                                continue;
                            }

                            pairs ??= GetConjugatePairs(valueMask);

                            if (TryEmptyRectangle(valueIndex, squareIndex, crossRow, crossColumn, pairs))
                            {
                                return true;
                            }
                        }
                    }
                }
            }

            return false;
        }

        private bool TryEmptyRectangle(int valueIndex, int squareIndex, int crossRow, int crossColumn, List<ConjugatePair> pairs)
        {
            int valueMask = 1 << valueIndex;

            for (int pairIndex = 0; pairIndex < pairs.Count; ++pairIndex)
            {
                ConjugatePair pair = pairs[pairIndex];
                bool isColumnPair = pair.UnitIndex >= 9 && pair.UnitIndex < 18;
                bool isRowPair = pair.UnitIndex < 9;

                if (!isColumnPair && !isRowPair)
                {
                    continue;
                }

                for (int ends = 0; ends < 2; ++ends)
                {
                    int near = ends == 0 ? pair.CellA : pair.CellB;
                    int far = ends == 0 ? pair.CellB : pair.CellA;

                    // Claude: The pair has to sit completely outside the square
                    if (SquareOf(near) == squareIndex || SquareOf(far) == squareIndex)
                    {
                        continue;
                    }

                    int target;
                    if (isColumnPair)
                    {
                        // Claude: A column pair with its near end on the cross's row; the target is the far end's row on the cross's column
                        if (RowOf(near) != crossRow)
                        {
                            continue;
                        }

                        target = CellAt(RowOf(far), crossColumn);
                    }
                    else
                    {
                        // Claude: A row pair with its near end on the cross's column; the target is the far end's column on the cross's row
                        if (ColumnOf(near) != crossColumn)
                        {
                            continue;
                        }

                        target = CellAt(crossRow, ColumnOf(far));
                    }

                    if (SquareOf(target) == squareIndex)
                    {
                        continue;
                    }

                    List<Elimination> eliminations = new List<Elimination>();
                    AddElimination(eliminations, target, valueMask);

                    string description = $"Empty Rectangle on Value {valueIndex + 1} in Square {squareIndex} (row {crossRow}, column {crossColumn}) with a conjugate pair at {Location(near)}, {Location(far)}";
                    if (TryEliminate(Technique.EmptyRectangle, description, eliminations))
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        // Claude: Links every conjugate pair for a Value into chains and colors them in two alternating colors; one color has to be all true.
        // Claude: If two Cells of the same color see each other, that color is false (color wrap).
        // Claude: Any other Cell that sees both colors can't be the Value (color trap).
        private bool FindSimpleColoring()
        {
            int[] colors = new int[81];
            List<int> component = new List<int>();
            Queue<int> queue = new Queue<int>();

            for (int valueIndex = 0; valueIndex < 9; MarkNothingFound(Technique.SimpleColoring, valueIndex++)) // Claude: Was ++valueIndex. Runs on continue too, but not when something was found
            {
                // Claude: Nothing can have changed for this Value since this technique last came up empty on it
                if (IsUnchangedSinceNothingFound(Technique.SimpleColoring, valueIndex))
                {
                    continue;
                }

                int valueMask = 1 << valueIndex;
                List<ConjugatePair> pairs = GetConjugatePairs(valueMask);

                if (pairs.Count < 2)
                {
                    continue;
                }

                // Claude: Build the links between Cells
                List<int>[] links = new List<int>[81];
                for (int pairIndex = 0; pairIndex < pairs.Count; ++pairIndex)
                {
                    ConjugatePair pair = pairs[pairIndex];
                    (links[pair.CellA] ??= new List<int>()).Add(pair.CellB);
                    (links[pair.CellB] ??= new List<int>()).Add(pair.CellA);
                }

                // Claude: 0 = uncolored, 1 and 2 are the two colors
                System.Array.Clear(colors, 0, colors.Length);

                for (int start = 0; start < 81; ++start)
                {
                    if (links[start] == null || colors[start] != 0)
                    {
                        continue;
                    }

                    component.Clear();
                    colors[start] = 1;
                    queue.Enqueue(start);

                    while (queue.Count > 0)
                    {
                        int cell = queue.Dequeue();
                        component.Add(cell);

                        List<int> neighbors = links[cell];
                        for (int neighborIndex = 0; neighborIndex < neighbors.Count; ++neighborIndex)
                        {
                            int neighbor = neighbors[neighborIndex];
                            if (colors[neighbor] == 0)
                            {
                                colors[neighbor] = 3 - colors[cell];
                                queue.Enqueue(neighbor);
                            }
                        }
                    }

                    if (component.Count < 3)
                    {
                        continue;
                    }

                    if (TrySimpleColoring(valueIndex, component, colors))
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        private bool TrySimpleColoring(int valueIndex, List<int> component, int[] colors)
        {
            int valueMask = 1 << valueIndex;
            List<Elimination> eliminations = new List<Elimination>();
            string rule = null;

            // Claude: Color wrap
            for (int color = 1; color <= 2 && rule == null; ++color)
            {
                for (int first = 0; first < component.Count && rule == null; ++first)
                {
                    for (int second = first + 1; second < component.Count; ++second)
                    {
                        int cellA = component[first];
                        int cellB = component[second];

                        if (colors[cellA] == color && colors[cellB] == color && Sees(cellA, cellB))
                        {
                            for (int index = 0; index < component.Count; ++index)
                            {
                                if (colors[component[index]] == color)
                                {
                                    AddElimination(eliminations, component[index], valueMask);
                                }
                            }

                            rule = $"two Cells of the same color ({Location(cellA)}, {Location(cellB)}) see each other, so that color is false";
                            break;
                        }
                    }
                }
            }

            // Claude: Color trap
            if (rule == null)
            {
                for (int cell = 0; cell < 81; ++cell)
                {
                    if ((Candidates(cell) & valueMask) == 0 || component.Contains(cell))
                    {
                        continue;
                    }

                    bool seesFirstColor = false;
                    bool seesSecondColor = false;

                    for (int index = 0; index < component.Count; ++index)
                    {
                        int member = component[index];
                        if (Sees(cell, member))
                        {
                            seesFirstColor |= colors[member] == 1;
                            seesSecondColor |= colors[member] == 2;
                        }
                    }

                    if (seesFirstColor && seesSecondColor)
                    {
                        AddElimination(eliminations, cell, valueMask);
                    }
                }

                rule = "Cells that see both colors can't be the Value";
            }

            if (eliminations.Count == 0)
            {
                return false;
            }

            string description = $"Simple Coloring on Value {valueIndex + 1} across {Locations(component)}: {rule}";
            return TryEliminate(Technique.SimpleColoring, description, eliminations);
        }
    }
}
