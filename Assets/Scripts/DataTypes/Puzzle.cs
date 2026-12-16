using System;
using System.Collections.Generic;
using System.Text;
using DataTypes.Deductions;
using DataTypes.Techniques; // Claude
using Definitions;
using UnityEngine;

namespace DataTypes
{
    public class Puzzle
    {
        
        #region Private Variables

        // Compile-time variables
        private CellArea[] _rows = new CellArea[9];
        private CellArea[] _columns = new CellArea[9];
        private CellArea[] _twoDimensionalAreas = new CellArea[9];
        private Cell[] _cells = new Cell[81];
    
        // Runtime variables
        private PuzzleState _state = PuzzleState.WaitToStart;
        private Queue<Deduction> _pendingDeductions = new Queue<Deduction>(); // Claude: Replaces the Deduction List. Only holds Deductions set off while another is being implemented
        private bool _isImplementingDeductions = false; // Claude: True while a Deduction is being implemented, so new ones wait their turn
        private bool _deductionUtilized = false; // Claude: Whether any Deduction changed the Puzzle during the current search
        private Action<Deduction> _implementDeduction; // Claude: Cached so a new delegate isn't allocated every time it's passed to a Find function
        private Dictionary<string, Group> _groups = new Dictionary<string, Group>(); // This will be something more later
        private Dictionary<string, bool> _pointers = new Dictionary<string, bool>(); // This will be something more later
        private int _stepCount = 0;
        private StringBuilder _solveLog = new StringBuilder(); // Claude: Collects the whole solve so it can be sent to the Console in one Debug.Log
        private AdvancedTechniques _advancedTechniques; // Claude: Every technique past Groups. Only created if a solve gets that far
        private DifficultyRating _difficulty = new DifficultyRating(); // Claude: Tracks which techniques the solve needed
        private bool _multipleSolutionsLogged = false; // Claude: So the brute force only warns about multiple solutions once
    
        #endregion
    
        #region Public Accessors

        public PuzzleState State => _state;
        public Cell[] Cells => _cells;
        public DifficultyRating Difficulty => _difficulty; // Claude
    
        #endregion
    
        #region Constructors

        public Puzzle()
        {
            CreateStandardPuzzle();
        }

        public Puzzle(string puzzleString)
        {
            CreateStandardPuzzle();
        
            if (string.IsNullOrWhiteSpace(puzzleString))
            {
                return;
            }
        
            puzzleString = FormatPuzzleString(puzzleString);
            PopulatePuzzleWithString(puzzleString);
        }
    
        // TODO: Create a Constructor that takes a custom rule set type and creates a puzzle with custom 2D areas.

        private void CreateStandardPuzzle()
        {
            // Claude: Both constructors come through here, so this is the one place to set it
            _implementDeduction = ImplementDeduction;

            // Populate the 9 row, column, and square areas
            for (int areaIndex = 0; areaIndex < 9; ++areaIndex)
            {
                _rows[areaIndex] = new CellArea(AreaType.Row, areaIndex);
                _columns[areaIndex] = new CellArea(AreaType.Column, areaIndex);
                _twoDimensionalAreas[areaIndex] = new CellArea(AreaType.Square, areaIndex);
            }

            // Populate the 81 cells, and connect them to the appropriate areas (and vice versa)
            for (int cellIndex = 0; cellIndex < 81; ++cellIndex)
            {
                int rowIndex = StandardPuzzleSettings.GetRowIndex(cellIndex);
                int columnIndex = StandardPuzzleSettings.GetColumnIndex(cellIndex);
                int squareIndex = StandardPuzzleSettings.GetSquareIndex(cellIndex);
            
                Cell cell = new Cell(cellIndex, _rows[rowIndex], _columns[columnIndex], _twoDimensionalAreas[squareIndex]);
                _cells[cellIndex] = cell;
            
                _rows[rowIndex].AddCell(cell);
                _columns[columnIndex].AddCell(cell);
                _twoDimensionalAreas[squareIndex].AddCell(cell);
            }
        }

        private void PopulatePuzzleWithString(string puzzleString)
        {
            for (int cellIndex = 0; cellIndex < puzzleString.Length; ++cellIndex)
            {
                if (cellIndex >= puzzleString.Length)
                {
                    break;
                }
            
                char cellChar = puzzleString[cellIndex];

                if (cellChar == ' ' || cellChar == '0' || cellChar == '?')
                {
                    continue;
                }
            
                SetStarterValue(cellIndex, (Value)(cellChar - '0'));
            }
        }

