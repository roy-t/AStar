using System;
using System.Collections.Generic;
using Roy_T.AStar.Graphs;
using Roy_T.AStar.Grids;
using Roy_T.AStar.Primitives;

namespace Roy_T.AStar.Paths
{
    public sealed class PathFinder
    {
        private readonly SearchNodes Nodes;
        private readonly SearchHeap Interesting;

        public PathFinder()
        {
            this.Nodes = new SearchNodes();
            this.Interesting = new SearchHeap(this.Nodes);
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
            this.Interesting.Clear();
            this.Nodes.StartSearch(start, goal);

            var closestToGoal = this.Nodes.GetId(start);
            this.AddNode(closestToGoal, start, null, Duration.Zero, goal, maximumVelocity);

            while (this.Interesting.Count > 0)
            {
                var id = this.Interesting.Extract();
                var node = this.Nodes[id].Node;
                if (node == goal)
                {
                    return this.ConstructPathTo(id, PathType.Complete, agentVelocity);
                }

                if (this.Nodes[id].ExpectedRemainingTime < this.Nodes[closestToGoal].ExpectedRemainingTime
                    && IsCloser(node.Position, this.Nodes[closestToGoal].Node.Position, goal.Position))
                {
                    closestToGoal = id;
                }

                var durationSoFar = this.Nodes[id].DurationSoFar;
                var outgoing = node.Outgoing;

                // A foreach would create a new enumerator for every node
                for (var i = 0; i < outgoing.Count; i++)
                {
                    var edge = outgoing[i];
                    var oppositeNode = edge.End;
                    var oppositeId = this.Nodes.GetId(oppositeNode);
                    var costSoFar = durationSoFar + TraversalDuration(edge, agentVelocity);

                    if (this.Nodes.IsFound(oppositeId))
                    {
                        this.UpdateNode(oppositeId, oppositeNode, edge, costSoFar);
                    }
                    else
                    {
                        this.AddNode(oppositeId, oppositeNode, edge, costSoFar, goal, maximumVelocity);
                    }
                }
            }

            return this.ConstructPathTo(closestToGoal, PathType.ClosestApproach, agentVelocity);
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

        private void AddNode(int id, INode node, IEdge cameFrom, Duration durationSoFar, INode goal, Velocity maximumVelocity)
        {
            var searchNode = new SearchNode
            {
                Node = node,
                CameFrom = cameFrom,
                DurationSoFar = durationSoFar,
                ExpectedRemainingTime = ExpectedDuration(node, goal, maximumVelocity),
                HeapIndex = -1
            };

            this.Nodes.Add(id, searchNode);
            this.Interesting.InsertOrMoveUp(id, durationSoFar + searchNode.ExpectedRemainingTime);
        }

        private void UpdateNode(int id, INode node, IEdge cameFrom, Duration durationSoFar)
        {
            ref var searchNode = ref this.Nodes[id];
            if (searchNode.DurationSoFar > durationSoFar)
            {
                // Can be another object if a custom INode has its own Equals
                searchNode.Node = node;
                searchNode.CameFrom = cameFrom;
                searchNode.DurationSoFar = durationSoFar;
                this.Interesting.InsertOrMoveUp(id, durationSoFar + searchNode.ExpectedRemainingTime);
            }
        }

        private Path ConstructPathTo(int id, PathType type, Velocity? agentVelocity)
        {
            var edges = new List<IEdge>();

            for (var via = this.Nodes[id].CameFrom; via != null; via = this.Nodes[this.Nodes.GetId(via.Start)].CameFrom)
            {
                edges.Add(via);
            }

            edges.Reverse();

            return new Path(type, edges, agentVelocity);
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
