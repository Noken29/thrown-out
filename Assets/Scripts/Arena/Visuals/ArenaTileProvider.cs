using System;
using Arena.Cell;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace Arena.Visuals
{
    [DisallowMultipleComponent]
    public sealed class ArenaTileProvider : MonoBehaviour
    {
        [SerializeField]
        private TileAtlasSlice terrain = new();

        [SerializeField]
        private TileAtlasSlice metal = new();

        [SerializeField]
        private TileAtlasSlice echolith = new();

        private bool isInitialized;

        private void Awake()
        {
            Initialize();
        }

        private void OnValidate()
        {
            terrain?.Validate();
            metal?.Validate();
            echolith?.Validate();
        }

        private void OnDestroy()
        {
            terrain?.Release();
            metal?.Release();
            echolith?.Release();
            isInitialized = false;
        }

        public Tile GetRandomTerrainTile()
        {
            EnsureInitialized();
            return terrain.GetRandomTile();
        }

        public Tile GetRandomResourceTile(ResourceType resourceType)
        {
            EnsureInitialized();
            return GetResourceSlice(resourceType).GetRandomTile();
        }

        public int GetResourceVariantCount(ResourceType resourceType)
        {
            EnsureInitialized();
            return GetResourceSlice(resourceType).ColumnCount;
        }

        public Tile GetResourceTile(
            ResourceType resourceType,
            int variantIndex,
            ResourceRichness richness)
        {
            EnsureInitialized();
            return GetResourceSlice(resourceType).GetTile(
                variantIndex,
                (int)richness);
        }

        private TileAtlasSlice GetResourceSlice(ResourceType resourceType)
        {
            if (resourceType == null)
                throw new ArgumentNullException(nameof(resourceType));

            if (ReferenceEquals(resourceType, ResourceType.Metal))
                return metal;

            if (ReferenceEquals(resourceType, ResourceType.Echolith))
                return echolith;

            throw new ArgumentOutOfRangeException(
                nameof(resourceType),
                resourceType,
                "There is no tile set configured for this resource type.");
        }

        private void EnsureInitialized()
        {
            if (!isInitialized)
                Initialize();
        }

        private void Initialize()
        {
            if (isInitialized)
                return;

            terrain ??= new TileAtlasSlice();
            metal ??= new TileAtlasSlice();
            echolith ??= new TileAtlasSlice();

            terrain.Initialize(Color.gray);
            metal.Initialize(ResourceType.Metal.Color);
            echolith.Initialize(ResourceType.Echolith.Color);
            isInitialized = true;
        }
    }

    [Serializable]
    public sealed class TileAtlasSlice
    {
        [SerializeField]
        private Texture2D texture;

        [Tooltip("Width and height of one tile inside the source texture, in pixels.")]
        [SerializeField]
        private Vector2Int tileSizePixels = new(32, 32);

        [Tooltip("Bottom-left pixel from which atlas slicing begins.")]
        [SerializeField]
        private Vector2Int startPixel;

        [Tooltip("Number of columns and rows to slice. Zero uses all available tiles on that axis.")]
        [SerializeField]
        private Vector2Int gridSizeInTiles;

        [Tooltip("How many source pixels fit into one Unity world unit.")]
        [SerializeField, Min(1f)]
        private float pixelsPerUnit = 32f;

        [NonSerialized]
        private Tile[] cachedTiles;

        [NonSerialized]
        private Texture2D fallbackTexture;

        [NonSerialized]
        private int columnCount;

        [NonSerialized]
        private int rowCount;

        public int ColumnCount => Mathf.Max(1, columnCount);
        public int RowCount => Mathf.Max(1, rowCount);

        public Tile GetRandomTile()
        {
            if (cachedTiles == null || cachedTiles.Length == 0)
                throw new InvalidOperationException("The tile atlas slice has not been initialized.");

            return cachedTiles[UnityEngine.Random.Range(0, cachedTiles.Length)];
        }

        public Tile GetTile(int column, int row)
        {
            if (cachedTiles == null || cachedTiles.Length == 0)
                throw new InvalidOperationException("The tile atlas slice has not been initialized.");

            int safeColumn = Mathf.Clamp(column, 0, ColumnCount - 1);
            int safeRow = Mathf.Clamp(row, 0, RowCount - 1);
            return cachedTiles[safeRow * ColumnCount + safeColumn];
        }

        public void Initialize(Color fallbackColor)
        {
            Release();
            Validate();

            if (texture == null)
            {
                columnCount = 1;
                rowCount = 1;
                cachedTiles = new[] { CreateFallbackTile(fallbackColor) };
                return;
            }

            int availableColumns = (texture.width - startPixel.x) / tileSizePixels.x;
            int availableRows = (texture.height - startPixel.y) / tileSizePixels.y;
            int columns = gridSizeInTiles.x == 0
                ? availableColumns
                : Mathf.Min(gridSizeInTiles.x, availableColumns);
            int rows = gridSizeInTiles.y == 0
                ? availableRows
                : Mathf.Min(gridSizeInTiles.y, availableRows);

            if (columns <= 0 || rows <= 0)
            {
                Debug.LogError(
                    $"Tile atlas '{texture.name}' has no tiles inside the configured slice. " +
                    "Check Start Pixel, Tile Size Pixels and Grid Size In Tiles.");
                columnCount = 1;
                rowCount = 1;
                cachedTiles = new[] { CreateFallbackTile(fallbackColor) };
                return;
            }

            columnCount = columns;
            rowCount = rows;
            cachedTiles = new Tile[columns * rows];
            int index = 0;

            for (int row = 0; row < rows; row++)
            {
                for (int column = 0; column < columns; column++)
                {
                    var rect = new Rect(
                        startPixel.x + column * tileSizePixels.x,
                        startPixel.y + row * tileSizePixels.y,
                        tileSizePixels.x,
                        tileSizePixels.y);

                    cachedTiles[index++] = CreateTile(texture, rect, pixelsPerUnit);
                }
            }
        }

        public void Validate()
        {
            tileSizePixels.x = Mathf.Max(1, tileSizePixels.x);
            tileSizePixels.y = Mathf.Max(1, tileSizePixels.y);
            startPixel.x = Mathf.Max(0, startPixel.x);
            startPixel.y = Mathf.Max(0, startPixel.y);
            gridSizeInTiles.x = Mathf.Max(0, gridSizeInTiles.x);
            gridSizeInTiles.y = Mathf.Max(0, gridSizeInTiles.y);
            pixelsPerUnit = Mathf.Max(1f, pixelsPerUnit);
        }

        public void Release()
        {
            if (cachedTiles != null)
            {
                foreach (Tile tile in cachedTiles)
                {
                    if (tile == null)
                        continue;

                    if (tile.sprite != null)
                        UnityEngine.Object.Destroy(tile.sprite);

                    UnityEngine.Object.Destroy(tile);
                }
            }

            if (fallbackTexture != null)
                UnityEngine.Object.Destroy(fallbackTexture);

            cachedTiles = null;
            fallbackTexture = null;
            columnCount = 0;
            rowCount = 0;
        }

        private Tile CreateFallbackTile(Color color)
        {
            fallbackTexture = new Texture2D(1, 1)
            {
                name = "Generated tile fallback",
                filterMode = FilterMode.Point
            };
            fallbackTexture.SetPixel(0, 0, color);
            fallbackTexture.Apply();

            return CreateTile(
                fallbackTexture,
                new Rect(0, 0, 1, 1),
                1f);
        }

        private static Tile CreateTile(Texture2D source, Rect rect, float sourcePixelsPerUnit)
        {
            Sprite sprite = Sprite.Create(
                source,
                rect,
                new Vector2(0.5f, 0.5f),
                sourcePixelsPerUnit,
                0,
                SpriteMeshType.FullRect);

            var tile = ScriptableObject.CreateInstance<Tile>();
            tile.sprite = sprite;
            tile.flags = TileFlags.None;
            return tile;
        }
    }
}
