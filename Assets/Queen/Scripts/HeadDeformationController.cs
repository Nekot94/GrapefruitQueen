using UnityEngine;
using System.Collections.Generic;

namespace Queen
{
    /// <summary>
    /// Скрипт для управления деформацией головы при ударе VRконтроллером
    /// </summary>
    public class HeadDeformationController : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private MeshDeformer meshDeformer;
        [SerializeField] private Transform headTransform;

        [Header("Deformation Settings")]
        [SerializeField] private float maxForce = 5.0f;
        [SerializeField] private bool autoFindMeshDeformer = true;
        [SerializeField] private bool addPhysicsComponents = true;

        [Header("Sound Effects")]
        [SerializeField] private AudioSource audioSource;
        [SerializeField] private List<AudioClip> hitSounds = new List<AudioClip>();
        [SerializeField] private float minTimeBetweenSounds = 0.1f;

        [Header("Visual Effects")]
        [SerializeField] private ParticleSystem hitParticles;
        [SerializeField] private float particleEmissionCount = 10f;

        [Header("Event Manager")]
        [SerializeField] private DeformationEventManager eventManager;

        [Header("Animation")]
        [SerializeField] private Animator animator;
        [SerializeField] private string talkBoolName = "Talk";
        [SerializeField] private bool playAnimationOnHit = true;
        [SerializeField] private bool autoDisableTalkAfterSound = true;

        private float lastSoundTime = -999f;
        private Rigidbody headRigidbody;
        private Collider headCollider;
        private Coroutine talkDisableCoroutine;

        private void Awake()
        {
            InitializeComponents();
        }

        /// <summary>
        /// Инициализация 
        /// </summary>
        private void InitializeComponents()
        {
            // Автоматический поиск MeshDeformer
            if (meshDeformer == null && autoFindMeshDeformer)
            {
                meshDeformer = GetComponentInChildren<MeshDeformer>();

                if (meshDeformer == null)
                {
                    MeshFilter[] meshFilters = GetComponentsInChildren<MeshFilter>();
                    if (meshFilters.Length > 0)
                    {
                        meshDeformer = meshFilters[0].gameObject.AddComponent<MeshDeformer>();
                        Debug.Log($"MeshDeformer automatically added to {meshFilters[0].gameObject.name}");
                    }
                }
            }

            // Настройка Transform
            if (headTransform == null)
            {
                headTransform = transform;
            }

            // Добавление физических коммпонентов
            if (addPhysicsComponents)
            {
                SetupPhysics();
            }

            // Настройка AudioSource для звука
            if (audioSource == null)
            {
                audioSource = GetComponent<AudioSource>();
                if (audioSource == null && hitSounds.Count > 0)
                {
                    audioSource = gameObject.AddComponent<AudioSource>();
                    audioSource.playOnAwake = false;
                }
            }

            // Автоматический поиск EventManager
            if (eventManager == null)
            {
                eventManager = GetComponent<DeformationEventManager>();
            }

            // Автоматический поиск Animator
            if (animator == null)
            {
                animator = GetComponent<Animator>();
                if (animator == null)
                {
                    animator = GetComponentInChildren<Animator>();
                }
            }
        }

        /// <summary>
        /// Настройка физических компонентов
        /// </summary>
        private void SetupPhysics()
        {
            // Добавляем Rigidbody если его нет
            headRigidbody = GetComponent<Rigidbody>();
            if (headRigidbody == null)
            {
                headRigidbody = gameObject.AddComponent<Rigidbody>();
            }

            // Настраиваем Rigidbody
            headRigidbody.useGravity = false;
            headRigidbody.isKinematic = false;
            headRigidbody.mass = 1.0f;
            headRigidbody.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;

            // Добавляем Collider если его нет
            headCollider = GetComponent<Collider>();
            if (headCollider == null)
            {
                // Пробуем найти существующий коллайдер в потомках
                headCollider = GetComponentInChildren<Collider>();

                // Если не найден, добавляем MeshCollider
                if (headCollider == null)
                {
                    MeshFilter meshFilter = GetComponentInChildren<MeshFilter>();
                    if (meshFilter != null)
                    {
                        MeshCollider meshCollider = meshFilter.gameObject.AddComponent<MeshCollider>();
                        meshCollider.convex = true;
                        headCollider = meshCollider;
                        Debug.Log("MeshCollider added to head");
                    }
                    else
                    {
                        // В крайнем случае добавляем SphereCollider
                        headCollider = gameObject.AddComponent<SphereCollider>();
                        Debug.LogWarning("SphereCollider added as fallback");
                    }
                }
            }
        }

