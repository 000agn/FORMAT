using UnityEngine;

internal sealed class BattleDroidDisplay
{    Material MatArmorMain, MatArmorMid, MatFrame, MatStripe,
                    MatAmber, MatRedEye, MatRifleLight, MatRifleDark;

    readonly Mesh cube;
    readonly System.Action<Object> own;

    internal BattleDroidDisplay(Mesh cube, System.Action<Object> own)
    {
        this.cube = cube;
        this.own = own;
    }

    internal GameObject Build()
    {
        CreateMaterials();

        var root = new GameObject("AssaultBattleDroid_Root");

        // Hips
        var hips = Child(root.transform, "Hips", new Vector3(0, 1.02f, 0));
        Part("PelvisFrame", cube, MatFrame, hips, new Vector3(0, 0.07f, 0), new Vector3(0.28f, 0.14f, 0.20f));
        Part("PelvisArmor", cube, MatArmorMid, hips, new Vector3(0, -0.04f, 0), new Vector3(0.34f, 0.12f, 0.24f));

        // Torso
        var torso = Child(hips, "Torso", new Vector3(0, 0.26f, 0));
        Part("AbdomenFrame", cube, MatFrame, torso, new Vector3(0, -0.06f, 0), new Vector3(0.34f, 0.16f, 0.24f));
        Part("ChestMain", cube, MatArmorMain, torso, new Vector3(0, 0.16f, 0.01f), new Vector3(0.52f, 0.34f, 0.30f));
        Part("ChestPlate", cube, MatArmorMid, torso, new Vector3(0, 0.17f, 0.165f), new Vector3(0.38f, 0.22f, 0.05f));
        Part("ChestIDStripe", cube, MatStripe, torso, new Vector3(0, 0.20f, 0.195f), new Vector3(0.24f, 0.045f, 0.02f));
        Part("ChestRedSlit", cube, MatRedEye, torso, new Vector3(-0.08f, 0.10f, 0.195f), new Vector3(0.12f, 0.025f, 0.02f));
        Part("Backpack", cube, MatFrame, torso, new Vector3(0, 0.16f, -0.19f), new Vector3(0.36f, 0.30f, 0.14f));

        // Head
        var head = Child(torso, "Head", new Vector3(0, 0.53f, 0.01f));
        Part("HelmetMain", cube, MatArmorMain, head, new Vector3(0, 0.10f, 0), new Vector3(0.28f, 0.24f, 0.30f));
        Part("HelmetTop", cube, MatArmorMid, head, new Vector3(0, 0.24f, -0.01f), new Vector3(0.22f, 0.06f, 0.24f));
        Part("FaceCavity", cube, MatFrame, head, new Vector3(0, 0.08f, 0.135f), new Vector3(0.22f, 0.14f, 0.06f));
        Part("Eye_L_Red", cube, MatRedEye, head, new Vector3(-0.055f, 0.095f, 0.165f), new Vector3(0.052f, 0.026f, 0.025f));
        Part("Eye_R_Red", cube, MatRedEye, head, new Vector3( 0.055f, 0.095f, 0.165f), new Vector3(0.052f, 0.026f, 0.025f));
        Part("EarPod_L", cube, MatFrame, head, new Vector3(-0.17f, 0.09f, 0), new Vector3(0.055f, 0.15f, 0.14f));
        Part("EarPod_R", cube, MatFrame, head, new Vector3( 0.17f, 0.09f, 0), new Vector3(0.055f, 0.15f, 0.14f));

        var antL = Part("Antenna_L", cube, MatArmorMid, head, new Vector3(-0.12f, 0.34f, -0.03f), new Vector3(0.022f, 0.22f, 0.06f));
        antL.localEulerAngles = new Vector3(0, 0, 12f);
        var antR = Part("Antenna_R", cube, MatArmorMid, head, new Vector3( 0.12f, 0.34f, -0.03f), new Vector3(0.022f, 0.22f, 0.06f));
        antR.localEulerAngles = new Vector3(0, 0, -12f);

        // Arms
        BuildArm(torso, -1, out Transform handL);
        BuildArm(torso,  1, out Transform handR);

        // Legs
        BuildLeg(hips, -1);
        BuildLeg(hips,  1);

        var rifle = BuildRifle(torso);
        rifle.localPosition = new Vector3(.20f, .30f, .31f);
        rifle.localEulerAngles = new Vector3(6f, -14f, 0f);
        var trigger = CastleBravoWeapons.Part(rifle,"TriggerGrip");
        var support = CastleBravoWeapons.Part(rifle,"SupportGrip");
        PoseArm(handR, trigger ? trigger.position : rifle.TransformPoint(new Vector3(0, -.11f, -.105f)), rifle.forward);
        PoseArm(handL, support ? support.position : rifle.TransformPoint(new Vector3(0, -.115f, .38f)), rifle.forward);

        return root;
    }

