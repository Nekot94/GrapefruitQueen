using UnityEngine;

namespace Queen
{
    /// <summary>
    /// Компонент для деформации меша при воздействии внешних сил
    /// Поддерживает два режима: упругая деформация (bounce) и вмятины (damage)
    /// </summary>
    [RequireComponent(typeof(MeshFilter))]
    public class MeshDeformer : MonoBehaviour
    {
        /// <summary>
        /// Режим деформации
        /// </summary>
        public enum DeformationMode
        {
            Bounce,     // Упругая деформация с отскоком
            Damage,     // Вмятины без отскока (только вовнутрь)
            Mixed       // Смешанный режим
        }

        [Header("Deformation Mode")]
        [Tooltip("Bounce - упругая деформация с отскоком\nDamage - только вмятины без отскока\nMixed - комбинация обоих")]
        [SerializeField] private DeformationMode deformationMode = DeformationMode.Bounce;

        [Header("Deformation Settings")]
        [SerializeField] private float deformationStrength = 0.1f;
        [SerializeField] private float deformationRadius = 0.3f;
        [Tooltip("Разрешить автоматическое восстановление формы")]
        [SerializeField] private bool allowRecovery = true;

        [Header("Recovery Settings")]
        [SerializeField] private float springForce = 50f;
        [SerializeField] private float damping = 5f;
        [Tooltip("Время до начала восстановления (секунды)")]
        [SerializeField] private float recoveryDelay = 0f;

        [Header("Damage Settings")]
        [Tooltip("Максимальная глубина вмятины (в локальных единицах)")]
        [SerializeField] private float maxDamageDepth = 0.5f;
        [Tooltip("Только вмятины вовнутрь (без выпуклостей)")]
        [SerializeField] private bool damageOnlyInward = true;
        [Tooltip("Скорость затухания при режиме Damage")]
        [SerializeField] private float damageSettleSpeed = 2f;

        [Header("Debug")]
        [SerializeField] private bool showDebugInfo = false;

        private Mesh deformingMesh;
        private Vector3[] originalVertices;
        private Vector3[] displacedVertices;
        private Vector3[] vertexVelocities;
        private float[] vertexRecoveryTimers;
        private int totalDeformations = 0;

        private void Start()
        {
            InitializeMesh();
        }

        /// <summary>
        /// Инициализация меша для деформации
        /// </summary>
        private void InitializeMesh()
        {
            MeshFilter meshFilter = GetComponent<MeshFilter>();

            // Создаем копию меша, чтобы не изменять оригинал
            deformingMesh = Instantiate(meshFilter.sharedMesh);
            meshFilter.mesh = deformingMesh;

            // Сохраняем оригинальные вершины
            originalVertices = deformingMesh.vertices;
            displacedVertices = new Vector3[originalVertices.Length];
            vertexVelocities = new Vector3[originalVertices.Length];
            vertexRecoveryTimers = new float[originalVertices.Length];

            // Копируем оригинальные позиции
            for (int i = 0; i < originalVertices.Length; i++)
            {
                displacedVertices[i] = originalVertices[i];
                vertexVelocities[i] = Vector3.zero;
                vertexRecoveryTimers[i] = 0f;
            }

            if (showDebugInfo)
            {
                Debug.Log($"MeshDeformer initialized with {originalVertices.Length} vertices. Mode: {deformationMode}");
            }
        }

        /// <summary>
        /// Применить деформацию в точке удара
        /// </summary>
        /// <param name="point">Точка удара в мировых координатах</param>
        /// <param name="force">Сила удара</param>
        public void AddDeformationForce(Vector3 point, float force)
        {
            totalDeformations++;

            // Преобразуем точку удара в локальные координаты
            Vector3 localPoint = transform.InverseTransformPoint(point);

            // Применяем силу к вершинам в радиусе воздействия
            for (int i = 0; i < displacedVertices.Length; i++)
            {
                Vector3 vertexPosition = displacedVertices[i];
                float distance = Vector3.Distance(vertexPosition, localPoint);

                if (distance < deformationRadius)
                {
                    // Вычисляем силу с учетом расстояния (ближе = сильнее)
                    float attenuatedForce = force * (1 - distance / deformationRadius);

                    // Направление от точки удара к вершине
                    Vector3 direction = (vertexPosition - localPoint).normalized;

                    // Применяем деформацию в зависимости от режима
                    ApplyDeformationByMode(i, direction, attenuatedForce, localPoint);

                    // Сбрасываем таймер восстановления
                    vertexRecoveryTimers[i] = recoveryDelay;
                }
            }

            // Немедленно обновляем меш в режиме Damage
            if (deformationMode == DeformationMode.Damage)
            {
                UpdateMeshImmediate();
            }

            if (showDebugInfo)
            {
                Debug.Log($"Deformation #{totalDeformations} applied at {point} with force {force}. Mode: {deformationMode}");
            }
        }

