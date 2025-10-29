using UnityEngine;
using UnityEditor;

namespace Queen.Editor
{
    /// <summary>
    /// Кастомный инспектор для HeadDeformationController
    /// Добавляет удобные кнопки для тестирования и настройки
    /// </summary>
    [CustomEditor(typeof(HeadDeformationController))]
    public class HeadDeformationControllerEditor : UnityEditor.Editor
    {
        private HeadDeformationController controller;
        private bool showTestingTools = false;
        private Vector3 testHitPoint;
        private float testForce = 1.0f;

        private void OnEnable()
        {
            controller = (HeadDeformationController)target;
        }

        public override void OnInspectorGUI()
        {
            // Отображаем стандартные поля
            DrawDefaultInspector();

            EditorGUILayout.Space(10);
            EditorGUILayout.LabelField("Quick Setup", EditorStyles.boldLabel);

            // Кнопка для автоматической настройки
            if (GUILayout.Button("Auto Setup All Components", GUILayout.Height(30)))
            {
                AutoSetup();
            }

            EditorGUILayout.Space(5);

            // Информация о статусе компонентов
            DrawComponentStatus();

            // Инструменты для тестирования в режиме Play
            if (Application.isPlaying)
            {
                EditorGUILayout.Space(10);
                showTestingTools = EditorGUILayout.Foldout(showTestingTools, "Testing Tools", true, EditorStyles.foldoutHeader);

                if (showTestingTools)
                {
                    EditorGUI.indentLevel++;
                    DrawTestingTools();
                    EditorGUI.indentLevel--;
                }
            }
            else
            {
                EditorGUILayout.Space(10);
                EditorGUILayout.HelpBox("Enter Play Mode to access testing tools", MessageType.Info);
            }

            // Кнопки для управления
            EditorGUILayout.Space(10);
            EditorGUILayout.LabelField("Controls", EditorStyles.boldLabel);

            EditorGUI.BeginDisabledGroup(!Application.isPlaying);

            if (GUILayout.Button("Reset Deformation"))
            {
                controller.ResetDeformation();
            }

            EditorGUI.EndDisabledGroup();
        }

        /// <summary>
        /// Автоматическая настройка всех компонентов
        /// </summary>
        private void AutoSetup()
        {
            Undo.RecordObject(controller.gameObject, "Auto Setup Head Deformation");

            // Проверяем MeshDeformer
            MeshDeformer meshDeformer = controller.GetComponentInChildren<MeshDeformer>();
            if (meshDeformer == null)
            {
                MeshFilter[] meshFilters = controller.GetComponentsInChildren<MeshFilter>();
                if (meshFilters.Length > 0)
                {
                    meshDeformer = Undo.AddComponent<MeshDeformer>(meshFilters[0].gameObject);
                    Debug.Log($"Added MeshDeformer to {meshFilters[0].gameObject.name}");
                }
            }

            // Проверяем Rigidbody
            Rigidbody rb = controller.GetComponent<Rigidbody>();
            if (rb == null)
            {
                rb = Undo.AddComponent<Rigidbody>(controller.gameObject);
                rb.useGravity = false;
                rb.isKinematic = false;
                Debug.Log("Added Rigidbody to Head");
            }

            // Проверяем Collider
            Collider col = controller.GetComponent<Collider>();
            if (col == null)
            {
                col = controller.GetComponentInChildren<Collider>();
                if (col == null)
                {
                    MeshFilter meshFilter = controller.GetComponentInChildren<MeshFilter>();
                    if (meshFilter != null)
                    {
                        MeshCollider meshCollider = Undo.AddComponent<MeshCollider>(meshFilter.gameObject);
                        meshCollider.convex = true;
                        Debug.Log("Added MeshCollider to Head");
                    }
                }
            }

            // Проверяем AudioSource
            AudioSource audioSource = controller.GetComponent<AudioSource>();
            if (audioSource == null)
            {
                audioSource = Undo.AddComponent<AudioSource>(controller.gameObject);
                audioSource.spatialBlend = 1.0f;
                audioSource.playOnAwake = false;
                Debug.Log("Added AudioSource to Head");
            }

            // Проверяем PlayerKnockback (новый компонент)
            PlayerKnockback knockback = controller.GetComponent<PlayerKnockback>();
            if (knockback == null)
            {
                knockback = Undo.AddComponent<PlayerKnockback>(controller.gameObject);
                Debug.Log("Added PlayerKnockback to Head");
            }

            // Проверяем HitPrefabSpawner (новый компонент)
            HitPrefabSpawner spawner = controller.GetComponent<HitPrefabSpawner>();
            if (spawner == null)
            {
                spawner = Undo.AddComponent<HitPrefabSpawner>(controller.gameObject);
                Debug.Log("Added HitPrefabSpawner to Head");
            }

            // Проверяем DeformationEventManager
            DeformationEventManager eventManager = controller.GetComponent<DeformationEventManager>();
            if (eventManager == null)
            {
                eventManager = Undo.AddComponent<DeformationEventManager>(controller.gameObject);
                Debug.Log("Added DeformationEventManager to Head");
            }

            EditorUtility.SetDirty(controller);
            Debug.Log("Auto setup completed! All components ready.");
        }

