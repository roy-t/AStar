using System.Collections.Generic;

namespace Roy_T.AStar.Serialization
{
    public class NodeDto
    {
        public PositionDto Position { get; set; }
        public GridPositionDto GridPosition { get; set; }

        /// <summary>
        /// Only in grids that were saved by older versions, OutGoingEdges already has all connections
        /// </summary>
        public List<EdgeDto> IncomingEdges { get; set; }

        public List<EdgeDto> OutGoingEdges { get; set; }
    }
}
