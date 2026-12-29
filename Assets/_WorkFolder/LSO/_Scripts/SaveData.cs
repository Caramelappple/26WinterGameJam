using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public struct BuildingSave
{
    public string Name;
    public Vector2Int Cell;
    public float Yaw;
    public int Price;
}

[Serializable]
public sealed class SaveData
{
    public int Version;

    public int Stage;
    //넓힐 때마다 뽑은 시드. 같은 순서로 다시 만들면 같은 섬이 된다
    public List<int> Seeds = new();

    public int Wave;
    public int ClearedWaves;
    public List<RaidDirection> Lineup = new();
    public List<RaidDirection> Directions = new();
    public RaidDirection BalloonDirection;

    public int Coins;
    public float Health;
    //시너지 연결이 지은 순서를 따라서 순서를 그대로 담는다
    public List<BuildingSave> Buildings = new();
}
