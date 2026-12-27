using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using NUnit.Framework;
using Roy_T.AStar.Graphs;
using Roy_T.AStar.Grids;
using Roy_T.AStar.Paths;
using Roy_T.AStar.Primitives;

namespace Roy_T.AStar.Tests
{
    public sealed class PathFinderTests
    {
        private readonly PathFinder PathFinder;

        public PathFinderTests()
        {
            this.PathFinder = new PathFinder();
        }


        [Test]
        public void Issue50()
        {
            var columns = 21;
            var rows = 21;
            var start = new GridPosition(0, 20);
            var end = new GridPosition(16, 2);

            var grid = Grid.CreateGridWithLateralAndDiagonalConnections(new GridSize(columns, rows), new Size(Distance.FromMeters(1), Distance.FromMeters(1)), Velocity.FromMetersPerSecond(1.0f));

            grid.DisconnectNode(new GridPosition(7, 3));
            grid.DisconnectNode(new GridPosition(8, 3));
            grid.DisconnectNode(new GridPosition(9, 3));
            grid.DisconnectNode(new GridPosition(10, 3));
            grid.DisconnectNode(new GridPosition(11, 3));
            grid.DisconnectNode(new GridPosition(12, 3));
            grid.DisconnectNode(new GridPosition(13, 3));
            grid.DisconnectNode(new GridPosition(14, 3));

            grid.DisconnectNode(new GridPosition(14, 4));
            grid.DisconnectNode(new GridPosition(14, 5));
            grid.DisconnectNode(new GridPosition(14, 6));
            grid.DisconnectNode(new GridPosition(14, 7));
            grid.DisconnectNode(new GridPosition(14, 8));
            grid.DisconnectNode(new GridPosition(14, 9));
            grid.DisconnectNode(new GridPosition(14, 10));
            grid.DisconnectNode(new GridPosition(14, 11));
            grid.DisconnectNode(new GridPosition(14, 12));

            var pathA = this.PathFinder.FindPath(start, end, grid);
            Assert.That(pathA.Edges.Count < 32);

            var pathB = this.PathFinder.FindPath(end, start, grid);
            Assert.That(pathB.Edges.Count < 32);
        }

        [Test]
        public void ShouldFindPath__WhenGoalIsLastItemInHeap()
        {
            // S . . # #
            // # . . # #
            // # # . . E
            var grid = Grid.CreateGridWithLateralAndDiagonalConnections(new GridSize(5, 3), new Size(Distance.FromMeters(1), Distance.FromMeters(1)), Velocity.FromMetersPerSecond(1.0f));

            grid.DisconnectNode(new GridPosition(3, 0));
            grid.DisconnectNode(new GridPosition(4, 0));
            grid.DisconnectNode(new GridPosition(0, 1));
            grid.DisconnectNode(new GridPosition(3, 1));
            grid.DisconnectNode(new GridPosition(4, 1));
            grid.DisconnectNode(new GridPosition(0, 2));
            grid.DisconnectNode(new GridPosition(1, 2));

            var path = this.PathFinder.FindPath(new GridPosition(0, 0), new GridPosition(4, 2), grid);

            Assert.That(path.Type, Is.EqualTo(PathType.Complete));
            Assert.That(path.Edges.Count, Is.EqualTo(4));
        }

        [Test]
        public void ShouldFindFastestPath__WhenNodesAreUpdatedDuringSearch()
        {
            // S . . . . .
            // # . . . . .
            // . . . . . .
            // . . . . . .
            // . . # . # .
            // . . . . # E
            var grid = Grid.CreateGridWithLateralAndDiagonalConnections(new GridSize(6, 6), new Size(Distance.FromMeters(1), Distance.FromMeters(1)), Velocity.FromMetersPerSecond(1.0f));

            grid.DisconnectNode(new GridPosition(0, 1));
            grid.DisconnectNode(new GridPosition(2, 4));
            grid.DisconnectNode(new GridPosition(4, 4));
            grid.DisconnectNode(new GridPosition(4, 5));

            var path = this.PathFinder.FindPath(new GridPosition(0, 0), new GridPosition(5, 5), grid);

            // Four diagonal and two straight steps
            Assert.That(path.Type, Is.EqualTo(PathType.Complete));
            Assert.That(path.Edges.Count, Is.EqualTo(6));
            Assert.That(path.Duration.Seconds, Is.EqualTo(7.657f).Within(0.001f));
        }

