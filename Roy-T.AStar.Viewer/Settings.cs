using Roy_T.AStar.Primitives;

namespace Roy_T.AStar.Viewer
{
    internal static class Settings
    {
        public static readonly Velocity MaxSpeed = Velocity.FromKilometersPerHour(100);
        public static readonly Velocity MinSpeed = Velocity.FromKilometersPerHour(10);
    }
}
