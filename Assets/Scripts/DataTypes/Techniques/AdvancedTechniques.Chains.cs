using System.Collections.Generic;
using System.Text;
using DataTypes.Deductions;
using Definitions;

namespace DataTypes.Techniques
{
    // Claude: Chains: X-Chains, XY-Chains, and Alternating Inference Chains (AIC).
    // Claude: Each node is one possibility (a Value in a Cell). A strong link means at least one of two nodes is true
    // Claude: (a Cell with only two possibilities, or an Area where a Value only fits in two Cells). A weak link means they can't both be true
    // Claude: (same Cell, or same Value in Cells that see each other). A chain that alternates strong and weak links,
    // Claude: starting and ending with strong links, proves at least one of its two ends is true, so anything that conflicts with both ends can go.
    public partial class AdvancedTechniques
    {
        private enum ChainMode
        {
            XChain, // Claude: One Value only, strong links from Areas
            XYChain, // Claude: Strong links only inside two-possibility Cells, weak links between Cells with the same Value
            Alternating // Claude: Any strong or weak link
        }

        private const int MaxChainLinks = 15; // Claude: Keeps the search quick, and longer chains are rarely needed
        private const int NodeCount = 81 * 9;

        // Claude: Reused by every chain search instead of made fresh each time
        private readonly int[] _chainParents = new int[NodeCount * 2];
        private readonly int[] _chainDepths = new int[NodeCount * 2];
        private readonly int[] _chainVisited = new int[NodeCount * 2];
        private readonly int[] _chainQueue = new int[NodeCount * 2];
        private readonly List<int> _chainWeakLinks = new List<int>(28);
        private int _chainStamp;

        private bool FindXChain() => FindChain(ChainMode.XChain, Technique.XChain);
        private bool FindXYChain() => FindChain(ChainMode.XYChain, Technique.XYChain);
        private bool FindAlternatingInferenceChain() => FindChain(ChainMode.Alternating, Technique.AlternatingInferenceChain);

        private static int NodeCell(int node) => node / 9;
        private static int NodeValue(int node) => node % 9;

        private bool FindChain(ChainMode mode, Technique technique)
        {
            // Claude: X-Chains stay on one Value, so a Value whose positions haven't moved since the last empty search can be skipped
            bool skipsUnchangedValues = mode == ChainMode.XChain;
            if (skipsUnchangedValues)
            {
                bool anyChanged = false;
                for (int valueIndex = 0; valueIndex < 9 && !anyChanged; ++valueIndex)
                {
                    anyChanged = !IsUnchangedSinceNothingFound(technique, valueIndex);
                }

                if (!anyChanged)
                {
                    return false;
                }
            }

            List<int>[] strongLinks = BuildStrongLinks(mode);

            // Claude: Breadth-first search over (node, arrived by strong link?) states, so the shortest chain from each start is found first
            int[] parents = _chainParents; // Claude: These were new arrays every search
            int[] depths = _chainDepths;
            int[] visited = _chainVisited;
            int[] queue = _chainQueue;
            List<int> weakLinks = _chainWeakLinks;

            for (int start = 0; start < NodeCount; ++start)
            {
                if (strongLinks[start] == null || (skipsUnchangedValues && IsUnchangedSinceNothingFound(technique, NodeValue(start)))) // Claude: Added the unchanged Value check
                {
                    continue;
                }

                int stamp = ++_chainStamp; // Claude: Was ++stamp, but the stamp now lasts between searches so the arrays never need clearing
                int head = 0;
                int tail = 0;
                int startState = start * 2;

                visited[startState] = stamp;
                parents[startState] = -1;
                depths[startState] = 0;
                queue[tail++] = startState;

                while (head < tail)
                {
                    int state = queue[head++];
                    int node = state >> 1;
                    bool arrivedByStrongLink = (state & 1) == 1;
                    int depth = depths[state];

                    if (depth >= MaxChainLinks)
                    {
                        continue;
                    }

                    // Claude: Links have to alternate, so after a weak link comes a strong one and vice versa
                    if (!arrivedByStrongLink)
                    {
                        List<int> links = strongLinks[node];
                        if (links == null)
                        {
                            continue;
                        }

                        for (int linkIndex = 0; linkIndex < links.Count; ++linkIndex)
                        {
                            int nextState = links[linkIndex] * 2 + 1;
                            if (visited[nextState] == stamp)
                            {
                                continue;
                            }

                            visited[nextState] = stamp;
                            parents[nextState] = state;
                            depths[nextState] = depth + 1;
                            queue[tail++] = nextState;

                            // Claude: A chain needs at least three links (strong, weak, strong) to say anything new
                            if (depth + 1 >= 3 && links[linkIndex] != start &&
                                TryChainEliminations(technique, start, links[linkIndex], nextState, parents))
                            {
                                return true;
                            }
                        }
                    }
                    else
                    {
                        GetWeakLinks(node, mode, weakLinks);

                        for (int linkIndex = 0; linkIndex < weakLinks.Count; ++linkIndex)
                        {
                            int nextState = weakLinks[linkIndex] * 2;
                            if (visited[nextState] == stamp || strongLinks[weakLinks[linkIndex]] == null)
                            {
                                continue;
                            }

                            visited[nextState] = stamp;
                            parents[nextState] = state;
                            depths[nextState] = depth + 1;
                            queue[tail++] = nextState;
                        }
                    }
                }
            }

            // Claude: Every Value came up empty, so remember where they all were
            if (skipsUnchangedValues)
            {
                for (int valueIndex = 0; valueIndex < 9; ++valueIndex)
                {
                    MarkNothingFound(technique, valueIndex);
                }
            }

            return false;
        }

