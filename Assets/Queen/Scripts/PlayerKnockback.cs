using Unity.XR.CoreUtils;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Locomotion;

namespace Queen
{
    /// <summary>
    /// Компонент для отталкивания игрока при столкновении с головой
    /// Добавьте на префаб Head
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public class PlayerKnockback : MonoBehaviour
    {
        [Header("Knockback Settings")]
        [SerializeField] private bool enableKnockback = true;
        [SerializeField] private float knockbackForceUp = 3.0f;
        [SerializeField] private float knockbackForceBack = 2.0f;
        [SerializeField] private float minCollisionVelocity = 0.5f;

        [Header("XR Origin References")]
        [SerializeField] private Transform xrOrigin;
        [SerializeField] private CharacterController characterController;
        [SerializeField] private bool autoFindXROrigin = true;

        [Header("Knockback Duration")]
        [SerializeField] private float knockbackDuration = 0.3f;

        private Vector3 currentKnockbackVelocity;
        private float knockbackTimer;
        private bool isBeingKnockedBack;

        private void Start()
        {
            if (autoFindXROrigin)
            {
                FindXROrigin();
            }
        }

        /// <summary>
        /// Автоматический поиск XR Origin
        /// </summary>
        private void FindXROrigin()
        {
            // Ищем XR Origin в сцене
            if (xrOrigin == null)
            {
                var origin = FindObjectOfType<XROrigin>();
                if (origin != null)
                {
                    xrOrigin = origin.transform;
                    Debug.Log($"XR Origin found: {xrOrigin.name}");
                }
                else
                {
                    // Попытка найти по имени
                    GameObject originObj = GameObject.Find("XR Origin");
                    if (originObj != null)
                    {
                        xrOrigin = originObj.transform;
                        Debug.Log($"XR Origin found by name: {xrOrigin.name}");
                    }
                }
            }

            // Ищем Character Controller
            if (characterController == null && xrOrigin != null)
            {
                characterController = xrOrigin.GetComponent<CharacterController>();
                if (characterController == null)
                {
                    characterController = xrOrigin.GetComponentInChildren<CharacterController>();
                }

                if (characterController != null)
                {
                    Debug.Log($"Character Controller found: {characterController.name}");
                }
                else
                {
                    Debug.LogWarning("Character Controller not found! Knockback will use Transform-based movement.");
                }
            }
        }

        private void OnCollisionEnter(Collision collision)
        {
            if (!enableKnockback)
            {
                return;
            }

            // Проверяем скорость столкновения
            if (collision.relativeVelocity.magnitude < minCollisionVelocity)
            {
                return;
            }

            // Проверяем, является ли это игроком или его частью
            if (IsPlayerOrController(collision.gameObject))
            {
                ApplyKnockback(collision);
            }
        }

        /// <summary>
        /// Проверка, является ли объект игроком или контроллером
        /// </summary>
        private bool IsPlayerOrController(GameObject obj)
        {
            // Проверяем по тегу
            if (obj.CompareTag("Player") || obj.CompareTag("MainCamera"))
            {
                return true;
            }

            // Проверяем наличие VR компонентов
            if (obj.GetComponent<VRControllerCollisionDetector>() != null)
            {
                return true;
            }

            // Проверяем, является ли это частью XR Origin
            if (xrOrigin != null && obj.transform.IsChildOf(xrOrigin))
            {
                return true;
            }

            return false;
        }

        /// <summary>
        /// Применить отталкивание
        /// </summary>
        private void ApplyKnockback(Collision collision)
        {
            if (xrOrigin == null)
            {
                Debug.LogWarning("XR Origin not found! Cannot apply knockback.");
                return;
            }

            // Получаем точку контакта
            ContactPoint contact = collision.contacts[0];

            // Вычисляем направление отталкивания (от точки контакта к игроку)
            Vector3 directionToPlayer = (xrOrigin.position - contact.point).normalized;

            // Создаем вектор отталкивания (назад и вверх)
            Vector3 knockbackDirection = new Vector3(
                directionToPlayer.x * knockbackForceBack,
                knockbackForceUp,
                directionToPlayer.z * knockbackForceBack
            );

            // Применяем отталкивание
            currentKnockbackVelocity = knockbackDirection;
            knockbackTimer = knockbackDuration;
            isBeingKnockedBack = true;

            Debug.Log($"Knockback applied! Direction: {knockbackDirection}, Force: {knockbackDirection.magnitude}");
        }

        private void Update()
        {
            if (isBeingKnockedBack && knockbackTimer > 0)
            {
                ApplyKnockbackMovement();
                knockbackTimer -= Time.deltaTime;

                if (knockbackTimer <= 0)
                {
                    isBeingKnockedBack = false;
                    currentKnockbackVelocity = Vector3.zero;
                }
            }
        }

        /// <summary>
        /// Применить движение отталкивания
        /// </summary>
        private void ApplyKnockbackMovement()
        {
            if (xrOrigin == null)
            {
                return;
            }

            // Вычисляем затухание (с течением времени сила уменьшается)
            float normalizedTime = 1f - (knockbackTimer / knockbackDuration);
            float damping = Mathf.Lerp(1f, 0f, normalizedTime);

            Vector3 movement = currentKnockbackVelocity * damping * Time.deltaTime;

            // Используем Character Controller если доступен
            if (characterController != null && characterController.enabled)
            {
                characterController.Move(movement);
            }
            else
            {
                // Используем прямое перемещение Transform
                xrOrigin.position += movement;
            }
        }

        /// <summary>
        /// Установить силу отталкивания
        /// </summary>
        public void SetKnockbackForce(float forceUp, float forceBack)
        {
            knockbackForceUp = forceUp;
            knockbackForceBack = forceBack;
        }

        /// <summary>
        /// Включить/выключить отталкивание
        /// </summary>
        public void SetKnockbackEnabled(bool enabled)
        {
            enableKnockback = enabled;
        }

        /// <summary>
        /// Получить состояние отталкивания
        /// </summary>
        public bool IsKnockedBack()
        {
            return isBeingKnockedBack;
        }

        /// <summary>
        /// Принудительная остановка отталкивания
        /// </summary>
        public void StopKnockback()
        {
            isBeingKnockedBack = false;
            knockbackTimer = 0;
            currentKnockbackVelocity = Vector3.zero;
        }

#if UNITY_EDITOR
        private void OnDrawGizmosSelected()
        {
            // Визуализация направления отталкивания
            if (isBeingKnockedBack)
            {
                Gizmos.color = Color.yellow;
                Gizmos.DrawRay(transform.position, currentKnockbackVelocity);
            }

            // Визуализация связи с XR Origin
            if (xrOrigin != null)
            {
                Gizmos.color = Color.cyan;
                Gizmos.DrawLine(transform.position, xrOrigin.position);
            }
        }
#endif
    }
}
