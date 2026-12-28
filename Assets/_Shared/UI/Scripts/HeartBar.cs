using System.Collections.Generic;
using UnityEngine;

namespace UI
{
    public sealed class HeartBar : MonoBehaviour
    {
        [Header("연결")]
        [SerializeField] private HeartIcon heartPrefab;

        [Header("설정")]
        [SerializeField] private float healthPerHeart = 10f;

        private readonly List<HeartIcon> _hearts = new();

        public void Set(float current, float max)
        {
            int count = Mathf.CeilToInt(max / healthPerHeart);

            while (_hearts.Count < count)
                _hearts.Add(Instantiate(heartPrefab, transform));

            for (int i = 0; i < _hearts.Count; i++)
            {
                _hearts[i].gameObject.SetActive(i < count);
                _hearts[i].SetFill(Mathf.Clamp01(current / healthPerHeart - i));
            }
        }
    }
}
