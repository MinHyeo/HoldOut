using UnityEngine;
using UnityEngine.Tilemaps;

public class ChunkDecorator : MonoBehaviour
{
    [SerializeField] private Tilemap _decorationTilemap;
    [SerializeField] private TileBase[] _decorationTiles;
    [SerializeField] private Vector2Int _chunkSizeInCells = new(16, 16);
    [SerializeField] private float _spawnChance = 0.05f;

    private void Awake()
    {
        int seed = Mathf.RoundToInt(transform.position.x) * 73856093 ^ Mathf.RoundToInt(transform.position.y) * 19349663;
        var rand = new System.Random(seed);

        for (int x = 0; x < _chunkSizeInCells.x; x++)
        {
            for (int y = 0; y < _chunkSizeInCells.y; y++)
            {
                if (rand.NextDouble() > _spawnChance)
                    continue;

                TileBase tile = _decorationTiles[rand.Next(_decorationTiles.Length)];
                _decorationTilemap.SetTile(new Vector3Int(x, y, 0), tile);
            }
        }
    }
}
