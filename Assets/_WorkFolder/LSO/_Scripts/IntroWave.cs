using DG.Tweening;
using UnityEngine;

//카메라 앞을 덮는 파도. 카메라의 자식으로 두고 덮은 정도를 바꾼다
[RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
public sealed class IntroWave : MonoBehaviour
{
    private const int Columns = 48;

    [Tooltip("카메라에서 떨어진 거리에서 화면 절반의 크기")]
    [SerializeField] private Vector2 halfView = new(1.1f, 0.6f);
    [SerializeField] private float crest = 0.08f;
    [SerializeField] private float speed = 4f;

    [Range(0f, 1f), SerializeField] private float cover;

    private readonly Vector3[] _vertices = new Vector3[(Columns + 1) * 2];
    private Mesh _mesh;

    private void Awake()
    {
        int[] triangles = new int[Columns * 6];
        for (int i = 0; i < Columns; i++)
        {
            int v = i * 2;
            int t = i * 6;
            triangles[t] = v;
            triangles[t + 1] = v + 1;
            triangles[t + 2] = v + 2;
            triangles[t + 3] = v + 2;
            triangles[t + 4] = v + 1;
            triangles[t + 5] = v + 3;
        }

        _mesh = new Mesh { name = "Intro Wave" };
        _mesh.MarkDynamic();
        Shape();
        _mesh.triangles = triangles;
        GetComponent<MeshFilter>().sharedMesh = _mesh;
    }

    private void OnDestroy() => Destroy(_mesh);

    private void LateUpdate() => Shape();

    public Tween Cover(float amount, float time)
        => DOTween.To(() => cover, value => cover = value, amount, time).SetEase(Ease.InOutSine);

    private void Shape()
    {
        //0이면 화면 아래로 숨고 1이면 물마루의 골까지 화면 위로 넘어간다
        float level = Mathf.Lerp(-halfView.y - crest * 2f, halfView.y + crest * 2f, cover);
        float time = Time.time * speed;

        for (int i = 0; i <= Columns; i++)
        {
            float x = Mathf.Lerp(-halfView.x, halfView.x, (float)i / Columns);
            float top = level + (Mathf.Sin(x * 5f + time) + Mathf.Sin(x * 11f - time * 1.3f) * 0.4f) * crest;
            float bottom = -halfView.y * 3f;
            _vertices[i * 2] = new Vector3(x, bottom, 0f);
            _vertices[i * 2 + 1] = new Vector3(x, top, 0f);
        }

        _mesh.vertices = _vertices;
        _mesh.RecalculateBounds();
    }
}
