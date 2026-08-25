using System;
using UnityEngine;

namespace Balance
{
    [CreateAssetMenu(
        fileName = ResourceName,
        menuName = "Thrown Out/Game Balance")]
    public sealed class GameBalanceConfig : ScriptableObject
    {
        public const string ResourceName = "GameBalance";

        private static GameBalanceConfig current;

        [SerializeField]
        private CombatBalance combat = new();

        [SerializeField]
        private EconomyBalance economy = new();

        [SerializeField]
        private MiningBalance mining = new();

        [SerializeField]
        private WaveBalance waves = new();

        [SerializeField]
        private ThreatBalance threat = new();

        [SerializeField]
        private ObjectiveBalance objective = new();

        public static GameBalanceConfig Current
        {
            get
            {
                if (current == null)
                    current = Resources.Load<GameBalanceConfig>(ResourceName);

                if (current == null)
                {
                    throw new InvalidOperationException(
                        $"Missing Resources/{ResourceName}.asset. " +
                        $"Create one through Assets/Create/Thrown Out/Game Balance.");
                }

                return current;
            }
        }

        public CombatBalance Combat => combat;
        public EconomyBalance Economy => economy;
        public MiningBalance Mining => mining;
        public WaveBalance Waves => waves;
        public ThreatBalance Threat => threat;
        public ObjectiveBalance Objective => objective;

