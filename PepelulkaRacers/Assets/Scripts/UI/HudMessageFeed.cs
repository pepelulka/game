using System.Collections.Generic;
using UnityEngine;

namespace PepelulkaRacers.UI
{
    [DisallowMultipleComponent]
    public sealed class HudMessageFeed : MonoBehaviour
    {
        [SerializeField] private float messageDurationSeconds = 2.4f;
        [SerializeField] private int maxQueuedMessages = 4;

        private readonly Queue<string> queuedMessages = new Queue<string>();
        private float activeMessageTimeRemaining;

        public string CurrentMessage { get; private set; } = string.Empty;

        public void PushMessage(string message)
        {
            if (string.IsNullOrWhiteSpace(message))
            {
                return;
            }

            queuedMessages.Enqueue(message.Trim());
            while (queuedMessages.Count > Mathf.Max(1, maxQueuedMessages))
            {
                queuedMessages.Dequeue();
            }
        }

        private void Update()
        {
            if (activeMessageTimeRemaining > 0f)
            {
                activeMessageTimeRemaining -= Time.deltaTime;
                if (activeMessageTimeRemaining <= 0f)
                {
                    CurrentMessage = string.Empty;
                }
            }

            if (!string.IsNullOrEmpty(CurrentMessage) || queuedMessages.Count == 0)
            {
                return;
            }

            CurrentMessage = queuedMessages.Dequeue();
            activeMessageTimeRemaining = Mathf.Max(0.1f, messageDurationSeconds);
        }
    }
}
