using System.Collections.Generic;
using DataTypes.Deductions;
using Definitions;

namespace DataTypes
{
    public class CellArea
    {
        #region Private Variables

        private AreaType _areaType;
        private int _areaIndex;
        private Cell[] _cells = new Cell[9];

        private int _uncertainCellCount;

        private int _solvedValues = 0; // Claude: Now a bitmask (see Util) instead of a bool[9]
    
        #endregion
    
        #region Public Accessors
    
        public AreaType AreaType => _areaType;
        public int AreaIndex => _areaIndex;
        public Cell[] Cells => _cells;

        public int UncertainCellCount => _uncertainCellCount;
    
        #endregion

        #region Constructors

        public CellArea(AreaType areaType, int areaIndex)
        {
            _areaType = areaType;
            _areaIndex = areaIndex;
        }

        public void AddCell(Cell cell)
        {
            int cellIndex = 0;

            while (cellIndex < _cells.Length && _cells[cellIndex] != null)
            {
                ++cellIndex;
            }

            cell.OnStarterValueSet += OnCellValueSet;
            cell.OnCellSolved += OnCellValueSet;
            
            _cells[cellIndex] = cell;

            ++_uncertainCellCount;
        }

        ~CellArea()
        {
            for (int cellIndex = 0; cellIndex < _cells.Length; ++cellIndex)
            {
                Cell cell = _cells[cellIndex];
                
                cell.OnStarterValueSet -= OnCellValueSet;
                cell.OnCellSolved -= OnCellValueSet;
            }
        }

        #endregion
        
        #region Public Functions

        public bool Is2DimensionalArea() => _areaType is AreaType.Square or AreaType.Custom;

        public void Obliterate(Value solvedValue)
        {
            for (int cellIndex = 0; cellIndex < _cells.Length; ++cellIndex)
            {
                if (_cells[cellIndex].IsSolved())
                {
                    continue;
                }
                
                _cells[cellIndex].ObliterateValue(solvedValue);
            }

            _solvedValues |= Util.ValueToMask(solvedValue); // Claude
            --_uncertainCellCount;
        }

        public bool MarkPointedToCells(List<Cell> groupedCells, Value pointerValue)
        {
            bool changeOccurred = false;
            
            for (int cellIndex = 0; cellIndex < _cells.Length; ++cellIndex)
            {
                Cell cell = _cells[cellIndex];
                
                if (cell.IsSolved() || groupedCells.Contains(cell))
                {
                    continue;
                }
                
                changeOccurred |= _cells[cellIndex].ObliterateValue(pointerValue);
            }

            return changeOccurred;
        }

        public bool MarkGroupedCells(List<Cell> groupedCells, int values)
        {
            bool changeOccurred = false;

            // Claude: Calculate the inverse once, rather than once for every Cell (masked so only the 9 Value bits are kept)
            int otherValues = ~values & Util.AllValuesMask;

            for (int cellIndex = 0; cellIndex < _cells.Length; ++cellIndex)
            {
                Cell cell = _cells[cellIndex];

                if (cell.IsSolved())
                {
                    continue;
                }

                if (groupedCells.Contains(cell))
                {
                    changeOccurred |= cell.SetAsOnlyPossibilities(values);
                    continue;
                }
                
                changeOccurred |= cell.SetAsOnlyPossibilities(otherValues);
            }

            return changeOccurred;
        }

        // Claude: The Find functions now take a callback instead of a List, so each Deduction is implemented the moment it's found
        public void FindSinglesInArea(System.Action<Deduction> implementDeduction)
        {
            Index[] numberLocations = { Index.None, Index.None, Index.None, Index.None, Index.None, Index.None, Index.None, Index.None, Index.None };

            for (int cellIndex = 0; cellIndex < _cells.Length; ++cellIndex)
            {
                Cell cell = _cells[cellIndex];
                    
                if (cell.IsSolved())
                {
                    continue;
                }

                for (int numberIndex = 0; numberIndex < numberLocations.Length; ++numberIndex)
                {
                    if (Util.MaskContains(cell.PossibleValues, numberIndex)) // Claude: Bitmask check
                    {
                        numberLocations[numberIndex] = numberLocations[numberIndex] == Index.None ? (Index)cellIndex : Index.Multiple;
                    }
                }
            }

            for (int numberIndex = 0; numberIndex < numberLocations.Length; ++numberIndex)
            {
                if (numberLocations[numberIndex] is Index.None or Index.Multiple)
                {
                    continue;
                }
                
                Index positionOfSingle = numberLocations[numberIndex];

                Deduction deduction = new SingleDeduction(Cells[(int)positionOfSingle], (Value)numberIndex + 1, _areaType, Cause.Area);
                implementDeduction(deduction);
            }
        }

