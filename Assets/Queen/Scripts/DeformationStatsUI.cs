using UnityEngine;
using TMPro;

namespace Queen
{
    /// <summary>
    /// Простой UI для отображения статистики деформации
    /// Требует TextMeshPro
    /// </summary>
    public class DeformationStatsUI : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private DeformationEventManager eventManager;
        [SerializeField] private TextMeshProUGUI statsText;

        [Header("Update Settings")]
        [SerializeField] private float updateInterval = 0.5f;
        [SerializeField] private bool updateOnHit = true;

        private float lastUpdateTime;

        private void Start()
        {
            // Автоматический поиск компонентов
            if (eventManager == null)
            {
                eventManager = FindObjectOfType<DeformationEventManager>();
            }

            if (statsText == null)
            {
                statsText = GetComponent<TextMeshProUGUI>();
            }

            // Подписываемся на события
            if (updateOnHit && eventManager != null)
            {
                eventManager.onHit.AddListener((pos, force) => UpdateDisplay());
            }

            UpdateDisplay();
        }

        private void Update()
        {
            // Обновляем с заданным интервалом
            if (Time.time - lastUpdateTime >= updateInterval)
            {
                UpdateDisplay();
                lastUpdateTime = Time.time;
            }
        }

        /// <summary>
        /// Обновить отображение статистики
        /// </summary>
        private void UpdateDisplay()
        {
            if (eventManager == null || statsText == null)
            {
                return;
            }

            statsText.text = eventManager.GetStatisticsString();
        }

        /// <summary>
        /// Принудительно обновить отображение
        /// </summary>
        public void ForceUpdate()
        {
            UpdateDisplay();
        }

        /// <summary>
        /// Сбросить и обновить статистику
        /// </summary>
        public void ResetAndUpdate()
        {
            if (eventManager != null)
            {
                eventManager.ResetStatistics();
            }
            UpdateDisplay();
        }
    }
}
