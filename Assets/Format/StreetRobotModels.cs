using UnityEngine;

internal sealed class StreetRobotModels
{
    Material DogYellow, DogDark, DogGrey, DogPatch,
                    DroidRed, DroidRedD, DroidBlk, DroidTag,
                    GunMetal, GunDark, RedEye, AmberEye;

    Mesh UnitBox;

    readonly System.Action<Object> own;

    internal StreetRobotModels(Mesh cube, System.Action<Object> own)
    {
        UnitBox = cube;
        this.own = own;
        CreateMaterials();
    }

    internal GameObject BuildDogBot()
    {
        var root = new GameObject("DogBot_Hound");
        var body = Child(root.transform, "Body", new Vector3(0, 0.56f, 0));

        Part("CoreBelly", UnitBox, DogDark, body, new Vector3(0, 0, 0), new Vector3(0.28f, 0.16f, 0.72f));
        Part("TopShell", UnitBox, DogYellow, body, new Vector3(0, 0.08f, -0.02f), new Vector3(0.26f, 0.09f, 0.56f));
        var sideL = Part("SidePlate_L", UnitBox, DogYellow, body, new Vector3(-0.145f, 0.02f, 0), new Vector3(0.05f, 0.14f, 0.48f));
        sideL.localEulerAngles = new Vector3(0, 0, 10f);
        var sideR = Part("SidePlate_R", UnitBox, DogYellow, body, new Vector3(0.145f, 0.02f, 0), new Vector3(0.05f, 0.14f, 0.48f));
        sideR.localEulerAngles = new Vector3(0, 0, -10f);

        Part("RearBattery", UnitBox, DogDark, body, new Vector3(0, 0.02f, -0.38f), new Vector3(0.24f, 0.14f, 0.18f));
        Part("TopRail", UnitBox, DogDark, body, new Vector3(0, 0.145f, 0.02f), new Vector3(0.08f, 0.03f, 0.44f));
        Part("SideVent", UnitBox, DogGrey, body, new Vector3(0.165f, 0.03f, 0.12f), new Vector3(0.02f, 0.055f, 0.14f));
        Part("StatusLED", UnitBox, AmberEye, body, new Vector3(0.17f, -0.01f, -0.12f), new Vector3(0.02f, 0.03f, 0.06f));

        var head = Child(body, "Head", new Vector3(0, 0.05f, 0.40f));
        Part("SensorCage", UnitBox, DogGrey, head, new Vector3(0, 0, 0.02f), new Vector3(0.26f, 0.19f, 0.18f));
        Part("VisorCavity", UnitBox, DogDark, head, new Vector3(0, -0.005f, 0.115f), new Vector3(0.21f, 0.11f, 0.04f));
        Part("Eye_L_Red", UnitBox, RedEye, head, new Vector3(-0.048f, -0.005f, 0.132f), new Vector3(0.052f, 0.032f, 0.02f));
        Part("Eye_R_Red", UnitBox, RedEye, head, new Vector3( 0.048f, -0.005f, 0.132f), new Vector3(0.052f, 0.032f, 0.02f));

        BuildDogLeg(body, "Leg_FL", -1,  0.28f);
        BuildDogLeg(body, "Leg_FR",  1,  0.28f);
        BuildDogLeg(body, "Leg_BL", -1, -0.30f);
        BuildDogLeg(body, "Leg_BR",  1, -0.30f);

        return root;
    }

    void BuildDogLeg(Transform body, string name, int sideX, float frontZ)
    {
        var hip = Child(body, name + "_Hip", new Vector3(sideX * 0.19f, 0, frontZ));
        Part("HipDrum", UnitBox, DogDark, hip, new Vector3(sideX * 0.02f, 0, 0), new Vector3(0.11f, 0.156f, 0.156f));

        var upper = Child(hip, name + "_Upper", Vector3.zero);
        var uSeg = Part("UpperArmor", UnitBox, DogYellow, upper, new Vector3(sideX*0.035f, -0.17f, 0), new Vector3(0.075f, 0.34f, 0.10f));
        uSeg.localEulerAngles = new Vector3(0, 0, sideX * 9f);
        Part("UpperCore", UnitBox, DogDark, upper, new Vector3(sideX*0.03f, -0.16f, 0), new Vector3(0.05f, 0.28f, 0.07f));

        var lower = Child(upper, name + "_Lower", new Vector3(sideX * 0.065f, -0.33f, 0));
        Part("KneeDrum", UnitBox, DogDark, lower, Vector3.zero, new Vector3(0.095f, 0.095f, 0.095f));
        Part("LowerStrut", UnitBox, DogDark, lower, new Vector3(0, -0.15f, 0), new Vector3(0.045f, 0.30f, 0.055f));

        var foot = Child(lower, name + "_Foot", new Vector3(0, -0.30f, 0.02f));
        Part("FootHoof", UnitBox, DogGrey, foot, Vector3.zero, new Vector3(0.09f, 0.055f, 0.13f));
        Part("FootTop", UnitBox, DogDark, foot, new Vector3(0, 0.02f, -0.02f), new Vector3(0.05f, 0.035f, 0.07f));
    }

