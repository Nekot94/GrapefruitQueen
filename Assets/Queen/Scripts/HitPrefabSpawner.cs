using UnityEngine;
using System.Collections;
using Queen;

/// <summary>
/// Спавнит префабы в точке удара с анимацией роста, выравниванием по нормали и привязкой к мешу
/// </summary>
public class HitPrefabSpawner : MonoBehaviour
{
    [Header("Prefab Settings")]
    [SerializeField] private GameObject[] prefabsToSpawn;
    [SerializeField] private bool spawnRandomPrefab = true;

    [Header("Scale Settings")]
    [SerializeField] private float minScale = 0.5f;
    [SerializeField] private float maxScale = 1.5f;
    [SerializeField] private bool randomizeScale = true;

    [Header("Animation Settings")]
    [SerializeField] private AnimationCurve scaleCurve = AnimationCurve.EaseInOut(0, 0, 1, 1);
    [SerializeField] private float animationSpeed = 1.0f;
    [SerializeField] private float spawnDelay = 0f;

    [Header("Attachment Settings")]
    [SerializeField] private bool attachToMesh = true;
    [SerializeField] private bool alignToNormal = true;
    [SerializeField] private float rayDistance = 2f;

    [Header("Lifetime Settings")]
    [SerializeField] private bool autoDestroy = false;
    [SerializeField] private float lifetime = 5f;

    private void Start()
    {
        // Подписываемся на события деформации
        DeformationEventManager eventManager = FindObjectOfType<DeformationEventManager>();
        if (eventManager != null)
        {
            eventManager.onHit.AddListener(OnDeformationHit);
        }
        else
        {
            Debug.LogWarning("DeformationEventManager не найден! HitPrefabSpawner не сможет получать события ударов.");
        }
    }

    private void OnDeformationHit(Vector3 hitPoint, float force)
    {
        if (prefabsToSpawn == null || prefabsToSpawn.Length == 0)
        {
            Debug.LogWarning("Нет префабов для спавна!");
            return;
        }

        StartCoroutine(SpawnPrefabWithDelay(hitPoint, force));
    }

    private IEnumerator SpawnPrefabWithDelay(Vector3 hitPoint, float force)
    {
        // Задержка перед спавном
        if (spawnDelay > 0)
        {
            yield return new WaitForSeconds(spawnDelay);
        }

        // Выбираем префаб
        GameObject prefabToSpawn = spawnRandomPrefab
            ? prefabsToSpawn[Random.Range(0, prefabsToSpawn.Length)]
            : prefabsToSpawn[0];

        // Определяем нормаль поверхности через Raycast
        Vector3 surfaceNormal = (hitPoint - transform.position).normalized; // По умолчанию - направление от центра к точке удара

        if (alignToNormal)
        {
            // Пускаем луч от центра объекта к точке удара
            Vector3 rayOrigin = transform.position;
            Vector3 rayDirection = (hitPoint - transform.position).normalized;

            RaycastHit hitInfo;
            if (Physics.Raycast(rayOrigin, rayDirection, out hitInfo, rayDistance))
            {
                surfaceNormal = hitInfo.normal;
            }
            else
            {
                // Если не попали, пробуем наоборот - от точки удара к центру
                rayOrigin = hitPoint + rayDirection * 0.5f;
                rayDirection = -rayDirection;

                if (Physics.Raycast(rayOrigin, rayDirection, out hitInfo, rayDistance))
                {
                    surfaceNormal = hitInfo.normal;
                }
                else
                {
                    Debug.LogWarning("Не удалось найти поверхность для выравнивания нормали. Используется направление от центра.");
                }
            }
        }

        // Вычисляем поворот на основе нормали
        // Префаб будет "смотреть" в направлении нормали (вверх от поверхности)
        Quaternion rotation = alignToNormal
            ? Quaternion.LookRotation(surfaceNormal)
            : Quaternion.identity;

        // Спавним объект
        GameObject spawnedObject = Instantiate(prefabToSpawn, hitPoint, rotation);

        // Привязываем к мешу
        if (attachToMesh)
        {
            spawnedObject.transform.SetParent(transform, true);
        }

        // Определяем целевой масштаб
        float targetScale = randomizeScale
            ? Random.Range(minScale, maxScale)
            : maxScale;

        // Анимация роста
        yield return StartCoroutine(AnimateScale(spawnedObject, targetScale));

        // Автоудаление через время
        if (autoDestroy && lifetime > 0)
        {
            Destroy(spawnedObject, lifetime);
        }
    }

    private IEnumerator AnimateScale(GameObject obj, float targetScale)
    {
        if (obj == null) yield break;

        float elapsed = 0f;
        float duration = 1f / animationSpeed;
        Vector3 startScale = Vector3.zero;
        Vector3 endScale = Vector3.one * targetScale;

        while (elapsed < duration)
        {
            if (obj == null) yield break;

            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            float curveValue = scaleCurve.Evaluate(t);

            obj.transform.localScale = Vector3.Lerp(startScale, endScale, curveValue);

            yield return null;
        }

        if (obj != null)
        {
            obj.transform.localScale = endScale;
        }
    }

    private void OnDrawGizmosSelected()
    {
        // Визуализация расстояния raycast для выравнивания
        if (alignToNormal)
        {
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireSphere(transform.position, rayDistance);
        }
    }
}
