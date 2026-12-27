using Roy_T.AStar.Primitives;

namespace Roy_T.AStar.Grids
{
    /// <summary>
    /// Tells in which grid a node was put. A node has this instead of the grid itself,
    /// because otherwise a single node would keep the whole grid in memory
    /// </summary>
    internal sealed class GridKey
    {
        private readonly int Rows;

        public GridKey(GridSize gridSize)
        {
            this.Rows = gridSize.Rows;
            this.Count = gridSize.Columns * gridSize.Rows;
        }

        public int Count { get; }

        public int GetIndex(GridPosition position) => (position.X * this.Rows) + position.Y;
    }
}
