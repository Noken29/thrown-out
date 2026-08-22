using System.Collections.Generic;
using Arena.Cell;
using UnityEngine;

namespace Arena
{
    public class CellMap<T> where T : ICell
    {
        private Dictionary<Vector3Int, T> Cells { get; } = new();

        public void Add(T cell)
        {
            Cells.Add(cell.Position, cell);
        }

        public void Remove(T cell)
        {
            Cells.Remove(cell.Position);
        }
        
        public T TryGet(Vector3Int position)
        {
            return Cells.GetValueOrDefault(position);
        }

        public bool Contains(Vector3Int position)
        {
            return Cells.ContainsKey(position);
        }
    }
}