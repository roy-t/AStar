using System.Collections.Generic;
using Roy_T.AStar.Graphs;
using Roy_T.AStar.Primitives;

namespace Roy_T.AStar.Paths
{
    public sealed class Path
    {
        public Path(PathType type, IReadOnlyList<IEdge> edges)
            : this(type, edges, null)
        {
        }

        internal Path(PathType type, IReadOnlyList<IEdge> edges, Velocity? agentVelocity)
        {
            this.Type = type;
            this.Edges = edges;

            for (var i = 0; i < this.Edges.Count; i++)
            {
                this.Duration += PathFinder.TraversalDuration(this.Edges[i], agentVelocity);
                this.Distance += this.Edges[i].Distance;
            }
        }

        public PathType Type { get; }

        public Duration Duration { get; }

        public IReadOnlyList<IEdge> Edges { get; }
        public Distance Distance { get; }
    }
}
