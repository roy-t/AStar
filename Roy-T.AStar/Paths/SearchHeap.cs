using System;
using Roy_T.AStar.Primitives;

namespace Roy_T.AStar.Paths
{
    /// <summary>
    /// A min heap where every item has up to four children. That makes it less deep than a binary heap.
    /// The nodes know their place in it, so a node with a faster path can move up without searching for it.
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
        public void InsertOrMoveUp(int id, Duration expectedTotalTime)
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

            while (index > 0)
            {
                var parentIndex = (index - 1) / Children;
                if (!(expectedTotalTime < this.Items[parentIndex].ExpectedTotalTime))
                {
                    break;
                }

                this.Place(this.Items[parentIndex], index);
                index = parentIndex;
            }

            this.Place(new Item(id, expectedTotalTime), index);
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
                    if (this.Items[child].ExpectedTotalTime < this.Items[best].ExpectedTotalTime)
                    {
                        best = child;
                    }
                }

                if (!(this.Items[best].ExpectedTotalTime < item.ExpectedTotalTime))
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

        private struct Item
        {
            public Item(int id, Duration expectedTotalTime)
            {
                this.Id = id;
                this.ExpectedTotalTime = expectedTotalTime;
            }

            public int Id { get; }
            public Duration ExpectedTotalTime { get; }
        }
    }
}
