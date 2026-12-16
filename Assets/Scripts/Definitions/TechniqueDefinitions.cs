
namespace Definitions
{
    // Claude: Every solving technique the engine can use, roughly from easiest to hardest.
    // Claude: Used to color the log and to rate the difficulty of a Puzzle.
    public enum Technique
    {
        FullHouse, // Claude: The last empty Cell in a row, column, or square
        HiddenSingleSquare,
        HiddenSingleLine,
        NakedSingle,
        Pointing,
        BoxLineReduction,
        NakedPair,
        XWing,
        HiddenPair,
        NakedTriplet,
        Swordfish,
        HiddenTriplet,
        XYWing,
        XYZWing,
        UniqueRectangleType1,
        UniqueRectangleType2,
        UniqueRectangleType4,
        NakedQuad,
        Jellyfish,
        HiddenQuad,
        BUGPlusOne,
        Skyscraper,
        TwoStringKite,
        EmptyRectangle,
        FinnedXWing,
        FinnedSwordfish,
        FinnedJellyfish,
        SimpleColoring,
        WWing,
        XChain,
        XYChain,
        AlternatingInferenceChain,
        BruteForce,
        None
    }

    public static class TechniqueDefinitions
    {
        // Claude: How hard each technique is to spot, from 0 to 10. A Puzzle's score starts from its hardest technique (see DifficultyRating).
        // Claude: Ordered by how hard each pattern is to find by hand: singles, then intersections, then subsets, then fish and wings,
        // Claude: then the more involved patterns and chains, with guessing at the top.
        public static float GetWeight(Technique technique) => technique switch
        {
            Technique.FullHouse => 0.5f,
            Technique.HiddenSingleSquare => 1.0f,
            Technique.HiddenSingleLine => 1.5f,
            Technique.NakedSingle => 2.0f,
            Technique.Pointing => 2.5f,
            Technique.BoxLineReduction => 2.7f,
            Technique.NakedPair => 3.0f,
            Technique.HiddenPair => 3.3f,
            Technique.NakedTriplet => 3.6f,
            Technique.HiddenTriplet => 3.9f,
            Technique.XWing => 4.2f,
            Technique.Skyscraper => 4.4f,
            Technique.TwoStringKite => 4.5f,
            Technique.XYWing => 4.6f,
            Technique.EmptyRectangle => 4.8f,
            Technique.Swordfish => 5.0f,
            Technique.XYZWing => 5.1f,
            Technique.UniqueRectangleType1 => 5.2f,
            Technique.UniqueRectangleType2 => 5.4f,
            Technique.UniqueRectangleType4 => 5.5f,
            Technique.NakedQuad => 5.6f,
            Technique.HiddenQuad => 5.8f,
            Technique.WWing => 5.9f,
            Technique.FinnedXWing => 6.0f,
            Technique.Jellyfish => 6.2f,
            Technique.SimpleColoring => 6.4f,
            Technique.BUGPlusOne => 6.5f,
            Technique.FinnedSwordfish => 6.7f,
            Technique.FinnedJellyfish => 7.0f,
            Technique.XChain => 7.3f,
            Technique.XYChain => 7.6f,
            Technique.AlternatingInferenceChain => 8.2f,
            Technique.BruteForce => 9.5f,
            _ => 0f
        };

        public static string GetName(Technique technique) => technique switch
        {
            Technique.FullHouse => "Full House",
            Technique.HiddenSingleSquare => "Hidden Single (Square)",
            Technique.HiddenSingleLine => "Hidden Single (Row/Column)",
            Technique.NakedSingle => "Naked Single",
            Technique.Pointing => "Pointing Pair/Triplet",
            Technique.BoxLineReduction => "Box/Line Reduction",
            Technique.NakedPair => "Naked Pair",
            Technique.XWing => "X-Wing",
            Technique.HiddenPair => "Hidden Pair",
            Technique.NakedTriplet => "Naked Triplet",
            Technique.Swordfish => "Swordfish",
            Technique.HiddenTriplet => "Hidden Triplet",
            Technique.XYWing => "XY-Wing",
            Technique.XYZWing => "XYZ-Wing",
            Technique.UniqueRectangleType1 => "Unique Rectangle Type 1",
            Technique.UniqueRectangleType2 => "Unique Rectangle Type 2",
            Technique.UniqueRectangleType4 => "Unique Rectangle Type 4",
            Technique.NakedQuad => "Naked Quad",
            Technique.Jellyfish => "Jellyfish",
            Technique.HiddenQuad => "Hidden Quad",
            Technique.BUGPlusOne => "BUG+1",
            Technique.Skyscraper => "Skyscraper",
            Technique.TwoStringKite => "2-String Kite",
            Technique.EmptyRectangle => "Empty Rectangle",
            Technique.FinnedXWing => "Finned X-Wing",
            Technique.FinnedSwordfish => "Finned Swordfish",
            Technique.FinnedJellyfish => "Finned Jellyfish",
            Technique.SimpleColoring => "Simple Coloring",
            Technique.WWing => "W-Wing",
            Technique.XChain => "X-Chain",
            Technique.XYChain => "XY-Chain",
            Technique.AlternatingInferenceChain => "Alternating Inference Chain",
            Technique.BruteForce => "Brute Force",
            _ => "None"
        };

        // Claude: Which log color a technique uses, based on the kind of pattern it searches for
        public static string GetLogColor(Technique technique) => technique switch
        {
            Technique.FullHouse or Technique.HiddenSingleSquare or Technique.HiddenSingleLine or Technique.NakedSingle => Util.SinglesLogColor,
            Technique.Pointing or Technique.BoxLineReduction => Util.PointersLogColor,
            Technique.NakedPair or Technique.HiddenPair or Technique.NakedTriplet or Technique.HiddenTriplet
                or Technique.NakedQuad or Technique.HiddenQuad => Util.GroupsLogColor,
            Technique.XWing or Technique.Swordfish or Technique.Jellyfish
                or Technique.FinnedXWing or Technique.FinnedSwordfish or Technique.FinnedJellyfish => Util.FishLogColor,
            Technique.XYWing or Technique.XYZWing or Technique.WWing => Util.WingsLogColor,
            Technique.Skyscraper or Technique.TwoStringKite or Technique.EmptyRectangle or Technique.SimpleColoring => Util.SingleDigitLogColor,
            Technique.UniqueRectangleType1 or Technique.UniqueRectangleType2 or Technique.UniqueRectangleType4
                or Technique.BUGPlusOne => Util.UniquenessLogColor,
            Technique.XChain or Technique.XYChain or Technique.AlternatingInferenceChain => Util.ChainsLogColor,
            Technique.BruteForce => Util.BruteForceLogColor,
            _ => Util.GeneralLogColor
        };
    }
}