        private List<int>[] BuildStrongLinks(ChainMode mode)
        {
            List<int>[] strongLinks = new List<int>[NodeCount];

            CellArea[] areas = new CellArea[3];

            for (int cellIndex = 0; cellIndex < 81; ++cellIndex)
            {
                int candidates = Candidates(cellIndex);
                if (candidates == 0)
                {
                    continue;
                }

                // Claude: A Cell with two possibilities has to be one of them
                if (mode != ChainMode.XChain && Util.MaskCount(candidates) == 2)
                {
                    int[] values = MaskToIndices(candidates);
                    AddStrongLink(strongLinks, cellIndex * 9 + values[0], cellIndex * 9 + values[1]);
                    AddStrongLink(strongLinks, cellIndex * 9 + values[1], cellIndex * 9 + values[0]);
                }

                // Claude: A Value that only fits in two Cells of an Area has to be in one of them
                if (mode == ChainMode.XYChain)
                {
                    continue;
                }

                Cell cell = _cells[cellIndex];
                areas[0] = cell.RowCellArea; // Claude: Was a new array for every Cell
                areas[1] = cell.ColumnCellArea;
                areas[2] = cell.TwoDimensionalCellArea;

                for (int valueIndex = 0; valueIndex < 9; ++valueIndex)
                {
                    int valueMask = 1 << valueIndex;
                    if ((candidates & valueMask) == 0)
                    {
                        continue;
                    }

                    for (int areaIndex = 0; areaIndex < areas.Length; ++areaIndex)
                    {
                        int locations = GetLocationsInUnit(areas[areaIndex], valueMask);
                        if (Util.MaskCount(locations) != 2)
                        {
                            continue;
                        }

                        int[] positions = MaskToIndices(locations);
                        int other = areas[areaIndex].Cells[positions[0]].CellIndex == cellIndex
                            ? areas[areaIndex].Cells[positions[1]].CellIndex
                            : areas[areaIndex].Cells[positions[0]].CellIndex;

                        AddStrongLink(strongLinks, cellIndex * 9 + valueIndex, other * 9 + valueIndex);
                    }
                }
            }

            return strongLinks;
        }

        private static void AddStrongLink(List<int>[] strongLinks, int nodeA, int nodeB)
        {
            List<int> links = strongLinks[nodeA] ??= new List<int>(4);
            if (!links.Contains(nodeB))
            {
                links.Add(nodeB);
            }
        }

        private void GetWeakLinks(int node, ChainMode mode, List<int> weakLinks)
        {
            weakLinks.Clear();
            int cellIndex = NodeCell(node);
            int valueIndex = NodeValue(node);
            int valueMask = 1 << valueIndex;

            // Claude: Other possibilities in the same Cell (only full AICs switch Values inside a Cell this way)
            if (mode == ChainMode.Alternating)
            {
                int others = Candidates(cellIndex) & ~valueMask;
                for (int otherValue = 0; otherValue < 9; ++otherValue)
                {
                    if ((others & (1 << otherValue)) != 0)
                    {
                        weakLinks.Add(cellIndex * 9 + otherValue);
                    }
                }
            }

            // Claude: The same Value in any Cell this one sees
            int[] peers = _peers[cellIndex];
            for (int peerIndex = 0; peerIndex < peers.Length; ++peerIndex)
            {
                if ((Candidates(peers[peerIndex]) & valueMask) != 0)
                {
                    weakLinks.Add(peers[peerIndex] * 9 + valueIndex);
                }
            }
        }

        // Claude: At least one of the two ends is true, so remove anything that would conflict with both of them
        private bool TryChainEliminations(Technique technique, int startNode, int endNode, int endState, int[] parents)
        {
            int startCell = NodeCell(startNode);
            int endCell = NodeCell(endNode);
            int startValue = 1 << NodeValue(startNode);
            int endValue = 1 << NodeValue(endNode);
            List<Elimination> eliminations = new List<Elimination>();

            if (startValue == endValue)
            {
                // Claude: Same Value at both ends: it can go from any Cell that sees both ends
                if (startCell != endCell)
                {
                    AddEliminationsSeenByAll(eliminations, startValue, startCell, endCell);
                }
            }
            else if (startCell == endCell)
            {
                // Claude: Both ends in one Cell: it has to be one of those two Values
                AddElimination(eliminations, startCell, Candidates(startCell) & ~(startValue | endValue));
            }
            else if (Sees(startCell, endCell))
            {
                // Claude: Different Values in Cells that see each other: each end's Value can go from the other end's Cell
                AddElimination(eliminations, startCell, endValue);
                AddElimination(eliminations, endCell, startValue);
            }

            if (eliminations.Count == 0)
            {
                return false;
            }

            return TryEliminate(technique, $"{TechniqueDefinitions.GetName(technique)}: {DescribeChain(endState, parents)}", eliminations);
        }

        // Claude: Writes the chain out as Value@(row, column), with = for strong links and - for weak links
        private string DescribeChain(int endState, int[] parents)
        {
            List<int> states = new List<int>();
            for (int state = endState; state != -1; state = parents[state])
            {
                states.Add(state);
            }

            StringBuilder builder = new StringBuilder();
            for (int index = states.Count - 1; index >= 0; --index)
            {
                int state = states[index];
                int node = state >> 1;

                if (index < states.Count - 1)
                {
                    builder.Append((state & 1) == 1 ? " = " : " - ");
                }

                builder.Append(NodeValue(node) + 1).Append('@').Append(Location(NodeCell(node)));
            }

            return builder.ToString();
        }
    }
}
