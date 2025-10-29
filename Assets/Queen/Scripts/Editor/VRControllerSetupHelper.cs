using UnityEngine;
using UnityEditor;

namespace Queen.Editor
{
    /// <summary>
    /// Помощник для настройки VR контроллеров с компонентом обнаружения столкновений
    /// </summary>
    public class VRControllerSetupHelper : EditorWindow
    {
        private GameObject leftController;
        private GameObject rightController;
        private bool addColliders = true;
        private bool setupRigidbody = true;
        private float colliderRadius = 0.05f;

        [MenuItem("Tools/Queen/VR Controller Setup Helper")]
        public static void ShowWindow()
        {
            VRControllerSetupHelper window = GetWindow<VRControllerSetupHelper>("VR Controller Setup");
            window.minSize = new Vector2(400, 300);
        }

        private void OnGUI()
        {
            EditorGUILayout.Space(10);
            EditorGUILayout.LabelField("VR Controller Setup Helper", EditorStyles.boldLabel);
            EditorGUILayout.HelpBox(
                "This tool helps you quickly setup VR controllers for collision detection with the Head deformation system.",
                MessageType.Info
            );

            EditorGUILayout.Space(10);

            // Поля для выбора контроллеров
            EditorGUILayout.LabelField("Controller References", EditorStyles.boldLabel);
            leftController = (GameObject)EditorGUILayout.ObjectField("Left Controller", leftController, typeof(GameObject), true);
            rightController = (GameObject)EditorGUILayout.ObjectField("Right Controller", rightController, typeof(GameObject), true);

            EditorGUILayout.Space(10);

            // Настройки
            EditorGUILayout.LabelField("Setup Options", EditorStyles.boldLabel);
            addColliders = EditorGUILayout.Toggle("Add Colliders", addColliders);

            if (addColliders)
            {
                EditorGUI.indentLevel++;
                colliderRadius = EditorGUILayout.Slider("Collider Radius", colliderRadius, 0.01f, 0.2f);
                EditorGUI.indentLevel--;
            }

            setupRigidbody = EditorGUILayout.Toggle("Setup Rigidbody", setupRigidbody);

            EditorGUILayout.Space(10);

            // Кнопка автопоиска контроллеров
            if (GUILayout.Button("Auto Find Controllers", GUILayout.Height(30)))
            {
                AutoFindControllers();
            }

            EditorGUILayout.Space(5);

            // Кнопка настройки
            EditorGUI.BeginDisabledGroup(leftController == null && rightController == null);

            if (GUILayout.Button("Setup Selected Controllers", GUILayout.Height(40)))
            {
                SetupControllers();
            }

            EditorGUI.EndDisabledGroup();

            EditorGUILayout.Space(10);

            // Статус
            DrawStatus();
        }

        /// <summary>
        /// Автоматический поиск контроллеров в сцене
        /// </summary>
        private void AutoFindControllers()
        {
            // Ищем по типичным именам
            string[] leftNames = { "LeftHand Controller", "Left Controller", "LeftHandController", "XR Controller (Left)" };
            string[] rightNames = { "RightHand Controller", "Right Controller", "RightHandController", "XR Controller (Right)" };

            GameObject[] allObjects = FindObjectsOfType<GameObject>();

            foreach (GameObject obj in allObjects)
            {
                string objName = obj.name;

                foreach (string leftName in leftNames)
                {
                    if (objName.Contains(leftName) && leftController == null)
                    {
                        leftController = obj;
                        Debug.Log($"Found left controller: {obj.name}");
                        break;
                    }
                }

                foreach (string rightName in rightNames)
                {
                    if (objName.Contains(rightName) && rightController == null)
                    {
                        rightController = obj;
                        Debug.Log($"Found right controller: {obj.name}");
                        break;
                    }
                }

                if (leftController != null && rightController != null)
                {
                    break;
                }
            }

            if (leftController == null && rightController == null)
            {
                EditorUtility.DisplayDialog(
                    "Controllers Not Found",
                    "Could not automatically find VR controllers in the scene. Please assign them manually.",
                    "OK"
                );
            }
            else
            {
                Repaint();
            }
        }

