#if UNITY_EDITOR
using System.Collections;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using System.Reflection;

// Batch play-mode regression check. Never saves the loaded scene or changes player preferences.
internal static class LondonLineCheck
{
    const BindingFlags Flags = BindingFlags.Instance | BindingFlags.NonPublic;
    static int errors;
    static void Require(bool valid, string message)
    {
        if (valid) return;
        errors++;
        Debug.LogError("CHECK " + message);
    }

    public static void Launch()
    {
        if (!Application.isBatchMode) return;
        EditorSceneManager.OpenScene("Assets/Format/Scenes/LondonLinePelham.unity");
        EditorApplication.playModeStateChanged += state =>
        {
            if (state == PlayModeStateChange.EnteredPlayMode) EditorApplication.update += Check;
        };
        EditorApplication.EnterPlaymode();
    }

    static void Check()
    {
        if (Time.frameCount < 4) return;
        EditorApplication.update -= Check;
        try
        {
            var waves = Object.FindAnyObjectByType<LondonLineWaves>();
            var player = Object.FindAnyObjectByType<GruntController>();
            var defence = (StationDefence)typeof(LondonLineWaves).GetField("defence",Flags).GetValue(waves);
            var street = waves.transform;
            Physics.SyncTransforms();

            var route = (Vector3[])typeof(StationDefence).GetField("flight",Flags).GetValue(defence);
            for (int i=1; i<route.Length; i++)
            {
                Vector3 step = route[i] - route[i-1];
                if (Physics.SphereCast(route[i-1],.38f,step.normalized,out var hit,step.magnitude))
                    Require(false,"Flight obstructed at " + hit.point + " by " + hit.collider.name);
            }
            var templates = street.Find("Wave models");
            foreach (Transform model in templates)
            {
                int guns = 0;
                foreach (var part in model.GetComponentsInChildren<Transform>(true))
                    if (part.name=="ShotOrigin") guns++;
                if (model.name.StartsWith("LightBattle")) Require(guns==2,"Light pistols");
                if (model.name.StartsWith("AssaultBattle")) Require(guns==1,"Heavy rifle");
            }
            Require(defence.TryLock(),"Shutter blocked in empty doorway");
            Physics.SyncTransforms();
            Require(Physics.Raycast(street.TransformPoint(0,1.5f,3),street.forward*-1,3),"Shutter collision");
            var menu = Object.FindAnyObjectByType<PlayerClassSelect>();
            var shop = (RamSalvage)typeof(PlayerClassSelect).GetField("salvage",Flags).GetValue(menu);
            var bench = (Transform)typeof(RamSalvage).GetField("bench",Flags).GetValue(shop);
            Require(bench,"Missing Safe House bench");
            var camera = player.GetComponentInChildren<Camera>();
            void Capture(string name)
            {
                var oldTarget = camera.targetTexture;
                var previous = RenderTexture.active;
                var target = RenderTexture.GetTemporary(800,450,24);
                camera.targetTexture = target;
                camera.Render();
                RenderTexture.active = target;
                var shot = new Texture2D(800,450);
                shot.ReadPixels(new Rect(0,0,800,450),0,0);
                shot.Apply();
                var encode = System.Type.GetType("UnityEngine.ImageConversion, UnityEngine.ImageConversionModule")?.GetMethod("EncodeToPNG");
                if (encode != null)
                    System.IO.File.WriteAllBytes("Library/" + name + ".png",(byte[])encode.Invoke(null,new object[]{shot}));
                RenderTexture.active = previous;
                camera.targetTexture = oldTarget;
                RenderTexture.ReleaseTemporary(target);
                Object.Destroy(shot);
            }
            int gunIndex = 0;
            foreach (var rifle in player.GetComponentsInChildren<GruntRifle>(true))
            {
                var kit = rifle.Attachments;
                Require(kit != null,"Missing fittings");
                typeof(RifleAttachments).GetField("mask",Flags).SetValue(kit,0);
                typeof(RifleAttachments).GetField("owned",Flags).SetValue(kit,0);
                typeof(RamSalvage).GetField("credits",Flags).SetValue(shop,60);
                typeof(RamSalvage).GetProperty("AtBench",Flags).SetValue(shop,false);
                shop.BuyOrEquip(kit,0);
                Require(!kit.Owns(0),"Off-site purchase");
                typeof(RamSalvage).GetProperty("AtBench",Flags).SetValue(shop,true);
                shop.BuyOrEquip(kit,0);
                shop.BuyOrEquip(kit,0);
                shop.BuyOrEquip(kit,0);
                Require(kit.Has(0) && shop.Credits==50,"Repeat charge");
                shop.BuyOrEquip(kit,2);
                Require(kit.Has(2) && !kit.Has(0),"Muzzle exclusion");
                shop.BuyOrEquip(kit,3);
                shop.BuyOrEquip(kit,1);
                Require(kit.Has(3) && !kit.Has(1) && shop.Credits==5,"Credit limits");
                rifle.SetEquipped(true);
                float aim = 1;
                StoreSights.Align(rifle.transform,camera.transform,kit.Sight,true,ref aim);
                Vector3 center = camera.WorldToViewportPoint(rifle.transform.TransformPoint(kit.Sight));
                Require(Vector2.Distance(center,new Vector2(.5f,.5f))<.001f,"Off-axis ADS");
                Debug.Log("CHECK sight " + rifle.name + " " + kit.Sight + " " + center);
                Capture("ADS" + gunIndex++);
                rifle.SetEquipped(false);
            }
            Require(player.GetComponentsInChildren<GruntRifle>(true).Length==2,"Expected two primary rifles");
            var active = (PlayerClassSelect.Kit)typeof(PlayerClassSelect).GetField("grunt",Flags).GetValue(menu);
            typeof(PlayerClassSelect).GetField("activeKit",Flags).SetValue(menu,active);
            player.SetClassSelection(false);
            typeof(GruntController).GetProperty("HasGameplayControl").SetValue(player,true);
            typeof(PlayerClassSelect).GetMethod("UpdateHud",Flags).Invoke(menu,null);
            Canvas.ForceUpdateCanvases();
            var canvas = (Canvas)typeof(PlayerClassSelect).GetField("hud",Flags).GetValue(menu);
            Require(canvas.enabled,"HUD hidden");
            var safe = (RectTransform)canvas.transform.Find("Safe area");
            foreach (RectTransform box in safe)
            {
                if (!box.gameObject.activeSelf) continue;
                var corners = new Vector3[4];
                box.GetWorldCorners(corners);
                foreach (var corner in corners)
                    Require(Screen.safeArea.Contains((Vector2)corner),box.name+" clipped");
            }
            var controller = player.GetComponent<CharacterController>();
            controller.enabled = false;
            var spawn = player.transform.position;
            player.transform.position = street.TransformPoint(0,0,3);
            defence.Step(true,false,player,11);
            Require(defence.Stage==0,"Capture advanced while contested");
            player.transform.position = spawn;
            var schedule = typeof(LondonLineWaves).GetMethod("Schedule",Flags);
            var parameters = schedule.GetParameters();
            var runners = (IList)typeof(LondonLineWaves).GetField("active",Flags).GetValue(waves);
            schedule.Invoke(waves,new object[]{ System.Enum.ToObject(parameters[0].ParameterType,2),
                System.Enum.ToObject(parameters[1].ParameterType,1),0 });
            var runner = runners[0];
            var advance = runner.GetType().GetMethod("Advance",Flags);
            object[] args = { 99f,player,new System.Collections.Generic.List<Vector3>(),defence };
            for (int stage=0;stage<3;stage++)
            {
                Require(!defence.Sweeping,"Early uplink");
                StationRobot bot = null;
                for (int step=0;step<Mathf.Clamp(80f/Mathf.Max(Time.deltaTime,.001f),500,18000);step++)
                {
                    advance.Invoke(runner,args);
                    bot = (StationRobot)runner.GetType().GetField("robot",Flags).GetValue(runner);
                    if (defence.Holding(bot.Position)) break;
                }
                Debug.Log("CHECK actual bot at " + street.InverseTransformPoint(bot.Position));
                Require(defence.Holding(bot.Position),"Bot path to " + stage);
                defence.Step(true,false,player,5);
                Require(defence.Stage == stage,"Premature capture");
                defence.Step(true,false,player,stage==0 ? 9 : 5);
                Physics.SyncTransforms();
                Require(defence.Stage==stage+1,"Capture sequence");
            }
            Require(defence.Sweeping,"Missing uplink");
            for (int i=0;i<110;i++) defence.Step(false,true,player,.1f);
            Debug.Log("CHECK " + defence.Status);
            var drone = GameObject.Find("Uplink Drone").GetComponent<StationRobot>();
            drone.Hit(drone.Position,2);
            defence.Step(false,true,player,12);
            Require(!defence.Lost && !defence.Sweeping,"Upload interruption");
            defence.Step(false,false,player,13);
            for (int i=0;i<240;i++) defence.Step(false,true,player,.1f);
            Require(defence.Lost,"Upload completion");
            var previousPose = camera.transform.position;
            camera.transform.SetPositionAndRotation(street.TransformPoint(0,1.32f,16),street.rotation);
            int count = 0;
            foreach (Transform template in templates)
                if (template.name.Contains("BattleDroid"))
                {
                    var unit = Object.Instantiate(template.gameObject,street,false);
                    unit.transform.localPosition += new Vector3(count++==0 ? -.77f : .77f,0,18.8f);
                    unit.transform.localRotation = Quaternion.Euler(0,180,0);
                }
            Capture("Presets");
            camera.transform.position = previousPose;
            Debug.Log("CHECK complete " + errors);
            EditorApplication.Exit(errors);
        }
        catch (System.Exception e) { Debug.LogException(e); EditorApplication.Exit(1); }
    }
}
#endif