        // Get rid of extraneous characters
        private string FormatPuzzleString(string puzzleString)
        {
            return puzzleString.Replace("\n", "").Replace("\r", "").Replace("\t", "");
        }
    
        #endregion
        
        #region Solve Puzzle Functions
    
        private const int MaxPassCount = 1000; // Claude: Each advanced step goes back to the singles, so long solves take many passes

        public bool SolvePuzzle()
        {
            int passCount = 0;
            _solveLog.Clear(); // Claude
            _difficulty.Reset(); // Claude

            do
            {
                // Claude: Added to the solve log instead of logged right away, colored by what this pass is searching for
                AppendToSolveLog($"Solve Pass: {++passCount} ({_state})", GetLogColor(_state));

                switch (_state)
                {
                    case PuzzleState.WaitToStart:
                        _state = PuzzleState.FindSingles;
                        goto case PuzzleState.FindSingles;
                    case PuzzleState.FindSingles:
                        SolvePuzzle_FindSingles();
                        break;
                    case PuzzleState.FindPointers:
                        SolvePuzzle_FindPointers();
                        break;
                    case PuzzleState.GenerateGroups:
                        SolvePuzzle_GenerateGroups();
                        break;
                    case PuzzleState.FindAdvanced: // Claude: Replaces FindXWings
                        SolvePuzzle_FindAdvanced();
                        break;
                    case PuzzleState.BruteForce: // Claude
                        SolvePuzzle_BruteForce();
                        break;
                    case PuzzleState.Finished:
                        break;
                    default:
                        throw new ArgumentOutOfRangeException();
                }

                // Claude: Removed the ResolveGroups pass, since Groups now resolve themselves the moment one of their Cells changes

                if (CheckSolved())
                {
                    _state = PuzzleState.Finished;
                }

            } while (_state != PuzzleState.Finished && passCount < MaxPassCount); // Claude: Was 100, which a long diabolical solve can legitimately pass

            // Claude: Send the whole solve to the Console at once. The first line is a summary, since that's what the Console's list shows
            bool isSolved = CheckSolved();
            AppendToSolveLog(_difficulty.GetBreakdown(), Util.GeneralLogColor);
            string difficulty = isSolved
                ? $"Difficulty {_difficulty.Score:0.0}/10 ({_difficulty.Label}), hardest technique: {TechniqueDefinitions.GetName(_difficulty.HardestTechnique)}"
                : "Difficulty unrated, since it couldn't be solved";
            Debug.Log($"Puzzle {(isSolved ? "Solved" : "Unsolved")}: {_stepCount} steps over {passCount} passes. {difficulty}\n{_solveLog}");

            if (passCount >= MaxPassCount) // Claude
            {
                Debug.LogError("Infinite Loop Detected. This should not happen!");
            }

            return _state == PuzzleState.Finished;
        }

        private void SolvePuzzle_FindSingles()
        {
            // Claude: Deductions are implemented as they're found now, so this just tracks whether any were
            _deductionUtilized = false;

            // Check 2D areas for single instances of Values
            for (int tdaIndex = 0; tdaIndex < _twoDimensionalAreas.Length; ++tdaIndex)
            {
                _twoDimensionalAreas[tdaIndex].FindSinglesInArea(_implementDeduction);
            }

            // Claude: Brought back the early returns, so easier singles are always used first. Without them, the solve would use
            // Claude: harder singles a puzzle didn't actually need, and its difficulty would be rated too high.
            if (_deductionUtilized)
            {
                return;
            }

            // Check rows for single instances of Values
            for (int rowIndex = 0; rowIndex < _rows.Length; ++rowIndex)
            {
                _rows[rowIndex].FindSinglesInArea(_implementDeduction);
            }

            // Check columns for single instances of Values
            for (int columnIndex = 0; columnIndex < _columns.Length; ++columnIndex)
            {
                _columns[columnIndex].FindSinglesInArea(_implementDeduction);
            }

            // Claude: Rows and columns are rated the same, so they share one early return
            if (_deductionUtilized)
            {
                return;
            }

            // Check for cells with only one possible Value
            for (int cellIndex = 0; cellIndex < _cells.Length; ++cellIndex)
            {
                _cells[cellIndex].CheckIfOnlyOnePossibility(_implementDeduction);
            }

            // Claude: If at least one deduction was made, run the singles again
            if (_deductionUtilized)
            {
                return;
            }

            // If deductions could NOT be found, move on to the next method
            _state = PuzzleState.FindPointers;
        }