        [Test]
        public void ShouldFindPath__StartNodeIsEndNode()
        {
            var node = new Node(Position.Zero);
            var path = this.PathFinder.FindPath(node, node, Velocity.FromMetersPerSecond(1));

            Assert.That(path.Type, Is.EqualTo(PathType.Complete));
            Assert.That(path.Edges.Count, Is.EqualTo(0));
            Assert.That(path.Distance, Is.EqualTo(Distance.FromMeters(0)));
            Assert.That(path.Duration, Is.EqualTo(Duration.Zero));
        }

        [Test]
        public void ShouldFindPath__GridWithOneNode()
        {
            var grid = Grid.CreateGridWithLateralConnections(new GridSize(1, 1), new Size(Distance.FromMeters(1), Distance.FromMeters(1)), Velocity.FromMetersPerSecond(1));

            var path = this.PathFinder.FindPath(new GridPosition(0, 0), new GridPosition(0, 0), grid);

            Assert.That(path.Type, Is.EqualTo(PathType.Complete));
            Assert.That(path.Edges.Count, Is.EqualTo(0));
        }

        [Test]
        public void ShouldFindClosestApproach__GridWithoutConnections()
        {
            var grid = Grid.CreateGridWithLateralConnections(new GridSize(2, 1), new Size(Distance.FromMeters(1), Distance.FromMeters(1)), Velocity.FromMetersPerSecond(1));
            grid.DisconnectNode(new GridPosition(1, 0));

            var path = this.PathFinder.FindPath(new GridPosition(0, 0), new GridPosition(1, 0), grid);

            Assert.That(path.Type, Is.EqualTo(PathType.ClosestApproach));
            Assert.That(path.Edges.Count, Is.EqualTo(0));
        }

        [Test]
        public void ShouldFindFastestPath__FastEdgeStartsOutsideGrid()
        {
            // One slow step from A to B, or a detour via C. C is not in the grid
            var nodeA = new Node(new Position(0, 0));
            var nodeB = new Node(new Position(3, 0));
            var nodeC = new Node(new Position(-1, 0));

            nodeA.Connect(nodeB, Velocity.FromMetersPerSecond(1));
            nodeA.Connect(nodeC, Velocity.FromMetersPerSecond(1));
            nodeC.Connect(nodeB, Velocity.FromMetersPerSecond(4));

            var grid = Grid.CreateGridFrom2DArrayOfNodes(new Node[,] { { nodeA }, { nodeB } });
            var path = this.PathFinder.FindPath(new GridPosition(0, 0), new GridPosition(1, 0), grid);

            Assert.That(path.Type, Is.EqualTo(PathType.Complete));
            Assert.That(path.Edges.Count, Is.EqualTo(2));
            Assert.That(path.Duration, Is.EqualTo(Duration.FromSeconds(2)));
        }

        [Test]
        public void ShouldFindFastestPath__NodeIsRemovedFromGrid()
        {
            var nodeA = new Node(new Position(0, 0));
            var nodeB = new Node(new Position(3, 0));
            var nodeC = new Node(new Position(-1, 0));

            nodeA.Connect(nodeB, Velocity.FromMetersPerSecond(1));
            nodeA.Connect(nodeC, Velocity.FromMetersPerSecond(1));
            nodeC.Connect(nodeB, Velocity.FromMetersPerSecond(4));

            var nodes = new Node[,] { { nodeA }, { nodeB }, { nodeC } };
            var grid = Grid.CreateGridFrom2DArrayOfNodes(nodes);
            nodes[2, 0] = null;

            var path = this.PathFinder.FindPath(new GridPosition(0, 0), new GridPosition(1, 0), grid);

            Assert.That(path.Type, Is.EqualTo(PathType.Complete));
            Assert.That(path.Duration, Is.EqualTo(Duration.FromSeconds(2)));
        }

