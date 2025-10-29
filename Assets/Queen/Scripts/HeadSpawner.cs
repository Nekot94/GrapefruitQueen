using UnityEngine;
using System.Collections;
using System.Collections.Generic;

namespace Queen
{
    /// <summary>
    /// Скрипт для появления головы с анимацией масштаба и изменением цвета материалов
    /// Работает со стандартными URP материалами (без кастомного шейдера)
    /// </summary>
    public class HeadSpawner : MonoBehaviour
    {
        [Header("Spawn Settings")]
        [Tooltip("Задержка перед началом появления (секунды)")]
        [SerializeField] private float spawnDelay = 0f;
        [Tooltip("Длительность эффекта появления (секунды)")]
        [SerializeField] private float spawnDuration = 2.0f;
        [Tooltip("Кривая анимации масштаба")]
        [SerializeField] private AnimationCurve scaleCurve = AnimationCurve.EaseInOut(0, 0, 1, 1);
        [SerializeField] private bool spawnOnStart = true;

        [Header("Mesh Renderers")]
        [Tooltip("Список Renderer'ов для последовательного появления")]
        [SerializeField] private List<Renderer> meshRenderers = new List<Renderer>();
        [Tooltip("Задержка между появлением мешей (секунды)")]
        [SerializeField] private float delayBetweenMeshes = 0.5f;

        [Header("Color Settings")]
        [Tooltip("Начальный цвет материалов при появлении")]
        [SerializeField] private Color initialColor = Color.red;
        [Tooltip("Финальный цвет материалов (обычно белый)")]
        [SerializeField] private Color finalColor = Color.white;
        [Tooltip("Анимировать изменение цвета")]
        [SerializeField] private bool animateColor = true;
        [Tooltip("Кривая анимации цвета")]
        [SerializeField] private AnimationCurve colorCurve = AnimationCurve.EaseInOut(0, 0, 1, 1);
        [Tooltip("Имя свойства цвета в материале")]
        [SerializeField] private string baseColorPropertyName = "_BaseColor";

        [Header("Sound")]
        [SerializeField] private AudioSource audioSource;
        [SerializeField] private List<AudioClip> spawnSounds = new List<AudioClip>();
        [Tooltip("Проигрывать звук после полного появления")]
        [SerializeField] private bool playSoundAfterSpawn = true;
        [Tooltip("Задержка перед проигрыванием звука после появления")]
        [SerializeField] private float soundDelayAfterSpawn = 0.2f;

        [Header("Debug")]
        [SerializeField] private bool showDebugInfo = false;

        private List<Material[]> originalMaterials = new List<Material[]>();
        private List<Material[]> instanceMaterials = new List<Material[]>();
        private List<Vector3> originalScales = new List<Vector3>();
        private bool isSpawning = false;
        private bool hasSpawned = false;

        private void Start()
        {
            // Автоматический поиск Renderer'ов если список пуст
            if (meshRenderers.Count == 0)
            {
                meshRenderers.AddRange(GetComponentsInChildren<Renderer>());
            }

            // Автоматический поиск AudioSource
            if (audioSource == null)
            {
                audioSource = GetComponent<AudioSource>();
            }

            // Сохраняем оригинальные данные
            SetupMeshes();

            if (spawnOnStart)
            {
                StartSpawn();
            }
        }

        /// <summary>
        /// Настройка мешей для эффекта появления
        /// </summary>
        private void SetupMeshes()
        {
            originalMaterials.Clear();
            instanceMaterials.Clear();
            originalScales.Clear();

            foreach (Renderer renderer in meshRenderers)
            {
                if (renderer == null) continue;

                // Сохраняем оригинальные материалы
                originalMaterials.Add(renderer.sharedMaterials);

                // Создаем копии материалов для каждого Renderer
                Material[] materials = renderer.materials; // Автоматически создает инстансы
                instanceMaterials.Add(materials);

                // Сохраняем оригинальный масштаб
                originalScales.Add(renderer.transform.localScale);

                // Настраиваем начальное состояние
                // Устанавливаем начальный цвет
                if (animateColor)
                {
                    foreach (Material mat in materials)
                    {
                        if (mat.HasProperty(baseColorPropertyName))
                        {
                            mat.SetColor(baseColorPropertyName, initialColor);
                        }
                    }
                }

                // Устанавливаем масштаб в 0
                renderer.transform.localScale = Vector3.zero;

                // Деактивируем Renderer до начала спавна
                renderer.enabled = false;
            }

            if (showDebugInfo)
            {
                Debug.Log($"HeadSpawner: Setup {meshRenderers.Count} mesh renderers");
            }
        }

