using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;

public class MapStreamer : MonoBehaviour
{
    [SerializeField] private Transform _target;
    [SerializeField] private int _chunkSize = 16;
    [SerializeField] private int _viewRadius = 2;

    private readonly Dictionary<Vector2Int, AsyncOperationHandle<GameObject>> _loaded = new();
    private Vector2Int _lastCenter = new(int.MinValue, int.MinValue);

    private void Update()
    {
        Vector2Int center = WorldToChunk(_target.position);
        if (center == _lastCenter)
            return;

        _lastCenter = center;
        RefreshChunks(center);
    }

    private Vector2Int WorldToChunk(Vector3 pos)
    {
        return new(Mathf.FloorToInt(pos.x / _chunkSize), Mathf.FloorToInt(pos.y / _chunkSize));
    }
        

    private void RefreshChunks(Vector2Int center)
    {
        var needed = new HashSet<Vector2Int>();
        for (int x = -_viewRadius; x <= _viewRadius; x++)
        {
            for (int y = -_viewRadius; y <= _viewRadius; y++)
            {
                needed.Add(center + new Vector2Int(x, y));
            }
        }     

        foreach (var coord in new List<Vector2Int>(_loaded.Keys))
        {
            if (!needed.Contains(coord))
            {
                UnloadChunk(coord);
            }
        }

        foreach (var coord in needed)
        {
            if (!_loaded.ContainsKey(coord))
            {
                LoadChunkAsync(coord);
            }
        }        
    }

    private async void LoadChunkAsync(Vector2Int coord)
    {
        string chunkId = "MapChunk_0";
        Vector3 position = new(coord.x * _chunkSize, coord.y * _chunkSize, 0f);

        var handle = Addressables.InstantiateAsync(chunkId, position, Quaternion.identity);
        _loaded[coord] = handle;
        await handle.Task;
    }

    private void UnloadChunk(Vector2Int coord)
    {
        if (_loaded.TryGetValue(coord, out var handle))
        {
            Addressables.ReleaseInstance(handle);
            _loaded.Remove(coord);
        }
    }
}
