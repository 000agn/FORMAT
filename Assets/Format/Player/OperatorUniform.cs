using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using Bone = UnityEngine.HumanBodyBones;

// Fitted to the two SAS humanoids in player space. Dimensions below are millimetres.
internal sealed class OperatorUniform : MonoBehaviour
{
    readonly List<Object> owned = new();
    Transform frame;
    Material template;
    Mesh block, shell, tube, cloth, dome, plate;
    private Transform headAssembly;
    private Transform upperBody;
    private Renderer[] bodyRenderers;
    internal GameObject[] RamSlots { get; private set; }
    private readonly RifleArm[] arms = new RifleArm[2];
    private readonly Transform[,] gait = new Transform[2,3];
    private readonly Pose[,] gaitRest = new Pose[2,3];
    private float gaitPhase, gaitWeight;
    private StoreMotion motion;
    private bool triedMotion;
    internal OperatorCustomization Customization { get; private set; }

    internal void PosePlayer(GruntRifle rifle, Transform heldItem, float speed, bool knife, Transform eye, float pickupAge, OperatorPistol pistol)
    {
        if (bodyRenderers == null)
            return;

        if (!motion && !triedMotion)
        {
            triedMotion = true;
            motion = StoreMotion.Attach(GetComponentInChildren<Animator>(), "Loco_Walk_Swagger_NoRM", true);
        }
        if (motion) motion.SetWalk(speed);
        else Walk(speed);
        foreach (Renderer piece in bodyRenderers)
            piece.shadowCastingMode = !piece.transform.IsChildOf(headAssembly) &&
                !piece.transform.IsChildOf(upperBody)
                ? ShadowCastingMode.On : ShadowCastingMode.ShadowsOnly;

        if (rifle == null)
        {
            foreach (RifleArm arm in arms)
                arm.Relax(frame);
            if (heldItem != null)
            {
                if (heldItem.name == "Shared pistol")
                {
                    Vector3 gripPoint = heldItem.TransformPoint(new Vector3(0,-.053f,-.022f));
                    arms[1].Pose(gripPoint, heldItem.up, frame);
                    arms[0].Pose(Reach(pistol.SupportPoint), heldItem.up, frame);
                }
                else arms[1].Pose(heldItem.position - (knife ? heldItem.parent.forward * .095f + heldItem.parent.up * .038f : heldItem.up * .035f), heldItem.up, frame);
            }
            return;
        }

        Transform mount = rifle.transform;
        // Anchor the hands to the animated rifle and the reload magazine.
        arms[0].Pose(Reach(rifle.SupportHandPoint), mount.up, frame);
        arms[1].Pose(rifle.TriggerHandPoint, mount.up, frame);

        Vector3 Reach(Vector3 rest)
        {
            if (pickupAge >= .44f || (pistol != null && pistol.IsReloading)) return rest;
            float phase = Mathf.Clamp01(pickupAge / .44f);
            Vector3 reach = Vector3.Lerp(new Vector3(-.19f, -.31f, .69f),
                new Vector3(-.11f, -.36f, .33f), phase);
            return Vector3.Lerp(rest, eye.TransformPoint(reach), Mathf.Sin(phase * Mathf.PI));
        }
    }

    private void Walk(float speed)
    {
        gaitPhase += speed * Time.deltaTime * 2.1f;
        gaitWeight = StoreMotion.BlendWalk(gaitWeight, speed, 4.8f, 8f);
        for (int side = 0; side < 2; side++)
        {
            for (int i = 0; i < 3; i++)
            {
                Pose rest = gaitRest[side,i];
                gait[side,i].SetLocalPositionAndRotation(rest.position, rest.rotation);
            }
            float stride = Mathf.Sin(gaitPhase + side * Mathf.PI);
            float lift = Mathf.Max(0, Mathf.Cos(gaitPhase + side * Mathf.PI));
            Transform thigh = gait[side,0], shin = gait[side,1], foot = gait[side,2];
            Vector3 axis = frame.right;
            float front = 24f * stride * gaitWeight;
            thigh.RotateAround(thigh.position, axis, front);
            shin.RotateAround(thigh.position, axis, front);
            foot.RotateAround(thigh.position, axis, front);
            float bend = 31f * lift * gaitWeight;
            shin.RotateAround(shin.position, axis, bend);
            foot.RotateAround(shin.position, axis, bend);
            foot.RotateAround(foot.position, axis, -front - bend * .72f);
        }
    }

