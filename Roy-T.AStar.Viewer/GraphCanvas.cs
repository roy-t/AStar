using System.Windows;
using System.Windows.Controls;

namespace Roy_T.AStar.Viewer
{
    /// <summary>
    /// A canvas that is as large as what is on it, so a ScrollViewer knows how far it can scroll
    /// </summary>
    internal sealed class GraphCanvas : Canvas
    {
        protected override Size MeasureOverride(Size constraint)
        {
            base.MeasureOverride(constraint);
            var size = new Size();
            foreach (UIElement child in this.InternalChildren)
            {
                if (GetLeft(child) > size.Width)
                {
                    size.Width = GetLeft(child);
                }

                if (GetTop(child) > size.Height)
                {
                    size.Height = GetTop(child);
                }
            }

            return size;
        }
    }
}