        /// <summary>
        /// Начать процесс появления
        /// </summary>
        public void StartSpawn()
        {
            if (isSpawning || hasSpawned)
            {
                if (showDebugInfo)
                {
                    Debug.LogWarning("HeadSpawner: Already spawning or has spawned");
                }
                return;
            }

            StartCoroutine(SpawnSequence());
        }

        /// <summary>
        /// Последовательность появления всех мешей
        /// </summary>
        private IEnumerator SpawnSequence()
        {
            isSpawning = true;

            // Начальная задержка
            if (spawnDelay > 0)
            {
                yield return new WaitForSeconds(spawnDelay);
            }

            if (showDebugInfo)
            {
                Debug.Log($"HeadSpawner: Starting spawn sequence for {meshRenderers.Count} meshes");
            }

            // Появление каждого меша по очереди
            for (int i = 0; i < meshRenderers.Count; i++)
            {
                if (meshRenderers[i] == null) continue;

                // Активируем Renderer
                meshRenderers[i].enabled = true;

                // Запускаем анимацию появления для этого меша
                yield return StartCoroutine(SpawnMesh(i));

                // Задержка перед следующим мешом
                if (i < meshRenderers.Count - 1 && delayBetweenMeshes > 0)
                {
                    yield return new WaitForSeconds(delayBetweenMeshes);
                }
            }

            isSpawning = false;
            hasSpawned = true;

            if (showDebugInfo)
            {
                Debug.Log("HeadSpawner: Spawn sequence completed");
            }

            // Проигрываем звук после полного появления
            if (playSoundAfterSpawn)
            {
                yield return new WaitForSeconds(soundDelayAfterSpawn);
                PlaySpawnSound();
            }
        }

        /// <summary>
        /// Анимация появления одного меша
        /// </summary>
        private IEnumerator SpawnMesh(int meshIndex)
        {
            if (meshIndex >= meshRenderers.Count || meshIndex >= instanceMaterials.Count)
            {
                yield break;
            }

            Renderer renderer = meshRenderers[meshIndex];
            Material[] materials = instanceMaterials[meshIndex];
            Vector3 targetScale = originalScales[meshIndex];

            float elapsedTime = 0f;

            while (elapsedTime < spawnDuration)
            {
                elapsedTime += Time.deltaTime;
                float normalizedTime = Mathf.Clamp01(elapsedTime / spawnDuration);

                // Применяем кривую анимации масштаба
                float scaleProgress = scaleCurve.Evaluate(normalizedTime);
                renderer.transform.localScale = Vector3.Lerp(Vector3.zero, targetScale, scaleProgress);

                // Анимация цвета
                if (animateColor)
                {
                    float colorProgress = colorCurve.Evaluate(normalizedTime);
                    Color currentColor = Color.Lerp(initialColor, finalColor, colorProgress);

                    foreach (Material mat in materials)
                    {
                        if (mat != null && mat.HasProperty(baseColorPropertyName))
                        {
                            mat.SetColor(baseColorPropertyName, currentColor);
                        }
                    }
                }

                yield return null;
            }

            // Устанавливаем финальные значения
            renderer.transform.localScale = targetScale;

            if (animateColor)
            {
                foreach (Material mat in materials)
                {
                    if (mat != null && mat.HasProperty(baseColorPropertyName))
                    {
                        mat.SetColor(baseColorPropertyName, finalColor);
                    }
                }
            }

            if (showDebugInfo)
            {
                Debug.Log($"HeadSpawner: Mesh {meshIndex} ({renderer.name}) spawned");
            }
        }

