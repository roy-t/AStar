using System;
using Roy_T.AStar.Primitives;

namespace Roy_T.AStar.Graphs
{
    public sealed class Edge : IEdge
    {
        private Velocity traversalVelocity;

        public Edge(INode start, INode end, Velocity traversalVelocity)
        {
            if (start == null)
            {
                throw new ArgumentNullException(nameof(start));
            }

            if (end == null)
            {
                throw new ArgumentNullException(nameof(end));
            }

            this.Start = start;
            this.End = end;

            this.Distance = Distance.BeweenPositions(start.Position, end.Position);
            this.TraversalVelocity = traversalVelocity;
        }

        public Velocity TraversalVelocity
        {
            get => this.traversalVelocity;
            set
            {
                if (!(value.MetersPerSecond > 0.0f))
                {
                    throw new ArgumentOutOfRangeException(
                        nameof(value), $"{nameof(this.TraversalVelocity)} is {value} but should be > 0.0 m/s");
                }

                this.traversalVelocity = value;
                this.TraversalDuration = this.Distance / value;
            }
        }

        public Duration TraversalDuration { get; private set; }

        public Distance Distance { get; }

        public INode Start { get; }
        public INode End { get; }

        public override string ToString() => $"{this.Start} -> {this.End} @ {this.TraversalVelocity}";
    }
}