        private void SolvePuzzle_FindPointers()
        {
            // Find Pointer Formations
            // These are when all possibilities for a Value within an Area are also within a conjoining Area,
            // meaning that Value is not possible anywhere else within the conjoined Area.
            _deductionUtilized = false; // Claude

            for (int tdaIndex = 0; tdaIndex < _twoDimensionalAreas.Length; ++tdaIndex)
            {
                _twoDimensionalAreas[tdaIndex].FindPointers(_implementDeduction);
            }
            for (int rowIndex = 0; rowIndex < _rows.Length; ++rowIndex)
            {
                _rows[rowIndex].FindPointers(_implementDeduction);
            }
            for (int columnIndex = 0; columnIndex < _columns.Length; ++columnIndex)
            {
                _columns[columnIndex].FindPointers(_implementDeduction);
            }

            // If at least one actionable deduction could be found, go back to basics
            if (_deductionUtilized) // Claude: Already implemented as they were found
            {
                _state = PuzzleState.FindSingles;
                return;
            }
            
            // If deductions could NOT be found, move on to the next method
            _state = PuzzleState.GenerateGroups;
        }

        private void SolvePuzzle_GenerateGroups()
        {
            // Create Groups
            _deductionUtilized = false; // Claude

            for (int tdaIndex = 0; tdaIndex < _twoDimensionalAreas.Length; ++tdaIndex)
            {
                _twoDimensionalAreas[tdaIndex].FindGroupsInArea(_implementDeduction);
            }
            for (int rowIndex = 0; rowIndex < _rows.Length; ++rowIndex)
            {
                _rows[rowIndex].FindGroupsInArea(_implementDeduction);
            }
            for (int columnIndex = 0; columnIndex < _columns.Length; ++columnIndex)
            {
                _columns[columnIndex].FindGroupsInArea(_implementDeduction);
            }

            // If at least one actionable deduction could be found, go back to basics
            if (_deductionUtilized) // Claude: Already implemented as they were found
            {
                _state = PuzzleState.FindSingles;
                return;
            }
            
            // If no deductions could be found, move on to the next method
            _state = PuzzleState.FindAdvanced; // Claude: Was Finished
        }

        // Claude: Tries every technique past Groups from easiest to hardest, going back to basics as soon as one makes a change
        private void SolvePuzzle_FindAdvanced()
        {
            _advancedTechniques ??= new AdvancedTechniques(_rows, _columns, _twoDimensionalAreas, _cells, TryImplementDeduction, note => AppendToSolveLog(note, Util.BruteForceLogColor));

            if (_advancedTechniques.TryNextTechnique())
            {
                _state = PuzzleState.FindSingles;
                return;
            }

            _state = PuzzleState.BruteForce;
        }

        // Claude: The last resort. Places one Cell by trial and error, then goes back to the logical techniques
        private void SolvePuzzle_BruteForce()
        {
            _advancedTechniques ??= new AdvancedTechniques(_rows, _columns, _twoDimensionalAreas, _cells, TryImplementDeduction, note => AppendToSolveLog(note, Util.BruteForceLogColor));

            bool placed = _advancedTechniques.TryBruteForce();

            if (_advancedTechniques.SolutionCount > 1 && !_multipleSolutionsLogged)
            {
                AppendToSolveLog("Warning: This puzzle has more than one solution, so the uniqueness techniques may not hold. One of the solutions was picked.", Util.BruteForceLogColor);
                _multipleSolutionsLogged = true;
            }

            if (placed)
            {
                _state = PuzzleState.FindSingles;
                return;
            }

            AppendToSolveLog("No solution exists for this puzzle from here, so it can't be finished.", Util.BruteForceLogColor);
            _state = PuzzleState.Finished;
        }

        // Claude: Removed SolvePuzzle_ResolveGroups(). Groups resolve themselves through ImplementDeduction now.
        // Claude: (It also always set the state to Finished at the end, which would have stopped the solve early whenever a Group existed.)

        #endregion
        
        #region Implement Deductions Functions

