using System;
using System.Collections.Generic;
using NUnit.Framework;
using Roy_T.AStar.Graphs;
using Roy_T.AStar.Grids;
using Roy_T.AStar.Paths;
using Roy_T.AStar.Primitives;

namespace Roy_T.AStar.Tests.Paths
{
    public sealed class GridStepsTests
    {
        private static readonly Velocity Speed = Velocity.FromMetersPerSecond(1);

        [TestCase(true, false)]
        [TestCase(false, true)]
        [TestCase(true, true)]
        public void ShouldExpectRealTime__NothingInTheWay(bool lateral, bool diagonal)
        {
            var grid = CreateGrid(new GridSize(8, 6), new Size(Distance.FromMeters(10), Distance.FromMeters(8)), lateral, diagonal);
            var start = grid.GetNode(new GridPosition(2, 1));
            var steps = GridSteps.Find(grid);
            var pathFinder = new PathFinder();

            foreach (var goal in grid.GetAllNodes())
            {
                var path = pathFinder.FindPath(start, goal, Speed);
                if (path.Type == PathType.Complete)
                {
                    Assert.That(steps.StartSearch(start, goal, Speed), Is.True);
                    Assert.That(steps.GetExpectedTime(start), Is.EqualTo(path.Duration.Seconds).Within(0.001));
                }
            }
        }

        [Test]
        public void ShouldNotCountSteps__OtherConnections()
        {
            var cellSize = new Size(Distance.FromMeters(1), Distance.FromMeters(1));

            var withJump = CreateGrid(new GridSize(4, 4), cellSize, true, true);
            withJump.AddEdge(new GridPosition(0, 0), new GridPosition(2, 0), Speed);
            Assert.That(GridSteps.Find(withJump), Is.Null);

            var withExit = CreateGrid(new GridSize(4, 4), cellSize, true, true);
            ((Node)withExit.GetNode(new GridPosition(0, 1))).Connect(new Node(new Position(-1, 1)), Speed);
            Assert.That(GridSteps.Find(withExit), Is.Null);

            // This edge takes less time than its distance and velocity say
            var withCustomEdge = CreateGrid(new GridSize(4, 4), cellSize, true, true);
            var start = withCustomEdge.GetNode(new GridPosition(0, 0));
            start.Outgoing.Add(new CustomEdge(start, withCustomEdge.GetNode(new GridPosition(1, 0))));
            Assert.That(GridSteps.Find(withCustomEdge), Is.Null);

            var node = new Node(Position.Zero);
            var other = new Node(new Position(1, 0));
            node.Connect(other, Speed);
            Assert.That(GridSteps.Find(Grid.CreateGridFrom2DArrayOfNodes(new Node[,] { { node }, { other }, { node } })), Is.Null);
        }

        [Test]
        public void ShouldFindFastestPath__RandomGrids()
        {
            var random = new Random(5);
            var sizes = new[] { 0.1f, 1.0f, 3.0f, 10.0f };

            for (var i = 0; i < 300; i++)
            {
                var size = new GridSize(random.Next(1, 12), random.Next(1, 12));
                var cellSize = new Size(Distance.FromMeters(sizes[random.Next(4)]), Distance.FromMeters(sizes[random.Next(4)]));
                var kind = random.Next(3);
                var grid = CreateGrid(size, cellSize, kind != 1, kind != 2);
                var pathFinder = new PathFinder(grid);
                Assert.That(GridSteps.Find(grid), Is.Not.Null);

                GridPosition RandomPosition() => new GridPosition(random.Next(size.Columns), random.Next(size.Rows));

                for (var search = 0; search < 5; search++)
                {
                    // It can still be used after these changes
                    grid.DisconnectNode(RandomPosition());
                    foreach (var node in grid.GetAllNodes())
                    {
                        foreach (var edge in node.Outgoing)
                        {
                            edge.TraversalVelocity = Velocity.FromMetersPerSecond(random.Next(1, 10));
                        }
                    }

                    AssertFastestPath(pathFinder, grid.GetNode(RandomPosition()), grid.GetNode(RandomPosition()), random.Next(1, 12));
                }
            }
        }

