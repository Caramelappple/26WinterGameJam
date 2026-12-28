using System;
using UnityEngine;

namespace DevLib.EventChannel
{
    [CreateAssetMenu(fileName = "Float channel", menuName = "Lib/Event/Float", order = 1)]
    public sealed class FloatEventChannelSO : ScriptableObject
    {
        public event Action<float> OnRaised;

        public void Raise(float amount) => OnRaised?.Invoke(amount);
    }
}
