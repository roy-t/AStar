using System;
using System.Collections.Generic;
using System.Linq;
using Roy_T.AStar.Collections;
using Roy_T.AStar.Graphs;
using Roy_T.AStar.Grids;
using Roy_T.AStar.Primitives;

namespace Roy_T.AStar.Paths
{
    public sealed class PathFinder
    {
        private const int LargeSearch = 10000;
        private const int SmallSearchesBeforeReset = 100;

        private readonly MinHeap<PathFinderNode> Interesting;

        private Dictionary<INode, PathFinderNode> Nodes;
        private PathReconstructor PathReconstructor;
        private PathFinderNode NodeClosestToGoal;
        private int SmallSearchesLeft;

        public PathFinder()
        {
            this.Interesting = new MinHeap<PathFinderNode>();
            this.Nodes = new Dictionary<INode, PathFinderNode>();
            this.PathReconstructor = new PathReconstructor();
        }

        public Path FindPath(GridPosition start, GridPosition end, Grid grid)
        {
            var startNode = grid.GetNode(start);
            var endNode = grid.GetNode(end);

            var maximumVelocity = FindMaximumVelocity(grid);

            return this.FindPath(startNode, endNode, maximumVelocity, null);
        }

        public Path FindPath(GridPosition start, GridPosition end, Grid grid, Velocity maximumVelocity)
        {
            var startNode = grid.GetNode(start);
            var endNode = grid.GetNode(end);

            return this.FindPath(startNode, endNode, maximumVelocity);
        }

        public Path FindPath(INode start, INode goal, Velocity maximumVelocity)
        {
            if (!(maximumVelocity.MetersPerSecond > 0.0f))
            {
                throw new ArgumentOutOfRangeException(
                    nameof(maximumVelocity), $"Argument {nameof(maximumVelocity)} is {maximumVelocity} but should be > 0.0 m/s");
            }

            return this.FindPath(start, goal, maximumVelocity, maximumVelocity);
        }

        private Path FindPath(INode start, INode goal, Velocity maximumVelocity, Velocity? agentVelocity)
        {
            this.ResetState();
            this.AddFirstNode(start, goal, maximumVelocity);

            while (this.Interesting.Count > 0)
            {
                var current = this.Interesting.Extract();
                if (GoalReached(goal, current))
                {
                    return this.PathReconstructor.ConstructPathTo(current.Node, goal, agentVelocity);
                }

                this.UpdateNodeClosestToGoal(current, goal);

                foreach (var edge in current.Node.Outgoing)
                {
                    var oppositeNode = edge.End;
                    var costSoFar = current.DurationSoFar + TraversalDuration(edge, agentVelocity);

                    if (this.Nodes.TryGetValue(oppositeNode, out var node))
                    {
                        this.UpdateExistingNode(goal, maximumVelocity, current, edge, oppositeNode, costSoFar, node);
                    }
                    else
                    {
                        this.InsertNode(oppositeNode, edge, goal, costSoFar, maximumVelocity);
                    }
                }
            }

            return this.PathReconstructor.ConstructPathTo(this.NodeClosestToGoal.Node, goal, agentVelocity);
        }

        private void ResetState()
        {
            this.Interesting.Clear();
            this.NodeClosestToGoal = null;

            // Clearing a dictionary takes as long as it was large once, even if it is almost empty now.
            // So start with new ones if there are only small searches after a large one.
            if (this.Nodes.Count > LargeSearch)
            {
                this.SmallSearchesLeft = SmallSearchesBeforeReset;
            }
            else if (this.SmallSearchesLeft > 0)
            {
                this.SmallSearchesLeft--;
                if (this.SmallSearchesLeft == 0)
                {
                    this.Nodes = new Dictionary<INode, PathFinderNode>();
                    this.PathReconstructor = new PathReconstructor();
                }
            }

            this.Nodes.Clear();
            this.PathReconstructor.Clear();
        }

