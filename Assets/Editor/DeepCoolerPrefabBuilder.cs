using System.Collections.Generic;
using System.IO;
using Assets.Scripts.Objects;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using stationeers.modding.exporter;

namespace StationeersDeepCooling.EditorTools
{
    public static class DeepCoolerPrefabBuilder
    {
        private const string RootFolder = "Assets/StationeersDeepCooling";
        private const string PrefabFolder = RootFolder + "/Prefabs";
        private const string MaterialFolder = RootFolder + "/Materials";
        private const string ModelFolder = RootFolder + "/Models";

        private struct MachineSpec
        {
            public string PrefabName;
            public float Width;
            public float Depth;
            public float Height;
            public float MinimumColdTemperature;
            public float ReferenceColdTemperature;
            public float MinimumHotTemperature;
            public float MaximumHotTemperature;
            public float RatedHeatLift;
            public float RelativeCarnotEfficiency;
            public float MaximumCop;
            public float IdlePower;
            public bool AllowAmbientHotSide;
            public float HotLiquidRejection;
            public float HotGasRejection;
            public float AmbientRejection;
            public float ThermalStoreCapacity;
            public float RequiredChargePressure;
            public float ChargeVolume;
            public float UsedPower;
            public bool Industrial;
        }

        public static void ExportMod()
        {
            BuildAll();
            BuildPlayerOptions options = new BuildPlayerOptions
            {
                locationPathName = Path.Combine(Directory.GetCurrentDirectory(), "Build", "StationeersDeepCooling.exe"),
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.None
            };
            LaunchPadExport.Export(options);
        }

        [MenuItem("Tools/Stationeers Deep Cooling/Build Greybox Prefabs")]
        public static void BuildAll()
        {
            EnsureFolder(RootFolder, "Prefabs");
            EnsureFolder(RootFolder, "Materials");
            EnsureFolder(RootFolder, "Models");

            Material frame = GetOrCreateMaterial("DC_Frame", new Color(0.12f, 0.14f, 0.16f));
            Material body = GetOrCreateMaterial("DC_Body", new Color(0.48f, 0.54f, 0.58f));
            Material panel = GetOrCreateMaterial("DC_Panel", new Color(0.18f, 0.22f, 0.26f));
            Material copper = GetOrCreateMaterial("DC_Copper", new Color(0.65f, 0.28f, 0.10f));

            GameObject pulseBlueprint = CreateBlueprint("DeepCoolerPulseTubeBlueprint", 1.0f, 1.25f, 1.0f, body);
            GameObject coldBoxBlueprint = CreateBlueprint("DeepCoolerHydrogenColdBoxBlueprint", 2.0f, 1.8f, 2.0f, body);

            MachineSpec pulse = new MachineSpec
            {
                PrefabName = "DeepCoolerPulseTube",
                Width = 1.0f,
                Depth = 1.0f,
                Height = 1.25f,
                MinimumColdTemperature = 20f,
                ReferenceColdTemperature = 80f,
                MinimumHotTemperature = 120f,
                MaximumHotTemperature = 330f,
                RatedHeatLift = 3000f,
                RelativeCarnotEfficiency = 0.35f,
                MaximumCop = 4f,
                IdlePower = 1000f,
                AllowAmbientHotSide = true,
                HotLiquidRejection = 20000f,
                HotGasRejection = 8000f,
                AmbientRejection = 2000f,
                ThermalStoreCapacity = 250000f,
                RequiredChargePressure = 2500f,
                ChargeVolume = 25f,
                UsedPower = 10000f,
                Industrial = false
            };

            MachineSpec coldBox = new MachineSpec
            {
                PrefabName = "DeepCoolerHydrogenColdBox",
                Width = 2.0f,
                Depth = 2.0f,
                Height = 1.8f,
                MinimumColdTemperature = 10f,
                ReferenceColdTemperature = 30f,
                MinimumHotTemperature = 80f,
                MaximumHotTemperature = 330f,
                RatedHeatLift = 6000f,
                RelativeCarnotEfficiency = 0.25f,
                MaximumCop = 3f,
                IdlePower = 8000f,
                AllowAmbientHotSide = false,
                HotLiquidRejection = 60000f,
                HotGasRejection = 15000f,
                AmbientRejection = 0f,
                ThermalStoreCapacity = 500000f,
                RequiredChargePressure = 2500f,
                ChargeVolume = 80f,
                UsedPower = 60000f,
                Industrial = true
            };

            BuildMachine(pulse, pulseBlueprint, frame, body, panel, copper);
            BuildMachine(coldBox, coldBoxBlueprint, frame, body, panel, copper);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("Stationeers Deep Cooling greybox prefabs built.");
        }