    // Each ring is (height, half width, half depth, twist). Split corners keep
    // every triangle's normal independent, even across the diagonal of a quad.
    Mesh Loft(string name, int sides, params Vector4[] profile)
    {
        var vertices = new List<Vector3>();
        var indices = new List<int>();
        Vector3 At(int row, int i)
        {
            Vector4 r = profile[row];
            float angle = (i + .5f + r.w) * 2 * Mathf.PI / sides;
            return new Vector3(Mathf.Sin(angle) * r.y, r.x, Mathf.Cos(angle) * r.z);
        }
        void Face(Vector3 a, Vector3 b, Vector3 c)
        {
            int k = vertices.Count;
            vertices.Add(a); vertices.Add(b); vertices.Add(c);
            indices.Add(k); indices.Add(k+1); indices.Add(k+2);
        }
        int top = profile.Length - 1;
        for (int i = 0; i < sides; i++)
        {
            for (int j = 0; j < top; j++)
            {
                Vector3 a = At(j,i), b = At(j,i+1), c = At(j+1,i+1), d = At(j+1,i);
                if ((i+j)%2 == 0) { Face(a,b,c); Face(a,c,d); }
                else { Face(a,b,d); Face(b,c,d); }
            }
            Face(Vector3.up * profile[0].x, At(0,i+1), At(0,i));
            Face(Vector3.up * profile[top].x, At(top,i), At(top,i+1));
        }
        var mesh = new Mesh { name = name };
        mesh.SetVertices(vertices);
        mesh.SetTriangles(indices, 0);
        mesh.RecalculateNormals();
        owned.Add(mesh);
        return mesh;
    }

    Material Dye(string name, Color tint, float shine = .15f)
    {
        var m = new Material(template) { name = name };
        m.SetTexture("_BaseMap", Texture2D.whiteTexture);
        m.SetColor("_BaseColor", tint);
        m.SetFloat("_Smoothness", shine);
        m.SetFloat("_Metallic",name == "Armour pads" ? .23f : name == "Coated optics" ? .38f : 0f);
        owned.Add(m);
        return m;
    }

    Transform Mount(Transform parent, string name, Vector3 position, Vector3 rotation = default)
    {
        var t = new GameObject(name).transform;
        t.SetParent(parent,false);
        t.localPosition = position * .001f;
        t.localRotation = Quaternion.Euler(rotation);
        return t;
    }

    Transform Socket(Transform bone, string name)
    {
        Transform t = Mount(frame,name,Vector3.zero);
        t.position = bone.position;
        t.SetParent(bone,true);
        return t;
    }

    void Part(Transform parent, string name, Mesh mesh, Material mat, Vector3 pos, Vector3 size, Vector3 rotation = default)
    {
        Transform t = Mount(parent,name,pos,rotation);
        t.localScale = size * .001f;
        t.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
        var r = t.gameObject.AddComponent<MeshRenderer>();
        r.sharedMaterial = mat;
        r.shadowCastingMode = ShadowCastingMode.ShadowsOnly;
    }

    private static Color Tint(string hex)
    {
        ColorUtility.TryParseHtmlString("#" + hex, out Color color);
        return color;
    }