        private static Velocity FindMaximumVelocity(Grid grid)
        {
            var maximumVelocity = Velocity.FromMetersPerSecond(0.0f);
            var nodes = new List<INode>(grid.GetAllNodes());
            var outside = new HashSet<INode>(ReferenceComparer.Instance);

            for (var i = 0; i < nodes.Count; i++)
            {
                if (nodes[i] == null)
                {
                    continue;
                }

                foreach (var edge in nodes[i].Outgoing)
                {
                    if (edge.TraversalVelocity > maximumVelocity)
                    {
                        maximumVelocity = edge.TraversalVelocity;
                    }

                    // An edge can lead out of the grid, the nodes there can have faster edges
                    if (!grid.Contains(edge.End) && outside.Add(edge.End))
                    {
                        nodes.Add(edge.End);
                    }
                }
            }

            // Without connections any velocity will do
            return maximumVelocity.MetersPerSecond > 0.0f ? maximumVelocity : Velocity.FromMetersPerSecond(1.0f);
        }

        /// <summary>
        /// A custom INode can have its own Equals, but here every node counts
        /// </summary>
        private sealed class ReferenceComparer : IEqualityComparer<INode>
        {
            public static readonly ReferenceComparer Instance = new ReferenceComparer();

            public bool Equals(INode x, INode y) => ReferenceEquals(x, y);

            public int GetHashCode(INode node) => System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(node);
        }

        private void AddFirstNode(INode start, INode goal, Velocity maximumVelocity)
        {
            var head = new PathFinderNode(start, Duration.Zero, ExpectedDuration(start, goal, maximumVelocity));
            this.Interesting.Insert(head);
            this.Nodes.Add(head.Node, head);
            this.NodeClosestToGoal = head;
        }

        private static bool GoalReached(INode goal, PathFinderNode current) => current.Node == goal;

        private void UpdateNodeClosestToGoal(PathFinderNode current, INode goal)
        {
            if (current.ExpectedRemainingTime < this.NodeClosestToGoal.ExpectedRemainingTime
                && IsCloser(current.Node.Position, this.NodeClosestToGoal.Node.Position, goal.Position))
            {
                this.NodeClosestToGoal = current;
            }
        }

        /// <summary>
        /// The coordinates are rounded to a float. So two nodes that are just as close to the goal can look a little different.
        /// The larger the coordinates, the larger that difference can be. A difference that small does not count, even if it is real
        /// </summary>
        private static bool IsCloser(Position position, Position closest, Position goal)
        {
            var largest = Math.Max(LargestCoordinate(position), Math.Max(LargestCoordinate(closest), LargestCoordinate(goal)));
            var rounding = largest * 0.0000004;

            return DistanceBetween(position, goal) < DistanceBetween(closest, goal) - rounding;
        }

        private static double LargestCoordinate(Position position) => Math.Max(Math.Abs(position.X), Math.Abs(position.Y));

        private static double DistanceBetween(Position a, Position b)
        {
            var x = (double)a.X - b.X;
            var y = (double)a.Y - b.Y;

            return Math.Sqrt((x * x) + (y * y));
        }

        private void UpdateExistingNode(INode goal, Velocity maximumVelocity, PathFinderNode current, IEdge edge, INode oppositeNode, Duration costSoFar, PathFinderNode node)
        {
            if (node.DurationSoFar > costSoFar)
            {
                this.Interesting.Remove(node);
                this.InsertNode(oppositeNode, edge, goal, costSoFar, maximumVelocity);
            }
        }

        private void InsertNode(INode current, IEdge via, INode goal, Duration costSoFar, Velocity maximumVelocity)
        {
            this.PathReconstructor.SetCameFrom(current, via);

            var node = new PathFinderNode(current, costSoFar, ExpectedDuration(current, goal, maximumVelocity));
            this.Interesting.Insert(node);
            this.Nodes[current] = node;
        }

        public static Duration ExpectedDuration(INode a, INode b, Velocity maximumVelocity)
            => Distance.BeweenPositions(a.Position, b.Position) / maximumVelocity;

        internal static Duration TraversalDuration(IEdge edge, Velocity? agentVelocity)
        {
            if (agentVelocity.HasValue && edge.TraversalVelocity > agentVelocity.Value)
            {
                var agentDuration = edge.Distance / agentVelocity.Value;

                // A custom edge can take extra time, for example for a gate that has to open first
                var normalDuration = edge.Distance / edge.TraversalVelocity;
                return edge.TraversalDuration > normalDuration
                    ? agentDuration + (edge.TraversalDuration - normalDuration)
                    : agentDuration;
            }

            return edge.TraversalDuration;
        }
    }
}
