using UnityEngine;
using UnityEngine.UI;

namespace UI
{
    public sealed class HeartIcon : MonoBehaviour
    {
        [SerializeField] private Image fill;

        public void SetFill(float amount) => fill.fillAmount = amount;
    }
}
