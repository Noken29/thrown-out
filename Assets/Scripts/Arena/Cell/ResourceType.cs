using System;
using Balance;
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
            MiningBalance mining = GameBalanceConfig.Current.Mining;

            return type switch
            {
                ResourceType.Metal => Mathf.Max(1, mining.metalDensity),
                ResourceType.Echolith => Mathf.Max(1, mining.echolithDensity),
                _ => throw Unknown(type)
            };
        }

        public static float GetNoiseMultiplier(this ResourceType type)
        {
            MiningBalance mining = GameBalanceConfig.Current.Mining;

            return type switch
            {
                ResourceType.Metal =>
                    Mathf.Max(0f, mining.metalNoiseMultiplier),
                ResourceType.Echolith =>
                    Mathf.Max(0f, mining.echolithNoiseMultiplier),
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