        private static void EnsureFolder(string parent, string folder)
        {
            string path = parent + "/" + folder;
            if (!AssetDatabase.IsValidFolder(path))
            {
                AssetDatabase.CreateFolder(parent, folder);
            }
        }

        private static Material GetOrCreateMaterial(string name, Color color)
        {
            string path = MaterialFolder + "/" + name + ".mat";
            Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(Shader.Find("Standard"));
                AssetDatabase.CreateAsset(material, path);
            }
            material.color = color;
            EditorUtility.SetDirty(material);
            return material;
        }

        private static GameObject CreateBlueprint(string name, float width, float height, float depth, Material material)
        {
            GameObject root = new GameObject(name);
            try
            {
                GameObject cube = CreateVisualPrimitive(PrimitiveType.Cube, root.transform, name + "Mesh", material, false);
                cube.transform.localPosition = new Vector3(0f, height * 0.5f, 0f);
                cube.transform.localScale = new Vector3(width * 0.92f, height, depth * 0.92f);
                return PrefabUtility.SaveAsPrefabAsset(root, PrefabFolder + "/" + name + ".prefab");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(root);
            }
        }

        private static void BuildMachine(
            MachineSpec spec,
            GameObject blueprint,
            Material frame,
            Material body,
            Material panel,
            Material copper)
        {
            GameObject root = new GameObject(spec.PrefabName);
            try
            {
                DeepCooler cooler = root.AddComponent<DeepCooler>();
                BoxCollider rootCollider = root.AddComponent<BoxCollider>();
                rootCollider.center = new Vector3(0f, spec.Height * 0.5f, 0f);
                rootCollider.size = new Vector3(spec.Width * 0.9f, spec.Height, spec.Depth * 0.9f);

                ConfigureMachine(cooler, spec, blueprint);

                GameObject state0;
                GameObject state1;
                GameObject state2;
                CreateStateVisuals(spec, root.transform, frame, body, panel, copper, out state0, out state1, out state2);

                InteractableColliders interactables = CreateInteractableVisuals(spec, state2.transform);
                ConfigureSlotsAndInteractables(cooler, interactables);
                ConfigureConnections(cooler, spec);
                ConfigureBuildStates(cooler, state0, state1, state2);
                ConfigureVisualDynamics(cooler, spec, state2.transform);

                PrefabUtility.SaveAsPrefabAsset(root, PrefabFolder + "/" + spec.PrefabName + ".prefab");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(root);
            }
        }