        [Test]
        public void ShouldFindPath_AcyclicGraph()
        {
            var nodeA = new Node(new Position(0, 0));
            var nodeB = new Node(new Position(10, 0));
            var nodeC = new Node(new Position(20, 0));

            nodeA.Connect(nodeB, Velocity.FromMetersPerSecond(1));
            nodeB.Connect(nodeC, Velocity.FromMetersPerSecond(1));

            var path = this.PathFinder.FindPath(nodeA, nodeC, Velocity.FromMetersPerSecond(1));

            Assert.That(path.Type, Is.EqualTo(PathType.Complete));
            Assert.That(path.Edges.Count, Is.EqualTo(2));
            Assert.That(path.Distance, Is.EqualTo(Distance.FromMeters(20)));
            Assert.That(path.Duration, Is.EqualTo(Duration.FromSeconds(20)));
        }

        [TestCase(4, 3)]
        [TestCase(1283, 1281)]
        public void ShouldStay__NextToBlockedGoal(int columns, int goalX)
        {
            var cellSize = new Size(Distance.FromMeters(0.1f), Distance.FromMeters(0.1f));
            var velocity = Velocity.FromMetersPerSecond(1);
            var grid = Grid.CreateGridWithLateralConnections(new GridSize(columns, 2), cellSize, velocity);

            var goal = new GridPosition(goalX, 0);
            grid.DisconnectNode(goal);

            // The cell below the goal is just as close, but not closer
            var path = this.PathFinder.FindPath(new GridPosition(goalX - 1, 0), goal, grid, velocity);

            Assert.That(path.Type, Is.EqualTo(PathType.ClosestApproach));
            Assert.That(path.Edges.Count, Is.EqualTo(0));
        }

        [Test]
        public void ShouldGoToClosestCell__SmallDifference()
        {
            var cellSize = new Size(Distance.FromMeters(1), Distance.FromMeters(1));
            var velocity = Velocity.FromMetersPerSecond(1);
            var grid = Grid.CreateGridWithLateralConnections(new GridSize(100, 100), cellSize, velocity);

            for (var y = 0; y < grid.Rows; y++)
            {
                grid.DisconnectNode(new GridPosition(1, y));
            }

            // 99.005 m from the goal, but the cell below it is at 99 m
            var path = this.PathFinder.FindPath(new GridPosition(0, 0), new GridPosition(99, 1), grid, velocity);

            Assert.That(path.Type, Is.EqualTo(PathType.ClosestApproach));
            Assert.That(path.Edges.Count, Is.EqualTo(1));
        }

        [Test]
        public void ShouldFindPath_CyclicGraph()
        {
            var nodeA = new Node(new Position(0, 0));
            var nodeB = new Node(new Position(10, 0));
            var nodeC = new Node(new Position(20, 0));

            nodeA.Connect(nodeB, Velocity.FromMetersPerSecond(1));
            nodeB.Connect(nodeC, Velocity.FromMetersPerSecond(1));

            nodeB.Connect(nodeA, Velocity.FromMetersPerSecond(1));
            nodeC.Connect(nodeB, Velocity.FromMetersPerSecond(1));

            var path = this.PathFinder.FindPath(nodeA, nodeC, Velocity.FromMetersPerSecond(1));

            Assert.That(path.Type, Is.EqualTo(PathType.Complete));
            Assert.That(path.Edges.Count, Is.EqualTo(2));
            Assert.That(path.Distance, Is.EqualTo(Distance.FromMeters(20)));
            Assert.That(path.Duration, Is.EqualTo(Duration.FromSeconds(20)));
        }

