using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using DG.Tweening;
using UnityEngine;

//새 땅이 바닷속에서 솟아올라 섬에 붙는다
public sealed class IslandLift : MonoBehaviour
{
    private const float Depth = 6f;
    private const float ShakeSpeed = 22f;
    private const float WaterLine = 0.2f;
    private const int SprayTries = 12;

    [Header("연결")]
    [SerializeField] private Island island;
    [SerializeField] private BuildController controller;
    [SerializeField] private Canvas hud;

    [Header("연출")]
    [SerializeField] private ParticleSystem spray;
    [SerializeField] private float riseTime = 4f;
    [SerializeField] private float shake = 0.05f;
    [SerializeField] private float cameraShake = 0.12f;
    [Tooltip("1초에 물가에서 튀는 물방울 수")]
    [SerializeField] private float sprayRate = 260f;

    private float _height;
    private float _sprayCount;

    public async UniTask Rise(Terrain ground, TerrainData expanded, IReadOnlyList<Vector3> land, CameraRig cameraRig, CancellationToken token)
    {
        SetControl(false);
        Vector3 origin = ground.transform.position;

        //원래 섬은 두고 넓어진 지형을 그 밑에서 올린다
        Terrain rising = Instantiate(ground, ground.transform.parent);
        rising.GetComponent<TerrainCollider>().enabled = false;
        rising.terrainData = expanded;
        Move(rising.transform, origin, -Depth);

        await DOTween.To(() => _height, height => Move(rising.transform, origin, height), 0f, riseTime)
            .SetEase(Ease.InOutSine)
            .OnUpdate(() =>
            {
                Splash(land);
                cameraRig.Shake(cameraShake * Mathf.Clamp01(-_height));
            })
            .SetLink(rising.gameObject)
            .ToUniTask(cancellationToken: token);

        ground.terrainData = expanded;
        ground.GetComponent<TerrainCollider>().terrainData = expanded;
        Destroy(rising.gameObject);
    }

    public void Release() => SetControl(true);

    private void SetControl(bool isOn)
    {
        if (!isOn) controller.Deselect();
        controller.enabled = isOn;
        hud.enabled = isOn;
    }

    //다 올라올수록 흔들림이 잦아든다
    private void Move(Transform rising, Vector3 origin, float height)
    {
        _height = height;
        float time = Time.time * ShakeSpeed;
        float power = shake * 2f * Mathf.Clamp01(-height);
        rising.position = origin + new Vector3((Mathf.PerlinNoise(time, 0f) - 0.5f) * power, height, (Mathf.PerlinNoise(0f, time) - 0.5f) * power);
    }

    //지금 막 수면을 뚫고 나오는 곳에서 튄다
    private void Splash(IReadOnlyList<Vector3> land)
    {
        _sprayCount += sprayRate * Time.deltaTime;
        ParticleSystem.EmitParams drop = new();
        for (; _sprayCount >= 1f; _sprayCount--)
        {
            for (int i = 0; i < SprayTries; i++)
            {
                Vector3 point = land[Random.Range(0, land.Count)];
                if (Mathf.Abs(point.y + _height - island.WaterHeight) > WaterLine) continue;

                point.y = island.WaterHeight;
                drop.position = point;
                spray.Emit(drop, 1);
                break;
            }
        }
    }
}
