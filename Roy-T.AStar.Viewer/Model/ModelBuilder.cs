using System;
using System.Collections.Generic;
using ReactiveUI;
using Roy_T.AStar.Grids;
using Roy_T.AStar.Primitives;

namespace Roy_T.AStar.Viewer.Model
{
    internal sealed class ModelBuilder
    {
        private const float NodeSpacing = 100.0f;

        public static IEnumerable<ReactiveObject> BuildModel(Grid grid, Action<NodeModel> leftClick, Action<NodeModel> rightClick)
        {
            var models = new List<ReactiveObject>();
            var scale = GetScale(grid);

            for (var x = 0; x < grid.Columns; x++)
            {
                for (var y = 0; y < grid.Rows; y++)
                {
                    var gridPosition = new GridPosition(x, y);

                    var node = grid.GetNode(gridPosition);

                    if (node.Outgoing.Count > 0)
                    {

                        var nodeModel = new NodeModel(node, gridPosition, scale);
                        nodeModel.LeftClickCommand = ReactiveCommand.Create(() => leftClick(nodeModel));
                        nodeModel.RightClickCommand = ReactiveCommand.Create(() => rightClick(nodeModel));

                        models.Add(nodeModel);

                        foreach (var edge in node.Outgoing)
                        {
                            var edgeModel = new EdgeModel(edge, scale);
                            models.Add(edgeModel);
                        }
                    }
                }
            }

            return models;
        }

        // Only for grids with the layout of Grid.CreateNodes, a grid with another layout keeps its positions
        private static float GetScale(Grid grid)
        {
            var dx = grid.Columns > 1 ? grid.GetNode(new GridPosition(1, 0)).Position.X : 0.0f;
            var dy = grid.Rows > 1 ? grid.GetNode(new GridPosition(0, 1)).Position.Y : 0.0f;
            var step = grid.Columns == 1 ? dy : grid.Rows == 1 ? dx : Math.Min(dx, dy);
            var scale = NodeSpacing / step;

            if (!(scale > 0.0f) || !float.IsFinite(scale) || scale == 1.0f)
            {
                return 1.0f;
            }

            for (var x = 0; x < grid.Columns; x++)
            {
                for (var y = 0; y < grid.Rows; y++)
                {
                    var p = grid.GetNode(new GridPosition(x, y)).Position;
                    if (p.X != x * dx || p.Y != y * dy ||
                        !float.IsFinite(p.X * scale) || !float.IsFinite(p.Y * scale))
                    {
                        return 1.0f;
                    }
                }
            }

            return scale;
        }
    }
}
