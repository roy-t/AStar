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

        /// <param name="maximumVelocity">
        /// The top speed of the agent. It never goes faster than this, even if an edge allows more.
        /// If the agent has no top speed, pass the highest velocity of all edges.
        /// </param>
        public Path FindPath(GridPosition start, GridPosition end, Grid grid, Velocity maximumVelocity)
        {
            var startNode = grid.GetNode(start);
            var endNode = grid.GetNode(end);

            return this.FindPath(startNode, endNode, maximumVelocity);
        }

        /// <param name="maximumVelocity">
        /// The top speed of the agent. It never goes faster than this, even if an edge allows more.
        /// If the agent has no top speed, pass the highest velocity of all edges.
        /// </param>
        public Path FindPath(INode start, INode goal, Velocity maximumVelocity)
        {
            if (!(maximumVelocity.MetersPerSecond > 0.0f))
            {
                throw new ArgumentOutOfRangeException(
                    nameof(maximumVelocity), $"Argument {nameof(maximumVelocity)} is {maximumVelocity} but should be > 0.0 m/s");
            }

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
                    return this.ConstructPathTo(id, PathType.Complete, maximumVelocity);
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
                    var costSoFar = durationSoFar + TraversalDuration(edge, maximumVelocity);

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

            return this.ConstructPathTo(closestToGoal, PathType.ClosestApproach, maximumVelocity);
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
