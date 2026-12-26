using System;
using NUnit.Framework;
using Roy_T.AStar.Graphs;
using Roy_T.AStar.Grids;
using Roy_T.AStar.Primitives;

namespace Roy_T.AStar.Tests
{
    public sealed class VelocityTests
    {
        [TestCase(0.0f)]
        [TestCase(-1.0f)]
        [TestCase(float.NaN)]
        public void ShouldThrow__InvalidTraversalVelocity(float metersPerSecond)
        {
            var velocity = Velocity.FromMetersPerSecond(metersPerSecond);
            var nodeA = new Node(new Position(0, 0));
            var nodeB = new Node(new Position(1, 0));

            Assert.Throws<ArgumentOutOfRangeException>(() => nodeA.Connect(nodeB, velocity));
            Assert.That(nodeA.Outgoing.Count, Is.EqualTo(0));
            Assert.That(nodeB.Incoming.Count, Is.EqualTo(0));

            nodeA.Connect(nodeB, Velocity.FromMetersPerSecond(1));
            Assert.Throws<ArgumentOutOfRangeException>(() => nodeA.Outgoing[0].TraversalVelocity = velocity);
            Assert.That(nodeA.Outgoing[0].TraversalVelocity, Is.EqualTo(Velocity.FromMetersPerSecond(1)));
        }

        [TestCase(0.0f)]
        [TestCase(-1.0f)]
        [TestCase(float.NaN)]
        public void ShouldThrow__InvalidVelocityForGrid(float metersPerSecond)
        {
            var cellSize = new Size(Distance.FromMeters(1), Distance.FromMeters(1));

            Assert.Throws<ArgumentOutOfRangeException>(() => Grid.CreateGridWithLateralConnections(new GridSize(1, 1), cellSize, Velocity.FromMetersPerSecond(metersPerSecond)));
        }
    }
}
