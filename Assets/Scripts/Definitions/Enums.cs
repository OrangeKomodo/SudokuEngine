
namespace Definitions
{
    public enum PuzzleState
    {
        WaitToStart,
        FindSingles,
        FindPointers,
        GenerateGroups,
        FindAdvanced, // Claude: Replaces FindXWings. X-Wings and every technique past Groups are tried here, easiest first
        BruteForce, // Claude: Trial and error, only once no logical technique can make progress
        Finished
    }

    public enum CellState
    {
        Uncertain,
        Starter,
        Grouped,
        Solved
    }

    public enum GroupState
    {
        Uncertain,
        OneCellRemaining,
        ContainsHiddenSingle,
        Resolved
    }

    public enum AreaType
    {
        Row,
        Column,
        Square,
        Cell,
        XWing,
        Custom,
        None
    }

    public enum Cause
    {
        Area,
        Cell,
        PointerGroup,
        ConstrainedGroup,
        NakedGroup,
        HiddenGroup,
        XWingGroup,
        GroupResolution, // Claude: A Cell solved because its Group noticed it only had one possibility left
        AdvancedTechnique, // Claude: Eliminations from any technique past Groups (see Technique)
        BruteForce // Claude: A Cell set by trial and error
    }

    public enum Index
    {
        Zero = 0,
        One = 1,
        Two = 2,
        Three = 3,
        Four = 4,
        Five = 5,
        Six = 6,
        Seven = 7,
        Eight = 8,
        None = 20,
        Multiple = 21
    }

    public enum Value
    {
        One = 1,
        Two = 2,
        Three = 3,
        Four = 4,
        Five = 5,
        Six = 6,
        Seven = 7,
        Eight = 8,
        Nine = 9,
        None = 20,
        Multiple = 21
    }
}