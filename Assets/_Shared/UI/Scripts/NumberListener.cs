using DevLib.EventChannel;
using UnityEngine;

namespace UI
{
    public sealed class NumberListener : MonoBehaviour
    {
        [SerializeField] private IntEventChannelSO channel;
        [SerializeField] private NumberText number;

        private void OnEnable() => channel.OnRaised += number.Set;

        private void OnDisable() => channel.OnRaised -= number.Set;
    }
}