        /// <summary>
        /// Отображение статуса компонентов
        /// </summary>
        private void DrawComponentStatus()
        {
            EditorGUILayout.BeginVertical(EditorStyles.helpBox);
            EditorGUILayout.LabelField("Component Status", EditorStyles.miniLabel);

            DrawStatusLine("MeshDeformer", controller.GetComponentInChildren<MeshDeformer>() != null);
            DrawStatusLine("Rigidbody", controller.GetComponent<Rigidbody>() != null);
            DrawStatusLine("Collider", controller.GetComponent<Collider>() != null || controller.GetComponentInChildren<Collider>() != null);
            DrawStatusLine("AudioSource", controller.GetComponent<AudioSource>() != null);

            EditorGUILayout.Space(3);
            EditorGUILayout.LabelField("New Features", EditorStyles.miniLabel);
            DrawStatusLine("PlayerKnockback", controller.GetComponent<PlayerKnockback>() != null);
            DrawStatusLine("HitPrefabSpawner", controller.GetComponent<HitPrefabSpawner>() != null);
            DrawStatusLine("EventManager", controller.GetComponent<DeformationEventManager>() != null);
            DrawStatusLine("Animator", controller.GetComponent<Animator>() != null || controller.GetComponentInChildren<Animator>() != null);

            EditorGUILayout.EndVertical();
        }

        /// <summary>
        /// Отображение строки статуса компонента
        /// </summary>
        private void DrawStatusLine(string componentName, bool exists)
        {
            EditorGUILayout.BeginHorizontal();
            GUIStyle labelStyle = new GUIStyle(EditorStyles.label);
            labelStyle.normal.textColor = exists ? Color.green : Color.red;

            string status = exists ? "✓" : "✗";
            EditorGUILayout.LabelField(status, labelStyle, GUILayout.Width(20));
            EditorGUILayout.LabelField(componentName, EditorStyles.miniLabel);

            EditorGUILayout.EndHorizontal();
        }

        /// <summary>
        /// Инструменты для тестирования в режиме Play
        /// </summary>
        private void DrawTestingTools()
        {
            EditorGUILayout.BeginVertical(EditorStyles.helpBox);

            EditorGUILayout.LabelField("Simulate Hit", EditorStyles.boldLabel);

            EditorGUILayout.Space(5);

            // Настройка точки удара относительно объекта
            EditorGUILayout.LabelField("Hit Point (Local Offset)", EditorStyles.miniLabel);
            testHitPoint = EditorGUILayout.Vector3Field("", testHitPoint);

            EditorGUILayout.Space(5);

            // Сила удара
            testForce = EditorGUILayout.Slider("Force", testForce, 0.1f, 5.0f);

            EditorGUILayout.Space(5);

            // Кнопки для быстрого тестирования
            EditorGUILayout.BeginHorizontal();

            if (GUILayout.Button("Hit Front"))
            {
                SimulateHit(Vector3.forward * 0.15f, testForce);
            }

            if (GUILayout.Button("Hit Back"))
            {
                SimulateHit(Vector3.back * 0.15f, testForce);
            }

            EditorGUILayout.EndHorizontal();

            EditorGUILayout.BeginHorizontal();

            if (GUILayout.Button("Hit Left"))
            {
                SimulateHit(Vector3.left * 0.15f, testForce);
            }

            if (GUILayout.Button("Hit Right"))
            {
                SimulateHit(Vector3.right * 0.15f, testForce);
            }

            EditorGUILayout.EndHorizontal();

            EditorGUILayout.BeginHorizontal();

            if (GUILayout.Button("Hit Top"))
            {
                SimulateHit(Vector3.up * 0.15f, testForce);
            }

            if (GUILayout.Button("Hit Bottom"))
            {
                SimulateHit(Vector3.down * 0.15f, testForce);
            }

            EditorGUILayout.EndHorizontal();

            EditorGUILayout.Space(5);

            if (GUILayout.Button("Hit Custom Position", GUILayout.Height(25)))
            {
                SimulateHit(testHitPoint, testForce);
            }

            EditorGUILayout.EndVertical();
        }

        /// <summary>
        /// Симуляция удара для тестирования
        /// </summary>
        private void SimulateHit(Vector3 localOffset, float force)
        {
            if (controller == null || !Application.isPlaying)
            {
                return;
            }

            Vector3 worldHitPoint = controller.transform.TransformPoint(localOffset);
            controller.ApplyHit(worldHitPoint, force);

            Debug.Log($"Simulated hit at {worldHitPoint} with force {force}");
        }

        /// <summary>
        /// Визуализация в Scene View
        /// </summary>
        private void OnSceneGUI()
        {
            if (!Application.isPlaying || !showTestingTools)
            {
                return;
            }

            // Визуализируем тестовую точку удара
            Handles.color = Color.red;
            Vector3 worldPoint = controller.transform.TransformPoint(testHitPoint);
            Handles.SphereHandleCap(0, worldPoint, Quaternion.identity, 0.05f, EventType.Repaint);

            // Позволяем перемещать точку удара в Scene View
            EditorGUI.BeginChangeCheck();
            Vector3 newWorldPoint = Handles.PositionHandle(worldPoint, Quaternion.identity);
            if (EditorGUI.EndChangeCheck())
            {
                Undo.RecordObject(this, "Move Test Hit Point");
                testHitPoint = controller.transform.InverseTransformPoint(newWorldPoint);
            }

            // Отображаем метку
            Handles.Label(worldPoint + Vector3.up * 0.1f, $"Test Hit Point\nForce: {testForce:F2}");
        }
    }
}
