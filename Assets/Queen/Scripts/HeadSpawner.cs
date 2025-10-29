using UnityEngine;
using System.Collections;
using System.Collections.Generic;

namespace Queen
{
    /// <summary>
    /// Скрипт для появления головы через URP шейдер с эффектом растворения
    /// Поддерживает последовательное появление нескольких мешей с цветными краями
    /// </summary>
    public class HeadSpawner : MonoBehaviour
    {
        [Header("Spawn Settings")]
        [Tooltip("Задержка перед началом появления (секунды)")]
        [SerializeField] private float spawnDelay = 0f;
        [Tooltip("Длительность эффекта появления (секунды)")]
        [SerializeField] private float spawnDuration = 2.0f;
        [SerializeField] private AnimationCurve spawnCurve = AnimationCurve.EaseInOut(0, 0, 1, 1);
        [SerializeField] private bool spawnOnStart = true;

        [Header("Mesh Renderers")]
        [Tooltip("Список Renderer'ов для последовательного появления")]
        [SerializeField] private List<Renderer> meshRenderers = new List<Renderer>();
        [Tooltip("Задержка между появлением мешей (секунды)")]
        [SerializeField] private float delayBetweenMeshes = 0.5f;

        [Header("Shader Properties")]
        [Tooltip("Имя свойства в шейдере для контроля растворения (обычно _DissolveAmount или _Cutoff)")]
        [SerializeField] private string dissolvePropertyName = "_DissolveAmount";
        [Tooltip("Направление появления: 0 = снизу вверх, 1 = сверху вниз")]
        [SerializeField] private bool topToBottom = true;
        [Tooltip("Имя свойства направления растворения")]
        [SerializeField] private string dissolveDirectionPropertyName = "_DissolveDirection";

        [Header("Edge Color")]
        [Tooltip("Цвет краев при появлении")]
        [SerializeField] private Color edgeColor = Color.cyan;
        [Tooltip("Имя свойства цвета краев в шейдере")]
        [SerializeField] private string edgeColorPropertyName = "_EdgeColor";
        [Tooltip("Ширина цветных краев")]
        [SerializeField] private float edgeWidth = 0.1f;
        [Tooltip("Имя свойства ширины краев")]
        [SerializeField] private string edgeWidthPropertyName = "_EdgeWidth";

        [Header("Sound")]
        [SerializeField] private AudioSource audioSource;
        [SerializeField] private List<AudioClip> spawnSounds = new List<AudioClip>();
        [Tooltip("Проигрывать звук после полного появления")]
        [SerializeField] private bool playSoundAfterSpawn = true;
        [Tooltip("Задержка перед проигрыванием звука после появления")]
        [SerializeField] private float soundDelayAfterSpawn = 0.2f;

        [Header("Base Color")]
        [Tooltip("Базовый цвет меша (без текстуры)")]
        [SerializeField] private Color baseColor = Color.white;
        [Tooltip("Имя свойства базового цвета")]
        [SerializeField] private string baseColorPropertyName = "_BaseColor";

        [Header("Debug")]
        [SerializeField] private bool showDebugInfo = false;

        private List<Material[]> originalMaterials = new List<Material[]>();
        private List<Material[]> instanceMaterials = new List<Material[]>();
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

            // Сохраняем оригинальные материалы и создаем инстансы
            SetupMaterials();

            if (spawnOnStart)
            {
                StartSpawn();
            }
        }

