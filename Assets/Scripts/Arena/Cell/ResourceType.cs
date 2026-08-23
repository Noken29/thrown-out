using System;
using UnityEngine;

namespace Arena.Cell
{
    public enum ResourceType
    {
        Metal = 0,
        Echolith = 1
    }

    public static class ResourceTypeInfo
    {
        public static string GetDisplayName(this ResourceType type)
        {
            return type switch
            {
                ResourceType.Metal => "Metal",
                ResourceType.Echolith => "Echolith",
                _ => throw Unknown(type)
            };
        }

        public static int GetDensity(this ResourceType type)
        {
            return type switch
            {
                ResourceType.Metal => 5,
                ResourceType.Echolith => 20,
                _ => throw Unknown(type)
            };
        }

        public static float GetNoiseMultiplier(this ResourceType type)
        {
            return type switch
            {
                ResourceType.Metal => 1f,
                ResourceType.Echolith => 3f,
                _ => throw Unknown(type)
            };
        }

        public static Color GetFallbackColor(this ResourceType type)
        {
            return type switch
            {
                ResourceType.Metal => Color.burlywood,
                ResourceType.Echolith => Color.cadetBlue,
                _ => throw Unknown(type)
            };
        }

        private static ArgumentOutOfRangeException Unknown(ResourceType type)
        {
            return new ArgumentOutOfRangeException(
                nameof(type),
                type,
                "Unknown resource type.");
        }
    }
}
