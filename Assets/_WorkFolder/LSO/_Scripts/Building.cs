using System.Collections.Generic;
using UnityEngine;

public sealed class Building : MonoBehaviour
{
    [Tooltip("따로 움직이는 부분. 나머지는 시작할 때 메시 하나로 합쳐진다")]
    [SerializeField] private Transform[] movingParts = { };

    private readonly List<Mesh> _meshes = new();

    public BuildingSO Source { get; private set; }
    public IslandTile Tile { get; private set; }
    public int Price { get; private set; }

    private void Awake()
    {
        _meshes.Add(MeshMerger.Merge(transform, movingParts));
        foreach (Transform part in movingParts)
            _meshes.Add(MeshMerger.Merge(part, movingParts));
    }

    private void OnDestroy()
    {
        foreach (Mesh mesh in _meshes)
            Destroy(mesh);
    }

    public void Initialize(BuildingSO source, IslandTile tile, int price)
    {
        Source = source;
        Tile = tile;
        Price = price;
    }
}
