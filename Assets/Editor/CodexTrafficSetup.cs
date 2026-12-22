using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

[InitializeOnLoad]
internal static partial class CodexTrafficSetup
{
    static readonly string[] Names = { "Sport Car_39", "Police Car N_4", "Pick Up_11", "N_Muscle Car_10", "N Van_10", "Monster Truck_12", "Military Vehicle_3", "Hatchback Car_15", "Classic Car_9" };
    static readonly string ProbeFile = Path.Combine(Path.GetTempPath(), "avn-traffic-scene-probe.txt");
    static CodexTrafficSetup() => EditorApplication.delayCall += ApplyOnce;
    [MenuItem("Tools/Codex Traffic/Inspect")]
    static void Probe()
    {
        var scene = SceneManager.GetActiveScene();
        if (scene.name != "SampleScene" || EditorApplication.isPlayingOrWillChangePlaymode) return;
        var roots = scene.GetRootGameObjects().SelectMany(x => x.GetComponentsInChildren<Transform>(true)).Select(t => t.gameObject).ToArray();
        var s = new StringBuilder($"{scene.path} dirty={scene.isDirty}\n");
        foreach (string name in Names)
        {
            var car = roots.Single(x => x.name == name);
            var t = car.transform;
            s.AppendLine($"{name} pos={t.position:F3} forward={t.forward:F3} scale={t.lossyScale:F3}");
            foreach (var b in car.GetComponentsInChildren<Collider>(true)) s.AppendLine($"  {b.name} {b.GetType().Name} {b.bounds.center:F3} size={b.bounds.size:F3}");
            foreach (var w in car.GetComponentsInChildren<MeshRenderer>(true)) s.AppendLine($"  mesh {w.name} center={w.bounds.center:F3} right={w.transform.right:F3}");
        }
        var center = roots.Single(x => x.name == Names[0]).transform.position;
        Physics.SyncTransforms();
        for(int x=-75; x<=75; x+=15)
        for(int z=-75; z<=75; z+=15)
        {
            var p = center + new Vector3(x, 12, z);
            var hit = Physics.RaycastAll(p,Vector3.down,35,~0,QueryTriggerInteraction.Ignore).OrderByDescending(h=>h.point.y).FirstOrDefault(h=>!h.collider.transform.GetComponentsInParent<Transform>().Any(t => Names.Contains(t.name) || t.name == "Porsche"));
            if(hit.collider) s.AppendLine($"{x,3} {z,3} y={hit.point.y:F2} {hit.collider.name}");
        }
        File.WriteAllText(ProbeFile,s.ToString());
    }
}
internal static partial class CodexTrafficSetup
{
    static void ApplyOnce()
    {
        string result = Path.Combine(Path.GetTempPath(), "avn-traffic-scene-result.txt");
        var scene = SceneManager.GetActiveScene();
        if (EditorApplication.isPlayingOrWillChangePlaymode || scene.path != "Assets/Scenes/SampleScene.unity" || File.Exists(result)) return;
        const string label = "Set up nine traffic vehicles";
        Undo.IncrementCurrentGroup();
        int group = Undo.GetCurrentGroup();
        Undo.SetCurrentGroupName(label);
        try
        {
            var roots = scene.GetRootGameObjects();
            var cars = Names.Select(name => roots.SelectMany(root => root.GetComponentsInChildren<Transform>(true)).Single(t => t.name == name)).ToArray();
            var porsche = roots.Single(root => root.name == "Porsche");
            string BeforePorsche() => string.Join("\n", porsche.GetComponentsInChildren<Component>(true).Where(c => c).Select(c => EditorJsonUtility.ToJson(c)));
            string porscheState = BeforePorsche();
            if (roots.Any(root => root.name == "Traffic Waypoints")) throw new System.Exception("An existing traffic route was found");
            var tiles = new Vector2[] { new(-37,14), new(16,14), new(24,22), new(24,51), new(16,59), new(-37,59), new(-45,51), new(-45,22) };
            Vector3 anchor = cars[0].position;
            Physics.SyncTransforms();
            Vector3 RoadPoint(Vector2 offset)
            {
                var origin = anchor + new Vector3(offset.x, 10f, offset.y);
                var hit = Physics.RaycastAll(origin, Vector3.down, 20f, ~0, QueryTriggerInteraction.Ignore)
                    .Where(h => h.collider.name.Equals("road", System.StringComparison.OrdinalIgnoreCase))
                    .OrderByDescending(h => h.point.y).FirstOrDefault();
                if (!hit.collider) throw new System.Exception($"No road collider at {origin}");
                return hit.point;
            }
            var points = tiles.Select(RoadPoint).ToArray();
            var lengths = new float[tiles.Length];
            for (int i = 0; i < tiles.Length; i++)
            {
                Vector2 a = tiles[i], b = tiles[(i + 1) % tiles.Length];
                lengths[i] = Vector2.Distance(a, b);
                int samples = Mathf.CeilToInt(lengths[i] / 3);
                for (int j = 1; j < samples; j++) RoadPoint(Vector2.Lerp(a, b, (float)j / samples));
            }
            var route = new GameObject("Traffic Waypoints");
            Undo.RegisterCreatedObjectUndo(route, label);
            var waypoints = new TrafficWaypoint[points.Length];
            for (int i = 0; i < points.Length; i++)
            {
                var node = new GameObject($"Waypoint {i + 1:00}");
                Undo.RegisterCreatedObjectUndo(node, label);
                Undo.SetTransformParent(node.transform, route.transform, label);
                node.transform.position = points[i] + Vector3.up * 0.15f;
                waypoints[i] = Undo.AddComponent<TrafficWaypoint>(node);
            }
            for (int i = 0; i < waypoints.Length; i++)
            {
                Undo.RecordObject(waypoints[i], label);
                waypoints[i].nextWaypoints.Add(waypoints[(i + 1) % points.Length]);
            }
            float perimeter = lengths.Sum();
            var report = new StringBuilder();
            for (int i = 0; i < cars.Length; i++)
            {
                var car = cars[i];
                var wheels = car.GetComponentsInChildren<MeshRenderer>(true).Where(r => r.name.EndsWith(" Tire", System.StringComparison.Ordinal)).ToArray();
                if (wheels.Length != 4) throw new System.Exception($"{car.name} has {wheels.Length} tires");
                var box = car.GetComponent<BoxCollider>();
                if (!box) throw new System.Exception("Missing BoxCollider for " + car.name);
                float wheelBottom = wheels.Min(w => car.InverseTransformPoint(w.bounds.min).y);
                float top = box.center.y + box.size.y * 0.5f;
                Undo.RecordObject(box, label);
                box.center = new Vector3(box.center.x, (top + wheelBottom) * .5f, box.center.z);
                box.size = new Vector3(box.size.x, top - wheelBottom, box.size.z);
                PrefabUtility.RecordPrefabInstancePropertyModifications(box);
                float distance = (i + 0.3f) * perimeter / cars.Length;
                int segment = 0;
                while (distance >= lengths[segment]) distance -= lengths[segment++];
                int next = (segment + 1) % points.Length;
                Vector2 offset = Vector2.Lerp(tiles[segment], tiles[next], distance / lengths[segment]);
                Vector3 dir = points[next] - points[segment];
                dir.y = 0;
                Undo.RecordObject(car, label);
                car.SetPositionAndRotation(RoadPoint(offset) + Vector3.up * (.08f - wheelBottom), Quaternion.LookRotation(dir));
                PrefabUtility.RecordPrefabInstancePropertyModifications(car);
                var rb = car.GetComponent<Rigidbody>();
                if (!rb) rb = Undo.AddComponent<Rigidbody>(car.gameObject);
                Undo.RecordObject(rb, label);
                rb.mass = car.name == "Monster Truck_12" || car.name == "Military Vehicle_3" ? 2200f : 1400f;
                rb.constraints |= RigidbodyConstraints.FreezeRotationX | RigidbodyConstraints.FreezeRotationZ;
                rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
                rb.interpolation = RigidbodyInterpolation.Interpolate;
                var ai = car.GetComponent<TrafficCarAI>();
                if (!ai) ai = Undo.AddComponent<TrafficCarAI>(car.gameObject);
                Undo.RecordObject(ai, label);
                var settings = new SerializedObject(ai);
                settings.FindProperty("currentWaypoint").objectReferenceValue = waypoints[next];
                settings.FindProperty("maxSpeed").floatValue = 7f;
                settings.FindProperty("waypointReachDistance").floatValue = 1.4f;
                var sensor = settings.FindProperty("sensorOffset");
                sensor.vector3Value = new Vector3(0f, Mathf.Max(0.65f, box.center.y), 1.5f);
                var array = settings.FindProperty("wheels");
                array.arraySize = wheels.Length;
                for (int j = 0; j < wheels.Length; j++) array.GetArrayElementAtIndex(j).objectReferenceValue = wheels[j].transform;
                settings.ApplyModifiedProperties();
                PrefabUtility.RecordPrefabInstancePropertyModifications(ai);
                report.AppendLine($"{car.name} -> {waypoints[next].name}, {wheels.Length} wheels, {car.position:F2}");
            }
            if (BeforePorsche() != porscheState) throw new System.Exception("Porsche hierarchy changed");
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene)) throw new System.Exception("Unity could not save SampleScene");
            Undo.CollapseUndoOperations(group);
            Selection.objects = cars.Select(c => (UnityEngine.Object)c.gameObject).ToArray();
            File.WriteAllText(result, $"PASS {scene.path}; {cars.Length} cars, {waypoints.Length} waypoints; Porsche identical\n" + report);
        }
        catch (System.Exception e)
        {
            Undo.RevertAllDownToGroup(group);
            File.WriteAllText(result, e.ToString());
            Debug.LogException(e);
        }
    }
}