using UnityEngine;

namespace Arena.Cell
{
    public sealed class ResourceType
    {
        public static readonly ResourceType Metal = new("Metal", 5, Color.burlywood);
        public static readonly ResourceType Echolith = new("Echolith", 20, Color.cadetBlue);

        public string Name { get; }
        public int Density { get; }
        public Color Color { get; }

        private ResourceType(string name, int density, Color color)
        {
            Name = name;
            Density = density;
            Color = color;
        }
    }
}