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

            var velocity = Velocity.FromMetersPerSecond(1.0f);
            var grid = Grid.CreateGridWithLateralAndDiagonalConnections(new GridSize(columns, rows), new Size(Distance.FromMeters(1), Distance.FromMeters(1)), velocity);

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

            var pathA = this.PathFinder.FindPath(start, end, grid, velocity);
            Assert.That(pathA.Edges.Count < 32);

            var pathB = this.PathFinder.FindPath(end, start, grid, velocity);
            Assert.That(pathB.Edges.Count < 32);
        }

        [Test]
        public void ShouldFindPath__WhenGoalIsLastItemInHeap()
        {
            // S . . # #
            // # . . # #
            // # # . . E
            var velocity = Velocity.FromMetersPerSecond(1.0f);
            var grid = Grid.CreateGridWithLateralAndDiagonalConnections(new GridSize(5, 3), new Size(Distance.FromMeters(1), Distance.FromMeters(1)), velocity);

            grid.DisconnectNode(new GridPosition(3, 0));
            grid.DisconnectNode(new GridPosition(4, 0));
            grid.DisconnectNode(new GridPosition(0, 1));
            grid.DisconnectNode(new GridPosition(3, 1));
            grid.DisconnectNode(new GridPosition(4, 1));
            grid.DisconnectNode(new GridPosition(0, 2));
            grid.DisconnectNode(new GridPosition(1, 2));

            var path = this.PathFinder.FindPath(new GridPosition(0, 0), new GridPosition(4, 2), grid, velocity);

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
            var velocity = Velocity.FromMetersPerSecond(1.0f);
            var grid = Grid.CreateGridWithLateralAndDiagonalConnections(new GridSize(6, 6), new Size(Distance.FromMeters(1), Distance.FromMeters(1)), velocity);

            grid.DisconnectNode(new GridPosition(0, 1));
            grid.DisconnectNode(new GridPosition(2, 4));
            grid.DisconnectNode(new GridPosition(4, 4));
            grid.DisconnectNode(new GridPosition(4, 5));

            var path = this.PathFinder.FindPath(new GridPosition(0, 0), new GridPosition(5, 5), grid, velocity);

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
            var velocity = Velocity.FromMetersPerSecond(1.0f);
            var grid = Grid.CreateGridWithLateralConnections(new GridSize(1, 1), new Size(Distance.FromMeters(1), Distance.FromMeters(1)), velocity);

            var path = this.PathFinder.FindPath(new GridPosition(0, 0), new GridPosition(0, 0), grid, velocity);

            Assert.That(path.Type, Is.EqualTo(PathType.Complete));
            Assert.That(path.Edges.Count, Is.EqualTo(0));
        }

        [Test]
        public void ShouldFindClosestApproach__GridWithoutConnections()
        {
            var velocity = Velocity.FromMetersPerSecond(1.0f);
            var grid = Grid.CreateGridWithLateralConnections(new GridSize(2, 1), new Size(Distance.FromMeters(1), Distance.FromMeters(1)), velocity);
            grid.DisconnectNode(new GridPosition(1, 0));

            var path = this.PathFinder.FindPath(new GridPosition(0, 0), new GridPosition(1, 0), grid, velocity);

            Assert.That(path.Type, Is.EqualTo(PathType.ClosestApproach));
            Assert.That(path.Edges.Count, Is.EqualTo(0));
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
    }
}
