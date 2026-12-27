using System;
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
