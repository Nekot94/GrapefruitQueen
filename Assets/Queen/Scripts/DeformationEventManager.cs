using UnityEngine;
using UnityEngine.Events;

namespace Queen
{
    /// <summary>
    /// Менеджер событий для системы деформации
    /// Позволяет отслеживать удары и реагировать на них через UnityEvents
    /// </summary>
    public class DeformationEventManager : MonoBehaviour
    {
        [System.Serializable]
        public class HitEvent : UnityEvent<Vector3, float> { }

        [Header("Events")]
        [Tooltip("Вызывается при каждом ударе. Параметры: позиция, сила")]
        public HitEvent onHit = new HitEvent();

        [Tooltip("Вызывается при слабом ударе (сила < mediumHitThreshold)")]
        public UnityEvent onWeakHit = new UnityEvent();

        [Tooltip("Вызывается при среднем ударе (сила >= mediumHitThreshold и < strongHitThreshold)")]
        public UnityEvent onMediumHit = new UnityEvent();

        [Tooltip("Вызывается при сильном ударе (сила >= strongHitThreshold)")]
        public UnityEvent onStrongHit = new UnityEvent();

        [Tooltip("Вызывается при сильном ударе (сила >= strongHitThreshold)")]
        public UnityEvent onFinal = new UnityEvent();


        [Header("Thresholds")]
        [SerializeField] private float mediumHitThreshold = 1.5f;
        [SerializeField] private float strongHitThreshold = 3.0f;

        [Header("Statistics")]
        [SerializeField] private bool trackStatistics = true;
        [SerializeField] private int totalHits = 0;
        [SerializeField] private int weakHits = 0;
        [SerializeField] private int mediumHits = 0;
        [SerializeField] private int strongHits = 0;
        [SerializeField] private float totalDamage = 0f;
        [SerializeField] private float maxHitForce = 0f;
        [SerializeField] private float maxHitCount = 15f;

        [Header("References")]
        [SerializeField] private HeadDeformationController headController;


        private bool isFinaled;
        private void Start()
        {
            // Автоматический поиск HeadDeformationController
            if (headController == null)
            {
                headController = GetComponent<HeadDeformationController>();
                if (headController == null)
                {
                    headController = GetComponentInChildren<HeadDeformationController>();
                }
            }

            // Подписываемся на события столкновений
            SubscribeToCollisions();
        }

        /// <summary>
        /// Подписка на события столкновений VR контроллеров
        /// </summary>
        private void SubscribeToCollisions()
        {
            // Находим все VRControllerCollisionDetector в сцене
            VRControllerCollisionDetector[] controllers = FindObjectsOfType<VRControllerCollisionDetector>();

            foreach (var controller in controllers)
            {
                // Подписываемся через события Unity (если они добавлены в VRControllerCollisionDetector)
                // В данном случае мы будем отслеживать через HeadDeformationController
            }
        }

        /// <summary>
        /// Вызывается внешним кодом при ударе
        /// Можно вызывать из HeadDeformationController.ApplyHit
        /// </summary>
        public void OnHitDetected(Vector3 hitPosition, float force)
        {
            // Обновляем статистику
            if (trackStatistics)
            {
                totalHits++;
                totalDamage += force;
                maxHitForce = Mathf.Max(maxHitForce, force);
            }

            // Вызываем события
            onHit?.Invoke(hitPosition, force);

            // Определяем силу удара и вызываем соответствующее событие
            if (force < mediumHitThreshold)
            {
                weakHits++;
                onWeakHit?.Invoke();
            }
            else if (force < strongHitThreshold)
            {
                mediumHits++;
                onMediumHit?.Invoke();
            }
            else
            {
                strongHits++;
                onStrongHit?.Invoke();
            }

            if (totalHits > maxHitCount && !isFinaled) {
                isFinaled = true;
                onFinal.Invoke();
            }



            // Логирование для отладки
            Debug.Log($"Hit detected: Position={hitPosition}, Force={force:F2}, Type={GetHitType(force)}");
        }

        /// <summary>
        /// Получить тип удара по силе
        /// </summary>
        private string GetHitType(float force)
        {
            if (force < mediumHitThreshold) return "Weak";
            if (force < strongHitThreshold) return "Medium";
            return "Strong";
        }

        /// <summary>
        /// Сбросить статистику
        /// </summary>
        public void ResetStatistics()
        {
            totalHits = 0;
            weakHits = 0;
            mediumHits = 0;
            strongHits = 0;
            totalDamage = 0f;
            maxHitForce = 0f;
        }

        /// <summary>
        /// Получить статистику в виде строки
        /// </summary>
        public string GetStatisticsString()
        {
            return $"Total Hits: {totalHits}\n" +
                   $"Weak: {weakHits} | Medium: {mediumHits} | Strong: {strongHits}\n" +
                   $"Total Damage: {totalDamage:F2}\n" +
                   $"Max Hit Force: {maxHitForce:F2}\n" +
                   $"Average Force: {(totalHits > 0 ? totalDamage / totalHits : 0f):F2}";
        }

        /// <summary>
        /// Получить количество ударов
        /// </summary>
        public int GetTotalHits() => totalHits;

        /// <summary>
        /// Получить общий урон
        /// </summary>
        public float GetTotalDamage() => totalDamage;

        /// <summary>
        /// Получить максимальную силу удара
        /// </summary>
        public float GetMaxHitForce() => maxHitForce;

        /// <summary>
        /// Получить среднюю силу удара
        /// </summary>
        public float GetAverageHitForce()
        {
            return totalHits > 0 ? totalDamage / totalHits : 0f;
        }

        /// <summary>
        /// Проверить, был ли нанесен хотя бы один сильный удар
        /// </summary>
        public bool HasStrongHit() => strongHits > 0;

        /// <summary>
        /// Установить пороги силы ударов
        /// </summary>
        public void SetHitThresholds(float medium, float strong)
        {
            mediumHitThreshold = medium;
            strongHitThreshold = strong;
        }

#if UNITY_EDITOR
        [ContextMenu("Log Statistics")]
        private void LogStatistics()
        {
            Debug.Log($"=== Deformation Statistics ===\n{GetStatisticsString()}");
        }

        [ContextMenu("Reset Statistics")]
        private void ResetStats()
        {
            ResetStatistics();
            Debug.Log("Statistics reset");
        }
#endif
    }
}
