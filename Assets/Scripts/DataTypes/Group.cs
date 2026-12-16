using System;
using System.Collections.Generic;
using DataTypes.Deductions;
using Definitions;

namespace DataTypes
{
    public class Group
    {
        private List<Cell> _cells;
        private GroupState _state;
        private AreaType _areaType; // Claude: Used to mark where a resolution came from in the log
        private Action<Deduction> _implementDeduction; // Claude: Lets the Group hand its resolutions straight to the Puzzle

        public GroupState State => _state;

        #region Constructor

        public Group(List<Cell> cells, AreaType areaType, Action<Deduction> implementDeduction)
        {
            // Claude: Copy the List, so removing solved Cells doesn't also change the GroupDeduction's List.
            // Claude: This is also set before the early return so the destructor doesn't hit a null List.
            _cells = new List<Cell>(cells);
            _state = GroupState.Uncertain;
            _areaType = areaType;
            _implementDeduction = implementDeduction;

            if (cells.Count == 0)
            {
                return;
            }

            for (int cellIndex = 0; cellIndex < _cells.Count; ++cellIndex)
            {
                Cell cell = _cells[cellIndex];

                if (cell == null)
                {
                    continue;
                }

                cell.OnCellValueEliminated += OnCellUpdated;
                cell.OnCellSolved += OnCellSolved;
            }
        }

        ~Group()
        {
            for (int cellIndex = 0; cellIndex < _cells.Count; ++cellIndex)
            {
                Cell cell = _cells[cellIndex];

                if (cell == null)
                {
                    continue;
                }

                cell.OnCellValueEliminated -= OnCellUpdated;
                cell.OnCellSolved -= OnCellSolved;
            }
        }
        
        #endregion
        
        #region Signaled Functions

        private void OnCellUpdated(Cell cell)
        {
            if (Util.MaskCount(cell.PossibleValues) != 1) // Claude: Bitmask count
            {
                return;
            }
            
            // Claude: Resolve the Cell right away instead of waiting for a ResolveGroups pass.
            // Claude: If the Puzzle is in the middle of implementing another Deduction, it queues this one until that's logged, so the log stays in order.
            _state = GroupState.ContainsHiddenSingle;
            cell.CheckIfOnlyOnePossibility(_implementDeduction, _areaType, Cause.GroupResolution);
        }

        private void OnCellSolved(Cell cell)
        {
            // Claude: The event can still reach us once after we've unsubscribed, so make sure the Cell was actually ours
            if (!RemoveCell(cell))
            {
                return;
            }

            // Claude: Once every Cell is solved, the Group is finished with
            if (_cells.Count == 0)
            {
                _state = GroupState.Resolved;
                return;
            }

            if (_cells.Count > 1)
            {
                _state = GroupState.Uncertain;
                return;
            }

            // Claude: The last Cell should have been narrowed down by now. This catches it even if that happened before the Group existed
            _state = GroupState.OneCellRemaining;
            _cells[0].CheckIfOnlyOnePossibility(_implementDeduction, _areaType, Cause.GroupResolution);
        }

        #endregion

        // Claude: Removed ResolveGroup() - Groups now resolve themselves from the Cell signals above, so there's nothing left to poll for

        #region Helper Functions

        // Claude: Now returns whether the Cell was actually in the Group
        private bool RemoveCell(Cell cell)
        {
            cell.OnCellValueEliminated -= OnCellUpdated;
            cell.OnCellSolved -= OnCellSolved;

            return _cells.Remove(cell);
        }
        
        #endregion
    }
}