        // Claude: Every Find function hands its Deductions here the moment they're found.
        // Claude: Implementing one can set off others (like a Group resolving one of its Cells). Those get queued and implemented
        // Claude: once the current one has been logged, so every log entry comes after the one that caused it.
        private void ImplementDeduction(Deduction deduction)
        {
            _pendingDeductions.Enqueue(deduction);

            // Claude: If we're already implementing, the loop below will get to this one
            if (_isImplementingDeductions)
            {
                return;
            }

            _isImplementingDeductions = true;

            try
            {
                while (_pendingDeductions.Count > 0)
                {
                    Deduction pendingDeduction = _pendingDeductions.Dequeue();

                    bool changeOccurred = pendingDeduction switch
                    {
                        SingleDeduction singleDeduction => ImplementDeduction_Single(singleDeduction),
                        PointerDeduction pointerDeduction => ImplementDeduction_Pointer(pointerDeduction),
                        GroupDeduction groupDeduction => ImplementDeduction_Group(groupDeduction),
                        EliminationDeduction eliminationDeduction => ImplementDeduction_Elimination(eliminationDeduction), // Claude
                        _ => throw new ArgumentOutOfRangeException()
                    };

                    _deductionUtilized |= changeOccurred;

                    // Claude: Only Deductions that actually changed something count toward the difficulty
                    if (changeOccurred)
                    {
                        _difficulty.Record(DifficultyRating.GetTechnique(pendingDeduction));
                    }
                }
            }
            finally
            {
                // Claude: Make sure an exception can't leave every future Deduction stuck in the queue
                _isImplementingDeductions = false;
            }
        }

        // Claude: Used by the advanced techniques, which need to know whether each Deduction changed the Puzzle
        // Claude: (so they can stop at the first one that did, or keep looking if it didn't)
        private bool TryImplementDeduction(Deduction deduction)
        {
            bool previouslyUtilized = _deductionUtilized;
            _deductionUtilized = false;

            ImplementDeduction(deduction);

            bool changeOccurred = _deductionUtilized;
            _deductionUtilized |= previouslyUtilized;
            return changeOccurred;
        }

        // Claude: Removes the Values each elimination names. Records exactly what was removed first, so the log matches what happened.
        private bool ImplementDeduction_Elimination(EliminationDeduction eliminationDeduction)
        {
            eliminationDeduction.AppliedEliminations.Clear();

            for (int eliminationIndex = 0; eliminationIndex < eliminationDeduction.Eliminations.Count; ++eliminationIndex)
            {
                Elimination elimination = eliminationDeduction.Eliminations[eliminationIndex];
                Cell cell = elimination.Cell;

                if (cell.IsSolved())
                {
                    continue;
                }

                int removedValues = cell.PossibleValues & elimination.Values;
                if (removedValues != 0)
                {
                    eliminationDeduction.AppliedEliminations.Add(new Elimination(cell, removedValues));
                }
            }

            if (eliminationDeduction.AppliedEliminations.Count == 0)
            {
                return false;
            }

            for (int eliminationIndex = 0; eliminationIndex < eliminationDeduction.AppliedEliminations.Count; ++eliminationIndex)
            {
                Elimination elimination = eliminationDeduction.AppliedEliminations[eliminationIndex];
                elimination.Cell.SetAsOnlyPossibilities(~elimination.Values & Util.AllValuesMask);
            }

            LogDeduction(eliminationDeduction);
            return true;
        }

        // Claude: The ImplementDeductions functions now handle one Deduction at a time instead of the whole List
        private bool ImplementDeduction_Single(SingleDeduction singleDeduction)
        {
            // Claude: The Cell may have been solved since this was found (e.g. by a Group), so don't solve or log it twice
            if (singleDeduction.Cell.IsSolved())
            {
                return false;
            }

            singleDeduction.Cell.SetSolvedValue(singleDeduction.SolvedValue);
            LogDeduction(singleDeduction);

            return true;
        }

        private bool ImplementDeduction_Pointer(PointerDeduction pointerDeduction)
        {
            if (_pointers.ContainsKey(pointerDeduction.PointerID))
            {
                return false;
            }
            
            _pointers.Add(pointerDeduction.PointerID, true);

            Cell pointingCell = pointerDeduction.Cells[0];
            CellArea pointedToCellArea = pointerDeduction.IntersectorAreaType switch
            {
                AreaType.Square => pointingCell.TwoDimensionalCellArea,
                AreaType.Custom => pointingCell.TwoDimensionalCellArea,
                AreaType.Row => pointingCell.RowCellArea,
                AreaType.Column => pointingCell.ColumnCellArea,
                _ => throw new ArgumentOutOfRangeException()
            };
                    
            bool changeOccurred = pointedToCellArea.MarkPointedToCells(pointerDeduction.Cells, pointerDeduction.PointerValue);

            if (!changeOccurred)
            {
                return false;
            }
            
            LogDeduction(pointerDeduction);
            return true;
        }

