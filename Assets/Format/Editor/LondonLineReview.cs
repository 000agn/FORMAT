using System.IO;
using UnityEditor;
using UnityEngine;

internal static class LondonLineReview
{
    [MenuItem("FORMAT/London Line/Capture player views", true)]
    static bool CanCapture() => Application.isPlaying && Object.FindAnyObjectByType<LondonLineArt>() != null;

    [MenuItem("FORMAT/London Line/Capture player views")]
    static void Capture()
    {
        var root = Object.FindAnyObjectByType<LondonLineArt>().transform;
        var hall = root.Find("Station B — ticket hall and street entrance");
        var street = hall.Find("Pelham Street, Thurloe Street and the Bullnose");
        var player = GameObject.Find("Grunt");
        var source = player.GetComponentInChildren<Camera>();
        var camera = new GameObject("London Line review").AddComponent<Camera>();
        var target = RenderTexture.GetTemporary(1600, 900, 24);
        var pixels = new Texture2D(1600, 900, TextureFormat.RGB24, false);
        var previous = RenderTexture.active;
        const string folder = "Library/LondonLineReview";
        try
        {
            Directory.CreateDirectory(folder);
            camera.CopyFrom(source);
            camera.enabled = false;
            camera.targetTexture = target;
            camera.aspect = 16f / 9f;
            Physics.SyncTransforms();
            View("approach", street, 0, -.12f, 26, 180);
            View("forecourt", street, 9, 0, 10, 220);
            View("junction", street, 52, 0, 8, 100);
            View("gates", hall, -3.5f, 0, 7, 13);
            View("stairs", hall, 0, 0, 15, 0);
            View("street-exit", street, 0, 0, 1.3f, 0);
            View("escalators", hall, 0, 0, 5, 180);
            View("platform", root, -6, 1.08f, 34, 90);
            View("carriage", root, 19, 1.08f, 33.6f, 103);
            View("second-platform", root, 22, 1.08f, 47.7f, -90);
            Debug.Log("London Line player views saved in " + Path.GetFullPath(folder));
            var controller = player.GetComponent<CharacterController>();
            Check(hall, new Vector3(0,0,21), new Vector3(0,0,3));
            Check(hall, new Vector3(0,1.62f,27.4f), new Vector3(0,1.62f,39));
            foreach (float lane in new[] { -2.18f, 2.18f })
                Check(hall, new Vector3(lane,0,4), new Vector3(lane,0,-2));
            foreach (float track in new[] { 29.8f, 51.9f })
            foreach (float offset in new[] { -4f, 4f })
                Check(root, new Vector3(-12,1.08f,track+offset), new Vector3(45,1.08f,track+offset));

            void Check(Transform space, Vector3 start, Vector3 end)
            {
                int steps = Mathf.CeilToInt(Vector3.Distance(start,end) / .2f);
                float r = controller.radius;
                for (int i = 0; i <= steps; i++)
                {
                    var feet = space.TransformPoint(Vector3.Lerp(start,end,(float)i/steps));
                    var low = feet + Vector3.up * (r + .04f);
                    var high = feet + Vector3.up * (controller.height - r);
                    foreach (var hit in Physics.OverlapCapsule(low,high,r,Physics.DefaultRaycastLayers,
                                 QueryTriggerInteraction.Ignore))
                    {
                        if (hit.transform.IsChildOf(player.transform)) continue;
                        Debug.LogError($"Route blocked at {feet} by {hit.name}", hit);
                        return;
                    }
                }
                Debug.Log($"Capsule clear in {space.name} from {start} to {end}");
            }
        }
        finally
        {
            camera.targetTexture = null;
            RenderTexture.active = previous;
            RenderTexture.ReleaseTemporary(target);
            Object.Destroy(pixels);
            Object.Destroy(camera.gameObject);
        }

        void View(string title, Transform parent, float x, float y, float z, float yaw)
        {
            camera.transform.SetPositionAndRotation(parent.TransformPoint(x, y + source.transform.localPosition.y, z),
                parent.rotation * Quaternion.Euler(0, yaw, 0));
            camera.Render();
            RenderTexture.active = target;
            pixels.ReadPixels(new Rect(0, 0, target.width, target.height), 0, 0);
            pixels.Apply();
            File.WriteAllBytes(Path.Combine(folder, title + ".png"), pixels.EncodeToPNG());
        }
    }
}
