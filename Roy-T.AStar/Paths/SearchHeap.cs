using System;

namespace Roy_T.AStar.Paths
{
    /// <summary>
    /// A min heap where every item has up to four children. That makes it less deep than a binary heap.
    /// The nodes know their place in it, so a node with a faster path can move up without searching for it.
    /// If two nodes have the same expected total time, the one with the least time left comes first.
    /// </summary>
    internal sealed class SearchHeap
    {
        private const int Children = 4;

        private readonly SearchNodes Nodes;

        private Item[] Items;

        public SearchHeap(SearchNodes nodes)
        {
            this.Nodes = nodes;
            this.Items = new Item[64];
        }

        public int Count { get; private set; }

        public void Clear() => this.Count = 0;

        /// <summary>
        /// Adds the node, or moves it up if it is in the heap already
        /// </summary>
        public void InsertOrMoveUp(int id, double expectedTotalTime, double expectedRemainingTime)
        {
            var index = this.Nodes[id].HeapIndex;
            if (index < 0)
            {
                if (this.Count == this.Items.Length)
                {
                    Array.Resize(ref this.Items, this.Items.Length * 2);
                }

                index = this.Count++;
            }

            var item = new Item(id, expectedTotalTime, expectedRemainingTime);

            while (index > 0)
            {
                var parentIndex = (index - 1) / Children;
                if (!IsBefore(item, this.Items[parentIndex]))
                {
                    break;
                }

                this.Place(this.Items[parentIndex], index);
                index = parentIndex;
            }

            this.Place(item, index);
        }

        public int Extract()
        {
            var id = this.Items[0].Id;
            this.Nodes[id].HeapIndex = -1;

            this.Count--;
            if (this.Count > 0)
            {
                this.MoveDown(this.Items[this.Count]);
            }

            return id;
        }

        private void MoveDown(Item item)
        {
            var index = 0;

            while (true)
            {
                var firstChild = (index * Children) + 1;
                if (firstChild >= this.Count)
                {
                    break;
                }

                var best = firstChild;
                var end = Math.Min(firstChild + Children, this.Count);
                for (var child = firstChild + 1; child < end; child++)
                {
                    if (IsBefore(this.Items[child], this.Items[best]))
                    {
                        best = child;
                    }
                }

                if (!IsBefore(this.Items[best], item))
                {
                    break;
                }

                this.Place(this.Items[best], index);
                index = best;
            }

            this.Place(item, index);
        }

        private void Place(Item item, int index)
        {
            this.Items[index] = item;
            this.Nodes[item.Id].HeapIndex = index;
        }

        private static bool IsBefore(in Item a, in Item b)
            => a.ExpectedTotalTime < b.ExpectedTotalTime
            || (a.ExpectedTotalTime == b.ExpectedTotalTime && a.ExpectedRemainingTime < b.ExpectedRemainingTime);

        private readonly struct Item
        {
            public Item(int id, double expectedTotalTime, double expectedRemainingTime)
            {
                this.Id = id;
                this.ExpectedTotalTime = expectedTotalTime;
                this.ExpectedRemainingTime = expectedRemainingTime;
            }

            public int Id { get; }
            public double ExpectedTotalTime { get; }
            public double ExpectedRemainingTime { get; }
        }
    }
}