        /// <summary>
        /// Применить деформацию в зависимости от выбранного режима
        /// </summary>
        private void ApplyDeformationByMode(int vertexIndex, Vector3 direction, float force, Vector3 impactPoint)
        {
            switch (deformationMode)
            {
                case DeformationMode.Bounce:
                    // Упругая деформация - добавляем к скорости
                    vertexVelocities[vertexIndex] += direction * force * deformationStrength;
                    break;

                case DeformationMode.Damage:
                    // Вмятина - напрямую смещаем вершину
                    Vector3 damageDirection = direction;

                    // Если нужны только вмятины вовнутрь
                    if (damageOnlyInward)
                    {
                        // Определяем, направлена ли деформация вовнутрь
                        Vector3 toCenter = (Vector3.zero - displacedVertices[vertexIndex]).normalized;
                        float dotProduct = Vector3.Dot(damageDirection, toCenter);

                        // Если направление наружу, инвертируем его
                        if (dotProduct < 0)
                        {
                            damageDirection = -damageDirection;
                        }
                    }

                    // Вычисляем новую позицию
                    Vector3 newPosition = displacedVertices[vertexIndex] + damageDirection * force * deformationStrength;

                    // Ограничиваем максимальную глубину вмятины
                    Vector3 totalDisplacement = newPosition - originalVertices[vertexIndex];
                    if (totalDisplacement.magnitude > maxDamageDepth)
                    {
                        totalDisplacement = totalDisplacement.normalized * maxDamageDepth;
                        newPosition = originalVertices[vertexIndex] + totalDisplacement;
                    }

                    displacedVertices[vertexIndex] = newPosition;

                    // Устанавливаем небольшую скорость для плавного "оседания"
                    vertexVelocities[vertexIndex] = damageDirection * force * deformationStrength * 0.1f;
                    break;

                case DeformationMode.Mixed:
                    // Комбинация: основное смещение + небольшой bounce
                    Vector3 mixedDirection = direction;

                    if (damageOnlyInward)
                    {
                        Vector3 toCenter = (Vector3.zero - displacedVertices[vertexIndex]).normalized;
                        float dotProduct = Vector3.Dot(mixedDirection, toCenter);
                        if (dotProduct < 0)
                        {
                            mixedDirection = -mixedDirection;
                        }
                    }

                    // 70% прямое смещение, 30% скорость (bounce)
                    Vector3 directDisplacement = mixedDirection * force * deformationStrength * 0.7f;
                    Vector3 velocityComponent = mixedDirection * force * deformationStrength * 0.3f;

                    displacedVertices[vertexIndex] += directDisplacement;
                    vertexVelocities[vertexIndex] += velocityComponent;

                    // Ограничиваем глубину
                    Vector3 totalDisp = displacedVertices[vertexIndex] - originalVertices[vertexIndex];
                    if (totalDisp.magnitude > maxDamageDepth)
                    {
                        totalDisp = totalDisp.normalized * maxDamageDepth;
                        displacedVertices[vertexIndex] = originalVertices[vertexIndex] + totalDisp;
                    }
                    break;
            }
        }

        private void Update()
        {
            UpdateVertices();
        }

        /// <summary>
        /// Обновление позиций вершин с симуляцией пружин или оседанием
        /// </summary>
        private void UpdateVertices()
        {
            // Если восстановление отключено и режим Damage, просто применяем затухание
            if (!allowRecovery && deformationMode == DeformationMode.Damage)
            {
                ApplyDamageSettling();
                return;
            }

            // Если восстановление отключено в режиме Bounce, ничего не делаем
            if (!allowRecovery)
            {
                return;
            }

            float deltaTime = Time.deltaTime;

            for (int i = 0; i < displacedVertices.Length; i++)
            {
                // Обновляем таймер восстановления
                if (vertexRecoveryTimers[i] > 0)
                {
                    vertexRecoveryTimers[i] -= deltaTime;
                    continue; // Пропускаем восстановление пока не истек таймер
                }

                // Вычисляем силу пружины (стремится вернуть вершину в оригинальную позицию)
                Vector3 velocity = vertexVelocities[i];
                Vector3 displacement = displacedVertices[i] - originalVertices[i];

                if (deformationMode == DeformationMode.Damage)
                {
                    // В режиме Damage используем более мягкое восстановление
                    velocity -= displacement * (springForce * 0.3f) * deltaTime;
                    velocity *= 1f - (damping * 0.5f) * deltaTime;
                }
                else
                {
                    // В режиме Bounce используем обычную пружинную физику
                    velocity -= displacement * springForce * deltaTime;
                    velocity *= 1f - damping * deltaTime;
                }

                vertexVelocities[i] = velocity;

                // Обновляем позицию вершины
                displacedVertices[i] += velocity * deltaTime;
            }

            // Применяем обновленные вершины к мешу
            UpdateMeshImmediate();
        }

