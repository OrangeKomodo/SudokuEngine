using System.Text;
using DataTypes.Deductions;
using Definitions;

namespace DataTypes
{
    // Claude: Rates how hard a Puzzle was from 0 to 10, based on which techniques its solve needed.
    // Claude: The hardest technique used sets the base score (see TechniqueDefinitions.GetWeight), and leaning on hard techniques
    // Claude: many times adds a small bonus on top. A Puzzle that needed nothing at all scores 0, and the most a guess-heavy Puzzle can reach is 10.
    public class DifficultyRating
    {
        #region Private Variables

        private const float RepeatBonusPerStep = 0.05f; // Claude: Added for each extra step that used a hard technique
        private const float MaxRepeatBonus = 0.5f; // Claude: Small enough that the hardest technique still decides the score
        private const float RepeatBonusRange = 1.0f; // Claude: Techniques within this much of the hardest one count as "hard" for this Puzzle
        private const float RepeatBonusMinimumWeight = 2.5f; // Claude: Singles never count, since every Puzzle is mostly singles

        private int[] _techniqueCounts = new int[(int)Technique.None];
        private Technique _hardestTechnique = Technique.None;

        #endregion

        #region Public Accessors

        public Technique HardestTechnique => _hardestTechnique;
        public int GetTechniqueCount(Technique technique) => _techniqueCounts[(int)technique];

        // Claude: The hardest technique's weight, plus 0.05 for every extra step that used a technique close to it (up to 0.5).
        // Claude: For example, one XY-Wing scores 4.6, but a Puzzle that needed five XY-Wings scores 4.8.
        public float Score
        {
            get
            {
                if (_hardestTechnique == Technique.None)
                {
                    return 0f;
                }

                float hardestWeight = TechniqueDefinitions.GetWeight(_hardestTechnique);
                float countedWeight = System.Math.Max(RepeatBonusMinimumWeight, hardestWeight - RepeatBonusRange);
                int hardSteps = 0;

                for (int techniqueIndex = 0; techniqueIndex < _techniqueCounts.Length; ++techniqueIndex)
                {
                    if (TechniqueDefinitions.GetWeight((Technique)techniqueIndex) >= countedWeight)
                    {
                        hardSteps += _techniqueCounts[techniqueIndex];
                    }
                }

                // Claude: The first hard step is already the base score, so only the extra ones add to it
                float bonus = System.Math.Min(MaxRepeatBonus, System.Math.Max(0, hardSteps - 1) * RepeatBonusPerStep);
                return System.Math.Min(10f, (float)System.Math.Round(hardestWeight + bonus, 1));
            }
        }

        // Claude: What kind of solver a Puzzle calls for
        public string Label
        {
            get
            {
                float score = Score;

                if (score <= 0f)
                {
                    return "None"; // Claude: Nothing was needed (already solved)
                }

                if (score < 1.6f)
                {
                    return "Easy"; // Claude: Hidden Singles only
                }

                if (score < 3.0f)
                {
                    return "Medium"; // Claude: Naked Singles and pointers
                }

                if (score < 4.2f)
                {
                    return "Hard"; // Claude: Pairs and Triplets
                }

                if (score < 6.0f)
                {
                    return "Expert"; // Claude: Basic fish, wings, single-Value patterns, Unique Rectangles, Quads
                }

                // Claude: Finned fish, coloring, BUG+1, and chains, or guessing for anything past them
                return score < 9.5f ? "Diabolical" : "Extreme";
            }
        }

        #endregion

        #region Public Functions

        public void Record(Technique technique)
        {
            if (technique == Technique.None)
            {
                return;
            }

            ++_techniqueCounts[(int)technique];

            if (_hardestTechnique == Technique.None ||
                TechniqueDefinitions.GetWeight(technique) > TechniqueDefinitions.GetWeight(_hardestTechnique))
            {
                _hardestTechnique = technique;
            }
        }

        public void Reset()
        {
            System.Array.Clear(_techniqueCounts, 0, _techniqueCounts.Length);
            _hardestTechnique = Technique.None;
        }

        // Claude: A line listing every technique used and how many times, hardest first
        public string GetBreakdown()
        {
            StringBuilder builder = new StringBuilder("Techniques used: ");
            bool first = true;

            for (int techniqueIndex = _techniqueCounts.Length - 1; techniqueIndex >= 0; --techniqueIndex)
            {
                if (_techniqueCounts[techniqueIndex] == 0)
                {
                    continue;
                }

                if (!first)
                {
                    builder.Append(", ");
                }

                builder.Append(TechniqueDefinitions.GetName((Technique)techniqueIndex)).Append(" x").Append(_techniqueCounts[techniqueIndex]);
                first = false;
            }

            return builder.ToString();
        }

        // Claude: Works out which technique a Deduction came from
        public static Technique GetTechnique(Deduction deduction)
        {
            switch (deduction)
            {
                case SingleDeduction singleDeduction:
                    // Claude: This runs right after the Cell is set, so if its Area has no unsolved Cells left, it was the last one (a Full House)
                    if (singleDeduction.Cause == Cause.Area)
                    {
                        Cell cell = singleDeduction.Cell;
                        CellArea area = singleDeduction.AreaType switch
                        {
                            AreaType.Row => cell.RowCellArea,
                            AreaType.Column => cell.ColumnCellArea,
                            _ => cell.TwoDimensionalCellArea
                        };

                        if (area.UncertainCellCount == 0)
                        {
                            return Technique.FullHouse;
                        }
                    }

                    return singleDeduction.Cause switch
                    {
                        Cause.Area => singleDeduction.AreaType is AreaType.Square or AreaType.Custom ? Technique.HiddenSingleSquare : Technique.HiddenSingleLine,
                        Cause.BruteForce => Technique.BruteForce,
                        _ => Technique.NakedSingle // Claude: Cell checks and Group resolutions are both Naked Singles
                    };
                case PointerDeduction pointerDeduction:
                    return pointerDeduction.AreaType is AreaType.Square or AreaType.Custom ? Technique.Pointing : Technique.BoxLineReduction;
                case GroupDeduction groupDeduction:
                {
                    bool hidden = groupDeduction.Cause == Cause.HiddenGroup;
                    return groupDeduction.Cells.Count switch
                    {
                        2 => hidden ? Technique.HiddenPair : Technique.NakedPair,
                        3 => hidden ? Technique.HiddenTriplet : Technique.NakedTriplet,
                        _ => hidden ? Technique.HiddenQuad : Technique.NakedQuad
                    };
                }
                case EliminationDeduction eliminationDeduction:
                    return eliminationDeduction.Technique;
                default:
                    return Technique.None;
            }
        }

        #endregion
    }
}
