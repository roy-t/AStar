using System;
using System.Linq;
using NUnit.Framework;
using Roy_T.AStar.Graphs;
using Roy_T.AStar.Paths;
using Roy_T.AStar.Primitives;

namespace Roy_T.AStar.Tests.Paths
{
    public sealed class SearchHeapTests
    {
        private SearchNodes Nodes;
        private SearchHeap Heap;

        [SetUp]
        public void SetUp()
        {
            this.Nodes = new SearchNodes();
            this.Heap = new SearchHeap(this.Nodes);
        }

        [Test]
        public void ShouldSort__RandomInput()
        {
            var random = new Random(1);
            var times = Enumerable.Range(0, 500).Select(_ => (float)random.Next(200)).ToArray();
            this.AddNodes(times);

            for (var id = 0; id < times.Length; id++)
            {
                this.Heap.InsertOrMoveUp(id, times[id], 0.0);
            }

            Assert.That(this.Extract(times), Is.EqualTo(times.OrderBy(t => t)));
        }

        [Test]
        public void ShouldSort__ItemsMoveUp()
        {
            var random = new Random(2);
            var times = Enumerable.Range(0, 500).Select(_ => 1000.0f + random.Next(200)).ToArray();
            this.AddNodes(times);

            for (var id = 0; id < times.Length; id++)
            {
                this.Heap.InsertOrMoveUp(id, times[id], 0.0);

                var faster = random.Next(id + 1);
                times[faster] -= random.Next(100);
                this.Heap.InsertOrMoveUp(faster, times[faster], 0.0);
            }

            Assert.That(this.Heap.Count, Is.EqualTo(times.Length));
            Assert.That(this.Extract(times), Is.EqualTo(times.OrderBy(t => t)));
        }

        [Test]
        public void ShouldSort__ItemsComeBack()
        {
            var random = new Random(3);
            var times = Enumerable.Range(0, 100).Select(_ => 1000.0f + random.Next(200)).ToArray();
            this.AddNodes(times);

            for (var id = 0; id < times.Length; id++)
            {
                this.Heap.InsertOrMoveUp(id, times[id], 0.0);
            }

            for (var i = 0; i < 1000; i++)
            {
                var id = this.Heap.Extract();
                Assert.That(this.Nodes[id].HeapIndex, Is.EqualTo(-1));

                // Give a random one a shorter time, and put the extracted one back
                var other = random.Next(times.Length);
                times[other] -= random.Next(20);
                this.Heap.InsertOrMoveUp(other, times[other], 0.0);
                this.Heap.InsertOrMoveUp(id, times[id], 0.0);
                Assert.That(this.Heap.Count, Is.EqualTo(times.Length));
            }

            Assert.That(this.Extract(times), Is.EqualTo(times.OrderBy(t => t)));
        }

        [Test]
        public void ShouldPreferNodeCloserToGoal__SameTotalTime()
        {
            var remainingTimes = new float[] { 4, 2, 7, 1, 5, 3, 6 };
            this.AddNodes(remainingTimes);

            for (var id = 0; id < remainingTimes.Length; id++)
            {
                this.Heap.InsertOrMoveUp(id, 10.0, remainingTimes[id]);
            }

            Assert.That(this.Extract(remainingTimes), Is.EqualTo(new float[] { 1, 2, 3, 4, 5, 6, 7 }));
        }

        private void AddNodes(float[] times)
        {
            var node = new Node(Position.Zero);
            this.Nodes.StartSearch(node, node);
            for (var id = 0; id < times.Length; id++)
            {
                this.Nodes.Add(id, new SearchNode { HeapIndex = -1 });
            }
        }

        private float[] Extract(float[] times)
        {
            var sorted = new float[this.Heap.Count];
            for (var i = 0; i < sorted.Length; i++)
            {
                var id = this.Heap.Extract();
                Assert.That(this.Nodes[id].HeapIndex, Is.EqualTo(-1));
                sorted[i] = times[id];
            }

            return sorted;
        }
    }
}
