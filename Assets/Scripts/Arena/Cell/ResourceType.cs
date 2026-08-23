using UnityEngine;

namespace Arena.Cell
{
    public sealed class ResourceType
    {
        public static readonly ResourceType Metal = new("Metal", 5, 1f, Color.burlywood);
        public static readonly ResourceType Echolith = new("Echolith", 20, 3f, Color.cadetBlue);

        public string Name { get; }
        public int Density { get; }
        public float NoiseMultiplier { get; }
        public Color Color { get; }

        private ResourceType(
            string name,
            int density,
            float noiseMultiplier,
            Color color)
        {
            Name = name;
            Density = density;
            NoiseMultiplier = noiseMultiplier;
            Color = color;
        }
    }
}