        [Test]
        public void ShouldFindFastestPath__StepsWithDifferentLengths()
        {
            var random = new Random(6);

            for (var i = 0; i < 300; i++)
            {
                var nodes = new Node[random.Next(2, 8), random.Next(2, 8)];
                for (var x = 0; x < nodes.GetLength(0); x++)
                {
                    for (var y = 0; y < nodes.GetLength(1); y++)
                    {
                        nodes[x, y] = new Node(new Position(x + random.Next(4), y + random.Next(4)));
                    }
                }

                for (var x = 0; x < nodes.GetLength(0); x++)
                {
                    for (var y = 0; y < nodes.GetLength(1); y++)
                    {
                        for (var step = 0; step < 6; step++)
                        {
                            var endX = x + random.Next(-1, 2);
                            var endY = y + random.Next(-1, 2);
                            if ((endX != x || endY != y) && endX >= 0 && endY >= 0 && endX < nodes.GetLength(0) && endY < nodes.GetLength(1))
                            {
                                nodes[x, y].Connect(nodes[endX, endY], Velocity.FromMetersPerSecond(random.Next(1, 4)));
                            }
                        }
                    }
                }

                var grid = Grid.CreateGridFrom2DArrayOfNodes(nodes);
                Assert.That(GridSteps.Find(grid), Is.Not.Null);
                AssertFastestPath(new PathFinder(grid), nodes[0, 0], nodes[nodes.GetLength(0) - 1, nodes.GetLength(1) - 1], 3);
            }
        }

        [Test]
        public void ShouldFindFastestPath__ExtremelySlow()
        {
            // The diagonal steps take longer than fits in a float
            var grid = CreateGrid(new GridSize(3, 2), new Size(Distance.FromMeters(1), Distance.FromMeters(4)), true, true);
            var path = new PathFinder(grid).FindPath(new GridPosition(0, 0), new GridPosition(2, 0), grid, Velocity.FromMetersPerSecond(1e-38f));

            Assert.That(path.Edges.Count, Is.EqualTo(2));
            Assert.That(path.Edges[0].End, Is.SameAs(grid.GetNode(new GridPosition(1, 0))));
        }

        [Test]
        public void ShouldFindFastestPath__InfinitelyFast()
        {
            // The length of the diagonal step does not fit in a float
            var side = Distance.FromMeters(1.4e19f);
            var grid = CreateGrid(new GridSize(2, 2), new Size(side, side), true, true);
            var path = new PathFinder(grid).FindPath(new GridPosition(0, 0), new GridPosition(1, 1), grid, Velocity.FromMetersPerSecond(float.PositiveInfinity));

            Assert.That(path.Type, Is.EqualTo(PathType.Complete));
            Assert.That(path.Edges.Count, Is.EqualTo(2));
        }

        [Test]
        public void ShouldFindFastestPath__StartIsNotInGrid()
        {
            var random = new Random(7);
            var grid = CreateGrid(new GridSize(8, 8), new Size(Distance.FromMeters(1), Distance.FromMeters(1)), true, true);
            var pathFinder = new PathFinder(grid);

            for (var i = 0; i < 100; i++)
            {
                // The start is connected to a few nodes in the grid, also to nodes that are far away
                var start = new Node(new Position(random.Next(-3, 11), random.Next(-3, 0)));
                for (var j = 0; j < 4; j++)
                {
                    start.Connect(grid.GetNode(new GridPosition(random.Next(8), random.Next(8))), Speed);
                }

                AssertFastestPath(pathFinder, start, grid.GetNode(new GridPosition(random.Next(8), random.Next(8))), 1);
            }
        }