        public void FindPointers(System.Action<Deduction> implementDeduction)
        {
            bool isTwoDArea = Is2DimensionalArea();
            
            for (Value value = Value.One; value <= Value.Nine; ++value)
            {
                int valueLocations = GetValueLocations(value); // Claude: Locations are a bitmask now, one bit per Cell in the Area
                int valueInstanceCount = Util.MaskCount(valueLocations);

                // Claude: Also skip 0 or 1 instances (solved or single Values), since they can't form a pointer and would only allocate a List for nothing
                if (valueInstanceCount > 3 || valueInstanceCount < 2)
                {
                    continue;
                }

                List<Cell> cells = GetCellsAtLocations(valueLocations);

                // Claude: Solved Cells are left out of the List, so in a broken puzzle (two of the same Value in one Area) it can come up short
                if (cells.Count != valueInstanceCount)
                {
                    continue;
                }

                AreaType intersector = AreaType.None;

                // No need for another loop with so few possibilities
                if (valueInstanceCount == 2)
                {
                    if (isTwoDArea && cells[0].RowIndex == cells[1].RowIndex)
                    {
                        intersector = AreaType.Row;
                    }
                    if (isTwoDArea && cells[0].ColumnIndex == cells[1].ColumnIndex)
                    {
                        intersector = AreaType.Column;
                    }

                    if (!isTwoDArea && cells[0].TwoDAreaIndex == cells[1].TwoDAreaIndex)
                    {
                        intersector = AreaType.Square;
                    }
                }

                if (valueInstanceCount == 3)
                {
                    if (isTwoDArea && cells[0].RowIndex == cells[1].RowIndex && cells[0].RowIndex == cells[2].RowIndex)
                    {
                        intersector = AreaType.Row;
                    }
                    if (isTwoDArea && cells[0].ColumnIndex == cells[1].ColumnIndex && cells[0].ColumnIndex == cells[2].ColumnIndex)
                    {
                        intersector = AreaType.Column;
                    }

                    if (!isTwoDArea && cells[0].TwoDAreaIndex == cells[1].TwoDAreaIndex && cells[0].TwoDAreaIndex == cells[2].TwoDAreaIndex)
                    {
                        intersector = AreaType.Square;
                    }
                }

                if (intersector != AreaType.None)
                {
                    Deduction deduction = new PointerDeduction(cells, value, _areaType, intersector, Cause.PointerGroup);
                    implementDeduction(deduction);
                }
            }
        }

        public void FindGroupsInArea(System.Action<Deduction> implementDeduction)
        {
            // This shouldn't ever be 1 when it hits here; that would mean that only one space is open in the Area, which would've been found already
            // It might be 0, though. And we might as well guard against the 1 case
            if (_uncertainCellCount <= 1)
            {
                return;
            }
            
            // If there are only two or three uncertain cells, automatically make a group out of them
            if (_uncertainCellCount <= 3)
            {
                CreateGroupFromRemainingCells(implementDeduction);
                
                return;
            }

            FindNakedGroups(implementDeduction);
            FindHiddenGroups(implementDeduction);
        }
        
        #endregion

        #region Helper Functions

        private void OnCellValueSet(Cell cell)
        {
            Obliterate(cell.CellValue);
        }

        private void CreateGroupFromRemainingCells(System.Action<Deduction> implementDeduction)
        {
            List<Cell> groupedCells = new List<Cell>();
            int cellGroupValues = 0; // Claude: Bitmask of the Values found in the remaining Cells

            for (int cellIndex = 0; cellIndex < _cells.Length; ++cellIndex)
            {
                Cell cell = _cells[cellIndex];
                    
                if (cell.IsSolved())
                {
                    continue;
                }

                groupedCells.Add(cell);
                cellGroupValues |= cell.PossibleValues;
            }
                
            Deduction deduction = new GroupDeduction(this, groupedCells, cellGroupValues, _areaType, Cause.ConstrainedGroup);
            implementDeduction(deduction);
        }