        [RuntimeInitializeOnLoadMethod(
            RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticState()
        {
            current = null;
        }

        private void OnValidate()
        {
            combat.baseMaxHealth = Mathf.Max(1, combat.baseMaxHealth);
            combat.cannonShellDamage = Mathf.Max(1, combat.cannonShellDamage);
            combat.cannonShellSpeed = Mathf.Max(0.1f, combat.cannonShellSpeed);
            combat.cannonShellLifetime = Mathf.Max(
                0.1f,
                combat.cannonShellLifetime);
            combat.turretVolleysPerSecond = Mathf.Max(
                0.1f,
                combat.turretVolleysPerSecond);
            combat.ammoPerProjectile = Mathf.Max(1, combat.ammoPerProjectile);
            combat.biterMaxHealth = Mathf.Max(1, combat.biterMaxHealth);
            combat.biterDamage = Mathf.Max(1, combat.biterDamage);
            combat.biterAttackInterval = Mathf.Max(
                0.05f,
                combat.biterAttackInterval);
            combat.biterAttackRange = Mathf.Max(
                0.1f,
                combat.biterAttackRange);
            combat.explosiveMaxHealth = Mathf.Max(
                1,
                combat.explosiveMaxHealth);
            combat.explosiveContactDamage = Mathf.Max(
                1,
                combat.explosiveContactDamage);
            combat.explosiveDroneDamage = Mathf.Max(
                1,
                combat.explosiveDroneDamage);

            objective.echolithQuota = Mathf.Max(1, objective.echolithQuota);

            economy.metalStorageCapacity = Mathf.Max(
                0,
                economy.metalStorageCapacity);
            economy.initialMetal = Mathf.Clamp(
                economy.initialMetal,
                0,
                economy.metalStorageCapacity);
            economy.echolithStorageCapacity = Mathf.Max(
                objective.echolithQuota,
                economy.echolithStorageCapacity);
            economy.initialEcholith = Mathf.Clamp(
                economy.initialEcholith,
                0,
                economy.echolithStorageCapacity);
            economy.shellCapacity = Mathf.Max(0, economy.shellCapacity);
            economy.initialShells = Mathf.Clamp(
                economy.initialShells,
                0,
                economy.shellCapacity);
            economy.shellsPerCraft = Mathf.Max(1, economy.shellsPerCraft);
            economy.shellTargetStock = Mathf.Clamp(
                economy.shellTargetStock,
                0,
                economy.shellCapacity);
            economy.maximumActiveDrones = Mathf.Max(
                1,
                economy.maximumActiveDrones);
            economy.baseRepairMetalCost = Mathf.Max(
                0,
                economy.baseRepairMetalCost);
            economy.baseRepairEcholithCost = Mathf.Max(
                0,
                economy.baseRepairEcholithCost);
            economy.baseRepairHealthAmount = Mathf.Max(
                1,
                economy.baseRepairHealthAmount);

            mining.baseMiningPower = Mathf.Max(0f, mining.baseMiningPower);
            mining.droneMiningSpeedDivisor = Mathf.Max(
                1f,
                mining.droneMiningSpeedDivisor);
            mining.droneCargoCapacity = Mathf.Max(
                1,
                mining.droneCargoCapacity);
            mining.resourceAmountPerDroneSlot = Mathf.Max(
                1,
                mining.resourceAmountPerDroneSlot);
            mining.maximumDronesPerVein = Mathf.Max(
                1,
                mining.maximumDronesPerVein);

            waves.maximumWaveInterval = Mathf.Max(
                0.1f,
                waves.maximumWaveInterval);
            waves.minimumWaveInterval = Mathf.Clamp(
                waves.minimumWaveInterval,
                0.1f,
                waves.maximumWaveInterval);
            waves.minimumWaveBudget = Mathf.Max(1, waves.minimumWaveBudget);
            waves.maximumWaveBudget = Mathf.Max(
                waves.minimumWaveBudget,
                waves.maximumWaveBudget);
            waves.minimumEnemiesPerWave = Mathf.Max(
                1,
                waves.minimumEnemiesPerWave);
            waves.maximumEnemiesPerWave = Mathf.Max(
                waves.minimumEnemiesPerWave,
                waves.maximumEnemiesPerWave);

            threat.maximumThreat = Mathf.Max(0.1f, threat.maximumThreat);
            threat.initialTimeThreat = Mathf.Clamp(
                threat.initialTimeThreat,
                0f,
                threat.maximumThreat);
        }
    }

    [Serializable]
    public sealed class CombatBalance
    {
        [Header("Base")]
        [Min(1)] public int baseMaxHealth = 100;

        [Header("Cannon")]
        [Min(1)] public int cannonShellDamage = 3;
        [Min(0.1f)] public float cannonShellSpeed = 12f;
        [Min(0.1f)] public float cannonShellLifetime = 5f;
        [Min(0.1f)] public float turretVolleysPerSecond = 5f;
        [Min(1)] public int ammoPerProjectile = 1;

        [Header("Biter")]
        [Min(1)] public int biterMaxHealth = 12;
        [Min(0f)] public float biterMoveSpeed = 4.3f;
        [Min(1)] public int biterDamage = 2;
        [Min(0.05f)] public float biterAttackInterval = 0.75f;
        [Min(0.1f)] public float biterAttackRange = 1.5f;

        [Header("Explosive enemy")]
        [Min(1)] public int explosiveMaxHealth = 9;
        [Min(0f)] public float explosiveMoveSpeed = 4.3f;
        [Min(1)] public int explosiveContactDamage = 18;

        [Header("Drones")]
        [Min(1)] public int miningDroneMaxHealth = 6;
        [Min(1)] public int explosiveDroneMaxHealth = 1;
        [Min(1)] public int explosiveDroneDamage = 18;
    }

    [Serializable]
    public sealed class EconomyBalance
    {
        [Header("Base storage")]
        [Min(0)] public int metalStorageCapacity = 200;
        [Min(0)] public int initialMetal = 0;
        [Min(0)] public int echolithStorageCapacity = 150;
        [Min(0)] public int initialEcholith = 0;

        [Header("Cannon shells")]
        [Min(0)] public int shellCapacity = 40;
        [Min(0)] public int initialShells = 20;
        [Min(0)] public int shellMetalCost = 1;
        [Min(1)] public int shellsPerCraft = 1;
        [Min(0.05f)] public float shellCraftDuration = 0.2f;
        [Min(0)] public int shellTargetStock = 40;

        [Header("Drone bay")]
        [Min(1)] public int maximumActiveDrones = 10;

        [Header("Mining drone")]
        [Min(0)] public int miningDroneMetalCost = 12;
        [Min(0)] public int miningDroneEcholithCost = 0;
        [Min(0.1f)] public float miningDroneProductionDuration = 4f;

        [Header("Explosive drone")]
        [Min(0)] public int explosiveDroneMetalCost = 4;
        [Min(0)] public int explosiveDroneEcholithCost = 1;
        [Min(0.1f)] public float explosiveDroneProductionDuration = 2.5f;

        [Header("Base repair")]
        [Min(0)] public int baseRepairMetalCost = 50;
        [Min(0)] public int baseRepairEcholithCost = 10;
        [Min(1)] public int baseRepairHealthAmount = 10;
    }

    [Serializable]
    public sealed class MiningBalance
    {
        [Header("Extraction")]
        [Min(0f)] public float baseMiningPower = 30f;
        [Tooltip("A drone mines this many times slower than the mobile base.")]
        [Min(1f)] public float droneMiningSpeedDivisor = 3f;
        [Min(1)] public int droneCargoCapacity = 15;

        public float DroneMiningPower =>
            baseMiningPower / Mathf.Max(1f, droneMiningSpeedDivisor);

        [Header("Resource resistance")]
        [Min(1)] public int metalDensity = 5;
        [Min(1)] public int echolithDensity = 20;

        [Header("Vibration")]
        [Min(0f)] public float metalNoiseMultiplier = 1f;
        [Min(0f)] public float echolithNoiseMultiplier = 3f;
        [Min(0f)] public float noisePerMiningPower = 0.15f;

        [Header("Drone slots in a vein")]
        [Tooltip("One slot is opened for each group of this much remaining ore.")]
        [Min(1)] public int resourceAmountPerDroneSlot = 8;
        [Min(1)] public int maximumDronesPerVein = 4;
    }

    [Serializable]
    public sealed class WaveBalance
    {
        [Header("Pacing")]
        [Min(0f)] public float initialWaveDelay = 20f;
        [Min(0.1f)] public float maximumWaveInterval = 22f;
        [Min(0.1f)] public float minimumWaveInterval = 11f;

        [Header("Growth")]
        [Min(1)] public int minimumWaveBudget = 8;
        [Min(1)] public int maximumWaveBudget = 75;
        [Min(1)] public int minimumEnemiesPerWave = 6;
        [Min(1)] public int maximumEnemiesPerWave = 30;

        [Header("Formation")]
        [Range(0f, 22.5f)] public float spawnArcHalfAngle = 10f;
        [Min(0f)] public float spawnSpacing = 0.45f;
        [Min(0f)] public float flankDelay = 1.5f;
        [Min(0f)] public float reinforcementDelay = 4f;

        [Header("Biter composition")]
        [Min(1)] public int biterCost = 1;
        [Min(0.01f)] public float biterWeight = 100f;
        [Min(0f)] public float biterMinimumThreat = 0f;

        [Header("Explosive composition")]
        [Min(1)] public int explosiveCost = 6;
        [Min(0.01f)] public float explosiveWeight = 18f;
        [Min(0f)] public float explosiveMinimumThreat = 12f;
    }

    [Serializable]
    public sealed class ThreatBalance
    {
        [Min(0f)] public float initialTimeThreat = 0f;
        [Min(0f)] public float timeThreatPerSecond = 0.1f;
        [Min(0f)] public float noiseThreatMultiplier = 1f;
        [Min(0f)] public float noiseRiseSpeed = 5f;
        [Min(0f)] public float noiseFallSpeed = 12f;
        [Min(0.1f)] public float maximumThreat = 100f;
    }

    [Serializable]
    public sealed class ObjectiveBalance
    {
        [Min(1)] public int echolithQuota = 150;
    }
}
