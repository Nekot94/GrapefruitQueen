using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Inputs.Haptics;

namespace Queen
{
    /// <summary>
    /// Компонент для обнаружения столкновений VR контроллера с объектами
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    [RequireComponent(typeof(Collider))]
    public class VRControllerCollisionDetector : MonoBehaviour
    {
        [Header("Collision Settings")]
        [SerializeField] private float minVelocityForDeformation = 0.5f;
        [SerializeField] private float forceMultiplier = 1.0f;
        [SerializeField] private LayerMask deformableLayerMask = -1;

        [Header("Haptic Feedback")]
        [SerializeField] private bool enableHapticFeedback = true;
        [SerializeField] private float hapticAmplitude = 0.5f;
        [SerializeField] private float hapticDuration = 0.1f;

        private Rigidbody controllerRigidbody;
        private Vector3 lastPosition;
        private Vector3 velocity;

        private void Start()
        {
            controllerRigidbody = GetComponent<Rigidbody>();

            // Настройка Rigidbody для контроллера
            if (controllerRigidbody != null)
            {
                controllerRigidbody.useGravity = false;
                controllerRigidbody.isKinematic = false;
                controllerRigidbody.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            }

            lastPosition = transform.position;
        }

        private void FixedUpdate()
        {
            // Вычисляем скорость контроллера
            velocity = (transform.position - lastPosition) / Time.fixedDeltaTime;
            lastPosition = transform.position;
        }

        private void OnCollisionEnter(Collision collision)
        {
            // Проверяем, находится ли объект на нужном слое
            if (((1 << collision.gameObject.layer) & deformableLayerMask) == 0)
            {
                return;
            }

            // Проверяем минимальную скорость для деформации
            float speed = velocity.magnitude;
            if (speed < minVelocityForDeformation)
            {
                return;
            }

            // Ищем компонент HeadDeformationController на объекте
            HeadDeformationController deformationController = collision.gameObject.GetComponent<HeadDeformationController>();
            if (deformationController != null)
            {
                // Получаем точку контакта
                ContactPoint contact = collision.contacts[0];

                // Вычисляем силу удара на основе скорости
                float force = speed * forceMultiplier;

                // Применяем деформацию
                deformationController.ApplyHit(contact.point, force);

                // Воспроизводим тактильную обратную связь
                if (enableHapticFeedback)
                {
                    TriggerHapticFeedback();
                }

                // Опционально: выводим информацию в консоль для отладки
                Debug.Log($"Controller hit at {contact.point} with force {force}");
            }
        }

        /// <summary>
        /// Активация тактильной обратной связи на контроллере
        /// </summary>
        private void TriggerHapticFeedback()
        {
            var haptic = GetComponent<HapticImpulsePlayer>();
            if (haptic != null)
            {
                haptic.SendHapticImpulse(hapticAmplitude, hapticDuration);
            }
        }

        /// <summary>
        /// Установить минимальную скорость для деформации
        /// </summary>
        public void SetMinVelocity(float velocity)
        {
            minVelocityForDeformation = velocity;
        }

        /// <summary>
        /// Установить множитель силы
        /// </summary>
        public void SetForceMultiplier(float multiplier)
        {
            forceMultiplier = multiplier;
        }

#if UNITY_EDITOR
        private void OnDrawGizmos()
        {
            // Визуализация скорости контроллера
            if (Application.isPlaying)
            {
                Gizmos.color = Color.red;
                Gizmos.DrawRay(transform.position, velocity * 0.1f);
            }
        }
#endif
    }
}
