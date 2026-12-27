using System.Collections.ObjectModel;

namespace Roy_T.AStar.Serialization
{
    public class GridDto
    {
        public Collection<Collection<NodeDto>> Nodes { get; } = new Collection<Collection<NodeDto>>();
    }
}