        private static void ConfigureMachine(DeepCooler cooler, MachineSpec spec, GameObject blueprint)
        {
            cooler.PrefabName = spec.PrefabName;
            cooler.PrefabHash = Animator.StringToHash(spec.PrefabName);
            cooler.ThingTransform = cooler.transform;
            cooler.Blueprint = blueprint;
            cooler.Bounds = new Bounds(new Vector3(0f, spec.Height * 0.5f, 0f), new Vector3(spec.Width, spec.Height, spec.Depth));
            cooler.SurfaceAreaScale = 1f;
            cooler.WillSave = true;
            cooler.CanFrustumCull = false;
            cooler.ThermodynamicsScale = 0.1f;
            cooler.SolarHeatingScale = 0.1f;
            cooler.WeatherDamageScale = 1f;
            cooler.ThingHealth = 100f;
            cooler.Slots = new List<Slot>();
            cooler.Interactables = new List<Interactable>();
            cooler.CanPickup = true;
            cooler.DestroyChildrenOnDead = true;
            cooler.GridSize = 0.5f;
            cooler.GridOffset = 0.25f;
            cooler.PlacementType = PlacementSnap.Grid;
            cooler.SelectionDisplay = SelectionHighlightMethod.Grid;
            cooler.StructureCollisionType = CollisionType.BlockCustom;
            cooler.BoundsGridRatio = 0.9f;
            cooler.BoundsGridExtraWidth = 0.2f;
            cooler.RotationAxis = RotationAxis.Y;
            cooler.AllowedRotations = AllowedRotations.All;
            cooler.BuildStates = new List<BuildState>();
            cooler.BrokenBuildStates = new List<BrokenBuildState>();
            cooler.OpenEnds = new List<Connection>();
            // Pipes/cables register in cells beyond their piece center because end caps protrude
            // into neighbor cells. If the device mask includes the Pipes/Cables bits, any pipe in
            // the cells adjacent to the machine collides with machine-occupied cells and placement
            // is blocked outright - users can only pipe one cell too far out, and connections never
            // form. Restrict the mask to Devices so pipes/cables can occupy edge cells like vanilla.
            cooler.SmallCollisionType = SmallGridBlock.Devices;
            cooler.HasErrorState = true;
            cooler.HasPowerState = true;
            cooler.HasOnOffState = true;
            cooler.HasButton3State = true;
            cooler.UsedPower = spec.UsedPower;

            cooler.MinimumColdTemperature = spec.MinimumColdTemperature;
            cooler.ReferenceColdTemperature = spec.ReferenceColdTemperature;
            cooler.MinimumHotTemperature = spec.MinimumHotTemperature;
            cooler.MaximumHotTemperature = spec.MaximumHotTemperature;
            cooler.RatedHeatLiftJoulesPerTick = spec.RatedHeatLift;
            cooler.RelativeCarnotEfficiency = spec.RelativeCarnotEfficiency;
            cooler.MaximumCoefficientOfPerformance = spec.MaximumCop;
            cooler.IdlePowerWatts = spec.IdlePower;
            cooler.AllowAmbientHotSide = spec.AllowAmbientHotSide;
            cooler.HotLiquidRejectionJoulesPerTick = spec.HotLiquidRejection;
            cooler.HotGasRejectionJoulesPerTick = spec.HotGasRejection;
            cooler.AmbientRejectionJoulesPerTick = spec.AmbientRejection;
            cooler.ThermalStoreCapacityJoules = spec.ThermalStoreCapacity;
            cooler.RequiredChargePressureKPa = spec.RequiredChargePressure;
            cooler.ChargeVolumeLitres = spec.ChargeVolume;
        }

        private struct InteractableColliders
        {
            public BoxCollider GasCanisterSlot;
            public Transform GasCanisterLocation;
            public Collider OnOff;
            public Collider TargetUp;
            public Collider TargetDown;
        }

        private static void CreateStateVisuals(
            MachineSpec spec,
            Transform root,
            Material frame,
            Material body,
            Material panel,
            Material copper,
            out GameObject state0,
            out GameObject state1,
            out GameObject state2)
        {
            state0 = new GameObject("BuildState0_Frame");
            state0.transform.SetParent(root, false);
            state1 = new GameObject("BuildState1_Partial");
            state1.transform.SetParent(root, false);
            state2 = new GameObject("BuildState2_Complete");
            state2.transform.SetParent(root, false);

            float w = spec.Width;
            float d = spec.Depth;
            float h = spec.Height;

            AddBox(state0.transform, "BasePlate", frame, new Vector3(0f, 0.04f, 0f), new Vector3(w * 0.92f, 0.08f, d * 0.92f));
            AddBox(state0.transform, "FrameBack", frame, new Vector3(0f, h * 0.45f, d * 0.38f), new Vector3(w * 0.82f, h * 0.82f, 0.08f));
            AddBox(state0.transform, "FrameLeft", frame, new Vector3(-w * 0.38f, h * 0.45f, 0f), new Vector3(0.08f, h * 0.82f, d * 0.72f));
            AddBox(state0.transform, "FrameRight", frame, new Vector3(w * 0.38f, h * 0.45f, 0f), new Vector3(0.08f, h * 0.82f, d * 0.72f));

            AddBox(state1.transform, "BasePlate", frame, new Vector3(0f, 0.04f, 0f), new Vector3(w * 0.92f, 0.08f, d * 0.92f));
            if (spec.Industrial)
            {
                AddBox(state1.transform, "CompressorA", panel, new Vector3(-w * 0.25f, 0.42f, 0.15f), new Vector3(0.62f, 0.68f, 0.78f));
                AddBox(state1.transform, "CompressorB", panel, new Vector3(w * 0.25f, 0.36f, 0.2f), new Vector3(0.52f, 0.56f, 0.65f));
                AddCylinder(state1.transform, "VesselShell", body, new Vector3(0f, 0.72f, -d * 0.22f), 0.48f, 1.1f);
                AddBox(state1.transform, "PipeRack", copper, new Vector3(0f, 1.18f, d * 0.32f), new Vector3(w * 0.72f, 0.12f, 0.12f));
            }
            else
            {
                AddBox(state1.transform, "Compressor", panel, new Vector3(-0.14f, 0.38f, 0.08f), new Vector3(0.48f, 0.58f, 0.56f));
                AddCylinder(state1.transform, "ColdHeadShell", body, new Vector3(0.2f, 0.62f, -0.12f), 0.28f, 0.88f);
                AddBox(state1.transform, "PipeRack", copper, new Vector3(0f, 0.88f, 0.3f), new Vector3(0.68f, 0.1f, 0.1f));
            }

            AddCompletedModel(spec, state2.transform);
        }