        /// <summary>
        /// Для удара в точке контакта
        /// </summary>
        public void ApplyHit(Vector3 hitPoint, float force)
        {
            if (meshDeformer == null)
            {
                Debug.LogWarning("MeshDeformer not found! Deformation disabled.");
                return;
            }

            // Ограничиваем силу максимальным значением
            force = Mathf.Min(force, maxForce);

            // Применяем деформацию
            meshDeformer.AddDeformationForce(hitPoint, force);

            // Воспроизводим звук
            PlayHitSound();

            // Создаем визуальные эффекты
            SpawnHitParticles(hitPoint); // пока не использую

            // Толаем неиного голову 
            if (headRigidbody != null)
            {
                Vector3 forceDirection = (hitPoint - headTransform.position).normalized;
                headRigidbody.AddForceAtPosition(forceDirection * force * 0.5f, hitPoint, ForceMode.Impulse);
            }

            // Воспроизводим анимацию
            PlayHitAnimation();

            // Уведомляем EventManager о ударе
            if (eventManager != null)
            {
                eventManager.OnHitDetected(hitPoint, force);
            }
        }

        /// <summary>
        /// Воспроизвести анимацию удара
        /// </summary>
        private void PlayHitAnimation()
        {
            if (!playAnimationOnHit || animator == null)
            {
                return;
            }

            // Проверяем bool Talk - воспроизводим только если Talk активен
            if (!string.IsNullOrEmpty(talkBoolName))
            {
                bool isTalking = animator.GetBool(talkBoolName);
                if (!isTalking)
                {
                    // Если Talk не активен, не воспроизводим анимацию
                    return;
                }
            }
        }

        /// <summary>
        /// Воспроизвести звук удара
        /// </summary>
        private void PlayHitSound()
        {
            if (audioSource == null || hitSounds.Count == 0)
            {
                return;
            }

            // Проверяем минимальное время между звуками
            if (Time.time - lastSoundTime < minTimeBetweenSounds)
            {
                return;
            }

            // Выбираем случайный звук из списка
            AudioClip clip = hitSounds[Random.Range(0, hitSounds.Count)];
            audioSource.pitch = Random.Range(0.9f, 1.1f); // Небольшая вариация высоты тона
            audioSource.PlayOneShot(clip);

            lastSoundTime = Time.time;

            if (animator != null && !string.IsNullOrEmpty(talkBoolName))
            {
                animator.SetBool(talkBoolName, true);
                Debug.Log($"Talk bool enabled for sound playback");
            }

            //  выключаем Talk после окончания звука
            if (autoDisableTalkAfterSound && clip != null)
            {
                // Останавливаем предыдущую корутину если она есть
                if (talkDisableCoroutine != null)
                {
                    StopCoroutine(talkDisableCoroutine);
                }

                // Запускаем новую корутину для отключения Talk
                talkDisableCoroutine = StartCoroutine(DisableTalkAfterSound(clip.length));
            }
        }

        /// <summary>
        /// Отключить Talk bool после окончания звука
        /// </summary>
        private System.Collections.IEnumerator DisableTalkAfterSound(float soundDuration)
        {
            // Ждем окончания звука
            yield return new WaitForSeconds(soundDuration);

            // Выключаем Talk bool
            if (animator != null && !string.IsNullOrEmpty(talkBoolName))
            {
                animator.SetBool(talkBoolName, false);
                Debug.Log($"Talk bool disabled after sound finished");
            }

            talkDisableCoroutine = null;
        }

        /// <summary>
        /// Создать частицы в точке удара (выглядело не очень оставил для экспериментов)
        /// </summary>
        private void SpawnHitParticles(Vector3 position)
        {
            if (hitParticles == null)
            {
                return;
            }

            // Устанавливаем позицию частиц
            hitParticles.transform.position = position;

            // Направляем частицы от точки удара
            var main = hitParticles.main;
            main.startRotation = Random.Range(0f, 360f) * Mathf.Deg2Rad;

            // Эмитируем частицы
            hitParticles.Emit((int)particleEmissionCount);
        }

        /// <summary>
        /// Сбросить деформацию головы к исходному состоянию (чтоы голву не разломамло)
        /// </summary>
        public void ResetDeformation()
        {
            if (meshDeformer != null)
            {
                meshDeformer.ResetDeformation();
            }
        }

        /// <summary>
        /// Включить/выключить физику головы
        /// </summary>
        public void SetPhysicsEnabled(bool enabled)
        {
            if (headRigidbody != null)
            {
                headRigidbody.isKinematic = !enabled;
            }

            if (headCollider != null)
            {
                headCollider.enabled = enabled;
            }
        }

#if UNITY_EDITOR
        private void OnValidate()
        {
            // Автоматическая настройка в редакторе
            if (meshDeformer == null && autoFindMeshDeformer)
            {
                meshDeformer = GetComponentInChildren<MeshDeformer>();
            }

            if (headTransform == null)
            {
                headTransform = transform;
            }
        }
#endif
    }
}
