using System.Threading;
using Cysharp.Threading.Tasks;
using DG.Tweening;
using UnityEngine;

//흔들리다가 블록 파편을 흩뿌리며 무너진다
public static class Collapse
{
    private const float ShakeTime = 0.8f;
    private const float ShakeStrength = 0.06f;
    private const float FallTime = 0.4f;
    private const float DebrisTime = 0.9f;
    private const int DebrisCount = 18;

    private static readonly int ColorId = Shader.PropertyToID("_AlbedoColor");

    public static async UniTask Play(GameObject target, Color[] colors, Material material, CancellationToken token)
    {
        await target.transform
            .DOShakePosition(ShakeTime, new Vector3(ShakeStrength, 0f, ShakeStrength), 30, 90f, false, false)
            .SetLink(target)
            .ToUniTask(cancellationToken: token);

        await Fall(target, colors, material, token);
    }

    public static async UniTask Fall(GameObject target, Color[] colors, Material material, CancellationToken token)
    {
        Scatter(target.transform.position, colors, material);
        await target.transform.DOScaleY(0f, FallTime).SetEase(Ease.InBack).SetLink(target).ToUniTask(cancellationToken: token);
        Object.Destroy(target);
    }

    private static void Scatter(Vector3 origin, Color[] colors, Material material)
    {
        MaterialPropertyBlock block = new();

        for (int i = 0; i < DebrisCount; i++)
        {
            GameObject debris = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Object.Destroy(debris.GetComponent<Collider>());

            Renderer body = debris.GetComponent<Renderer>();
            body.sharedMaterial = material;
            block.SetColor(ColorId, colors[Random.Range(0, colors.Length)]);
            body.SetPropertyBlock(block);

            Vector2 side = Random.insideUnitCircle;
            debris.transform.position = origin + new Vector3(side.x * 0.3f, Random.Range(0.15f, 0.55f), side.y * 0.3f);
            debris.transform.rotation = Random.rotation;
            debris.transform.localScale = Vector3.one * Random.Range(0.07f, 0.14f);

            Vector3 landing = origin + new Vector3(side.x, 0.05f, side.y) * Random.Range(0.6f, 1f);
            DOTween.Sequence()
                .Append(debris.transform.DOJump(landing, Random.Range(0.3f, 0.8f), 1, DebrisTime))
                .Join(debris.transform.DORotate(Random.insideUnitSphere * 360f, DebrisTime, RotateMode.FastBeyond360))
                .Append(debris.transform.DOScale(0f, FallTime))
                .SetLink(debris)
                .OnComplete(() => Object.Destroy(debris));
        }
    }
}
