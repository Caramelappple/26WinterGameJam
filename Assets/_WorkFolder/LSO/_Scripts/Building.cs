using UnityEngine;

public sealed class Building : MonoBehaviour
{
    public BuildingSO Source { get; private set; }
    public IslandTile Tile { get; private set; }
    public int Price { get; private set; }

    public void Initialize(BuildingSO source, IslandTile tile, int price)
    {
        Source = source;
        Tile = tile;
        Price = price;
    }
}