    public void Apply(int seed, int body = 0)
    {
        var rig = GetComponentInChildren<Animator>(true);
        var skins = GetComponentsInChildren<SkinnedMeshRenderer>(true);
        if (!rig || !rig.isHuman || skins.Length == 0) return;
        frame = transform.parent;
        template = skins[0].sharedMaterial;
        Transform Joint(Bone id) => rig.GetBoneTransform(id);
        bool heavy = seed == 37, medic = seed == 13;
        var colors = seed switch
        {
            11 => ("394652", "2e3540", "222a33", "9a8c62", "39424c", "181b20", "c96b2b"),
            13 => ("424952", "2b3038", "23272d", "23272d", "40464f", "181a1e", "c93a2e"),
            23 => ("5c6243", "2b3e56", "3a3d37", "6c5f46", "4e4739", "1e2124", "a64a2d"),
            37 => ("4f4538", "38332d", "2c2823", "20252c", "433c32", "191715", "d48224"),
            47 => ("2e333c", "242930", "1b1f24", "1b1f24", "2f353e", "141619", "2d88b8"),
            _  => ("4c553e", "3b4232", "2e322c", "4c553e", "3a3d32", "17191b", "6b7a45")
        };
        var (shirt, pants, carrier, helmet, pads, boots, stripe) = colors;
        var jacket = Dye("Ripstop", Tint(shirt));
        var legs = Dye("Cargo", Tint(pants));
        var web = Dye("Carrier", Tint(carrier));
        var trim = Dye("Binding",Color.Lerp(Tint(carrier),Color.black,.24f));
        var lid = Dye("Headgear",Tint(helmet),.25f);
        var rubber = Dye("Rubber",Tint(boots));
        var hard = Dye("Armour pads",Tint(pads),.32f);
        var accent = Dye("Class accent",Tint(stripe));
        var lens = Dye("Coated optics",Tint(seed == 47 ? "3da8ff" : "d88e22"),.49f);
        var glove = medic ? Dye("Nitrile",DocGloves.Purple,.34f) : heavy ? rubber : trim;
        var leather = rubber;
        block = Loft("Clipped edges",4,new(-.5f,.57f,.57f,0),new(-.34f,.707f,.707f,0),
            new(.36f,.707f,.707f,0),new(.5f,.56f,.56f,0));
        shell = Loft("Shell",14,new(-.5f,.32f,.31f,0),new(-.22f,.51f,.49f,.1f),
            new(.22f,.52f,.53f,0),new(.5f,.33f,.32f,0));
        tube = Loft("Barrel",10,new(-.5f,.5f,.5f,0),new(.5f,.5f,.5f,0));
        cloth = Loft("Tapered folds",14,new(-.5f,.34f,.34f,0),new(-.37f,.46f,.45f,.24f),
            new(-.24f,.41f,.42f,-.08f),new(.12f,.5f,.48f,.19f),new(.36f,.52f,.51f,0),new(.5f,.35f,.38f,.2f));
        dome = Loft("Helmet shell",20,new(-.5f,.49f,.49f,0),new(-.18f,.515f,.515f,0),
            new(.16f,.46f,.46f,.17f),new(.4f,.31f,.31f,0),new(.5f,.15f,.16f,.16f));
        plate = Loft("Ballistic plate",8,new(-.5f,.42f,.42f,0),new(-.36f,.51f,.52f,0),
            new(.12f,.54f,.55f,.07f),new(.32f,.5f,.53f,0),new(.5f,.34f,.38f,0));

        var buckle = Dye("Oxidised steel",Tint("565d61"),.48f);
        buckle.SetFloat("_Metallic",.69f);
        void Bag(Transform root,string name,Vector3 pos,Vector3 size,float yaw=0)
        {
            var bag = Mount(root,name,pos,new(0,yaw,0));
            Part(bag,"Pocket",block,web,default,size);
            Part(bag,"Flap",block,trim,new(0,size.y*.28f,size.z*.45f),new(size.x*1.02f,size.y*.39f,21));
            for (int side=-1;side<=1;side+=2)
                Part(bag,"Bound seam",block,trim,new(side*size.x*.42f,-size.y*.09f,size.z*.49f),new(6,size.y*.61f,6));
            Part(bag,"Snap",tube,buckle,new(0,-size.y*.11f,size.z*.55f+8),new(11,5,11),new(90,0,0));
            Part(bag,"Tab",block,rubber,new(0,0,size.z*.54f),new(21,size.y*.44f,13));
        }

        var head = headAssembly = Socket(Joint(Bone.Head),"Head assembly");
        var face = Mount(head, "Face protection", default);
        Part(face, "Head base", shell, medic ? Dye("Skin", Tint("c49272")) : rubber,
            new(0,108,0), new(180,211,194));
        switch (seed)
        {
            case 13:
                Part(head,"Medic cap",shell,lid,new(0,179,0),new(198,86,215));
                Part(head,"Cap brim",block,rubber,new(0,163,105),new(162,22,89));
                foreach (int side in new[]{-1,1})
                    Part(face,"Dark glasses",block,rubber,new(side*39,128,95),new(73,30,21));
                break;
            case 23:
                Part(head,"Beanie",shell,lid,new(0,173,0),new(203,107,209));
                Part(face,"Shemagh",cloth,jacket,new(0,71,44),new(191,116,156));
                Part(face,"Goggle strap",block,rubber,new(0,125,99),new(178,43,24));
                foreach (int side in new[]{-1,1})
                    Part(face,"Amber goggle",block,lens,new(side*41,125,115),new(65,34,22));
                break;
            case 37:
                Part(head,"Welding hood",shell,lid,new(0,117,17),new(222,222,226));
                Part(face,"Welding window",block,rubber,new(0,123,126),new(165,55,27));
                Part(face,"Amber filter",block,lens,new(0,123,142),new(133,28,15));
                Part(head,"Orange hood band",block,accent,new(0,181,117),new(174,26,17));
                break;
            case 47:
                Part(head,"Tech hood",dome,lid,new(0,148,-6),new(209,178,216));
                Part(face,"Scanner faceplate",block,rubber,new(0,108,100),new(173,63,34));
                Part(face,"Cyan scanner strip",block,lens,new(0,127,120),new(145,19,13));
                break;
            default:
                Part(head,"Ballistic helmet",dome,lid,new(0,178,0),new(222,126,242));
                Part(face,"Visor housing",block,rubber,new(0,122,104),new(178,46,30));
                Part(face,"Amber visor",block,lens,new(0,130,122),new(153,24,14));
                if (seed == 11)
                    Part(head,"Helmet rail",block,hard,new(-106,167,0),new(15,30,106));
                break;
        }
        if (seed == 23 || seed == 47)
        {
            Part(head,"Headset",shell,hard,new(99,113,0),new(42,72,71));
            Part(face,"Mic boom",block,rubber,new(81,87,67),new(14,14,108),new(0,-22,0));
        }
        var hips = Socket(Joint(Bone.Hips),"Belt assembly");
        var torso = Socket(Joint(Bone.Chest) ?? Joint(Bone.Spine),"Upper body");
        upperBody = torso;
        torso.position = Joint(Bone.Hips).position + frame.TransformVector(Vector3.up*.285f);
        Part(hips,"Seat",shell,legs,new(0,-39,0),new(360,196,242));
        Part(hips,"Belt",tube,rubber,new(0,45,0),new(380,61,268));
        Part(hips,"Buckle",block,hard,new(0,44,134),new(78,44,19));
        Part(torso,"Jacket",cloth,jacket,new(0,-21,0),new(432,483,272));
        Part(torso,"High collar",shell,jacket,new(0,227,0),new(245,118,238));
        var vest = Mount(torso,"Plate carrier",default);
        Part(vest,"Wrap",plate,trim,default,new(406,358,310));
        Part(vest,"Front armour",plate,web,new(0,26,126),new(heavy?380:324,306,107));

        for (int side=-1; side<=1; side+=2)
        {
            Part(vest,"Harness",block,trim,new(side*126,55,149),new(41,188,25),new(0,0,-side*7));
            Part(vest,"Quick release",block,buckle,new(side*128,82,166),new(50,46,13));
            Part(vest,"Release tongue",block,rubber,new(side*128,82,175),new(32,26,10));
            Part(vest,"Team tape",block,accent,new(side*128,48,169),new(37,12,8));
            Part(vest,"Side plate",plate,hard,new(side*183,-13,15),new(59,194,194));
            for (int row=0;row<3;row++)
                Part(vest,"Side webbing",block,trim,new(side*210,-55+row*39,14),new(12,21,135));
        }
        Part(vest,"Chest panel",block,trim,new(0,92,177),new(191,66,17));
        for(int i=0;i<2;i++)
            Part(vest,"Webbing",block,web,new(0,78+i*27,187),new(173,13,8));
        if (seed == 7 || heavy)
        {
            for(int i=-1;i<=1;i++) Bag(vest,"Magazine pouch",new(i*89,-75,172),new(81,141,78));
        }
        else
        {
            Bag(vest,medic?"Trauma pouch":"Utility pouch",new(-44,-76,176),new(181,135,86));
            Bag(vest,"Radio",new(99,-49,168),new(75,172,64));
        }
        if(medic)
        {
            var tape = Dye("Medical tape", Tint("c8cdd4"));
            Part(vest,"Medical ID",block,tape,new(-44,-66,235),new(63,19,9));
            Part(vest,"Medical ID",block,tape,new(-44,-66,235),new(19,63,9));
            Part(vest,"Medical red centre",block,accent,new(-44,-66,241),new(16,16,8));
        }
        if(seed == 23)
            Part(vest,"Sling",block,trim,new(0,59,190),new(37,320,21),new(0,0,-51));
        var pack = Mount(torso,"Backpack",new(0,11,-189),new(0,180,0));
        bool large = medic || seed == 47;
        Part(pack,"Main bag",plate,web,default,new(large?336:274,large?413:349,177));
        Bag(pack,"Outer pocket",new(0,-55,95),new(207,150,80));
        Part(pack,"Top flap",block,trim,new(0,89,71),new(239,104,78));
        if(seed == 47 || seed == 7) Part(pack,"Antenna",tube,rubber,new(112,267,27),new(14,297,14),new(0,0,-7));
        if (seed == 47)
        {
            Part(pack,"Scanner status strip",block,lens,new(50,73,118),new(58,19,14));
            Part(hips,"Hip scanner",block,lens,new(-188,-32,80),new(56,87,27));
        }
        if (heavy)
            Part(pack,"Orange demolition pack band",block,accent,new(0,72,116),new(228,44,16));
        if (seed == 23)
        {
            var bat = Mount(pack,"Stowed salvage bat",new(113,62,118),new(0,0,-29));
            Part(bat,"Wooden shaft",tube,Dye("Bat wood",Tint("6c5f46")),default,new(49,542,49));
            Part(bat,"Wrapped handle",tube,rubber,new(0,-219,0),new(52,134,52));
            for (int wrap = 0; wrap < 4; wrap++)
                Part(bat,"Wire wrap",tube,hard,new(0,89+wrap*37,0),new(59,9,59),new(0,0,14));
        }

        var sockets = new Transform[15];
        sockets[0] = hips;
        sockets[1] = torso;
        sockets[2] = head;
        foreach (int s in new[]{-1,1})
        {
            Part(vest,"Shoulder strap",block,web,new(s*113,160,95),new(57,181,57),new(-34,0,s*9));
            Part(vest,"Adjuster",block,hard,new(s*111,122,137),new(63,35,32),new(-34,0,0));
            Part(pack,"Compression strap",block,trim,new(s*112,-6,87),new(28,289,26));
            var upper = Socket(Joint(s<0?Bone.LeftUpperArm:Bone.RightUpperArm),"Sleeve");
            var lower = Socket(Joint(s<0?Bone.LeftLowerArm:Bone.RightLowerArm),"Forearm");
            var hand = Socket(Joint(s<0?Bone.LeftHand:Bone.RightHand),"Glove");
            Vector3 along = new(0,0,s*90);
            Part(upper,"Upper sleeve",cloth,jacket,new(s*106,0,0),new(153,335,155),along);
            Part(upper,"Shoulder cap",shell,heavy?hard:web,new(s*66,66,0),heavy?new(201,117,221):new(138,75,161));
            Part(lower,"Cuff",cloth,jacket,new(s*103,0,0),new(127,267,135),along);
            for (int fold=0; fold<5; fold++)
            {
                float radius = 130 - fold*4;
                Part(lower,"Gathered sleeve",shell,jacket,new(s*(67+fold*28),0,0),
                    new(radius,42,radius+6),new(fold*9,0,s*(fold%2==0?79:102)));
            }
            Part(lower,"Cuff binding",tube,web,new(s*189,0,0),new(134,14,136),along);
            Part(lower,"Elbow pad",plate,hard,new(s*14,14,-65),new(122,144,72),along);
            Part(lower,"Wrist band",tube,glove,new(s*213,0,0),new(138,46,140),along);
            Part(hand,"Palm",shell,glove,new(s*35,0,0),new(85,116,104),along);
            for(int i=0;i<4;i++)
                Part(hand,"Finger",block,glove,new(s*104,-14,i*23-35),new(32,81-Mathf.Abs(i-1)*9,22),new(0,0,s*69));
            Part(hand,"Thumb",shell,glove,new(s*47,-26,50),new(39,77,41),new(0,0,s*45));
            var grip = Mount(hand, "Closed glove", default);
            Part(grip, "Palm", shell, glove, default, new(76, 80, 70));
            for (int digit=0; digit<4; digit++)
            {
                Part(grip,"Curled finger",shell,glove,new(s*30,4,digit*17-20),new(31,67,17));
                Part(grip,"Knuckle guard",shell,rubber,new(-s*30,14,digit*17-22),new(24,32,16));
            }
            Part(grip, "Thumb", shell, glove, new(0, 24, -22), new(54, 31, 40));
            grip.gameObject.SetActive(false);
            arms[s < 0 ? 0 : 1] = new RifleArm(s, upper, lower, hand, grip);

            var thigh = Socket(Joint(s<0?Bone.LeftUpperLeg:Bone.RightUpperLeg),"Thigh");
            var shin = Socket(Joint(s<0?Bone.LeftLowerLeg:Bone.RightLowerLeg),"Shin");
            var boot = Socket(Joint(s<0?Bone.LeftFoot:Bone.RightFoot),"Boot");
            int sideIndex = s < 0 ? 0 : 1;
            sockets[3 + sideIndex] = upper;
            sockets[5 + sideIndex] = lower;
            sockets[7 + sideIndex] = hand;
            sockets[9 + sideIndex] = thigh;
            sockets[11 + sideIndex] = shin;
            sockets[13 + sideIndex] = boot;
            gait[sideIndex,0] = thigh;
            gait[sideIndex,1] = shin;
            gait[sideIndex,2] = boot;
            for (int joint = 0; joint < 3; joint++)
            {
                Transform part = gait[sideIndex,joint];
                gaitRest[sideIndex,joint] = new Pose(part.localPosition, part.localRotation);
            }
            Part(thigh,"Trouser",cloth,legs,new(s*7,-177,0),new(185,471,204));
            Part(thigh,"Thigh strap",tube,trim,new(s*9,-203,0),new(206,33,228));
            Bag(thigh,"Drop pouch",new(s*113,-217,13),new(138,169,83),s*73);
            Part(shin,"Calf",cloth,legs,new(s*4,-145,0),new(152,414,170));
            var knee = Mount(shin,"Knee guard",new(0,-19,81));
            Part(knee,"Binding",shell,trim,default,new(169,207,103));
            Part(knee,"Impact shield",plate,hard,new(0,0,37),new(132,164,61));
            Part(boot,"Boot cuff",tube,leather,new(0,36,0),new(161,43,173));
            Part(boot,"Ankle",cloth,leather,new(0,-42,0),new(152,217,177));
            Part(boot,"Toe",shell,leather,new(0,-126,48),new(145,107,268));
            Part(boot,"Sole",block,rubber,new(0,-175,48),new(151,39,267));
        }
        Transform Accessory(Transform parent, string name) => Mount(parent, "Accessory " + name, default);
        var gaiter = Accessory(head, "Gaiter");
        Part(gaiter, "Black fabric", shell, rubber, new(0,67,85), new(177,106,88));
        var faceWrap = Accessory(head, "Wrap");
        Part(faceWrap, "Olive fabric", cloth, Dye("Olive wrap", Tint("555f40")), new(0,66,82), new(184,111,96));
        Transform Goggles(string name, Material glass)
        {
            var group = Accessory(head, name);
            Part(group, "Frame", block, rubber, new(0,129,121), new(175,43,23));
            foreach (int side in new[]{-1, 1})
                Part(group, "Lens", block, glass, new(side*40,129,137), new(67,30,14));
            return group;
        }
        var amber = Goggles("Amber goggles", Dye("Amber lens", Tint("ba7a23"), .44f));
        var smoke = Goggles("Smoke goggles", Dye("Smoke lens", Tint("384654"), .55f));
        var headset = Accessory(head, "Headset");
        foreach (int side in new[]{-1, 1})
            Part(headset, "Ear cup", shell, hard, new(side*109,111,-8), new(45,76,68));
        Part(headset, "Microphone", block, rubber, new(86,77,69), new(13,15,116), new(0,-24,0));
        var utilityBelt = Accessory(hips, "Utility belt");
        Part(utilityBelt, "Web belt", tube, hard, new(0,39,0), new(398,54,275));
        Part(utilityBelt, "Tool pouch", block, trim, new(-181,0,10), new(87,116,106));
        var medicBelt = Accessory(hips, "Medic belt");
        Part(medicBelt, "Web belt", tube, trim, new(0,39,0), new(398,54,275));
        Part(medicBelt, "Medical pouch", block, accent, new(166,0,73), new(104,108,71));
        var watch = Accessory(sockets[5], "Field watch");
        Part(watch, "Band", tube, rubber, new(-207,0,0), new(123,36,126), new(0,0,-90));
        Part(watch, "Dial", tube, hard, new(-206,65,0), new(47,18,47));
        var band = Accessory(sockets[5], "Signal band");
        Part(band, "Signal tape", tube, accent, new(-208,0,0), new(130,42,135), new(0,0,-90));
        Customization = new OperatorCustomization(seed, body, sockets, vest, pack, template, owned,
            new[] { new[]{gaiter,faceWrap}, new[]{amber,smoke}, new[]{headset}, new[]{utilityBelt,medicBelt}, new[]{watch,band} },
            AddBodyBridges);
        void AddBodyBridges()
        {
            Mesh torsoCore = Loft("Continuous torso underlayer", 16,
                new(-.36f,.132f,.095f,0), new(-.26f,.146f,.106f,0), new(-.16f,.139f,.103f,0),
                new(-.04f,.152f,.108f,0), new(.08f,.173f,.114f,0),
                new(.17f,.194f,.118f,0), new(.23f,.139f,.091f,0), new(.30f,.050f,.052f,0));
            Part(torso, "Continuous torso", torsoCore, jacket, default, new(1000,1000,1000));
            for (int side = 0; side < 2; side++)
            {
                Part(sockets[3+side], "Deltoid underlayer", shell, jacket, default, new(162,156,148));
                Part(sockets[5+side], "Elbow underlayer", shell, jacket, default, new(115,110,110));
                Part(sockets[5+side], "Wrist underlayer", shell, glove,
                    new((side == 0 ? -1 : 1)*215,0,0), new(74,72,72));
                Part(sockets[11+side], "V9 fabric knee underlayer", shell, legs,
                    new(0,-8,0), new(123,147,120));
                Part(sockets[11+side], "V9 fabric ankle underlayer", shell, legs,
                    new(0,-324,5), new(108,116,113));
            }
        }
        {
            var rack = Mount(torso, "RAM rack", new(0, -30, -345));
            Part(rack, "Rack plate", block, hard, default, new(240, 282, 34));
            var board = Dye("RAM board", Tint("38bf8f"));
            RamSlots = new GameObject[RamSalvage.Capacity];
            for (int i = 0; i < RamSlots.Length; i++)
            {
                var module = Mount(rack, "RAM module", new(0, 105 - i * 42, -22));
                Part(module, "Board", block, board, default, new(188, 33, 9));
                Part(module, "Contacts", block, lens, new(0, -13, -6), new(180, 6, 4));
                for (int chip = 0; chip < 4; chip++)
                    Part(module, "Chip", block, rubber, new(-63 + chip * 42, 3, -7), new(30, 17, 6));
                RamSlots[i] = module.gameObject;
                module.gameObject.SetActive(false);
            }
        }
        torso.localScale = Vector3.Scale(torso.localScale, new Vector3(heavy ? .99f : .91f, 1f, .82f));
        hips.localScale = Vector3.Scale(hips.localScale, new Vector3(.91f, 1f, .90f));
        // Retain the original skinned assets as a fallback and animation source.
        foreach(var skin in skins) skin.enabled = false;
        bodyRenderers = GetComponentsInChildren<MeshRenderer>(true);
    }

    void OnDestroy()
    {
        foreach(Object asset in owned) Destroy(asset);
    }
}