        /// <summary>
        /// Настройка выбранных контроллеров
        /// </summary>
        private void SetupControllers()
        {
            int setupCount = 0;

            if (leftController != null)
            {
                SetupSingleController(leftController, "Left");
                setupCount++;
            }

            if (rightController != null)
            {
                SetupSingleController(rightController, "Right");
                setupCount++;
            }

            EditorUtility.DisplayDialog(
                "Setup Complete",
                $"Successfully setup {setupCount} controller(s) for collision detection!",
                "OK"
            );

            Debug.Log($"VR Controller setup completed for {setupCount} controller(s)");
        }

        /// <summary>
        /// Настройка отдельного контроллера
        /// </summary>
        private void SetupSingleController(GameObject controller, string side)
        {
            Undo.RecordObject(controller, $"Setup {side} Controller");

            // Добавляем VRControllerCollisionDetector
            VRControllerCollisionDetector detector = controller.GetComponent<VRControllerCollisionDetector>();
            if (detector == null)
            {
                detector = Undo.AddComponent<VRControllerCollisionDetector>(controller);
                Debug.Log($"Added VRControllerCollisionDetector to {controller.name}");
            }

            // Настраиваем Rigidbody
            if (setupRigidbody)
            {
                Rigidbody rb = controller.GetComponent<Rigidbody>();
                if (rb == null)
                {
                    rb = Undo.AddComponent<Rigidbody>(controller);
                }

                rb.useGravity = false;
                rb.isKinematic = false;
                rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
                rb.mass = 0.1f;

                Debug.Log($"Configured Rigidbody on {controller.name}");
            }

            // Добавляем Collider
            if (addColliders)
            {
                Collider col = controller.GetComponent<Collider>();
                if (col == null)
                {
                    SphereCollider sphereCol = Undo.AddComponent<SphereCollider>(controller);
                    sphereCol.radius = colliderRadius;
                    Debug.Log($"Added SphereCollider to {controller.name}");
                }
            }

            EditorUtility.SetDirty(controller);
        }

        /// <summary>
        /// Отображение статуса компонентов на контроллерах
        /// </summary>
        private void DrawStatus()
        {
            EditorGUILayout.BeginVertical(EditorStyles.helpBox);
            EditorGUILayout.LabelField("Controller Status", EditorStyles.boldLabel);

            DrawControllerStatus("Left Controller", leftController);
            DrawControllerStatus("Right Controller", rightController);

            EditorGUILayout.EndVertical();
        }

        /// <summary>
        /// Отображение статуса отдельного контроллера
        /// </summary>
        private void DrawControllerStatus(string label, GameObject controller)
        {
            EditorGUILayout.BeginHorizontal();
            EditorGUILayout.LabelField(label, GUILayout.Width(120));

            if (controller == null)
            {
                EditorGUILayout.LabelField("Not assigned", EditorStyles.miniLabel);
            }
            else
            {
                bool hasDetector = controller.GetComponent<VRControllerCollisionDetector>() != null;
                bool hasRigidbody = controller.GetComponent<Rigidbody>() != null;
                bool hasCollider = controller.GetComponent<Collider>() != null;

                GUIStyle style = new GUIStyle(EditorStyles.miniLabel);
                style.normal.textColor = (hasDetector && hasRigidbody && hasCollider) ? Color.green : Color.yellow;

                string status = $"Detector: {(hasDetector ? "✓" : "✗")} | RB: {(hasRigidbody ? "✓" : "✗")} | Col: {(hasCollider ? "✓" : "✗")}";
                EditorGUILayout.LabelField(status, style);
            }

            EditorGUILayout.EndHorizontal();
        }
    }
}
