using UnityEngine;
using UnityEngine.Rendering;
using UnityEditor;
using UnityEditor.SceneManagement;
using System.Collections.Generic;

internal static class PelhamLighting
{
    public static void BakeSky()
    {
        const string folder = "Assets/Format/Resources/";
        if (!AssetDatabase.IsValidFolder("Assets/Format/Resources")) AssetDatabase.CreateFolder("Assets/Format","Resources");
        var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(folder+"PelhamClouds.asset");
        var generated = new Texture2D(1024,512,TextureFormat.RGBAHalf,true,true);
        var pixels = new Color[1024*512];
        for (int y=0;y<512;y++)
        for (int x=0;x<1024;x++)
        {
            float angle = x*Mathf.PI/512;
            float elevation = (y-256)*Mathf.PI/512;
            float radius = Mathf.Cos(elevation)*1.6f/(.18f+Mathf.Max(0,Mathf.Sin(elevation)));
            float u = 9+radius*Mathf.Cos(angle), v = 8+radius*Mathf.Sin(angle);
            float cloud = 0;
            for (int octave=1;octave<=32;octave*=2)
                cloud += (Mathf.PerlinNoise(u*octave,v*octave)-.5f)/octave;
            float light = Mathf.Clamp(.61f+cloud*.66f,.24f,1.35f);
            Color haze = new Color(.34f,.38f,.42f);
            pixels[y*1024+x] = Color.Lerp(haze,new Color(.85f,.9f,.96f)*light,Mathf.Clamp01(elevation*3));
        }
        generated.SetPixels(pixels);
        generated.Apply(true,false);
        if (texture) { EditorUtility.CopySerialized(generated,texture); EditorUtility.SetDirty(texture); AssetDatabase.SaveAssets(); return; }
        texture = generated;
        AssetDatabase.CreateAsset(texture,folder+"PelhamClouds.asset");
        var sky = new Material(Shader.Find("Skybox/Panoramic"));
        sky.SetTexture("_MainTex",texture);
        AssetDatabase.CreateAsset(sky,folder+"PelhamOvercast.mat");
        AssetDatabase.SaveAssets();
    }

    public static void Bake()
    {
        if (!Application.isBatchMode) return;
        var scene = EditorSceneManager.OpenScene("Assets/Format/Scenes/LondonLinePelham.unity");
        var house = GameObject.Find("Safe House").transform;
        var street = GameObject.Find("Pelham Street, Thurloe Street and the Bullnose").transform;
        var settings = Lightmapping.lightingSettings = new LightingSettings
        {
            bakedGI = true, lightmapResolution = 5,
            lightmapMaxSize = 1024, maxBounces = 2, directSampleCount = 16,
            indirectSampleCount = 48, environmentSampleCount = 32,
            mixedBakeMode = MixedLightingMode.IndirectOnly
        };
        string path = "Assets/Format/Scenes/Pelham.lighting";
        if (!AssetDatabase.LoadAssetAtPath<LightingSettings>(path)) AssetDatabase.CreateAsset(settings,path);
        else Lightmapping.lightingSettings = AssetDatabase.LoadAssetAtPath<LightingSettings>(path);
        int count = 0;
        foreach (var r in Object.FindObjectsByType<MeshRenderer>())
        {
            if (!r.TryGetComponent<MeshFilter>(out var filter) || !filter.sharedMesh || filter.sharedMesh.name != "Cube") continue;
            if (r.GetComponentInParent<GruntController>() || r.transform.IsChildOf(street)) continue;
            if (!r.transform.IsChildOf(house) && !r.name.ToLowerInvariant().Contains("floor")) continue;
            if (r.bounds.size.magnitude < .65f || r.name.ToLowerInvariant().Contains("door")) continue;
            GameObjectUtility.SetStaticEditorFlags(r.gameObject, GameObjectUtility.GetStaticEditorFlags(r.gameObject) | StaticEditorFlags.ContributeGI);
            r.receiveGI = ReceiveGI.Lightmaps;
            count++;
        }
        foreach (var light in house.GetComponentsInChildren<Light>())
            light.lightmapBakeType = LightmapBakeType.Mixed;
        var group = GameObject.Find("Pelham bounce probes") ?? new GameObject("Pelham bounce probes",typeof(LightProbeGroup));
        var points = new List<Vector3>();
        void Grid(Transform root, int x0,int x1,int z0,int z1,int step)
        {
            for(int x=x0;x<=x1;x+=step)
                for(int z=z0;z<=z1;z+=step)
                    foreach(float y in new[]{.45f,2.3f}) points.Add(root.TransformPoint(x,y,z));
        }
        Grid(house,-12,12,-12,24,4);
        Grid(street,-72,84,-48,156,12);
        foreach (var r in Object.FindObjectsByType<MeshRenderer>())
            if (r.name == "Concourse floor" || r.name == "Public walkway floor")
                GridAtFloor(r.bounds);
        void GridAtFloor(Bounds floor)
        {
            for(float x=floor.min.x+1;x<floor.max.x;x+=4)
                for(float z=floor.min.z+1;z<floor.max.z;z+=4)
                    foreach(float h in new[]{.4f,2.2f}) points.Add(new Vector3(x,floor.max.y+h,z));
        }
        group.GetComponent<LightProbeGroup>().probePositions = points.ToArray();
        Debug.Log($"PELHAM baking {count} renderers, {points.Count} probes, {house.GetComponentsInChildren<Light>().Length} lights");
        if (!Lightmapping.Bake()) throw new System.Exception("Bake failed");
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
        Debug.Log($"PELHAM baked {LightmapSettings.lightmaps.Length} maps");
    }
}