        [Test]
        public void ShouldFindPath__AfterLargeSearch()
        {
            var grid = Grid.CreateGridWithLateralConnections(new GridSize(101, 101), new Size(Distance.FromMeters(1), Distance.FromMeters(1)), Velocity.FromMetersPerSecond(1));
            var unreachable = new Node(new Position(200, 200));

            // Goes through all nodes
            var closest = this.PathFinder.FindPath(grid.GetNode(new GridPosition(0, 0)), unreachable, Velocity.FromMetersPerSecond(1));
            Assert.That(closest.Type, Is.EqualTo(PathType.ClosestApproach));
            Assert.That(closest.Edges.Count, Is.EqualTo(200));

            for (var i = 0; i < 200; i++)
            {
                var path = this.PathFinder.FindPath(new GridPosition(0, 0), new GridPosition(3, 0), grid, Velocity.FromMetersPerSecond(1));
                Assert.That(path.Type, Is.EqualTo(PathType.Complete));
                Assert.That(path.Edges.Count, Is.EqualTo(3));
            }
        }

        [Test]
        public void ShouldFindFastestPath__RandomGrids()
        {
            var random = new Random(3);

            for (var i = 0; i < 300; i++)
            {
                var size = new GridSize(random.Next(1, 12), random.Next(1, 12));
                var cellSize = new Size(Distance.FromMeters(1), Distance.FromMeters(1));
                var grid = random.Next(2) == 0
                    ? Grid.CreateGridWithLateralConnections(size, cellSize, Velocity.FromMetersPerSecond(1))
                    : Grid.CreateGridWithLateralAndDiagonalConnections(size, cellSize, Velocity.FromMetersPerSecond(1));

                GridPosition RandomPosition() => new GridPosition(random.Next(size.Columns), random.Next(size.Rows));

                for (var hole = random.Next(size.Columns * size.Rows / 2); hole > 0; hole--)
                {
                    grid.DisconnectNode(RandomPosition());
                }

                // Also go through a node that is not in the grid
                var outside = new Node(new Position(5, -3));
                ((Node)grid.GetNode(RandomPosition())).Connect(outside, Velocity.FromMetersPerSecond(1));
                outside.Connect(grid.GetNode(RandomPosition()), Velocity.FromMetersPerSecond(1));

                foreach (var node in grid.GetAllNodes())
                {
                    foreach (var edge in node.Outgoing)
                    {
                        edge.TraversalVelocity = Velocity.FromMetersPerSecond(random.Next(1, 10));
                    }
                }

                var start = RandomPosition();
                var goal = RandomPosition();
                var path = this.PathFinder.FindPath(start, goal, grid);

                if (FindDurations(grid.GetNode(start)).TryGetValue(grid.GetNode(goal), out var fastest))
                {
                    Assert.That(path.Type, Is.EqualTo(PathType.Complete));
                    Assert.That(path.Duration.Seconds, Is.EqualTo(fastest).Within(0.001f));
                }
                else
                {
                    Assert.That(path.Type, Is.EqualTo(PathType.ClosestApproach));
                }
            }
        }

        // A slow but simple way to get the fastest durations to all nodes
        private static Dictionary<INode, float> FindDurations(INode start)
        {
            var durations = new Dictionary<INode, float> { [start] = 0.0f };
            var queue = new Queue<INode>();
            queue.Enqueue(start);

            while (queue.Count > 0)
            {
                var node = queue.Dequeue();
                foreach (var edge in node.Outgoing)
                {
                    var duration = durations[node] + edge.TraversalDuration.Seconds;
                    if (!durations.TryGetValue(edge.End, out var known) || duration < known)
                    {
                        durations[edge.End] = duration;
                        queue.Enqueue(edge.End);
                    }
                }
            }

            return durations;
        }

