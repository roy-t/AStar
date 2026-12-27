using System;
using Roy_T.AStar.Graphs;
using Roy_T.AStar.Grids;
using Roy_T.AStar.Primitives;

namespace Roy_T.AStar.Paths
{
    /// <summary>
    /// Estimates the time to the goal by counting the steps. In most grids that is closer to the real time than
    /// a straight line, but it only works if every node is only connected to the nodes next to it
    /// </summary>
    internal sealed class GridSteps
    {
        /// <summary>
        /// The time in seconds of a kind of step that the grid does not have. The estimate never counts more than
        /// this for one step, so it does not become infinite for extremely low velocities
        /// </summary>
        private const double NoStep = 1e30;

        private readonly Grid Grid;
        private readonly Distance? Horizontal;
        private readonly Distance? Vertical;
        private readonly Distance? Diagonal;

        private GridPosition Goal;
        private double HorizontalTime;
        private double VerticalTime;
        private double DiagonalTime;

        private GridSteps(Grid grid, Distance? horizontal, Distance? vertical, Distance? diagonal)
        {
            this.Grid = grid;
            this.Horizontal = horizontal;
            this.Vertical = vertical;
            this.Diagonal = diagonal;
        }

        /// <summary>
        /// Finds the shortest step of every kind. Returns null if there is a connection that is not a step to a node next to it
        /// </summary>
        public static GridSteps Find(Grid grid)
        {
            Distance? horizontal = null;
            Distance? vertical = null;
            Distance? diagonal = null;

            for (var x = 0; x < grid.Columns; x++)
            {
                for (var y = 0; y < grid.Rows; y++)
                {
                    var position = new GridPosition(x, y);
                    var node = grid.GetNode(position) as Node;
                    if (node == null)
                    {
                        continue;
                    }

                    // The same node can be in two places, or in another grid as well
                    if (node.GridKey != grid.Key || node.GridPosition != position)
                    {
                        return null;
                    }

                    foreach (var edge in node.Outgoing)
                    {
                        // A custom edge can take less time than its distance and velocity say
                        if (!(edge is Edge) || !grid.Contains(edge.End))
                        {
                            return null;
                        }

                        var end = ((Node)edge.End).GridPosition;
                        var stepX = Math.Abs(end.X - x);
                        var stepY = Math.Abs(end.Y - y);

                        if (stepX == 1 && stepY == 0)
                        {
                            horizontal = Shortest(horizontal, edge.Distance);
                        }
                        else if (stepX == 0 && stepY == 1)
                        {
                            vertical = Shortest(vertical, edge.Distance);
                        }
                        else if (stepX == 1 && stepY == 1)
                        {
                            diagonal = Shortest(diagonal, edge.Distance);
                        }
                        else
                        {
                            return null;
                        }
                    }
                }
            }

            return new GridSteps(grid, horizontal, vertical, diagonal);
        }

        /// <summary>
        /// Returns false if the start or the goal is not in the grid, the steps can't be counted then
        /// </summary>
        public bool StartSearch(INode start, INode goal, Velocity maximumVelocity)
        {
            if (!this.Grid.Contains(start) || !this.Grid.Contains(goal))
            {
                return false;
            }

            this.Goal = ((Node)goal).GridPosition;

            this.HorizontalTime = GetTime(this.Horizontal, maximumVelocity);
            this.VerticalTime = GetTime(this.Vertical, maximumVelocity);
            this.DiagonalTime = GetTime(this.Diagonal, maximumVelocity);

            // One kind of step can replace another. For example without diagonal steps, a horizontal and a vertical step do the same
            this.DiagonalTime = Math.Min(this.DiagonalTime, this.HorizontalTime + this.VerticalTime);
            this.HorizontalTime = Math.Min(this.HorizontalTime, this.DiagonalTime);
            this.VerticalTime = Math.Min(this.VerticalTime, this.DiagonalTime);

            return true;
        }

        /// <summary>
        /// The time in seconds from this node to the goal, if there is nothing in the way and every step is as fast as possible
        /// </summary>
        public double GetExpectedTime(INode node)
        {
            // The node can be in another grid now. Zero is never too high
            var gridNode = node as Node;
            if (gridNode?.GridKey != this.Grid.Key)
            {
                return 0.0;
            }

            var position = gridNode.GridPosition;
            var x = Math.Abs(position.X - this.Goal.X);
            var y = Math.Abs(position.Y - this.Goal.Y);
            var diagonal = Math.Min(x, y);

            return (diagonal * this.DiagonalTime) + ((x - diagonal) * this.HorizontalTime) + ((y - diagonal) * this.VerticalTime);
        }

        private static Distance Shortest(Distance? a, Distance b) => a.HasValue && a.Value < b ? a.Value : b;

        private static double GetTime(Distance? step, Velocity velocity)
        {
            var seconds = step.HasValue ? (step.Value / velocity).Seconds : NoStep;

            // Not Math.Min, the time is NaN if both the distance and the velocity are infinite
            return seconds < NoStep ? seconds : NoStep;
        }
    }
}
