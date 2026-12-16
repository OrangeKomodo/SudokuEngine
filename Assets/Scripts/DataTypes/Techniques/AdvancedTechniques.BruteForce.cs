using DataTypes.Deductions;
using Definitions;

namespace DataTypes.Techniques
{
    // Claude: Brute force, the last resort. Solves a copy of the Puzzle by trial and error, then places just one Cell
    // Claude: (the one with the fewest possibilities) so the logical techniques can take over again.
    public partial class AdvancedTechniques
    {
        private int[] _solution;
        private int _solutionCount = -1; // Claude: -1 until it's been checked. Stops counting at 2.

        // Claude: How many solutions the brute force found from where it started (0, 1, or 2 meaning "more than one")
        public int SolutionCount => _solutionCount;

        public bool TryBruteForce()
        {
            if (_solution == null || !IsSolutionStillPossible())
            {
                _solution = null;
                _solutionCount = CountSolutions(GetCurrentGrid(), 2, out _solution);

                if (_solution == null)
                {
                    return false;
                }
            }

            // Claude: Place the unsolved Cell with the fewest possibilities, since that's the smallest guess
            int bestCell = -1;
            int bestCount = 10;
            for (int cellIndex = 0; cellIndex < 81; ++cellIndex)
            {
                int count = Util.MaskCount(Candidates(cellIndex));
                if (count > 0 && count < bestCount)
                {
                    bestCell = cellIndex;
                    bestCount = count;
                }
            }

            if (bestCell == -1)
            {
                return false;
            }

            // Claude: Guess each Value in order. Any guess that has no solution is logged as a note (not a step, so it
            // Claude: doesn't count toward difficulty), and nothing from inside that failed search gets logged.
            int candidates = Candidates(bestCell);
            for (int valueIndex = 0; valueIndex < 9; ++valueIndex)
            {
                int valueMask = 1 << valueIndex;
                if ((candidates & valueMask) == 0)
                {
                    continue;
                }

                // Claude: With only one solution, any other Value is sure to fail, so only search when there might be more
                if (valueMask != _solution[bestCell] && (_solutionCount == 1 || !GuessHasSolution(bestCell, valueMask)))
                {
                    _logNote?.Invoke($"Guessed {ValueNumber(valueMask)} at {Location(bestCell)} (Brute Force), but it led to a contradiction, so it can't go there");
                    continue;
                }

                Value value = Util.MaskToValue(valueMask);
                return _implementDeduction(new SingleDeduction(_cells[bestCell], value, AreaType.Cell, Cause.BruteForce));
            }

            return false;
        }

        // Claude: Whether every Cell can still hold its Value from the saved solution
        private bool IsSolutionStillPossible()
        {
            for (int cellIndex = 0; cellIndex < 81; ++cellIndex)
            {
                if ((_cells[cellIndex].PossibleValues & _solution[cellIndex]) == 0)
                {
                    return false;
                }
            }

            return true;
        }

        // Claude: A copy of every Cell's possible Values
        private int[] GetCurrentGrid()
        {
            int[] grid = new int[81];
            for (int cellIndex = 0; cellIndex < 81; ++cellIndex)
            {
                grid[cellIndex] = _cells[cellIndex].PossibleValues;
            }

            return grid;
        }

        // Claude: Whether the Puzzle can still be solved with this Value placed in this Cell
        private bool GuessHasSolution(int cellIndex, int valueMask)
        {
            int[] grid = GetCurrentGrid();
            grid[cellIndex] = valueMask;
            return CountSolutions(grid, 1, out _) > 0;
        }

        // Claude: Counts the solutions of a grid, stopping at the limit, and gives back the first one found (or null)
        private int CountSolutions(int[] grid, int limit, out int[] firstSolution)
        {
            firstSolution = null;
            int solutionCount = 0;

            for (int cellIndex = 0; cellIndex < 81; ++cellIndex)
            {
                if (Util.MaskCount(grid[cellIndex]) == 1 && !Propagate(grid, cellIndex, grid[cellIndex]))
                {
                    return 0;
                }
            }

            Search(grid, limit, ref solutionCount, ref firstSolution);
            return solutionCount;
        }

        // Claude: Tries every possibility of the Cell with the fewest options, depth first, until the limit is found
        private void Search(int[] grid, int limit, ref int solutionCount, ref int[] firstSolution)
        {
            int bestCell = -1;
            int bestCount = 10;

            for (int cellIndex = 0; cellIndex < 81; ++cellIndex)
            {
                int count = Util.MaskCount(grid[cellIndex]);
                if (count == 0)
                {
                    return;
                }

                if (count > 1 && count < bestCount)
                {
                    bestCell = cellIndex;
                    bestCount = count;
                }
            }

            if (bestCell == -1)
            {
                if (solutionCount == 0)
                {
                    firstSolution = (int[])grid.Clone();
                }

                ++solutionCount;
                return;
            }

            int candidates = grid[bestCell];
            for (int valueIndex = 0; valueIndex < 9 && solutionCount < limit; ++valueIndex)
            {
                int valueMask = 1 << valueIndex;
                if ((candidates & valueMask) == 0)
                {
                    continue;
                }

                int[] attempt = (int[])grid.Clone();
                attempt[bestCell] = valueMask;

                if (Propagate(attempt, bestCell, valueMask))
                {
                    Search(attempt, limit, ref solutionCount, ref firstSolution);
                }
            }
        }

        // Claude: Removes a placed Value from every Cell that sees it, placing any Cell that drops to one possibility.
        // Claude: Returns false if that leaves a Cell with nothing, or two Cells that see each other with the same Value.
        private bool Propagate(int[] grid, int cellIndex, int valueMask)
        {
            int[] peers = _peers[cellIndex];

            for (int peerIndex = 0; peerIndex < peers.Length; ++peerIndex)
            {
                int peer = peers[peerIndex];
                if ((grid[peer] & valueMask) == 0)
                {
                    continue;
                }

                if (grid[peer] == valueMask)
                {
                    return false;
                }

                grid[peer] &= ~valueMask;

                if (Util.MaskCount(grid[peer]) == 1 && !Propagate(grid, peer, grid[peer]))
                {
                    return false;
                }
            }

            return true;
        }
    }
}
