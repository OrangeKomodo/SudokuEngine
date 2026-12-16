using System.Collections.Generic;
using System.Text;
using DataTypes.Deductions;
using Definitions;

namespace DataTypes.Techniques
{
    // Claude: Finds every technique past Groups. Each family of techniques lives in its own file (AdvancedTechniques.*.cs).
    // Claude: Every Find function hands its Deduction to the Puzzle the moment it's found, and returns true as soon as one changes the Puzzle,
    // Claude: so the Puzzle can go back to the easier techniques before trying anything harder.
    public partial class AdvancedTechniques
    {
        #region Private Variables

        private delegate bool TechniqueFinder();

        private readonly CellArea[] _rows;
        private readonly CellArea[] _columns;
        private readonly CellArea[] _squares;
        private readonly CellArea[] _units; // Claude: All 27 Areas: rows 0-8, columns 9-17, squares 18-26
        private readonly Cell[] _cells;
        private readonly System.Func<Deduction, bool> _implementDeduction;
        private readonly System.Action<string> _logNote; // Claude: Writes a line to the solve log that isn't a deduction (like a failed guess)

        private readonly bool[] _sees = new bool[81 * 81]; // Claude: Whether two Cells share a row, column, or square
        private readonly int[][] _peers = new int[81][]; // Claude: The 20 Cells each Cell shares an Area with
        private readonly TechniqueFinder[] _orderedFinders;

        #endregion

        #region Constructor

        public AdvancedTechniques(CellArea[] rows, CellArea[] columns, CellArea[] squares, Cell[] cells, System.Func<Deduction, bool> implementDeduction, System.Action<string> logNote)
        {
            _rows = rows;
            _columns = columns;
            _squares = squares;
            _cells = cells;
            _implementDeduction = implementDeduction;
            _logNote = logNote;

            _units = new CellArea[27];
            for (int areaIndex = 0; areaIndex < 9; ++areaIndex)
            {
                _units[areaIndex] = rows[areaIndex];
                _units[areaIndex + 9] = columns[areaIndex];
                _units[areaIndex + 18] = squares[areaIndex];
            }

            // Claude: Uses each Cell's own Areas, so this would still work with custom 2D areas
            List<int> peers = new List<int>(20);
            for (int cellIndex = 0; cellIndex < 81; ++cellIndex)
            {
                peers.Clear();
                Cell cell = _cells[cellIndex];

                for (int otherIndex = 0; otherIndex < 81; ++otherIndex)
                {
                    Cell other = _cells[otherIndex];
                    bool sees = otherIndex != cellIndex &&
                                (cell.RowIndex == other.RowIndex || cell.ColumnIndex == other.ColumnIndex || cell.TwoDAreaIndex == other.TwoDAreaIndex);

                    _sees[cellIndex * 81 + otherIndex] = sees;
                    if (sees)
                    {
                        peers.Add(otherIndex);
                    }
                }

                _peers[cellIndex] = peers.ToArray();
            }

            // Claude: Ordered by their weight in TechniqueDefinitions (easiest first), so the hardest technique a solve needed is a fair measure of its difficulty
            _orderedFinders = new TechniqueFinder[]
            {
                FindXWing,
                FindSkyscraper,
                FindTwoStringKite,
                FindXYWing,
                FindEmptyRectangle,
                FindSwordfish,
                FindXYZWing,
                FindUniqueRectangleType1,
                FindUniqueRectangleType2,
                FindUniqueRectangleType4,
                FindNakedQuad,
                FindHiddenQuad,
                FindWWing,
                FindFinnedXWing,
                FindJellyfish,
                FindSimpleColoring,
                FindBUGPlusOne,
                FindFinnedSwordfish,
                FindFinnedJellyfish,
                FindXChain,
                FindXYChain,
                FindAlternatingInferenceChain
            };
        }

        #endregion

        #region Public Functions

        // Claude: Tries each technique from easiest to hardest, stopping at the first one that changes the Puzzle
        public bool TryNextTechnique()
        {
            for (int finderIndex = 0; finderIndex < _orderedFinders.Length; ++finderIndex)
            {
                if (_orderedFinders[finderIndex]())
                {
                    return true;
                }
            }

            return false;
        }

        #endregion

        #region Helper Functions