        // Claude: Possibilities are bitmasks now, so combining Cells is a single | and counting is a table lookup
        private void FindNakedGroups(System.Action<Deduction> implementDeduction)
        {
            // Goes from index 0 through 7 for the first Cell - Cell 8 will be compared with this first Cell
            for (int firstCellIndex = 0; firstCellIndex < _cells.Length - 1; ++firstCellIndex)
            {
                // Check if the Cell is already solved
                Cell firstCell = _cells[firstCellIndex];
                if (firstCell.IsSolved())
                {
                    continue;
                }
                
                // Get first count
                int firstCellPossibilities = firstCell.PossibleValues;
                int firstCount = Util.MaskCount(firstCellPossibilities);

                // We're only looking for pairs or triplets at this time
                if (firstCount > 3)
                {
                    continue;
                }
                
                // Goes from the cell beyond the first to 8
                for (int secondCellIndex = firstCellIndex + 1; secondCellIndex < _cells.Length; ++secondCellIndex)
                {
                    // Check if the Cell is already solved
                    Cell secondCell = _cells[secondCellIndex];
                    if (secondCell.IsSolved())
                    {
                        continue;
                    }
                    
                    // Get first and second combined count
                    int secondCellPossibilities = secondCell.PossibleValues;
                    int cellPairValues = firstCellPossibilities | secondCellPossibilities;
                    int cellPairCount = Util.MaskCount(cellPairValues);

                    // If there are more than 3, we don't have a group here
                    if (cellPairCount > 3)
                    {
                        continue;
                    }

                    // If there are 2 possibilities, the pair has been found
                    if (cellPairCount == 2)
                    {
                        List<Cell> groupedCells = new List<Cell>
                        {
                            firstCell,
                            secondCell
                        };
                        Deduction deduction = new GroupDeduction(this, groupedCells, cellPairValues, _areaType, Cause.NakedGroup);
                        implementDeduction(deduction);

                        break;
                    }
                    
                    // If there are no more cells, we shouldn't bother searching for a triplet
                    if (secondCellIndex >= _cells.Length - 1)
                    {
                        continue;
                    }

                    // Try to find a third cell for the possible group
                    for (int thirdCellIndex = secondCellIndex + 1; thirdCellIndex < _cells.Length; ++thirdCellIndex)
                    {
                        // Check if the Cell is already solved
                        Cell thirdCell = _cells[thirdCellIndex];
                        if (thirdCell.IsSolved())
                        {
                            continue;
                        }
                    
                        // Get first, second, and third combined count
                        int thirdCellPossibilities = thirdCell.PossibleValues;
                        int cellTripletValues = cellPairValues | thirdCellPossibilities;
                        int cellTripletCount = Util.MaskCount(cellTripletValues);
                        
                        // If there are only three possibilities between all cells, the triplet has been found
                        if (cellTripletCount == 3)
                        {
                            List<Cell> groupedCells = new List<Cell>()
                            {
                                firstCell, 
                                secondCell,
                                thirdCell
                            };
                            Deduction deduction = new GroupDeduction(this, groupedCells, cellTripletValues, _areaType, Cause.NakedGroup);
                            implementDeduction(deduction);

                            break;
                        }
                    }
                }
            }
        }