        private static void ConfigureVisualDynamics(DeepCooler cooler, MachineSpec spec, Transform stateParent)
        {
            string prefix = spec.Industrial ? "CB" : "PT";
            Transform model = stateParent.Find(spec.PrefabName + "_Model");
            if (model == null)
            {
                Debug.LogError("Missing completed model while configuring visual dynamics for " + spec.PrefabName);
                return;
            }

            Transform lever = FindChildByName(model, prefix + "_StockSwitchLever");
            if (lever != null)
            {
                ConfigureSwitch(cooler, stateParent, lever);
            }
            else
            {
                Debug.LogError("Missing switch lever visual for " + spec.PrefabName);
            }

            Transform screen = FindChildByName(model, prefix + "_StockGreenScreen");
            if (screen != null)
            {
                ConfigureInfoScreen(cooler, screen);
                CreateComputerScreen(cooler, stateParent, screen);
            }
            else
            {
                Debug.LogError("Missing info screen visual for " + spec.PrefabName);
            }

            ConfigureFans(cooler, spec, stateParent, model);
        }

        private static Transform FindChildByName(Transform parent, string name)
        {
            foreach (Transform child in parent)
            {
                if (child.name == name)
                {
                    return child;
                }
                Transform found = FindChildByName(child, name);
                if (found != null)
                {
                    return found;
                }
            }
            return null;
        }

        private static void ConfigureFans(DeepCooler cooler, MachineSpec spec, Transform stateParent, Transform model)
        {
            string[] fanNames = spec.Industrial
                ? new[] { "CB_StockFanL", "CB_StockFanR" }
                : new[] { "PT_StockCoolingFan" };
            List<Transform> fanPivots = new List<Transform>();
            foreach (string fanName in fanNames)
            {
                Transform fan = FindChildByName(model, fanName);
                if (fan == null)
                {
                    Debug.LogError("Missing fan visual " + fanName + " for " + spec.PrefabName);
                    continue;
                }

                MeshRenderer fanRenderer = fan.GetComponent<MeshRenderer>();
                GameObject pivotObject = new GameObject(fanName + "Pivot");
                pivotObject.transform.SetParent(stateParent, false);
                Vector3 center = fanRenderer != null ? fanRenderer.bounds.center : fan.position;
                pivotObject.transform.SetPositionAndRotation(center, Quaternion.identity);
                fan.SetParent(pivotObject.transform, true);
                fanPivots.Add(pivotObject.transform);
            }
            cooler.FanTransforms = fanPivots.ToArray();
        }

