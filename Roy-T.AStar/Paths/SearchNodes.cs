using System;
using System.Collections.Generic;
using Roy_T.AStar.Graphs;
using Roy_T.AStar.Grids;

namespace Roy_T.AStar.Paths
{
    /// <summary>
    /// Keeps a SearchNode for every node that a search finds. The nodes in the same grid as the start use their place
    /// in that grid as id, other nodes get the ids after that. Only those have to be looked up in a dictionary.
    /// The array is split in pages, so a short search in a large grid only needs a few of them.
    /// </summary>
    internal sealed class SearchNodes
    {
        private const int PageBits = 8;
        private const int PageSize = 1 << PageBits;
        private const int LargeSearch = 10000;

        private Dictionary<INode, int> NodesOutsideGrid;
        private SearchNode[][] Pages;
        private INode Goal;
        private GridKey Grid;
        private int GridCount;
        private int LastId;

        public SearchNodes()
        {
            this.NodesOutsideGrid = new Dictionary<INode, int>();
            this.Pages = new SearchNode[0][];
            this.LastId = -1;
        }

        public ref SearchNode this[int id] => ref this.Pages[id >> PageBits][id & (PageSize - 1)];

        public void StartSearch(INode start, INode goal)
        {
            // Only clear what the previous search used
            while (this.LastId >= 0)
            {
                ref var searchNode = ref this[this.LastId];
                this.LastId = searchNode.PreviousId;
                searchNode = default;
            }

            // A dictionary stays as large as it once was, and clearing a large one takes a while
            if (this.NodesOutsideGrid.Count > LargeSearch)
            {
                this.NodesOutsideGrid = new Dictionary<INode, int>();
            }
            else
            {
                this.NodesOutsideGrid.Clear();
            }

            this.Goal = goal;
            this.Grid = (start as Node)?.GridKey;
            this.GridCount = this.Grid == null ? 0 : this.Grid.Count;
        }

        public int GetId(INode node)
        {
            if (this.Grid != null && node is Node gridNode && gridNode.GridKey == this.Grid)
            {
                return this.Grid.GetIndex(gridNode.GridPosition);
            }

            // The goal has its own id, because a custom INode can be equal to it without being the goal
            if (node == this.Goal)
            {
                return this.GridCount;
            }

            if (!this.NodesOutsideGrid.TryGetValue(node, out var id))
            {
                id = this.GridCount + 1 + this.NodesOutsideGrid.Count;
                this.NodesOutsideGrid.Add(node, id);
            }

            return id;
        }

        public bool IsFound(int id)
        {
            var page = id >> PageBits;
            return page < this.Pages.Length && this.Pages[page] != null && this.Pages[page][id & (PageSize - 1)].Node != null;
        }

        public void Add(int id, in SearchNode searchNode)
        {
            var page = id >> PageBits;
            if (page >= this.Pages.Length)
            {
                Array.Resize(ref this.Pages, Math.Max(page + 1, this.Pages.Length * 2));
            }

            if (this.Pages[page] == null)
            {
                this.Pages[page] = new SearchNode[PageSize];
            }

            ref var added = ref this[id];
            added = searchNode;
            added.PreviousId = this.LastId;
            this.LastId = id;
        }
    }
}