    internal static void PoseArm(Transform hand, Vector3 grip, Vector3 forward)
    {
        Transform forearm = hand.parent;
        Transform upper = forearm.parent;
        float side = hand.name.EndsWith("_L") ? -1f : 1f;
        Vector3 wrist = grip - forward * (forearm.localPosition.magnitude * .19f);
        Vector3 elbow = Vector3.Lerp(upper.position, wrist, .5f) + new Vector3(side * .08f, -.27f, -.06f);
        upper.rotation = Quaternion.FromToRotation(Vector3.down, elbow - upper.position);
        forearm.position = elbow;
        forearm.rotation = Quaternion.FromToRotation(Vector3.down, wrist - elbow);
        hand.SetPositionAndRotation(wrist, Quaternion.FromToRotation(Vector3.down, forward));
    }

    void BuildArm(Transform torso, int side, out Transform handOut)
    {
        var shoulder = Child(torso, side < 0 ? "Shoulder_L" : "Shoulder_R",
                             new Vector3(side * 0.34f, 0.27f, 0));
        var pad = Part("Pauldron", cube, MatArmorMain, shoulder,
                       new Vector3(side * 0.06f, 0.04f, 0), new Vector3(0.22f, 0.16f, 0.26f));
        pad.localEulerAngles = new Vector3(0, 0, -side * 12f);

        var stripe = Part("Stripe", cube, MatStripe, shoulder,
                          new Vector3(side * 0.075f, 0.055f, 0), new Vector3(0.14f, 0.035f, 0.27f));
        stripe.localEulerAngles = new Vector3(0, 0, -side * 12f);

        var upper = Child(shoulder, side < 0 ? "UpperArm_L" : "UpperArm_R",
                          new Vector3(side * 0.08f, -0.10f, 0));
        Part("UpperFrame", cube, MatFrame, upper, new Vector3(0, -0.16f, 0), new Vector3(0.13f, 0.32f, 0.14f));
        Part("UpperArmor", cube, MatArmorMid, upper, new Vector3(0, -0.14f, 0), new Vector3(0.15f, 0.20f, 0.16f));

        var forearm = Child(upper, side < 0 ? "Forearm_L" : "Forearm_R", new Vector3(0, -0.36f, 0));
        Part("ForearmArmor", cube, MatArmorMain, forearm, new Vector3(0, -0.16f, 0), new Vector3(0.14f, 0.32f, 0.16f));
        Part("ForearmCore", cube, MatFrame, forearm, new Vector3(0, -0.16f, 0.08f), new Vector3(0.11f, 0.26f, 0.10f));

        var hand = Child(forearm, side < 0 ? "Hand_L" : "Hand_R", new Vector3(0, -0.40f, 0));
        Part("Palm", cube, MatFrame, hand, new Vector3(0, -0.05f, 0), new Vector3(0.10f, 0.11f, 0.07f));
        Part("Fingers", cube, MatFrame, hand, new Vector3(0, -0.13f, 0.01f), new Vector3(0.09f, 0.09f, 0.04f));

        handOut = hand;
    }

    void BuildLeg(Transform hips, int side)
    {
        var hip = Child(hips, side < 0 ? "Hip_L" : "Hip_R",
                        new Vector3(side * 0.155f, -0.02f, 0));
        Part("HipFrame", cube, MatFrame, hip, new Vector3(0, -0.08f, 0), new Vector3(0.16f, 0.15f, 0.20f));
        Part("HipPlate", cube, MatArmorMid, hip, new Vector3(0, -0.07f, 0.11f), new Vector3(0.09f, 0.09f, 0.03f));
        var warn = Part("WarningTriangle", cube, MatAmber, hip, new Vector3(0, -0.07f, 0.13f), new Vector3(0.045f, 0.045f, 0.015f));
        warn.localEulerAngles = new Vector3(0, 0, 45f);

        var thigh = Child(hip, side < 0 ? "Thigh_L" : "Thigh_R", new Vector3(0, -0.14f, 0));
        Part("ThighArmor", cube, MatArmorMain, thigh, new Vector3(0, -0.21f, 0.01f), new Vector3(0.19f, 0.42f, 0.22f));
        Part("ThighFront", cube, MatArmorMid, thigh, new Vector3(0, -0.20f, 0.12f), new Vector3(0.15f, 0.30f, 0.06f));

        var shin = Child(thigh, side < 0 ? "Shin_L" : "Shin_R", new Vector3(0, -0.46f, 0));
        Part("KneeCap", cube, MatArmorMid, shin, new Vector3(0, 0.02f, 0.09f), new Vector3(0.15f, 0.14f, 0.09f));
        Part("ShinArmor", cube, MatArmorMain, shin, new Vector3(0, -0.22f, 0), new Vector3(0.17f, 0.42f, 0.19f));
        Part("ShinCore", cube, MatFrame, shin, new Vector3(0, -0.22f, -0.05f), new Vector3(0.10f, 0.38f, 0.12f));

        var foot = Child(shin, side < 0 ? "Foot_L" : "Foot_R", new Vector3(0, -0.48f, 0));
        Part("FootMain", cube, MatFrame, foot, new Vector3(0, -0.04f, 0.04f), new Vector3(0.17f, 0.09f, 0.20f));
        Part("Toe_L", cube, MatArmorMid, foot, new Vector3(-0.045f, -0.05f, 0.16f), new Vector3(0.07f, 0.07f, 0.14f));
        Part("Toe_R", cube, MatArmorMid, foot, new Vector3( 0.045f, -0.05f, 0.16f), new Vector3(0.07f, 0.07f, 0.14f));
    }