        private static void ConfigureSwitch(DeepCooler cooler, Transform parent, Transform leverVisual)
        {
            Quaternion offRotation = Quaternion.Euler(-13.5f, 0f, 0f);
            GameObject switchObject = new GameObject("SwitchOnOff");
            switchObject.transform.SetParent(parent, false);
            switchObject.transform.SetPositionAndRotation(
                leverVisual.position,
                leverVisual.rotation * Quaternion.Inverse(offRotation));

            leverVisual.SetParent(switchObject.transform, true);
            leverVisual.localPosition = Vector3.zero;
            leverVisual.localRotation = offRotation;
            leverVisual.name = "Switch";

            cooler.SwitchTransform = leverVisual;
            cooler.SwitchRenderer = leverVisual.GetComponent<MeshRenderer>();
            cooler.SwitchOffMaterial = GetOrCreateMaterial("DC_SwitchOffRed", new Color(0.62f, 0.025f, 0.018f));
            cooler.SwitchOnMaterial = GetOrCreateMaterial("DC_SwitchOnGreen", new Color(0.025f, 0.34f, 0.045f));
            cooler.SwitchOnPoweredMaterial = GetOrCreateEmissiveMaterial("DC_SwitchOnGreenEmissive", new Color(0.025f, 0.34f, 0.045f), new Color(0.0f, 1.2f, 0.08f));
            cooler.SwitchErrorMaterial = GetOrCreateMaterial("DC_SwitchErrorOrange", new Color(0.8f, 0.28f, 0.01f));
            cooler.SwitchErrorEmissiveMaterial = GetOrCreateEmissiveMaterial("DC_SwitchErrorOrangeEmissive", new Color(0.8f, 0.28f, 0.01f), new Color(1.4f, 0.7f, 0.0f));
            cooler.SwitchRenderer.sharedMaterial = cooler.SwitchOffMaterial;
        }

        private static void ConfigureInfoScreen(DeepCooler cooler, Transform screenVisual)
        {
            cooler.InfoScreenRenderer = screenVisual.GetComponent<MeshRenderer>();
            cooler.InfoScreenDimMaterial = GetOrCreateEmissiveMaterial("DC_InfoScreenDimGreen", new Color(0.002f, 0.025f, 0.005f), new Color(0.0f, 0.08f, 0.015f));
            cooler.InfoScreenBrightMaterial = GetOrCreateEmissiveMaterial("DC_InfoScreenBrightGreen", new Color(0.0f, 0.15f, 0.03f), new Color(0.0f, 0.75f, 0.15f));
            cooler.InfoScreenRenderer.sharedMaterial = cooler.InfoScreenDimMaterial;
        }

        private static void CreateComputerScreen(DeepCooler cooler, Transform parent, Transform screenVisual)
        {
            GameObject screen = new GameObject("ComputerScreen", typeof(RectTransform), typeof(Canvas));
            screen.transform.SetParent(parent, false);
            RectTransform screenRect = (RectTransform)screen.transform;
            Vector3 localPosition = parent.InverseTransformPoint(screenVisual.GetComponent<MeshRenderer>().bounds.center);
            localPosition.z -= 0.003f;
            screenRect.localPosition = localPosition;
            screenRect.localRotation = Quaternion.identity;
            screenRect.localScale = Vector3.one * 0.00081f;
            screenRect.sizeDelta = new Vector2(320f, 170f);
            Canvas canvas = screen.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;

            cooler.TargetTemperatureText = CreateScreenText(screenRect, "TargetTemperatureText", 44f, 30, "TARGET -- K");
            cooler.InputTemperatureText = CreateScreenText(screenRect, "InputTemperatureText", 0f, 21, "IN -- K");
            cooler.OutputTemperatureText = CreateScreenText(screenRect, "OutputTemperatureText", -42f, 21, "OUT -- K");
            cooler.ComputerScreen = screen;
            screen.SetActive(false);
        }