        /// <summary>
        /// Настройка материалов для эффекта растворения
        /// </summary>
        private void SetupMaterials()
        {
            originalMaterials.Clear();
            instanceMaterials.Clear();

            foreach (Renderer renderer in meshRenderers)
            {
                if (renderer == null) continue;

                // Сохраняем оригинальные материалы
                originalMaterials.Add(renderer.sharedMaterials);

                // Создаем копии материалов для каждого Renderer
                Material[] materials = renderer.materials; // Автоматически создает инстансы
                instanceMaterials.Add(materials);

                // Настраиваем начальное состояние (полностью невидимый)
                foreach (Material mat in materials)
                {
                    if (mat.HasProperty(dissolvePropertyName))
                    {
                        mat.SetFloat(dissolvePropertyName, 0f); // Всегда начинаем с 0 (невидимый)
                    }

                    // Настраиваем направление растворения
                    if (mat.HasProperty(dissolveDirectionPropertyName))
                    {
                        Vector4 direction = topToBottom ? new Vector4(0, -1, 0, 0) : new Vector4(0, 1, 0, 0);
                        mat.SetVector(dissolveDirectionPropertyName, direction);
                    }

                    // Настраиваем цвета
                    if (mat.HasProperty(baseColorPropertyName))
                    {
                        mat.SetColor(baseColorPropertyName, baseColor);
                    }

                    if (mat.HasProperty(edgeColorPropertyName))
                    {
                        mat.SetColor(edgeColorPropertyName, edgeColor);
                    }

                    if (mat.HasProperty(edgeWidthPropertyName))
                    {
                        mat.SetFloat(edgeWidthPropertyName, edgeWidth);
                    }
                }

                // Деактивируем Renderer до начала спавна
                renderer.enabled = false;
            }

            if (showDebugInfo)
            {
                Debug.Log($"HeadSpawner: Setup {meshRenderers.Count} mesh renderers with dissolve effect");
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
            if (meshIndex >= instanceMaterials.Count)
            {
                yield break;
            }

            Material[] materials = instanceMaterials[meshIndex];
            float elapsedTime = 0f;

            while (elapsedTime < spawnDuration)
            {
                elapsedTime += Time.deltaTime;
                float normalizedTime = Mathf.Clamp01(elapsedTime / spawnDuration);

                // Применяем кривую анимации
                float curveValue = spawnCurve.Evaluate(normalizedTime);

                // DissolveAmount всегда идет от 0 до 1
                float dissolveValue = curveValue;

                // Применяем к всем материалам этого меша
                foreach (Material mat in materials)
                {
                    if (mat != null && mat.HasProperty(dissolvePropertyName))
                    {
                        mat.SetFloat(dissolvePropertyName, dissolveValue);
                    }
                }

                yield return null;
            }

            // Устанавливаем финальное значение (полностью видимый)
            foreach (Material mat in materials)
            {
                if (mat != null && mat.HasProperty(dissolvePropertyName))
                {
                    mat.SetFloat(dissolvePropertyName, 1f);
                }

                // Опционально: убираем цветные края после появления
                if (mat.HasProperty(edgeWidthPropertyName))
                {
                    mat.SetFloat(edgeWidthPropertyName, 0f);
                }
            }

            if (showDebugInfo)
            {
                Debug.Log($"HeadSpawner: Mesh {meshIndex} ({meshRenderers[meshIndex].name}) spawned");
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
            audioSource.PlayOneShot(clip);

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

            // Сбрасываем все меши в невидимое состояние
            for (int i = 0; i < instanceMaterials.Count; i++)
            {
                Material[] materials = instanceMaterials[i];
                foreach (Material mat in materials)
                {
                    if (mat != null && mat.HasProperty(dissolvePropertyName))
                    {
                        mat.SetFloat(dissolvePropertyName, 0f); // Всегда 0 = невидимый
                    }

                    if (mat != null && mat.HasProperty(edgeWidthPropertyName))
                    {
                        mat.SetFloat(edgeWidthPropertyName, edgeWidth);
                    }

                    // Восстанавливаем направление
                    if (mat.HasProperty(dissolveDirectionPropertyName))
                    {
                        Vector4 direction = topToBottom ? new Vector4(0, -1, 0, 0) : new Vector4(0, 1, 0, 0);
                        mat.SetVector(dissolveDirectionPropertyName, direction);
                    }
                }

                if (i < meshRenderers.Count && meshRenderers[i] != null)
                {
                    meshRenderers[i].enabled = false;
                }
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
                if (meshRenderers[i] != null)
                {
                    meshRenderers[i].enabled = true;
                }

                if (i < instanceMaterials.Count)
                {
                    Material[] materials = instanceMaterials[i];
                    foreach (Material mat in materials)
                    {
                        if (mat != null && mat.HasProperty(dissolvePropertyName))
                        {
                            mat.SetFloat(dissolvePropertyName, 1f); // 1 = полностью видимый
                        }

                        if (mat != null && mat.HasProperty(edgeWidthPropertyName))
                        {
                            mat.SetFloat(edgeWidthPropertyName, 0f);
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
#endif
    }
}