    // ============================================================
    // LIGHT BATTLE DROID ("SKIRMISHER")
    // ============================================================
    internal GameObject BuildLightBattleDroid()
    {
        var root = new GameObject("LightBattleDroid_Skirmisher");

        var hips = Child(root.transform, "Hips", new Vector3(0, 0.86f, 0));
        Part("PelvisPod", UnitBox, DroidBlk, hips, Vector3.zero, new Vector3(0.24f, 0.14f, 0.22f));
        Part("RaceTag", UnitBox, DroidTag, hips, new Vector3(0, -0.02f, 0.04f), new Vector3(0.16f, 0.06f, 0.17f));
        Part("WaistStalk", UnitBox, DroidBlk, hips, new Vector3(0, 0.14f, 0), new Vector3(0.11f, 0.16f, 0.11f));

        var torso = Child(hips, "Torso", new Vector3(0, 0.24f, 0));
        Part("ChestRed", UnitBox, DroidRed, torso, new Vector3(0, 0.12f, 0.02f), new Vector3(0.30f, 0.28f, 0.20f));
        var chestTop = Part("ChestUpper", UnitBox, DroidRed, torso, new Vector3(0, 0.25f, 0.01f), new Vector3(0.24f, 0.14f, 0.19f));
        chestTop.localEulerAngles = new Vector3(-10f, 0, 0);
        Part("CenterSpine", UnitBox, DroidBlk, torso, new Vector3(0, 0.15f, 0.015f), new Vector3(0.075f, 0.34f, 0.215f));
        Part("ChestTag", UnitBox, DroidTag, torso, new Vector3(0, 0.16f, 0.135f), new Vector3(0.14f, 0.032f, 0.02f));
        Part("BackPack", UnitBox, DroidBlk, torso, new Vector3(0, 0.15f, -0.14f), new Vector3(0.20f, 0.24f, 0.11f));

        var head = Child(torso, "Head", new Vector3(0, 0.40f, 0.02f));
        Part("HeadShell", UnitBox, DroidRed, head, new Vector3(0, 0.06f, 0), new Vector3(0.17f, 0.13f, 0.19f));
        Part("VisorCavity", UnitBox, DroidBlk, head, new Vector3(0, 0.05f, 0.095f), new Vector3(0.14f, 0.08f, 0.04f));
        Part("Visor_Red", UnitBox, RedEye, head, new Vector3(0, 0.06f, 0.12f), new Vector3(0.12f, 0.028f, 0.02f));

        var armL = BuildDroidArm(torso, -1);
        var armR = BuildDroidArm(torso,  1);

        FitSidearm(armR, 1);
        FitSidearm(armL, -1);
        void FitSidearm(Transform hand, int side)
        {
            var gun = Child(torso, side > 0 ? "Right pistol" : "Left pistol", new Vector3(side*.225f,.23f,.415f));
            gun.localRotation = Quaternion.Euler(4,-side*2,0);
            var imported = CastleBravoWeapons.Mount("Pistol_R",gun,new Vector3(0,.004f,.003f),.91f);
            if (!imported)
            {
                Part("Slide",UnitBox,GunMetal,gun,new Vector3(0,.045f,.05f),new Vector3(.053f,.046f,.225f));
                Part("Frame",UnitBox,GunDark,gun,new Vector3(0,.005f,.045f),new Vector3(.06f,.038f,.195f));
                Part("Grip",UnitBox,GunDark,gun,new Vector3(0,-.06f,-.022f),new Vector3(.06f,.135f,.074f));
                Part("Blade sight",UnitBox,GunDark,gun,new Vector3(0,.075f,.14f),new Vector3(.018f,.014f,.026f));
            }
            var tip = Child(gun,"ShotOrigin",new Vector3(0,.045f,.165f));
            if (imported) CastleBravoWeapons.FitMuzzle(imported, tip, "Pistol_R_Barrel");
            var trigger = CastleBravoWeapons.Part(gun,"TriggerGrip");
            BattleDroidDisplay.PoseArm(hand,trigger ? trigger.position : gun.TransformPoint(new Vector3(0,-.06f,-.022f)),gun.forward);
        }
        BuildDroidLeg(hips, -1);
        BuildDroidLeg(hips,  1);

        return root;
    }