        private static Text CreateScreenText(RectTransform parent, string name, float y, int fontSize, string initialText)
        {
            GameObject textObject = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Text));
            textObject.transform.SetParent(parent, false);
            RectTransform rect = (RectTransform)textObject.transform;
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = new Vector2(0f, y);
            rect.sizeDelta = new Vector2(292f, 42f);

            Text text = textObject.GetComponent<Text>();
            Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (font == null)
            {
                font = Resources.GetBuiltinResource<Font>("Arial.ttf");
            }
            text.font = font;
            text.text = initialText;
            text.fontSize = fontSize;
            text.alignment = TextAnchor.MiddleCenter;
            text.color = new Color(0.18f, 1f, 0.24f);
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            return text;
        }

        private static Material GetOrCreateEmissiveMaterial(string name, Color color, Color emission)
        {
            Material material = GetOrCreateMaterial(name, color);
            material.EnableKeyword("_EMISSION");
            material.SetColor("_EmissionColor", emission);
            EditorUtility.SetDirty(material);
            return material;
        }

        private static GameObject AddCompletedModel(MachineSpec spec, Transform parent)
        {
            string path = ModelFolder + "/" + spec.PrefabName + ".fbx";
            GameObject modelAsset = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (modelAsset == null)
            {
                Debug.LogError("Missing deep cooler model: " + path);
                return null;
            }

            GameObject model = (GameObject)PrefabUtility.InstantiatePrefab(modelAsset);
            PrefabUtility.UnpackPrefabInstance(model, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            model.name = spec.PrefabName + "_Model";
            model.transform.SetParent(parent, false);
            model.transform.localRotation = Quaternion.Euler(0f, 180f, 0f) * model.transform.localRotation;
            foreach (Renderer renderer in model.GetComponentsInChildren<Renderer>(true))
            {
                // Connector meshes must not inflate the device Bounds: CachePrefabBounds() encapsulates
                // every child renderer at prefab load, and the occupancy bounds derive from that.
                if (renderer.name.Contains("StockConnector"))
                {
                    renderer.gameObject.tag = "ExcludeFromBounds";
                }
            }
            return model;
        }

        private static InteractableColliders CreateInteractableVisuals(MachineSpec spec, Transform parent)
        {
            InteractableColliders result = new InteractableColliders();
            float frontZ = -spec.Depth * 0.5f - 0.035f;
            float switchX = spec.Industrial ? -0.795f : -0.302f;
            float switchY = spec.Industrial ? 0.910f : 0.698f;
            float switchZ = spec.Industrial ? -1.055f : -0.430f;
            float buttonX = spec.Industrial ? -0.510f : -0.023f;
            float upY = spec.Industrial ? 0.956f : 0.733f;
            float downY = spec.Industrial ? 0.852f : 0.655f;
            float buttonZ = spec.Industrial ? -1.050f : -0.420f;
            Vector3 switchSize = spec.Industrial ? new Vector3(0.11f, 0.14f, 0.08f) : new Vector3(0.12f, 0.15f, 0.12f);
            Vector3 buttonSize = spec.Industrial ? new Vector3(0.058f, 0.058f, 0.06f) : new Vector3(0.072f, 0.072f, 0.10f);

            result.OnOff = CreateInteractionCollider(parent, "OnOffLever",
                new Vector3(switchX, switchY, switchZ), switchSize);
            result.TargetUp = CreateButton(parent, "TargetUpButton", new Vector3(buttonX, upY, buttonZ), buttonSize);
            result.TargetDown = CreateButton(parent, "TargetDownButton", new Vector3(buttonX, downY, buttonZ), buttonSize);

            GameObject slotObject = new GameObject("GasCanisterSlot");
            slotObject.transform.SetParent(parent, false);
            float slotX = spec.Industrial ? 0.55f : 0.25f;
            slotObject.transform.localPosition = new Vector3(slotX, 0.34f, frontZ - 0.08f);
            BoxCollider slotCollider = slotObject.AddComponent<BoxCollider>();
            slotCollider.center = new Vector3(0f, 0.18f, 0f);
            slotCollider.size = new Vector3(0.34f, 0.48f, 0.34f);
            result.GasCanisterSlot = slotCollider;
            result.GasCanisterLocation = slotObject.transform;
            return result;
        }

        private static BoxCollider CreateInteractionCollider(Transform parent, string name, Vector3 position, Vector3 size)
        {
            GameObject interactionObject = new GameObject(name);
            interactionObject.transform.SetParent(parent, false);
            interactionObject.transform.localPosition = position;
            BoxCollider collider = interactionObject.AddComponent<BoxCollider>();
            collider.center = Vector3.zero;
            collider.size = size;
            return collider;
        }

        private static Collider CreateButton(Transform parent, string name, Vector3 position, Vector3 size)
        {
            return CreateInteractionCollider(parent, name, position, size);
        }

        private static void ConfigureSlotsAndInteractables(DeepCooler cooler, InteractableColliders colliders)
        {
            Physics.SyncTransforms();
            Slot gasSlot = new Slot
            {
                StringKey = "GasCanister",
                StringHash = Animator.StringToHash("GasCanister"),
                Type = Slot.Class.GasCanister,
                Location = colliders.GasCanisterLocation,
                Parent = cooler,
                ScaleMultiplier = 0.55f,
                OccupantCastsShadows = true,
                IsInteractable = true,
                IsSwappable = true,
                Action = InteractableType.Slot1,
                Collider = colliders.GasCanisterSlot,
                Size = colliders.GasCanisterSlot.size
            };
            cooler.Slots.Add(gasSlot);

            cooler.Interactables.Add(MakeInteractable(cooler, "Slot1", InteractableType.Slot1, colliders.GasCanisterSlot, true));
            cooler.Interactables.Add(MakeInteractable(cooler, "OnOff", InteractableType.OnOff, colliders.OnOff, true));
            cooler.Interactables.Add(MakeInteractable(cooler, "DC_TargetUp", InteractableType.Button3, colliders.TargetUp, true));
            cooler.Interactables.Add(MakeInteractable(cooler, "DC_TargetDown", InteractableType.Button4, colliders.TargetDown, true));
            cooler.Interactables.Add(MakeInteractable(cooler, "Powered", InteractableType.Powered, null, false));
            cooler.Interactables.Add(MakeInteractable(cooler, "Error", InteractableType.Error, null, false));
        }

        private static Interactable MakeInteractable(Thing parent, string key, InteractableType action, Collider collider, bool canKeyInteract)
        {
            Interactable interactable = new Interactable
            {
                StringKey = key,
                StringHash = Animator.StringToHash(key),
                Parent = parent,
                Collider = collider,
                ParentInteractableIndex = -1,
                Action = action,
                JoinInProgressSync = true,
                Layer = 0,
                CanKeyInteract = canKeyInteract
            };
            BoxCollider boxCollider = collider as BoxCollider;
            if (boxCollider != null)
            {
                interactable.Bounds = new Bounds(boxCollider.center, boxCollider.size);
            }
            return interactable;
        }

        private static void ConfigureConnections(
            DeepCooler cooler,
            MachineSpec spec)
        {
            // Connector positions use exact small-grid cell centers. The device pivot snaps exactly
            // onto the small grid (verified in scan logs: positions are exact multiples of 0.5), so
            // center-aligned relative positions quantize exactly onto cell centers with maximum
            // margin. Positions at +/-0.25/0.75 relative would land exactly on cell boundaries and
            // round randomly; irregular positions quantize fine but end up in non-obvious pipe
            // columns and visually misalign with the pipe pieces, which sit exactly on cell centers.
            float x = spec.Width * 0.5f + 0.5f;
            float z = spec.Depth * 0.5f + 0.5f;
            float pipeSpread = 0.5f;

            Transform coldGasTransform = CreateConnector(cooler.transform, "ColdGas", new Vector3(x, 0f, -pipeSpread), 270f);
            Transform coldLiquidTransform = CreateConnector(cooler.transform, "ColdLiquid", new Vector3(x, 0f, pipeSpread), 270f);
            Transform hotGasTransform = CreateConnector(cooler.transform, "HotGas", new Vector3(-x, 0f, -pipeSpread), 90f);
            Transform hotLiquidTransform = CreateConnector(cooler.transform, "HotLiquid", new Vector3(-x, 0f, pipeSpread), 90f);
            Transform powerTransform = CreateConnector(cooler.transform, "PowerData", new Vector3(0f, 0f, -z), 0f);

            cooler.ColdGasConnection = MakeConnection(cooler, NetworkType.Pipe, ConnectionRole.None, coldGasTransform);
            cooler.ColdLiquidConnection = MakeConnection(cooler, NetworkType.PipeLiquid, ConnectionRole.None, coldLiquidTransform);
            cooler.HotGasConnection = MakeConnection(cooler, NetworkType.Pipe, ConnectionRole.None, hotGasTransform);
            cooler.HotLiquidConnection = MakeConnection(cooler, NetworkType.PipeLiquid, ConnectionRole.None, hotLiquidTransform);
            Connection powerConnection = MakeConnection(cooler, NetworkType.PowerAndData, ConnectionRole.None, powerTransform);

            cooler.OpenEnds.Add(cooler.ColdGasConnection);
            cooler.OpenEnds.Add(cooler.ColdLiquidConnection);
            cooler.OpenEnds.Add(cooler.HotGasConnection);
            cooler.OpenEnds.Add(cooler.HotLiquidConnection);
            cooler.OpenEnds.Add(powerConnection);
        }

        private static Transform CreateConnector(Transform parent, string name, Vector3 position, float rotationY)
        {
            GameObject connector = new GameObject(name);
            connector.transform.SetParent(parent, false);
            connector.transform.localPosition = position;
            connector.transform.localRotation = Quaternion.Euler(0f, rotationY, 0f);
            SphereCollider collider = connector.AddComponent<SphereCollider>();
            collider.radius = 0.14f;
            collider.isTrigger = true;
            return connector.transform;
        }

        private static Connection MakeConnection(DeepCooler owner, NetworkType type, ConnectionRole role, Transform connectionTransform)
        {
            return new Connection(owner)
            {
                ConnectionType = type,
                Transform = connectionTransform,
                Collider = connectionTransform.GetComponent<Collider>(),
                ConnectionRole = role,
                Parent = owner
            };
        }

        private static void ConfigureBuildStates(DeepCooler cooler, GameObject state0, GameObject state1, GameObject state2)
        {
            cooler.BuildStates.Add(MakeBuildState(state0, 1.2f, 0));
            cooler.BuildStates.Add(MakeBuildState(state1, 1.5f, 2));
            cooler.BuildStates.Add(MakeBuildState(state2, 2.0f, 4));
        }

        private static BuildState MakeBuildState(GameObject stateObject, float entryTime, int entryQuantity2)
        {
            Renderer visualizer = stateObject.GetComponentInChildren<MeshRenderer>();
            return new BuildState
            {
                RenderMode = BuildStateRenderMode.OnMyState,
                Visualizer = visualizer,
                Tool = new ToolUse
                {
                    EntryTime = entryTime,
                    EntryQuantity = 1,
                    EntryQuantity2 = entryQuantity2,
                    ToolUseType = ToolUseType.Construction,
                    ExitTime = entryTime,
                    ExitQuantity = 1
                },
                ColliderMode = BuildStateColliders.None,
                Colliders = new List<Collider>(),
                LinkedGameObjects = new List<GameObject> { stateObject },
                Interactables = new List<Interactable>(),
                ManufactureDat = new BuildStateManufacturingDat()
            };
        }

        private static GameObject AddBox(Transform parent, string name, Material material, Vector3 position, Vector3 size)
        {
            GameObject box = CreateVisualPrimitive(PrimitiveType.Cube, parent, name, material, false);
            box.transform.localPosition = position;
            box.transform.localScale = size;
            return box;
        }

        private static GameObject AddCylinder(Transform parent, string name, Material material, Vector3 position, float diameter, float height)
        {
            GameObject cylinder = CreateVisualPrimitive(PrimitiveType.Cylinder, parent, name, material, false);
            cylinder.transform.localPosition = position;
            cylinder.transform.localScale = new Vector3(diameter, height * 0.5f, diameter);
            return cylinder;
        }

        private static GameObject CreateVisualPrimitive(PrimitiveType type, Transform parent, string name, Material material, bool keepCollider)
        {
            GameObject primitive = GameObject.CreatePrimitive(type);
            primitive.name = name;
            primitive.transform.SetParent(parent, false);
            if (!keepCollider)
            {
                Collider collider = primitive.GetComponent<Collider>();
                if (collider != null)
                {
                    UnityEngine.Object.DestroyImmediate(collider);
                }
            }
            MeshRenderer renderer = primitive.GetComponent<MeshRenderer>();
            if (renderer != null && material != null)
            {
                renderer.sharedMaterial = material;
            }
            return primitive;
        }
    }
}
