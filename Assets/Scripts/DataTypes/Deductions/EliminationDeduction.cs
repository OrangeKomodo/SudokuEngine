using System.Collections.Generic;
using Definitions;

namespace DataTypes.Deductions
{
    // Claude: One Cell and the Values (as a bitmask) that can be removed from it
    public struct Elimination
    {
        public Cell Cell;
        public int Values;

        public Elimination(Cell cell, int values)
        {
            Cell = cell;
            Values = values;
        }
    }

    // Claude: A Deduction from any technique past Groups. Each one found a pattern that rules out some Values in some Cells.
    public class EliminationDeduction : Deduction
    {
        public Technique Technique;
        public string Description;
        public List<Elimination> Eliminations;

        // Claude: Filled in by the Puzzle with only the eliminations that actually changed something, so the log is exact
        public List<Elimination> AppliedEliminations = new List<Elimination>();

        public EliminationDeduction(Technique technique, string description, List<Elimination> eliminations)
        {
            Technique = technique;
            Description = description;
            Eliminations = eliminations;
            AreaType = AreaType.None;
            Cause = Cause.AdvancedTechnique;
        }
    }
}