        [Test]
        public void ShouldFindPath__NodeIsInTwoGrids()
        {
            var speed = Velocity.FromMetersPerSecond(1);
            var nodeA = new Node(new Position(0, 0));
            var nodeB = new Node(new Position(1, 0));
            var nodeC = new Node(new Position(2, 0));
            nodeA.Connect(nodeB, speed);
            nodeB.Connect(nodeC, speed);

            var first = Grid.CreateGridFrom2DArrayOfNodes(new Node[,] { { nodeA }, { nodeB }, { nodeC } });
            var second = Grid.CreateGridFrom2DArrayOfNodes(new Node[,] { { nodeB }, { nodeA } });

            for (var i = 0; i < 2; i++)
            {
                Assert.That(this.PathFinder.FindPath(new GridPosition(0, 0), new GridPosition(2, 0), first).Edges.Count, Is.EqualTo(2));
                Assert.That(this.PathFinder.FindPath(new GridPosition(1, 0), new GridPosition(0, 0), second).Edges.Count, Is.EqualTo(1));
            }
        }

        [Test]
        public void ShouldNotKeepOldGraphs()
        {
            var old = this.FindPathInNewGraph();

            // A shorter search, so it doesn't overwrite everything of the previous one
            var node = new Node(Position.Zero);
            this.PathFinder.FindPath(node, node, Velocity.FromMetersPerSecond(1));

            GC.Collect();
            Assert.That(old.IsAlive, Is.False);
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        private WeakReference FindPathInNewGraph()
        {
            var nodeA = new Node(new Position(0, 0));
            var nodeB = new Node(new Position(1, 0));
            var nodeC = new Node(new Position(2, 0));
            nodeA.Connect(nodeB, Velocity.FromMetersPerSecond(1));
            nodeB.Connect(nodeC, Velocity.FromMetersPerSecond(1));

            var path = this.PathFinder.FindPath(nodeA, nodeC, Velocity.FromMetersPerSecond(1));
            Assert.That(path.Type, Is.EqualTo(PathType.Complete));

            return new WeakReference(nodeA);
        }

        [TestCase(true)]
        [TestCase(false)]
        public void ShouldReachGoal__OtherNodeIsEqual(bool goalFirst)
        {
            var velocity = Velocity.FromMetersPerSecond(1);
            var start = new Node(new Position(0, 0));
            var viaA = new Node(new Position(1, 0));
            var viaB = new Node(new Position(1, 0));
            var goal = new EqualNode(new Position(2, 0));

            start.Connect(goalFirst ? viaA : viaB, Velocity.FromMetersPerSecond(0.5f));
            start.Connect(goalFirst ? viaB : viaA, Velocity.FromMetersPerSecond(0.5f));
            start.Connect(new Node(new Position(1, 0)), Velocity.FromMetersPerSecond(0.5f));
            start.Connect(new Node(new Position(1, 0)), velocity);
            viaA.Connect(goal, velocity);
            viaB.Connect(new EqualNode(new Position(2, 0)), velocity);

            var path = this.PathFinder.FindPath(start, goal, velocity);

            Assert.That(path.Type, Is.EqualTo(PathType.Complete));
            Assert.That(path.Edges[1].End, Is.SameAs(goal));
            Assert.That(path.Duration, Is.EqualTo(Duration.FromSeconds(3)));
        }

        [Test]
        public void ShouldUseFastestOfEqualNodes()
        {
            var velocity = Velocity.FromMetersPerSecond(2);
            var start = new Node(new Position(0, 0));
            var slow = new EqualNode(new Position(2, 0));
            var fast = new EqualNode(new Position(2, 0));
            var goal = new Node(new Position(4, 0));

            start.Connect(slow, Velocity.FromMetersPerSecond(1));
            start.Connect(fast, velocity);
            fast.Outgoing.Add(new Edge(fast, goal, velocity));

            var path = this.PathFinder.FindPath(start, goal, velocity);

            Assert.That(path.Type, Is.EqualTo(PathType.Complete));
            Assert.That(path.Edges[0].End, Is.SameAs(fast));
            Assert.That(path.Duration, Is.EqualTo(Duration.FromSeconds(2)));
        }

        [Test]
        public void ShouldFindPath__SamePlaceInTwoGrids()
        {
            var velocity = Velocity.FromMetersPerSecond(1);
            var start = new Node(new Position(0, 0));
            var goal = new Node(new Position(1, 0));
            start.Connect(goal, velocity);

            // Both are in the first column and row of their last grid
            Grid.CreateGridFrom2DArrayOfNodes(new Node[,] { { start } });
            Grid.CreateGridFrom2DArrayOfNodes(new Node[,] { { goal } });

            var path = this.PathFinder.FindPath(start, goal, velocity);

            Assert.That(path.Type, Is.EqualTo(PathType.Complete));
            Assert.That(path.Edges.Count, Is.EqualTo(1));
        }

        private sealed class EqualNode : INode
        {
            public EqualNode(Position position)
            {
                this.Position = position;
            }

            public Position Position { get; }
            public IList<IEdge> Incoming { get; } = new List<IEdge>();
            public IList<IEdge> Outgoing { get; } = new List<IEdge>();

            public override bool Equals(object obj) => obj is EqualNode other && other.Position == this.Position;

            public override int GetHashCode() => this.Position.GetHashCode();
        }

        [Test]
        public void ShouldFindPath_GraphWithDeadEnds()
        {
            var nodeCenter = new Node(new Position(10, 10));
            var nodeLeft = new Node(new Position(0, 10));
            var nodeRight = new Node(new Position(20, 10));
            var nodeAbove = new Node(new Position(10, 0));
            var nodeBelow = new Node(new Position(10, 20));

            nodeCenter.Connect(nodeLeft, Velocity.FromMetersPerSecond(1));
            nodeLeft.Connect(nodeCenter, Velocity.FromMetersPerSecond(1));

            nodeCenter.Connect(nodeRight, Velocity.FromMetersPerSecond(1));
            nodeRight.Connect(nodeCenter, Velocity.FromMetersPerSecond(1));

            nodeCenter.Connect(nodeAbove, Velocity.FromMetersPerSecond(1));
            nodeAbove.Connect(nodeCenter, Velocity.FromMetersPerSecond(1));

            nodeCenter.Connect(nodeBelow, Velocity.FromMetersPerSecond(1));
            nodeBelow.Connect(nodeCenter, Velocity.FromMetersPerSecond(1));

            var path = this.PathFinder.FindPath(nodeLeft, nodeBelow, Velocity.FromMetersPerSecond(1));

            Assert.That(path.Type, Is.EqualTo(PathType.Complete));
            Assert.That(path.Edges.Count, Is.EqualTo(2));
            Assert.That(path.Distance, Is.EqualTo(Distance.FromMeters(20)));
            Assert.That(path.Duration, Is.EqualTo(Duration.FromSeconds(20)));
        }

        [Test]
        public void ShouldUseSpeedOfAgent__AgentIsSlowerThanSpeedLimit()
        {
            var nodeA = new Node(new Position(0, 0));
            var nodeB = new Node(new Position(100, 0));

            nodeA.Connect(nodeB, Velocity.FromMetersPerSecond(50));

            var car = this.PathFinder.FindPath(nodeA, nodeB, Velocity.FromMetersPerSecond(100));
            var bike = this.PathFinder.FindPath(nodeA, nodeB, Velocity.FromMetersPerSecond(25));

            Assert.That(car.Duration, Is.EqualTo(Duration.FromSeconds(2)));
            Assert.That(bike.Duration, Is.EqualTo(Duration.FromSeconds(4)));
        }

        [Test]
        public void ShouldFindFastestPath__AgentIsSlowerThanSpeedLimit()
        {
            // A direct road and a longer but faster road via C
            var nodeA = new Node(new Position(0, 0));
            var nodeB = new Node(new Position(10000, 0));
            var nodeC = new Node(new Position(5000, 5000));

            nodeA.Connect(nodeB, Velocity.FromKilometersPerHour(25));
            nodeA.Connect(nodeC, Velocity.FromKilometersPerHour(100));
            nodeC.Connect(nodeB, Velocity.FromKilometersPerHour(100));

            var car = this.PathFinder.FindPath(nodeA, nodeB, Velocity.FromKilometersPerHour(100));
            var bike = this.PathFinder.FindPath(nodeA, nodeB, Velocity.FromKilometersPerHour(25));

            Assert.That(car.Edges.Count, Is.EqualTo(2));
            Assert.That(bike.Edges.Count, Is.EqualTo(1));
            Assert.That(bike.Duration.Seconds, Is.EqualTo(24 * 60).Within(0.1f));
        }

        [Test]
        public void ShouldUseSpeedLimits__NoSpeedGiven()
        {
            // The fastest edge starts at a node that is not in the grid
            var nodeA = new Node(new Position(0, 0));
            var nodeB = new Node(new Position(2, 0));
            var nodeC = new Node(new Position(1, 0));

            nodeA.Connect(nodeC, Velocity.FromMetersPerSecond(1));
            nodeC.Connect(nodeB, Velocity.FromMetersPerSecond(10));

            var grid = Grid.CreateGridFrom2DArrayOfNodes(new Node[,] { { nodeA }, { nodeB } });
            var path = this.PathFinder.FindPath(new GridPosition(0, 0), new GridPosition(1, 0), grid);

            Assert.That(path.Type, Is.EqualTo(PathType.Complete));
            Assert.That(path.Duration, Is.EqualTo(Duration.FromSeconds(1.1f)));
        }

        [TestCase(0.0f)]
        [TestCase(-1.0f)]
        [TestCase(float.NaN)]
        public void ShouldThrow__InvalidMaximumVelocity(float metersPerSecond)
        {
            var node = new Node(Position.Zero);

            Assert.Throws<ArgumentOutOfRangeException>(() => this.PathFinder.FindPath(node, node, Velocity.FromMetersPerSecond(metersPerSecond)));
        }

        [TestCase(2.0f, 35.0f)]
        [TestCase(1.0f, 40.0f)]
        public void ShouldKeepExtraTimeOfEdge__GateTakes30SecondsToOpen(float metersPerSecond, float expectedSeconds)
        {
            var nodeA = new Node(new Position(0, 0));
            var nodeB = new Node(new Position(10, 0));
            nodeA.Outgoing.Add(new CustomEdge(nodeA, nodeB, Duration.FromSeconds(35)));

            var path = this.PathFinder.FindPath(nodeA, nodeB, Velocity.FromMetersPerSecond(metersPerSecond));

            Assert.That(path.Duration, Is.EqualTo(Duration.FromSeconds(expectedSeconds)));
        }

        [Test]
        public void ShouldUseSpeedOfAgent__EdgeTakesLessTimeThanSpeedLimit()
        {
            var nodeA = new Node(new Position(0, 0));
            var nodeB = new Node(new Position(10, 0));
            nodeA.Outgoing.Add(new CustomEdge(nodeA, nodeB, Duration.FromSeconds(1)));

            var path = this.PathFinder.FindPath(nodeA, nodeB, Velocity.FromMetersPerSecond(1));

            Assert.That(path.Duration, Is.EqualTo(Duration.FromSeconds(10)));
        }

        /// <summary>
        /// 10 meters with a speed limit of 2 m/s, so that normally takes 5 seconds
        /// </summary>
        private sealed class CustomEdge : IEdge
        {
            public CustomEdge(INode start, INode end, Duration traversalDuration)
            {
                this.Start = start;
                this.End = end;
                this.TraversalDuration = traversalDuration;
            }

            public INode Start { get; }
            public INode End { get; }
            public Distance Distance => Distance.FromMeters(10);
            public Velocity TraversalVelocity { get; set; } = Velocity.FromMetersPerSecond(2);
            public Duration TraversalDuration { get; }
        }
    }
}