    Transform BuildRifle(Transform handR)
    {
        var rifle = new GameObject("Rifle_Ref3").transform;
        rifle.SetParent(handR, false);
        rifle.localPosition = new Vector3(0.02f, -0.10f, 0.12f);
        rifle.localEulerAngles = new Vector3(8f, 3f, 0f);

        var imported = CastleBravoWeapons.Mount("AR_X",rifle,new Vector3(-.014f,0,-.044f),1.18f);
        if (imported)
        {
            var tip = Child(rifle, "ShotOrigin", new Vector3(0,.01f,.77f));
            CastleBravoWeapons.FitMuzzle(imported, tip, "AR_X_Barrel");
            return rifle;
        }
        Part("Receiver", cube, MatRifleLight, rifle, new Vector3(0, 0.01f, 0.06f), new Vector3(0.11f, 0.15f, 0.56f));
        Part("SidePlate", cube, MatArmorMid, rifle, new Vector3(0, 0.03f, 0.04f), new Vector3(0.125f, 0.09f, 0.34f));
        Part("TopSight", cube, MatRifleDark, rifle, new Vector3(0, 0.108f, 0.02f), new Vector3(0.075f, 0.055f, 0.26f));
        Part("Shroud", cube, MatRifleLight, rifle, new Vector3(0, 0, 0.42f), new Vector3(0.10f, 0.115f, 0.24f));
        Part("Barrel", cube, MatRifleDark, rifle, new Vector3(0, 0.01f, 0.60f), new Vector3(0.044f, 0.044f, 0.24f));
        Part("Muzzle", cube, MatRifleDark, rifle, new Vector3(0, 0.01f, 0.73f), new Vector3(0.064f, 0.064f, 0.075f));
        Part("Foregrip", cube, MatRifleDark, rifle, new Vector3(0, -0.125f, 0.38f), new Vector3(0.045f, 0.11f, 0.075f));
        Part("Grip", cube, MatRifleDark, rifle, new Vector3(0, -.113f, -.105f), new Vector3(.055f,.12f,.07f));
        Part("Magazine", cube, MatRifleDark, rifle, new Vector3(0, -.125f, .075f), new Vector3(.065f,.17f,.11f));
        Part("Stock", cube, MatRifleDark, rifle, new Vector3(0, -0.005f, -0.26f), new Vector3(0.06f, 0.12f, 0.18f));
        Child(rifle, "ShotOrigin", new Vector3(0,.01f,.77f));
        return rifle;
    }

    // --- Helpers ---
    Transform Child(Transform parent, string name, Vector3 pos)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        return go.transform;
    }

    Transform Part(string name, Mesh mesh, Material mat, Transform parent, Vector3 pos, Vector3 scale)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        go.transform.localScale = scale;
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        go.AddComponent<MeshRenderer>().sharedMaterial = mat;
        return go.transform;
    }

    void CreateMaterials()
    {
        MatArmorMain  = MakeMat("Droid_ArmorMain",  new Color(0.36f, 0.39f, 0.43f), 0.84f, 0.38f);
        MatArmorMid   = MakeMat("Droid_ArmorMid",   new Color(0.23f, 0.25f, 0.29f), 0.82f, 0.44f);
        MatFrame      = MakeMat("Droid_Frame",      new Color(0.07f, 0.08f, 0.09f), 0.90f, 0.34f);
        MatStripe     = MakeMat("Droid_Stripe",     new Color(0.85f, 0.87f, 0.90f), 0.35f, 0.45f);
        MatAmber      = MakeMat("Droid_Amber",      new Color(0.94f, 0.63f, 0.12f), 0.2f, 0.4f, new Color(0.94f, 0.63f, 0.12f), 0.8f);
        MatRedEye     = MakeMat("Droid_RedEye",     new Color(1.0f, 0.11f, 0.06f), 0.0f, 0.2f, new Color(1.0f, 0.11f, 0.06f), 5.5f);
        MatRifleLight = MakeMat("Droid_RifleLight", new Color(0.49f, 0.52f, 0.56f), 0.85f, 0.35f);
        MatRifleDark  = MakeMat("Droid_RifleDark",  new Color(0.09f, 0.10f, 0.12f), 0.88f, 0.36f);
    }

    Material MakeMat(string name, Color col, float metal, float rough, Color? emit = null, float power = 4f)
    {
        var m = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = name };
        m.color = col;
        if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", metal);
        if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", 1f - rough);
        if (emit.HasValue)
        {
            m.color = Color.red;
            m.EnableKeyword("_EMISSION");
            m.SetColor("_EmissionColor", Color.red * Mathf.Min(power, 2f));
        }
        own(m);
        return m;
    }
}
