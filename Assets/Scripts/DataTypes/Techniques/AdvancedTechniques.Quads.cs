using System.Collections.Generic;
using DataTypes.Deductions;
using Definitions;

namespace DataTypes.Techniques
{
    // Claude: Naked and Hidden Quads. CellArea already finds Pairs and Triplets; these make GroupDeductions the same way,
    // Claude: so the Puzzle builds a Group out of them just like the smaller ones.
    public partial class AdvancedTechniques
    {
        // Claude: Four Cells in an Area that only have four Values between them, so those Values can't go anywhere else in the Area
        private bool FindNakedQuad()
        {
            int[] positions = new int[9];

            for (int unitIndex = 0; unitIndex < _units.Length; ++unitIndex)
            {
                CellArea unit = _units[unitIndex];
                Cell[] cells = unit.Cells;
                int positionCount = 0;

                for (int position = 0; position < 9; ++position)
                {
                    int candidates = Candidates(cells[position].CellIndex);

                    // Claude: Cells with more than four possibilities can't be part of a Naked Quad
                    if (candidates != 0 && Util.MaskCount(candidates) <= 4)
                    {
                        positions[positionCount++] = position;
                    }
                }

                // Claude: The Quad needs at least one other unsolved Cell in the Area to remove anything from
                if (positionCount < 4 || unit.UncertainCellCount < 5)
                {
                    continue;
                }

                bool found = ForEachCombination(positions, positionCount, 4, quad =>
                {
                    int values = 0;
                    for (int index = 0; index < 4; ++index)
                    {
                        values |= Candidates(cells[quad[index]].CellIndex);
                    }

                    if (Util.MaskCount(values) != 4)
                    {
                        return false;
                    }

                    // Claude: Only worth implementing if another Cell in the Area still has one of the Values
                    int quadLocations = (1 << quad[0]) | (1 << quad[1]) | (1 << quad[2]) | (1 << quad[3]);
                    bool effective = false;
                    for (int position = 0; position < 9 && !effective; ++position)
                    {
                        effective = (quadLocations & (1 << position)) == 0 && (Candidates(cells[position].CellIndex) & values) != 0;
                    }

                    if (!effective)
                    {
                        return false;
                    }

                    List<Cell> groupedCells = new List<Cell> { cells[quad[0]], cells[quad[1]], cells[quad[2]], cells[quad[3]] };
                    return _implementDeduction(new GroupDeduction(unit, groupedCells, values, unit.AreaType, Cause.NakedGroup));
                });

                if (found)
                {
                    return true;
                }
            }

            return false;
        }

        // Claude: Four Values that can only go in the same four Cells of an Area, so those Cells can't hold anything else
        private bool FindHiddenQuad()
        {
            int[] values = new int[9];
            int[] valueLocations = new int[9];

            for (int unitIndex = 0; unitIndex < _units.Length; ++unitIndex)
            {
                CellArea unit = _units[unitIndex];
                Cell[] cells = unit.Cells;
                int valueCount = 0;

                for (int valueIndex = 0; valueIndex < 9; ++valueIndex)
                {
                    int locations = GetLocationsInUnit(unit, 1 << valueIndex);
                    valueLocations[valueIndex] = locations;

                    // Claude: Values that are solved (no locations) or have more than four locations can't be part of a Hidden Quad
                    int locationCount = Util.MaskCount(locations);
                    if (locationCount >= 2 && locationCount <= 4)
                    {
                        values[valueCount++] = valueIndex;
                    }
                }

                // Claude: There have to be more than four unsolved Cells, or there's nothing left over to remove
                if (valueCount < 4 || unit.UncertainCellCount < 5)
                {
                    continue;
                }

                bool found = ForEachCombination(values, valueCount, 4, quad =>
                {
                    int locations = valueLocations[quad[0]] | valueLocations[quad[1]] | valueLocations[quad[2]] | valueLocations[quad[3]];

                    if (Util.MaskCount(locations) != 4)
                    {
                        return false;
                    }

                    int quadValues = (1 << quad[0]) | (1 << quad[1]) | (1 << quad[2]) | (1 << quad[3]);
                    List<Cell> groupedCells = new List<Cell>();
                    bool effective = false;

                    for (int position = 0; position < 9; ++position)
                    {
                        if ((locations & (1 << position)) == 0)
                        {
                            continue;
                        }

                        groupedCells.Add(cells[position]);

                        // Claude: Only worth implementing if one of the Cells still has some other Value
                        effective |= (Candidates(cells[position].CellIndex) & ~quadValues) != 0;
                    }

                    if (!effective)
                    {
                        return false;
                    }

                    return _implementDeduction(new GroupDeduction(unit, groupedCells, quadValues, unit.AreaType, Cause.HiddenGroup));
                });

                if (found)
                {
                    return true;
                }
            }

            return false;
        }
    }
}
