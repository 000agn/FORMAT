using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

public sealed partial class LondonLineArt
{
    bool? previousReflections;

    Material Scorch()
    {
        var stain = Finish(clear,"Diesel soot",new Color(.095f,.079f,.068f,.82f),.05f);
        var map = Own(new Texture2D(128,128,TextureFormat.RGBA32,true));
        for (int y=0;y<128;y++)
        for (int x=0;x<128;x++)
        {
            float noise = Mathf.PerlinNoise(x*.071f,y*.071f);
            float distance = new Vector2(x-64,y-64).magnitude/64;
            float alpha = Mathf.Clamp01((.63f+.35f*noise-distance)*4)*(.5f+.5f*noise);
            map.SetPixel(x,y,new Color(1,1,1,alpha));
        }
        map.Apply(true,true);
        stain.SetTexture("_BaseMap",map);
        stain.SetFloat("_Metallic",0);
        return stain;
    }

    void Illuminate(Transform root)
    {
        var lit = new System.Collections.Generic.Dictionary<Material,Material>();
        foreach (var renderer in root.GetComponentsInChildren<MeshRenderer>())
        {
            var source = renderer.sharedMaterial;
            if (!source || !source.HasProperty("_EmissionColor")) continue;
            if (source != lamp && source != opal && source.name != "Vault status lights" &&
                source.name != "Amber work lights" && source.name != "Access warning lights") continue;
            if (!lit.TryGetValue(source,out var glow))
            {
                glow = Own(new Material(source));
                glow.EnableKeyword("_EMISSION");
                Color tint = source.GetColor("_EmissionColor");
                if (tint.maxColorComponent < .01f) tint = source.color;
                glow.SetColor("_EmissionColor",tint*(1.85f/Mathf.Max(.01f,tint.maxColorComponent)));
                lit.Add(source,glow);
            }
            renderer.sharedMaterial = glow;
        }
    }

    void Atmosphere(Transform street)
    {
        previousReflections = QualitySettings.realtimeReflectionProbes;
        QualitySettings.realtimeReflectionProbes = true;
        Illuminate(transform.root);
        var camera = Camera.main;
        camera.allowHDR = true;
        var data = camera.GetUniversalAdditionalCameraData();
        data.renderPostProcessing = true;
        data.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
        data.antialiasingQuality = AntialiasingQuality.High;
        var volume = gameObject.AddComponent<Volume>();
        volume.isGlobal = true;
        volume.priority = 5;
        var profile = Own(ScriptableObject.CreateInstance<VolumeProfile>());
        volume.sharedProfile = profile;
        profile.Add<Tonemapping>().mode.Override(TonemappingMode.Neutral);
        var bloom = profile.Add<Bloom>();
        bloom.threshold.Override(1.05f);
        bloom.intensity.Override(.19f);
        bloom.scatter.Override(.53f);
        var grade = profile.Add<ColorAdjustments>();
        grade.postExposure.Override(.22f);
        grade.saturation.Override(-9);
        grade.contrast.Override(6);
        grade.colorFilter.Override(new Color(.96f,.98f,1));
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.ExponentialSquared;
        RenderSettings.fogDensity = .006f;
        RenderSettings.fogColor = new Color(.61f,.65f,.68f);
        var sky = Resources.Load<Material>("PelhamOvercast");
        if (sky)
        {
            RenderSettings.skybox = sky;
            camera.clearFlags = CameraClearFlags.Skybox;
        }
        Capture(street, new Vector3(0,3,16), new Vector3(180,40,190));
        Capture(street.parent, new Vector3(0,2,7), new Vector3(48,8,40));
        var vault = GameObject.Find("Vault plinth");
        if (vault) Capture(vault.transform,Vector3.zero,new Vector3(48,9,48));
    }

    void Capture(Transform root, Vector3 position, Vector3 size)
    {
        var probe = new GameObject("Local reflections").AddComponent<ReflectionProbe>();
        probe.transform.SetParent(transform, false);
        probe.transform.position = root.TransformPoint(position);
        if (root.name == "Vault plinth") probe.transform.position += Vector3.up*2 + root.forward*3;
        probe.mode = ReflectionProbeMode.Realtime;
        probe.refreshMode = ReflectionProbeRefreshMode.OnAwake;
        probe.timeSlicingMode = ReflectionProbeTimeSlicingMode.IndividualFaces;
        probe.resolution = 128;
        probe.boxProjection = true;
        probe.size = size;
        probe.importance = size.y < 10 ? 2 : 1;
        probe.nearClipPlane = .25f;
    }

    // Sample the same staggered joints as the colour map. Store smoothness in mask alpha.
    void Weather(Material material, int size, int width, int height, bool stagger, bool wet)
    {
        var normal = Own(new Texture2D(size,size,TextureFormat.RGBA32,true,true));
        var mask = wet ? Own(new Texture2D(size,size,TextureFormat.RGBA32,true,true)) : null;
        var relief = new Color32[size*size];
        var gloss = wet ? new Color32[size*size] : null;
        float Level(int x,int y)
        {
            y = (y+size)%size;
            int u = (x+size+(stagger && y/height%2==1 ? width/2 : 0))%width;
            return u<2 || y%height<2 ? 0 : 1;
        }
        for (int y=0;y<size;y++)
        for (int x=0;x<size;x++)
        {
            float pool = 0;
            if (wet)
            {
                float u = Mathf.Abs(2f*x/size-1), v = Mathf.Abs(2f*y/size-1);
                float noise = Mathf.PerlinNoise(3*u,4*v) + .18f*Mathf.PerlinNoise(17*u,15*v);
                pool = Mathf.SmoothStep(0,1,Mathf.InverseLerp(.68f,.75f,noise));
                gloss[y*size+x] = new Color(0,0,0,.43f+.49f*pool);
            }
            var n = new Vector3(Level(x-1,y)-Level(x+1,y),Level(x,y-1)-Level(x,y+1),3+pool*9).normalized;
            relief[y*size+x] = new Color(.5f+.5f*n.x,.5f+.5f*n.y,.5f+.5f*n.z,1);
        }
        normal.SetPixels32(relief);
        normal.Apply(true,true);
        material.SetTexture("_BumpMap",normal);
        material.EnableKeyword("_NORMALMAP");
        if (!mask) return;
        mask.SetPixels32(gloss);
        mask.Apply(true,true);
        material.SetTexture("_MetallicGlossMap",mask);
        material.EnableKeyword("_METALLICSPECGLOSSMAP");
        material.SetFloat("_Smoothness",1);
        material.color *= new Color(.77f,.8f,.83f,1);
    }
}