        [Test]
        public void ShouldFindFastestPath__StartIsRemovedFromGrid()
        {
            // The start is not in the grid anymore, but it still has a connection that is not a step
            var nodes = new Node[4, 1];
            for (var x = 0; x < 4; x++)
            {
                nodes[x, 0] = new Node(new Position(x, x % 3 == 0 ? 0 : 5));
            }

            var start = nodes[0, 0];
            var goal = nodes[3, 0];
            start.Connect(nodes[1, 0], Speed);
            start.Connect(nodes[2, 0], Velocity.FromMetersPerSecond(0.1f));
            nodes[1, 0].Connect(nodes[2, 0], Speed);
            nodes[2, 0].Connect(goal, Speed);
            start.Connect(goal, Velocity.FromMetersPerSecond(0.3f));

            var grid = Grid.CreateGridFrom2DArrayOfNodes(nodes);
            nodes[0, 0] = null;

            Assert.That(GridSteps.Find(grid), Is.Not.Null);
            Assert.That(GridSteps.Find(grid).StartSearch(start, goal, Speed), Is.False);
            AssertFastestPath(new PathFinder(grid), start, goal, 1);
        }

        [Test]
        public void ShouldFindFastestPath__NodesAreInAnotherGridNow()
        {
            var random = new Random(8);

            for (var i = 0; i < 100; i++)
            {
                var grid = CreateGrid(new GridSize(6, 6), new Size(Distance.FromMeters(1), Distance.FromMeters(1)), true, true);
                var pathFinder = new PathFinder(grid);

                Node RandomNode() => (Node)grid.GetNode(new GridPosition(random.Next(6), random.Next(6)));

                var others = new Node[4, 3];
                for (var x = 0; x < 4; x++)
                {
                    for (var y = 0; y < 3; y++)
                    {
                        // Some of them stay at the same position
                        others[x, y] = random.Next(2) == 0 ? RandomNode() : (Node)grid.GetNode(new GridPosition(x, y));
                    }
                }

                Grid.CreateGridFrom2DArrayOfNodes(others);

                for (var search = 0; search < 5; search++)
                {
                    RandomNode().Outgoing.Clear();
                    AssertFastestPath(pathFinder, RandomNode(), RandomNode(), 1);
                }
            }
        }

        private static Grid CreateGrid(GridSize size, Size cellSize, bool lateral, bool diagonal)
            => lateral && diagonal ? Grid.CreateGridWithLateralAndDiagonalConnections(size, cellSize, Speed)
            : lateral ? Grid.CreateGridWithLateralConnections(size, cellSize, Speed)
            : Grid.CreateGridWithDiagonalConnections(size, cellSize, Speed);

        private static void AssertFastestPath(PathFinder pathFinder, INode start, INode goal, float maximumVelocity)
        {
            var velocity = Velocity.FromMetersPerSecond(maximumVelocity);
            var path = pathFinder.FindPath(start, goal, velocity);

            if (FindTimes(start, velocity).TryGetValue(goal, out var fastest))
            {
                Assert.That(path.Type, Is.EqualTo(PathType.Complete));

                var time = 0.0;
                foreach (var edge in path.Edges)
                {
                    time += PathFinder.TraversalDuration(edge, velocity).Seconds;
                }

                Assert.That(time, Is.EqualTo(fastest).Within(0.000000001));
            }
            else
            {
                Assert.That(path.Type, Is.EqualTo(PathType.ClosestApproach));
            }
        }

        // A slow but simple way to get the fastest times to all nodes
        private static Dictionary<INode, double> FindTimes(INode start, Velocity velocity)
        {
            var times = new Dictionary<INode, double> { [start] = 0.0 };
            var queue = new Queue<INode>();
            queue.Enqueue(start);

            while (queue.Count > 0)
            {
                var node = queue.Dequeue();
                foreach (var edge in node.Outgoing)
                {
                    var time = times[node] + PathFinder.TraversalDuration(edge, velocity).Seconds;
                    if (!times.TryGetValue(edge.End, out var known) || time < known)
                    {
                        times[edge.End] = time;
                        queue.Enqueue(edge.End);
                    }
                }
            }

            return times;
        }

        private sealed class CustomEdge : IEdge
        {
            public CustomEdge(INode start, INode end)
            {
                this.Start = start;
                this.End = end;
            }

            public INode Start { get; }
            public INode End { get; }
            public Distance Distance => Distance.FromMeters(1);
            public Velocity TraversalVelocity { get; set; } = Speed;
            public Duration TraversalDuration => Duration.FromSeconds(0.1f);
        }
    }
}