        private bool ImplementDeduction_Group(GroupDeduction groupDeduction)
        {
            if (_groups.ContainsKey(groupDeduction.GroupID))
            {
                return false;
            }

            // Claude: The Area may have changed since its search started (earlier Deductions get implemented mid-search now),
            // Claude: so make sure the Group still holds before using it
            if (!IsGroupStillValid(groupDeduction))
            {
                return false;
            }
            
            // Claude: The Group now gets its AreaType for logging, and a way to implement its own resolutions
            Group newGroup = new Group(groupDeduction.Cells, groupDeduction.AreaType, _implementDeduction);
            _groups.Add(groupDeduction.GroupID, newGroup);

            bool changeOccurred = groupDeduction.CellArea.MarkGroupedCells(groupDeduction.Cells, groupDeduction.GroupedValues);

            if (!changeOccurred)
            {
                return false;
            }

            LogDeduction(groupDeduction);
            return true;
        }

        // Claude: A Group is only valid if none of its Cells are solved and it has exactly as many Values as Cells
        private bool IsGroupStillValid(GroupDeduction groupDeduction)
        {
            List<Cell> cells = groupDeduction.Cells;

            if (cells.Count < 2 || cells.Count != Util.MaskCount(groupDeduction.GroupedValues))
            {
                return false;
            }

            for (int cellIndex = 0; cellIndex < cells.Count; ++cellIndex)
            {
                if (cells[cellIndex].IsSolved())
                {
                    return false;
                }
            }

            return true;
        }
        
        #endregion
    
        #region Public Functions

        public override string ToString() => ToString(false);

        public string ToString(bool printWithLineBreaks)
        {
            StringBuilder puzzleResult = new StringBuilder();

            for (int cellIndex = 0; cellIndex < _cells.Length; ++cellIndex)
            {
                Cell cell = _cells[cellIndex];
                char cellChar = cell.IsSolved() ? (char)(cell.CellValue + '0') : '?';
                puzzleResult.Append(cellChar);

                if (printWithLineBreaks && cellIndex % 9 == 8)
                {
                    puzzleResult.Append("\n");
                }
            }
        
            return puzzleResult.ToString();
        }
    
        #endregion
    
        #region Helper Functions

        private void SetStarterValue(int cellIndex, Value starterValue)
        {
            _cells[cellIndex].SetStarterValue(starterValue);

            /*ResetAllSolvedValues();
            stepCount = 0;
            SolvePuzzle();*/
        }

        private bool CheckSolved()
        {
            for (int cellIndex = 0; cellIndex < _cells.Length; ++cellIndex)
            {
                Cell cell = _cells[cellIndex];
                CellState cellState = cell.State;
                if (cellState != CellState.Starter && cellState != CellState.Solved)
                {
                    return false;
                }
            }
        
            return true;
        }

        private void ResetAllSolvedValues()
        {
            for (int cellIndex = 0; cellIndex < _cells.Length; ++cellIndex)
            {
                Cell cell = _cells[cellIndex];
                cell.ResetSolvedValue();
            }
        }