    Transform BuildDroidArm(Transform torso, int s)
    {
        var shoulder = Child(torso, s < 0 ? "Shoulder_L" : "Shoulder_R", new Vector3(s * 0.23f, 0.22f, 0));
        var guard = Part("ShoulderGuard", UnitBox, DroidRed, shoulder, new Vector3(s*0.03f, 0.02f, 0), new Vector3(0.09f, 0.13f, 0.16f));
        guard.localEulerAngles = new Vector3(0, 0, -s * 16f);

        var upper = Child(shoulder, s < 0 ? "UpperArm_L" : "UpperArm_R", new Vector3(s * 0.04f, -0.06f, 0));
        Part("UpperStrut", UnitBox, DroidBlk, upper, new Vector3(0, -0.12f, 0), new Vector3(0.055f, 0.24f, 0.06f));

        var forearm = Child(upper, s < 0 ? "Forearm_L" : "Forearm_R", new Vector3(0, -0.24f, 0));
        Part("ForearmArmor", UnitBox, DroidRedD, forearm, new Vector3(0, -0.12f, 0), new Vector3(0.085f, 0.24f, 0.10f));

        var hand = Child(forearm, s < 0 ? "Hand_L" : "Hand_R", new Vector3(0, -0.26f, 0));
        Part("HandBlock", UnitBox, DroidBlk, hand, new Vector3(0, -0.04f, 0), new Vector3(0.065f, 0.08f, 0.055f));
        return hand;
    }

    void BuildDroidLeg(Transform hips, int s)
    {
        var hip = Child(hips, s < 0 ? "Hip_L" : "Hip_R", new Vector3(s * 0.135f, -0.04f, 0));
        Part("HipDrum", UnitBox, DroidBlk, hip, new Vector3(s * 0.02f, 0, 0), new Vector3(0.13f, 0.17f, 0.17f));

        var thigh = Child(hip, s < 0 ? "Thigh_L" : "Thigh_R", new Vector3(s * 0.05f, -0.04f, 0));
        Part("ThighRed", UnitBox, DroidRed, thigh, new Vector3(0, -0.14f, 0), new Vector3(0.095f, 0.28f, 0.11f));
        Part("ThighBlack", UnitBox, DroidBlk, thigh, new Vector3(0, -0.26f, 0), new Vector3(0.07f, 0.20f, 0.08f));

        var shin = Child(thigh, s < 0 ? "Shin_L" : "Shin_R", new Vector3(0, -0.36f, 0));
        Part("KneeDrum", UnitBox, DroidBlk, shin, Vector3.zero, new Vector3(0.11f, 0.116f, 0.116f));
        Part("ShinStrut", UnitBox, DroidBlk, shin, new Vector3(0, -0.20f, 0), new Vector3(0.06f, 0.40f, 0.07f));

        var foot = Child(shin, s < 0 ? "Foot_L" : "Foot_R", new Vector3(0, -0.42f, 0));
        Part("BladeFoot", UnitBox, DroidBlk, foot, new Vector3(0, -0.02f, 0.06f), new Vector3(0.065f, 0.035f, 0.22f));
        var toe = Part("ToePlate", UnitBox, DroidBlk, foot, new Vector3(0, 0.02f, 0.16f), new Vector3(0.07f, 0.07f, 0.04f));
        toe.localEulerAngles = new Vector3(-20f, 0, 0);
        Part("HeelSpur", UnitBox, DroidBlk, foot, new Vector3(0, 0.01f, -0.05f), new Vector3(0.05f, 0.05f, 0.06f));
    }

    // ============================================================
    // HELPERS
    // ============================================================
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
        DogYellow = MakeMat("Dog_Yellow", new Color(0.72f, 0.58f, 0.16f), 0.65f, 0.48f);
        DogDark   = MakeMat("Dog_Dark",   new Color(0.08f, 0.09f, 0.10f), 0.86f, 0.40f);
        DogGrey   = MakeMat("Dog_Grey",   new Color(0.43f, 0.45f, 0.48f), 0.80f, 0.38f);
        DogPatch  = MakeMat("Dog_Patch",  new Color(0.49f, 0.16f, 0.10f), 0.60f, 0.58f);

        DroidRed  = MakeMat("Skirm_Red",  new Color(0.64f, 0.15f, 0.11f), 0.62f, 0.42f);
        DroidRedD = MakeMat("Skirm_RedD", new Color(0.36f, 0.09f, 0.07f), 0.68f, 0.48f);
        DroidBlk  = MakeMat("Skirm_Black",new Color(0.07f, 0.08f, 0.09f), 0.88f, 0.36f);
        DroidTag  = MakeMat("Skirm_Tag",  new Color(0.84f, 0.86f, 0.90f), 0.25f, 0.50f);
        GunMetal  = MakeMat("Gun_Metal",  new Color(0.27f, 0.29f, 0.33f), 0.85f, 0.35f);
        GunDark   = MakeMat("Gun_Dark",   new Color(0.09f, 0.10f, 0.12f), 0.88f, 0.36f);

        RedEye    = MakeMat("Shared_RedEye", new Color(1.0f, 0.13f, 0.06f), 0f, 0.2f, new Color(1f, 0.13f, 0.06f), 5.8f);
        AmberEye  = MakeMat("Shared_Amber",  new Color(1.0f, 0.60f, 0.12f), 0f, 0.2f, new Color(1f, 0.60f, 0.12f), 4.0f);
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