        // Claude: Locations are bitmasks now (one bit per Cell), so combining Values is a single | and counting is a table lookup
        private void FindHiddenGroups(System.Action<Deduction> implementDeduction)
        {
            // Get Value location map for the Area
            // Claude: An array indexed by Value is much quicker than a Dictionary, and solved Values are skipped using _solvedValues instead
            int[] valueLocationMap = new int[9];
            for (Value value = Value.One; value <= Value.Nine; ++value)
            {
                // Check if Value has already been solved within the Area
                if ((_solvedValues & Util.ValueToMask(value)) != 0)
                {
                    continue;
                }
                
                valueLocationMap[(int)value - 1] = GetValueLocations(value);
            }
            
            // Goes One through Eight for the first Value - Nine will be compared with this first Value
            for (Value firstValue = Value.One; firstValue <= Value.Nine - 1; ++firstValue)
            {
                // Check if Value has already been solved within the Area
                int firstValueLocations = valueLocationMap[(int)firstValue - 1];
                if ((_solvedValues & Util.ValueToMask(firstValue)) != 0)
                {
                    continue;
                }

                // Get first count
                int firstCount = Util.MaskCount(firstValueLocations);

                // We're looking for Values with only up to 3 instances
                if (firstCount > 3)
                {
                    continue;
                }
                
                // Goes from the value beyond the first to Nine
                for (Value secondValue = firstValue + 1; secondValue <= Value.Nine; ++secondValue)
                {
                    // Check if Value has already been solved within the Area
                    int secondValueLocations = valueLocationMap[(int)secondValue - 1];
                    if ((_solvedValues & Util.ValueToMask(secondValue)) != 0)
                    {
                        continue;
                    }
                    
                    // Get first and second combined count
                    int valuePairLocations = firstValueLocations | secondValueLocations;
                    int valuePairCount = Util.MaskCount(valuePairLocations);

                    // If there are more than 3, we don't have a group here
                    if (valuePairCount > 3)
                    {
                        continue;
                    }

                    // If there are 2 possible locations for both values, the pair has been found
                    if (valuePairCount == 2)
                    {
                        List<Cell> groupedCells = GetCellsAtLocations(valuePairLocations);
                        int groupedValues = GetValueList(firstValue, secondValue);
                        Deduction deduction = new GroupDeduction(this, groupedCells, groupedValues, _areaType, Cause.HiddenGroup);
                        implementDeduction(deduction);

                        break;
                    }
                    
                    // If there are no more values, we shouldn't bother searching for a triplet
                    if (secondValue >= Value.Nine)
                    {
                        continue;
                    }

                    // Try to find a third value for the possible group
                    for (Value thirdValue = secondValue + 1; thirdValue <= Value.Nine; ++thirdValue)
                    {
                        // Check if Value has already been solved within the Area
                        int thirdValueLocations = valueLocationMap[(int)thirdValue - 1];
                        if ((_solvedValues & Util.ValueToMask(thirdValue)) != 0)
                        {
                            continue;
                        }
                        
                        // Get first, second, and third combined count
                        int cellTripletLocations = valuePairLocations | thirdValueLocations;
                        int cellTripletCount = Util.MaskCount(cellTripletLocations);
                        
                        // If there are only three possibilities between all cells, the triplet has been found
                        if (cellTripletCount == 3)
                        {
                            List<Cell> groupedCells = GetCellsAtLocations(cellTripletLocations);
                            int groupedValues = GetValueList(firstValue, secondValue, thirdValue);
                            Deduction deduction = new GroupDeduction(this, groupedCells, groupedValues, _areaType, Cause.HiddenGroup);
                            implementDeduction(deduction);

                            break;
                        }
                    }
                }
            }
        }

        // Claude: Returns a bitmask with one bit per Cell in the Area that could hold the Value
        private int GetValueLocations(Value value)
        {
            int output = 0;
            int valueMask = Util.ValueToMask(value);

            for (int cellIndex = 0; cellIndex < _cells.Length; ++cellIndex)
            {
                if ((_cells[cellIndex].PossibleValues & valueMask) != 0)
                {
                    output |= 1 << cellIndex;
                }
            }

            return output;
        }

        // Claude: Returns a bitmask of the Values
        private int GetValueList(params Value[] values)
        {
            int output = 0;

            for (int valueIndex = 0; valueIndex < values.Length; ++valueIndex)
            {
                Value value = values[valueIndex];
                output |= Util.ValueToMask(value);
            }

            return output;
        }

        // Claude: Takes a location bitmask now
        private List<Cell> GetCellsAtLocations(int locations)
        {
            List<Cell> output = new List<Cell>();

            for (int locationIndex = 0; locationIndex < _cells.Length; ++locationIndex)
            {
                if (!Util.MaskContains(locations, locationIndex))
                {
                    continue;
                }
                
                Cell cell = _cells[locationIndex];
                    
                if (cell.IsSolved())
                {
                    continue;
                }

                output.Add(cell);
            }

            return output;
        }

        #endregion
    }
}