        private void LogDeduction(Deduction deduction)
        {
            string log = "";
            
            if (deduction is SingleDeduction singleDeduction)
            {
                string value = $"Value {(int)singleDeduction.SolvedValue}";
                
                string cellLocation = $"was set at location {GetLocationStringFromCell(singleDeduction.Cell)}";
                
                string cause = deduction.Cause switch
                {
                    Cause.Area => $"as the only possibility within the {singleDeduction.AreaType}",
                    Cause.Cell => $"as the only possibility in the cell",
                    Cause.GroupResolution => $"as the last possibility left in its Group within the {singleDeduction.AreaType}", // Claude
                    Cause.BruteForce => $"by trial and error (Brute Force), since no logical technique could make progress", // Claude
                    _ => null
                };

                log = $"{value} {cellLocation} {cause}";
            }

            if (deduction is PointerDeduction pointerDeduction)
            {
                string groupWord = pointerDeduction.Cells.Count switch
                {
                    2 => "Pair",
                    3 => "Triplet",
                    _ => "Group"
                };

                string cause = $"A pointer {groupWord}";
                
                string value = $"involving Value {(int)pointerDeduction.PointerValue}";
                
                string locations = $"was found at locations {GetLocationStringFromCells(pointerDeduction.Cells)}";

                string startingArea = $"starting from their shared {pointerDeduction.AreaType}";

                string endingArea = $"pointing to their shared {pointerDeduction.IntersectorAreaType}";

                log = $"{cause} {value} {locations} {startingArea} {endingArea}";
            }
            
            if (deduction is GroupDeduction groupDeduction)
            {
                string cause = groupDeduction.Cause switch
                {
                    Cause.ConstrainedGroup => $"Constrained",
                    Cause.NakedGroup => $"Naked",
                    Cause.HiddenGroup => $"Hidden",
                    Cause.XWingGroup => $"XWing",
                    _ => null
                };

                string groupWord = groupDeduction.Cells.Count switch
                {
                    2 => "Pair",
                    3 => "Triplet",
                    4 => "Quad", // Claude
                    _ => "Group"
                };

                string values = $"involving values {Util.MaskToString(groupDeduction.GroupedValues)}";
                
                string locations = $"was found at locations {GetLocationStringFromCells(groupDeduction.Cells)}";

                string area = $"within their shared {groupDeduction.AreaType}";
                
                log = $"{cause} {groupWord} {values} {locations} {area}";
            }

            // Claude: Advanced techniques describe their own pattern; this adds exactly what it removed
            if (deduction is EliminationDeduction eliminationDeduction)
            {
                string[] removals = new string[eliminationDeduction.AppliedEliminations.Count];

                for (int eliminationIndex = 0; eliminationIndex < removals.Length; ++eliminationIndex)
                {
                    Elimination elimination = eliminationDeduction.AppliedEliminations[eliminationIndex];
                    removals[eliminationIndex] = $"{Util.MaskToString(elimination.Values)} from {GetLocationStringFromCell(elimination.Cell)}";
                }

                log = $"{eliminationDeduction.Description}, removing {string.Join("; ", removals)}";
            }

            // Claude: Added to the solve log instead of logged right away, colored by the kind of Deduction
            AppendToSolveLog($"{++_stepCount}. {log}", GetLogColor(deduction));
        }

        // Claude: Each line gets its own Unity rich text color tag, so the colors still work with everything in one message
        private void AppendToSolveLog(string log, string color)
        {
            _solveLog.Append("<color=").Append(color).Append('>').Append(log).Append("</color>\n");
        }

        // Claude: The color for what a Solve Pass is searching for
        private static string GetLogColor(PuzzleState state) => state switch
        {
            PuzzleState.FindSingles => Util.SinglesLogColor,
            PuzzleState.FindPointers => Util.PointersLogColor,
            PuzzleState.GenerateGroups => Util.GroupsLogColor,
            PuzzleState.BruteForce => Util.BruteForceLogColor, // Claude
            _ => Util.GeneralLogColor
        };

        // Claude: The color for the search that found a Deduction. Group resolutions get their own, since they're set off rather than searched for
        private static string GetLogColor(Deduction deduction) => deduction switch
        {
            SingleDeduction { Cause: Cause.GroupResolution } => Util.GroupResolutionLogColor,
            SingleDeduction { Cause: Cause.BruteForce } => Util.BruteForceLogColor, // Claude
            SingleDeduction => Util.SinglesLogColor,
            PointerDeduction => Util.PointersLogColor,
            GroupDeduction => Util.GroupsLogColor,
            EliminationDeduction eliminationDeduction => TechniqueDefinitions.GetLogColor(eliminationDeduction.Technique), // Claude: Colored by technique family
            _ => Util.GeneralLogColor
        };

        private string GetLocationStringFromCell(Cell cell) => $"({cell.RowIndex}, {cell.ColumnIndex})";
        
        private string GetLocationStringFromCells(List<Cell> cells)
        {
            string[] locationStrings = new string[cells.Count];
            
            for (int cellIndex = 0; cellIndex < cells.Count; ++cellIndex)
            {
                Cell cell = cells[cellIndex];
                locationStrings[cellIndex] = GetLocationStringFromCell(cell);
            }

            return string.Join(", ", locationStrings);
        }
    
        #endregion
    }
}