        // Claude: A Cell's possibilities, or 0 once it's solved, so solved Cells never take part in a pattern
        private int Candidates(int cellIndex)
        {
            Cell cell = _cells[cellIndex];
            return cell.IsSolved() ? 0 : cell.PossibleValues;
        }

        private bool Sees(int cellIndexA, int cellIndexB) => _sees[cellIndexA * 81 + cellIndexB];

        private int RowOf(int cellIndex) => _cells[cellIndex].RowIndex;
        private int ColumnOf(int cellIndex) => _cells[cellIndex].ColumnIndex;
        private int SquareOf(int cellIndex) => _cells[cellIndex].TwoDAreaIndex;
        private int CellAt(int row, int column) => _rows[row].Cells[column].CellIndex;

        // Claude: The positions (0-8) within an Area where a Value is still possible, as a bitmask
        private int GetLocationsInUnit(CellArea unit, int valueMask)
        {
            int locations = 0;
            Cell[] cells = unit.Cells;

            for (int position = 0; position < cells.Length; ++position)
            {
                if ((Candidates(cells[position].CellIndex) & valueMask) != 0)
                {
                    locations |= 1 << position;
                }
            }

            return locations;
        }

        // Claude: Adds an elimination only if it would actually remove something
        private void AddElimination(List<Elimination> eliminations, int cellIndex, int valueMask)
        {
            int removable = Candidates(cellIndex) & valueMask;

            if (removable == 0)
            {
                return;
            }

            eliminations.Add(new Elimination(_cells[cellIndex], removable));
        }

        // Claude: Removes a Value from every Cell that sees all of the given Cells (but isn't one of them)
        private void AddEliminationsSeenByAll(List<Elimination> eliminations, int valueMask, params int[] cellIndices)
        {
            int[] firstPeers = _peers[cellIndices[0]];

            for (int peerIndex = 0; peerIndex < firstPeers.Length; ++peerIndex)
            {
                int target = firstPeers[peerIndex];
                bool seesAll = true;

                for (int cellIndex = 1; cellIndex < cellIndices.Length; ++cellIndex)
                {
                    if (target == cellIndices[cellIndex] || !Sees(target, cellIndices[cellIndex]))
                    {
                        seesAll = false;
                        break;
                    }
                }

                if (seesAll)
                {
                    AddElimination(eliminations, target, valueMask);
                }
            }
        }

        // Claude: Hands the eliminations to the Puzzle, which implements and logs them. Returns whether anything changed.
        private bool TryEliminate(Technique technique, string description, List<Elimination> eliminations)
        {
            if (eliminations.Count == 0)
            {
                return false;
            }

            return _implementDeduction(new EliminationDeduction(technique, description, eliminations));
        }

        // Claude: Calls the action with every combination of `count` items, stopping early if it returns true
        private static bool ForEachCombination(int[] items, int itemCount, int count, System.Func<int[], bool> action)
        {
            int[] combination = new int[count];
            return ForEachCombination(items, itemCount, count, 0, 0, combination, action);
        }

        private static bool ForEachCombination(int[] items, int itemCount, int count, int start, int depth, int[] combination, System.Func<int[], bool> action)
        {
            if (depth == count)
            {
                return action(combination);
            }

            for (int itemIndex = start; itemIndex <= itemCount - (count - depth); ++itemIndex)
            {
                combination[depth] = items[itemIndex];

                if (ForEachCombination(items, itemCount, count, itemIndex + 1, depth + 1, combination, action))
                {
                    return true;
                }
            }

            return false;
        }

        private static int ValueNumber(int valueMask) => (int)Util.MaskToValue(valueMask);

        private string Location(int cellIndex) => $"({RowOf(cellIndex)}, {ColumnOf(cellIndex)})";

        private string Locations(IList<int> cellIndices)
        {
            StringBuilder builder = new StringBuilder();

            for (int index = 0; index < cellIndices.Count; ++index)
            {
                if (index > 0)
                {
                    builder.Append(", ");
                }

                builder.Append(Location(cellIndices[index]));
            }

            return builder.ToString();
        }

        private static string Indices(IList<int> indices)
        {
            StringBuilder builder = new StringBuilder();

            for (int index = 0; index < indices.Count; ++index)
            {
                if (index > 0)
                {
                    builder.Append(", ");
                }

                builder.Append(indices[index]);
            }

            return builder.ToString();
        }

        #endregion
    }
}