        /// <summary>
        /// Проиграть звук появления
        /// </summary>
        private void PlaySpawnSound()
        {
            if (audioSource == null || spawnSounds.Count == 0)
            {
                return;
            }

            // Выбираем случайный звук
            AudioClip clip = spawnSounds[Random.Range(0, spawnSounds.Count)];
            audioSource.PlayOneShot(clip, 1);

            if (showDebugInfo)
            {
                Debug.Log($"HeadSpawner: Playing spawn sound ({clip.name})");
            }
        }

        /// <summary>
        /// Сбросить состояние для повторного появления
        /// </summary>
        public void ResetSpawn()
        {
            StopAllCoroutines();
            isSpawning = false;
            hasSpawned = false;

            // Сбрасываем все меши в начальное состояние
            for (int i = 0; i < meshRenderers.Count; i++)
            {
                if (meshRenderers[i] == null) continue;

                // Сбрасываем масштаб
                meshRenderers[i].transform.localScale = Vector3.zero;

                // Сбрасываем цвет
                if (i < instanceMaterials.Count && animateColor)
                {
                    Material[] materials = instanceMaterials[i];
                    foreach (Material mat in materials)
                    {
                        if (mat != null && mat.HasProperty(baseColorPropertyName))
                        {
                            mat.SetColor(baseColorPropertyName, initialColor);
                        }
                    }
                }

                // Деактивируем Renderer
                meshRenderers[i].enabled = false;
            }

            if (showDebugInfo)
            {
                Debug.Log("HeadSpawner: Reset to initial state");
            }
        }

        /// <summary>
        /// Мгновенно показать все меши
        /// </summary>
        public void ShowImmediate()
        {
            StopAllCoroutines();
            isSpawning = false;
            hasSpawned = true;

            for (int i = 0; i < meshRenderers.Count; i++)
            {
                if (meshRenderers[i] == null) continue;

                // Включаем Renderer
                meshRenderers[i].enabled = true;

                // Устанавливаем финальный масштаб
                if (i < originalScales.Count)
                {
                    meshRenderers[i].transform.localScale = originalScales[i];
                }

                // Устанавливаем финальный цвет
                if (i < instanceMaterials.Count && animateColor)
                {
                    Material[] materials = instanceMaterials[i];
                    foreach (Material mat in materials)
                    {
                        if (mat != null && mat.HasProperty(baseColorPropertyName))
                        {
                            mat.SetColor(baseColorPropertyName, finalColor);
                        }
                    }
                }
            }

            if (showDebugInfo)
            {
                Debug.Log("HeadSpawner: Shown immediately");
            }
        }

        /// <summary>
        /// Проверить, завершился ли процесс появления
        /// </summary>
        public bool HasSpawned()
        {
            return hasSpawned;
        }

        /// <summary>
        /// Проверить, идет ли процесс появления
        /// </summary>
        public bool IsSpawning()
        {
            return isSpawning;
        }

        private void OnDestroy()
        {
            // Очищаем созданные материалы
            foreach (Material[] materials in instanceMaterials)
            {
                foreach (Material mat in materials)
                {
                    if (mat != null)
                    {
                        Destroy(mat);
                    }
                }
            }
        }

#if UNITY_EDITOR
        [ContextMenu("Test Spawn")]
        private void TestSpawn()
        {
            if (Application.isPlaying)
            {
                ResetSpawn();
                StartSpawn();
            }
            else
            {
                Debug.LogWarning("Test Spawn only works in Play Mode");
            }
        }

        [ContextMenu("Show Immediate")]
        private void TestShowImmediate()
        {
            if (Application.isPlaying)
            {
                ShowImmediate();
            }
            else
            {
                Debug.LogWarning("Show Immediate only works in Play Mode");
            }
        }

        [ContextMenu("Reset Spawn")]
        private void TestReset()
        {
            if (Application.isPlaying)
            {
                ResetSpawn();
            }
            else
            {
                Debug.LogWarning("Reset Spawn only works in Play Mode");
            }
        }
#endif
    }
}
