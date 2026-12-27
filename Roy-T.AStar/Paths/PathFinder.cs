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
        private readonly GridSteps GridSteps;

        public PathFinder()
        {
            this.Nodes = new SearchNodes();
            this.Interesting = new SearchHeap(this.Nodes);
        }

        /// <summary>
        /// Finds paths in this grid a lot faster if there is not much in the way, because it counts the steps to the goal
        /// instead of using a straight line. That only works if every node is only connected to the nodes next to it, otherwise
        /// this is the same as a normal PathFinder. This looks at all connections in the grid once. After that you can change
        /// velocities, remove connections and put those back. Create a new PathFinder if you add other connections,
        /// replace nodes or put them in another grid.
        /// </summary>
        public PathFinder(Grid grid)
            : this()
        {
            this.GridSteps = GridSteps.Find(grid);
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

            var countSteps = this.GridSteps != null && this.GridSteps.StartSearch(start, goal, maximumVelocity);

            var closestToGoal = this.Nodes.GetId(start);
            var closestDistance = DistanceBetween(start.Position, goal.Position);
            this.AddNode(closestToGoal, start, null, 0.0, goal, maximumVelocity, countSteps);

            while (this.Interesting.Count > 0)
            {
                var id = this.Interesting.Extract();
                var node = this.Nodes[id].Node;
                if (node == goal)
                {
                    return this.ConstructPathTo(id, PathType.Complete, maximumVelocity);
                }

                var distance = DistanceBetween(node.Position, goal.Position);
                if (distance < closestDistance)
                {
                    closestToGoal = id;
                    closestDistance = distance;
                }

                var timeSoFar = this.Nodes[id].TimeSoFar;
                var outgoing = node.Outgoing;

                // A foreach would create a new enumerator for every node
                for (var i = 0; i < outgoing.Count; i++)
                {
                    var edge = outgoing[i];
                    var oppositeNode = edge.End;
                    var oppositeId = this.Nodes.GetId(oppositeNode);
                    var costSoFar = timeSoFar + TraversalDuration(edge, maximumVelocity).Seconds;

                    if (this.Nodes.IsFound(oppositeId))
                    {
                        this.UpdateNode(oppositeId, oppositeNode, edge, costSoFar);
                    }
                    else
                    {
                        this.AddNode(oppositeId, oppositeNode, edge, costSoFar, goal, maximumVelocity, countSteps);
                    }
                }
            }

            return this.ConstructPathTo(closestToGoal, PathType.ClosestApproach, maximumVelocity);
        }

        private static double DistanceBetween(Position a, Position b)
        {
            var x = (double)a.X - b.X;
            var y = (double)a.Y - b.Y;

            return Math.Sqrt((x * x) + (y * y));
        }

        private void AddNode(int id, INode node, IEdge cameFrom, double timeSoFar, INode goal, Velocity maximumVelocity, bool countSteps)
        {
            var expectedRemainingTime = countSteps
                ? this.GridSteps.GetExpectedTime(node)
                : ExpectedDuration(node, goal, maximumVelocity).Seconds;

            var searchNode = new SearchNode
            {
                Node = node,
                CameFrom = cameFrom,
                TimeSoFar = timeSoFar,
                ExpectedRemainingTime = expectedRemainingTime,
                HeapIndex = -1
            };

            this.Nodes.Add(id, searchNode);
            this.Interesting.InsertOrMoveUp(id, timeSoFar + expectedRemainingTime, expectedRemainingTime);
        }

        private void UpdateNode(int id, INode node, IEdge cameFrom, double timeSoFar)
        {
            ref var searchNode = ref this.Nodes[id];
            if (searchNode.TimeSoFar > timeSoFar)
            {
                // Can be another object if a custom INode has its own Equals
                searchNode.Node = node;
                searchNode.CameFrom = cameFrom;
                searchNode.TimeSoFar = timeSoFar;
                this.Interesting.InsertOrMoveUp(id, timeSoFar + searchNode.ExpectedRemainingTime, searchNode.ExpectedRemainingTime);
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
