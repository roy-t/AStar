using System.Collections.ObjectModel;

namespace Roy_T.AStar.Serialization
{
    public class NodeDto
    {
        public PositionDto Position { get; set; }
        public GridPositionDto GridPosition { get; set; }
        public Collection<EdgeDto> OutGoingEdges { get; } = new Collection<EdgeDto>();
    }
}
