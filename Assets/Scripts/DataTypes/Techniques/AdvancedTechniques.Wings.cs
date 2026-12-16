using System.Collections.Generic;
using DataTypes.Deductions;
using Definitions;

namespace DataTypes.Techniques
{
    // Claude: Wings: XY-Wing, XYZ-Wing, and W-Wing
    public partial class AdvancedTechniques
    {
        // Claude: A pivot with {X, Y} sees one pincer with {X, Z} and another with {Y, Z}.
        // Claude: Whichever Value the pivot takes, one of the pincers has to be Z, so Z can go from anything that sees both pincers.
        private bool FindXYWing()
        {
            for (int pivot = 0; pivot < 81; ++pivot)
            {
                int pivotValues = Candidates(pivot);
                if (Util.MaskCount(pivotValues) != 2)
                {
                    continue;
                }

                int[] peers = _peers[pivot];
                for (int firstIndex = 0; firstIndex < peers.Length; ++firstIndex)
                {
                    int pincerA = peers[firstIndex];
                    int valuesA = Candidates(pincerA);
                    int sharedA = valuesA & pivotValues;

                    if (Util.MaskCount(valuesA) != 2 || Util.MaskCount(sharedA) != 1)
                    {
                        continue;
                    }

                    int zMask = valuesA & ~pivotValues;

                    for (int secondIndex = firstIndex + 1; secondIndex < peers.Length; ++secondIndex)
                    {
                        int pincerB = peers[secondIndex];
                        int valuesB = Candidates(pincerB);

                        // Claude: Pincer B has to be the pivot's other Value plus the same Z
                        if (valuesB != ((pivotValues & ~sharedA) | zMask))
                        {
                            continue;
                        }

                        List<Elimination> eliminations = new List<Elimination>();
                        AddEliminationsSeenByAll(eliminations, zMask, pincerA, pincerB);

                        string description = $"XY-Wing with pivot {Location(pivot)} and pincers {Location(pincerA)}, {Location(pincerB)} on Value {ValueNumber(zMask)}";
                        if (TryEliminate(Technique.XYWing, description, eliminations))
                        {
                            return true;
                        }
                    }
                }
            }

            return false;
        }

        // Claude: Like an XY-Wing, but the pivot also holds Z ({X, Y, Z}), so Z can only go from Cells that see the pivot too
        private bool FindXYZWing()
        {
            for (int pivot = 0; pivot < 81; ++pivot)
            {
                int pivotValues = Candidates(pivot);
                if (Util.MaskCount(pivotValues) != 3)
                {
                    continue;
                }

                int[] peers = _peers[pivot];
                for (int firstIndex = 0; firstIndex < peers.Length; ++firstIndex)
                {
                    int pincerA = peers[firstIndex];
                    int valuesA = Candidates(pincerA);

                    if (Util.MaskCount(valuesA) != 2 || (valuesA & ~pivotValues) != 0)
                    {
                        continue;
                    }

                    for (int secondIndex = firstIndex + 1; secondIndex < peers.Length; ++secondIndex)
                    {
                        int pincerB = peers[secondIndex];
                        int valuesB = Candidates(pincerB);

                        if (Util.MaskCount(valuesB) != 2 || (valuesB & ~pivotValues) != 0 || valuesB == valuesA)
                        {
                            continue;
                        }

                        int zMask = valuesA & valuesB;

                        List<Elimination> eliminations = new List<Elimination>();
                        AddEliminationsSeenByAll(eliminations, zMask, pivot, pincerA, pincerB);

                        string description = $"XYZ-Wing with pivot {Location(pivot)} and pincers {Location(pincerA)}, {Location(pincerB)} on Value {ValueNumber(zMask)}";
                        if (TryEliminate(Technique.XYZWing, description, eliminations))
                        {
                            return true;
                        }
                    }
                }
            }

            return false;
        }

        // Claude: Two Cells with the same {X, Y} that don't see each other, joined by a strong link on X
        // Claude: (an Area where X only fits in two Cells, one seeing each of them). One of the pair has to be Y,
        // Claude: so Y can go from anything that sees both.
        private bool FindWWing()
        {
            for (int cellA = 0; cellA < 81; ++cellA)
            {
                int values = Candidates(cellA);
                if (Util.MaskCount(values) != 2)
                {
                    continue;
                }

                for (int cellB = cellA + 1; cellB < 81; ++cellB)
                {
                    if (Candidates(cellB) != values || Sees(cellA, cellB))
                    {
                        continue;
                    }

                    // Claude: Try each of the two Values as the linking Value X
                    int lowMask = values & -values;
                    for (int linkIndex = 0; linkIndex < 2; ++linkIndex)
                    {
                        int linkMask = linkIndex == 0 ? lowMask : values & ~lowMask;
                        int otherMask = values & ~linkMask;

                        if (FindStrongLinkBetween(linkMask, cellA, cellB, out int linkStart, out int linkEnd))
                        {
                            List<Elimination> eliminations = new List<Elimination>();
                            AddEliminationsSeenByAll(eliminations, otherMask, cellA, cellB);

                            string description = $"W-Wing on Values {Util.MaskToString(values)} at {Location(cellA)}, {Location(cellB)}, joined by a strong link on Value {ValueNumber(linkMask)} at {Location(linkStart)}, {Location(linkEnd)}";
                            if (TryEliminate(Technique.WWing, description, eliminations))
                            {
                                return true;
                            }
                        }
                    }
                }
            }

            return false;
        }

        // Claude: Looks for an Area where the Value only fits in two Cells, one of which sees cellA and the other cellB
        private bool FindStrongLinkBetween(int valueMask, int cellA, int cellB, out int linkStart, out int linkEnd)
        {
            for (int unitIndex = 0; unitIndex < _units.Length; ++unitIndex)
            {
                CellArea unit = _units[unitIndex];
                int locations = GetLocationsInUnit(unit, valueMask);

                if (Util.MaskCount(locations) != 2)
                {
                    continue;
                }

                int[] positions = MaskToIndices(locations);
                int first = unit.Cells[positions[0]].CellIndex;
                int second = unit.Cells[positions[1]].CellIndex;

                if (first == cellA || first == cellB || second == cellA || second == cellB)
                {
                    continue;
                }

                if ((Sees(first, cellA) && Sees(second, cellB)) || (Sees(first, cellB) && Sees(second, cellA)))
                {
                    linkStart = first;
                    linkEnd = second;
                    return true;
                }
            }

            linkStart = -1;
            linkEnd = -1;
            return false;
        }
    }
}