        /// <summary>
        /// Применить плавное оседание вмятин (для режима Damage без восстановления)
        /// </summary>
        private void ApplyDamageSettling()
        {
            float deltaTime = Time.deltaTime;
            bool hasMovement = false;

            for (int i = 0; i < displacedVertices.Length; i++)
            {
                // Плавно затухаем скорость
                if (vertexVelocities[i].sqrMagnitude > 0.0001f)
                {
                    vertexVelocities[i] *= 1f - damageSettleSpeed * deltaTime;
                    displacedVertices[i] += vertexVelocities[i] * deltaTime;
                    hasMovement = true;
                }
            }

            // Обновляем меш только если есть движение
            if (hasMovement)
            {
                UpdateMeshImmediate();
            }
        }

        /// <summary>
        /// Немедленное обновление меша
        /// </summary>
        private void UpdateMeshImmediate()
        {
            deformingMesh.vertices = displacedVertices;
            deformingMesh.RecalculateNormals();
            deformingMesh.RecalculateBounds();
        }

        /// <summary>
        /// Сброс деформации к исходному состоянию
        /// </summary>
        public void ResetDeformation()
        {
            for (int i = 0; i < originalVertices.Length; i++)
            {
                displacedVertices[i] = originalVertices[i];
                vertexVelocities[i] = Vector3.zero;
                vertexRecoveryTimers[i] = 0f;
            }

            UpdateMeshImmediate();

            if (showDebugInfo)
            {
                Debug.Log("Deformation reset to original state");
            }
        }

        /// <summary>
        /// Установить режим деформации
        /// </summary>
        public void SetDeformationMode(DeformationMode mode)
        {
            deformationMode = mode;

            if (showDebugInfo)
            {
                Debug.Log($"Deformation mode changed to: {mode}");
            }
        }

        /// <summary>
        /// Получить текущий режим деформации
        /// </summary>
        public DeformationMode GetDeformationMode()
        {
            return deformationMode;
        }

        /// <summary>
        /// Установить режим восстановления
        /// </summary>
        public void SetAllowRecovery(bool allow)
        {
            allowRecovery = allow;
        }

        /// <summary>
        /// Получить текущий режим восстановления
        /// </summary>
        public bool GetAllowRecovery()
        {
            return allowRecovery;
        }

        /// <summary>
        /// Установить максимальную глубину вмятины
        /// </summary>
        public void SetMaxDamageDepth(float depth)
        {
            maxDamageDepth = Mathf.Max(0.01f, depth);
        }

        /// <summary>
        /// Установить силу деформации
        /// </summary>
        public void SetDeformationStrength(float strength)
        {
            deformationStrength = Mathf.Max(0.01f, strength);
        }

        /// <summary>
        /// Установить радиус деформации
        /// </summary>
        public void SetDeformationRadius(float radius)
        {
            deformationRadius = Mathf.Max(0.01f, radius);
        }

        /// <summary>
        /// Получить количество примененных деформаций
        /// </summary>
        public int GetTotalDeformations()
        {
            return totalDeformations;
        }

        /// <summary>
        /// Получить текущую степень деформации (среднее смещение вершин)
        /// </summary>
        public float GetAverageDeformation()
        {
            float totalDeformation = 0f;
            for (int i = 0; i < displacedVertices.Length; i++)
            {
                totalDeformation += Vector3.Distance(displacedVertices[i], originalVertices[i]);
            }
            return totalDeformation / displacedVertices.Length;
        }

        private void OnDestroy()
        {
            // Очищаем созданный меш
            if (deformingMesh != null)
            {
                Destroy(deformingMesh);
            }
        }

#if UNITY_EDITOR
        private void OnDrawGizmosSelected()
        {
            // Визуализация радиуса деформации в редакторе
            if (Application.isPlaying && displacedVertices != null)
            {
                // Цвет в зависимости от режима
                switch (deformationMode)
                {
                    case DeformationMode.Bounce:
                        Gizmos.color = Color.green;
                        break;
                    case DeformationMode.Damage:
                        Gizmos.color = Color.red;
                        break;
                    case DeformationMode.Mixed:
                        Gizmos.color = Color.yellow;
                        break;
                }

                Gizmos.DrawWireSphere(transform.position, deformationRadius);

                // Показываем информацию о деформации
                if (showDebugInfo)
                {
                    UnityEditor.Handles.Label(transform.position + Vector3.up * 0.3f,
                        $"Mode: {deformationMode}\n" +
                        $"Hits: {totalDeformations}\n" +
                        $"Avg Deform: {GetAverageDeformation():F3}");
                }
            }
        }
#endif
    }
}
