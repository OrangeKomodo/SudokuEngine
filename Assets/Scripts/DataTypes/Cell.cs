using System;
using System.Collections.Generic;
using DataTypes.Deductions;
using Definitions;

namespace DataTypes
{
    public class Cell
    {
        #region Private Variables

        private int _cellIndex = -1;
        private Value _cellValue = Value.None;
        private int _possibleValues = Util.AllValuesMask; // Claude: Now a bitmask (see Util) instead of a bool[9]
        private CellState _state = CellState.Uncertain;
    
        private CellArea _rowCellArea;
        private CellArea _columnCellArea;
        private CellArea _twoDimensionalCellArea;
    
        #endregion
    
        #region Public Accessors

        public int CellIndex => _cellIndex;
        public Value CellValue => _cellValue;
        public int PossibleValues => _possibleValues;
        public CellState State => _state;

        public int RowIndex => _rowCellArea.AreaIndex;
        public int ColumnIndex => _columnCellArea.AreaIndex;
        public int TwoDAreaIndex => _twoDimensionalCellArea.AreaIndex;
    
        public CellArea RowCellArea => _rowCellArea;
        public CellArea ColumnCellArea => _columnCellArea;
        public CellArea TwoDimensionalCellArea => _twoDimensionalCellArea;

        public Action<Cell> OnStarterValueSet;
        public Action<Cell> OnCellValueEliminated;
        public Action<Cell> OnCellSolved;
    
        #endregion
        
        #region Constructors

        public Cell(int cellIndex, CellArea rowCellArea, CellArea columnCellArea, CellArea twoDimensionalCellArea)
        {
            _cellIndex = cellIndex;
            _rowCellArea = rowCellArea;
            _columnCellArea = columnCellArea;
            _twoDimensionalCellArea = twoDimensionalCellArea;
        }
        
        #endregion
        
        #region Public Functions

        public bool IsSolved() => _state == CellState.Starter || _state == CellState.Solved;

        // Claude: Takes a callback instead of a List so the Deduction is implemented the moment it's found.
        // Claude: The optional AreaType and Cause let a Group mark the Deduction as coming from its resolution.
        public void CheckIfOnlyOnePossibility(Action<Deduction> implementDeduction, AreaType areaType = AreaType.Cell, Cause cause = Cause.Cell)
        {
            if (IsSolved())
            {
                return;
            }
        
            // Claude: With a bitmask, this is just a count instead of a loop
            if (Util.MaskCount(_possibleValues) != 1)
            {
                return;
            }

            Value possibilityNumber = Util.MaskToValue(_possibleValues);

            Deduction deduction = new SingleDeduction(this, possibilityNumber, areaType, cause);
            implementDeduction(deduction);
        }

        public bool ObliterateValue(Value obliteratedNumber)
        {
            int numberMask = Util.ValueToMask(obliteratedNumber); // Claude

            // If no change occurred, make that known
            if ((_possibleValues & numberMask) == 0)
            {
                return false;
            }

            _possibleValues &= ~numberMask;
            
            OnCellValueEliminated?.Invoke(this);
            return true;
        }

        public bool SetAsOnlyPossibilities(int newValues)
        {
            // Claude: Keep only the old values that are still possible in the new values, all at once
            int remainingValues = _possibleValues & newValues;

            // If no change occurred, make that known
            if (remainingValues == _possibleValues)
            {
                return false;
            }

            _possibleValues = remainingValues;

            OnCellValueEliminated?.Invoke(this);
            return true;
        }

        public void SetStarterValue(Value starterNumber)
        {
            SetValue(starterNumber);
            _state = CellState.Starter;
            
            OnStarterValueSet?.Invoke(this);
        }

        public void SetSolvedValue(Value solvedNumber)
        {
            SetValue(solvedNumber);
            _state = CellState.Solved;

            OnCellSolved?.Invoke(this);
        }

        public void ResetSolvedValue()
        {
            if (_state == CellState.Starter)
            {
                return;
            }
        
            _cellValue = Value.None;
            _possibleValues = Util.AllValuesMask; // Claude
            _state = CellState.Uncertain;
        }
        
        #endregion
    
        #region Helper Functions

        private void SetValue(Value number)
        {
            _cellValue = number;

            _possibleValues = Util.ValueToMask(number); // Claude
        }
    
        #endregion
    
    }
}
