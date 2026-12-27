using Roy_T.AStar.Graphs;

namespace Roy_T.AStar.Paths
{
    /// <summary>
    /// What a search knows about a node. This is a struct, so they can be stored next to each other in an array
    /// </summary>
    internal struct SearchNode
    {
        public INode Node;
        public IEdge CameFrom;

        /// <summary>
        /// In seconds. This is a double, because with floats two paths that are just as fast can get a different time
        /// </summary>
        public double TimeSoFar;

        /// <summary>
        /// In seconds
        /// </summary>
        public double ExpectedRemainingTime;

        /// <summary>
        /// The place in the heap, or -1 if the node is not in the heap
        /// </summary>
        public int HeapIndex;

        /// <summary>
        /// The id of the node that was found before this one, or -1 if this is the first one
        /// </summary>
        public int PreviousId;
    }
}
