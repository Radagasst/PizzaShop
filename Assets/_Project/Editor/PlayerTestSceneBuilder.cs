#if UNITY_EDITOR
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using PizzaShop.Player;
using PizzaShop.CameraSystem;

namespace PizzaShop.EditorTools
{
    /// <summary>
    /// Menü: PizzaShop > Create Player Test Scene
    /// Zemin, birkaç engel, oyuncu ve kamerayı içeren bir test sahnesi kurar.
    /// </summary>
    public static class PlayerTestSceneBuilder
    {
        private const string Root = "Assets/_Project";
        private const string ScenePath = Root + "/Scenes/PlayerTest.unity";
        private const string MaterialFolder = Root + "/Materials";

        [MenuItem("PizzaShop/Create Player Test Scene")]
        public static void CreateScene()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            Directory.CreateDirectory(Root + "/Scenes");
            Directory.CreateDirectory(MaterialFolder);
            AssetDatabase.Refresh();

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // Işık
            var lightGo = new GameObject("Directional Light");
            var light = lightGo.AddComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = 1.2f;
            light.shadows = LightShadows.Soft;
            lightGo.transform.rotation = Quaternion.Euler(50f, -30f, 0f);
            RenderSettings.ambientMode = AmbientMode.Skybox;

            // Malzemeler
            var groundMat = GetOrCreateMaterial("Ground", new Color(0.35f, 0.55f, 0.35f));
            var obstacleMat = GetOrCreateMaterial("Obstacle", new Color(0.8f, 0.55f, 0.3f));
            var playerMat = GetOrCreateMaterial("Player", new Color(0.85f, 0.2f, 0.2f));
            var noseMat = GetOrCreateMaterial("PlayerNose", new Color(0.95f, 0.9f, 0.8f));

            // Zemin (100 x 100 metre)
            var ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
            ground.name = "Ground";
            ground.transform.localScale = new Vector3(10f, 1f, 10f);
            ground.GetComponent<Renderer>().sharedMaterial = groundMat;

            // Yön ve ölçek hissi için birkaç engel ve rampa
            var obstacles = new GameObject("Obstacles").transform;
            CreateBox("Box_1", new Vector3(5f, 0.5f, 5f), Vector3.one, obstacleMat, obstacles);
            CreateBox("Box_2", new Vector3(-6f, 1f, 8f), new Vector3(2f, 2f, 2f), obstacleMat, obstacles);
            CreateBox("Step", new Vector3(0f, 0.25f, 10f), new Vector3(4f, 0.5f, 2f), obstacleMat, obstacles);
            CreateBox("Wall", new Vector3(10f, 1.5f, 0f), new Vector3(0.5f, 3f, 10f), obstacleMat, obstacles);
            var ramp = CreateBox("Ramp", new Vector3(-8f, 0.9f, -6f), new Vector3(3f, 0.2f, 8f), obstacleMat, obstacles);
            ramp.transform.rotation = Quaternion.Euler(-15f, 0f, 0f);

            // Oyuncu
            var player = new GameObject("Player");
            player.transform.position = new Vector3(0f, 0.1f, 0f);
            var cc = player.AddComponent<CharacterController>();
            cc.height = 2f;
            cc.radius = 0.4f;
            cc.center = new Vector3(0f, 1f, 0f);
            var reader = player.AddComponent<PlayerInputReader>();
            var movement = player.AddComponent<PlayerMovement>();

            var body = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            body.name = "Body";
            Object.DestroyImmediate(body.GetComponent<Collider>());
            body.transform.SetParent(player.transform, false);
            body.transform.localPosition = new Vector3(0f, 1f, 0f);
            body.transform.localScale = new Vector3(0.8f, 1f, 0.8f);
            body.GetComponent<Renderer>().sharedMaterial = playerMat;

            // Karakterin baktığı yönü görmek için "burun"
            var nose = GameObject.CreatePrimitive(PrimitiveType.Cube);
            nose.name = "Nose";
            Object.DestroyImmediate(nose.GetComponent<Collider>());
            nose.transform.SetParent(player.transform, false);
            nose.transform.localPosition = new Vector3(0f, 1.5f, 0.4f);
            nose.transform.localScale = new Vector3(0.3f, 0.15f, 0.2f);
            nose.GetComponent<Renderer>().sharedMaterial = noseMat;

            // Kamera
            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            var cam = camGo.AddComponent<Camera>();
            cam.nearClipPlane = 0.1f;
            camGo.AddComponent<AudioListener>();
            var urpCamType = System.Type.GetType(
                "UnityEngine.Rendering.Universal.UniversalAdditionalCameraData, Unity.RenderPipelines.Universal.Runtime");
            if (urpCamType != null) camGo.AddComponent(urpCamType);
            camGo.transform.position = new Vector3(0f, 3f, -5f);
            var tpc = camGo.AddComponent<ThirdPersonCamera>();
            tpc.SetTarget(player.transform, reader);

            // Hareketi kameraya bağla
            var so = new SerializedObject(movement);
            so.FindProperty("cameraTransform").objectReferenceValue = camGo.transform;
            so.FindProperty("input").objectReferenceValue = reader;
            so.ApplyModifiedPropertiesWithoutUndo();

            var camSo = new SerializedObject(tpc);
            camSo.FindProperty("target").objectReferenceValue = player.transform;
            camSo.FindProperty("input").objectReferenceValue = reader;
            camSo.ApplyModifiedPropertiesWithoutUndo();

            EditorSceneManager.SaveScene(scene, ScenePath);
            AddSceneToBuildSettings(ScenePath);
            Selection.activeGameObject = player;

            Debug.Log("[PizzaShop] PlayerTest sahnesi oluşturuldu: " + ScenePath +
                      "  Play'e bas: WASD yürü, Shift koş, Space zıpla, fare kamera, Esc imleci serbest bırak.");
        }

        private static GameObject CreateBox(string name, Vector3 pos, Vector3 scale, Material mat, Transform parent)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            go.transform.localScale = scale;
            go.GetComponent<Renderer>().sharedMaterial = mat;
            return go;
        }

        private static Material GetOrCreateMaterial(string name, Color color)
        {
            string path = $"{MaterialFolder}/{name}.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat != null) return mat;

            var shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            mat = new Material(shader);
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
            mat.color = color;
            AssetDatabase.CreateAsset(mat, path);
            return mat;
        }

        private static void AddSceneToBuildSettings(string path)
        {
            var scenes = EditorBuildSettings.scenes.ToList();
            if (scenes.Any(s => s.path == path)) return;
            scenes.Insert(0, new EditorBuildSettingsScene(path, true));
            EditorBuildSettings.scenes = scenes.ToArray();
        }
    }
}
#endif
