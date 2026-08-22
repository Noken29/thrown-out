using System;
using System.Collections.Generic;
using Arena.Cell;
using UnityEngine;
using UnityEngine.Tilemaps;
using Random = UnityEngine.Random;

namespace Arena.Visuals
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(ArenaTileProvider))]
    public sealed class ResourceTilePresenter : MonoBehaviour
    {
        [SerializeField]
        private Tilemap resourceTilemap;

        [SerializeField]
        private ArenaTileProvider tileProvider;

        private readonly Dictionary<ResourceCell, ResourceVisualState> visualStates = new();

        private void Awake()
        {
            if (tileProvider == null)
                tileProvider = GetComponent<ArenaTileProvider>();
        }

        public void Configure(
            Tilemap targetTilemap,
            ArenaTileProvider targetTileProvider)
        {
            resourceTilemap = targetTilemap != null
                ? targetTilemap
                : throw new ArgumentNullException(nameof(targetTilemap));
            tileProvider = targetTileProvider != null
                ? targetTileProvider
                : throw new ArgumentNullException(nameof(targetTileProvider));
        }

        private void OnDestroy()
        {
            foreach (ResourceCell cell in visualStates.Keys)
                cell.AmountChanged -= OnResourceAmountChanged;

            visualStates.Clear();
        }

        public void Present(ResourceCell cell)
        {
            EnsureConfigured();

            if (visualStates.ContainsKey(cell))
                return;

            int variantCount = tileProvider.GetResourceVariantCount(cell.Type);
            var state = new ResourceVisualState(
                Random.Range(0, variantCount),
                Random.Range(0, 4));

            visualStates.Add(cell, state);
            cell.AmountChanged += OnResourceAmountChanged;
            Refresh(cell, state);
        }

        public void Remove(ResourceCell cell)
        {
            EnsureConfigured();
            cell.AmountChanged -= OnResourceAmountChanged;
            visualStates.Remove(cell);
            resourceTilemap.SetTile(cell.Position, null);
            resourceTilemap.SetTransformMatrix(cell.Position, Matrix4x4.identity);
        }

        private void OnResourceAmountChanged(ResourceCell cell)
        {
            if (visualStates.TryGetValue(cell, out ResourceVisualState state))
                Refresh(cell, state);
        }

        private void Refresh(ResourceCell cell, ResourceVisualState state)
        {
            EnsureConfigured();

            if (cell.IsDepleted)
            {
                resourceTilemap.SetTile(cell.Position, null);
                return;
            }

            if (state.HasRichness && state.Richness == cell.Richness)
                return;

            Tile tile = tileProvider.GetResourceTile(
                cell.Type,
                state.VariantIndex,
                cell.Richness);

            resourceTilemap.SetTile(cell.Position, tile);
            resourceTilemap.SetTransformMatrix(
                cell.Position,
                Matrix4x4.Rotate(
                    Quaternion.Euler(0f, 0f, state.QuarterTurns * 90f)));

            state.Richness = cell.Richness;
            state.HasRichness = true;
        }

        private void EnsureConfigured()
        {
            if (resourceTilemap == null)
            {
                throw new InvalidOperationException(
                    "ResourceTilePresenter needs a resource Tilemap. " +
                    "Configure it from ArenaController before presenting resources.");
            }

            if (tileProvider == null)
            {
                throw new InvalidOperationException(
                    "ResourceTilePresenter needs an ArenaTileProvider.");
            }
        }

        private sealed class ResourceVisualState
        {
            public int VariantIndex { get; }
            public int QuarterTurns { get; }
            public ResourceRichness Richness { get; set; }
            public bool HasRichness { get; set; }

            public ResourceVisualState(int variantIndex, int quarterTurns)
            {
                VariantIndex = variantIndex;
                QuarterTurns = quarterTurns;
            }
        }
    }
}
