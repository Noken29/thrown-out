using System.Collections.Generic;
using Arena.Cell;
using UnityEngine;

namespace Arena
{
    public sealed class CellMap<T> where T : class, ICell
    {
        private readonly Dictionary<Vector3Int, T> cells = new();

        public int Count => cells.Count;
        public IEnumerable<T> Values => cells.Values;

        public void Add(T cell)
        {
            cells.Add(cell.Position, cell);
        }

        public void Remove(T cell)
        {
            if (cell != null)
                cells.Remove(cell.Position);
        }

        public T TryGet(Vector3Int position)
        {
            return cells.GetValueOrDefault(position);
        }

        public bool Contains(Vector3Int position)
        {
            return cells.ContainsKey(position);
        }

        public void Clear()
        {
            cells.Clear();
        }
    }
}
