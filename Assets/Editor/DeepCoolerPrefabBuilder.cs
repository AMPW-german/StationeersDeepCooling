using System.Collections.Generic;
using System.IO;
using Assets.Scripts.Objects;
using UnityEditor;
using UnityEngine;
using stationeers.modding.exporter;

namespace StationeersDeepCooling.EditorTools
{
    public static class DeepCoolerPrefabBuilder
    {
        private const string RootFolder = "Assets/StationeersDeepCooling";
        private const string PrefabFolder = RootFolder + "/Prefabs";
        private const string MaterialFolder = RootFolder + "/Materials";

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

            Material frame = GetOrCreateMaterial("DC_Frame", new Color(0.12f, 0.14f, 0.16f));
            Material body = GetOrCreateMaterial("DC_Body", new Color(0.48f, 0.54f, 0.58f));
            Material panel = GetOrCreateMaterial("DC_Panel", new Color(0.18f, 0.22f, 0.26f));
            Material coldGas = GetOrCreateMaterial("DC_ColdGas", new Color(0.05f, 0.65f, 0.95f));
            Material coldLiquid = GetOrCreateMaterial("DC_ColdLiquid", new Color(0.02f, 0.18f, 0.75f));
            Material hotGas = GetOrCreateMaterial("DC_HotGas", new Color(0.95f, 0.28f, 0.04f));
            Material hotLiquid = GetOrCreateMaterial("DC_HotLiquid", new Color(0.65f, 0.04f, 0.02f));
            Material power = GetOrCreateMaterial("DC_PowerData", new Color(0.95f, 0.75f, 0.05f));
            Material control = GetOrCreateMaterial("DC_Control", new Color(0.05f, 0.75f, 0.22f));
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

            BuildMachine(pulse, pulseBlueprint, frame, body, panel, coldGas, coldLiquid, hotGas, hotLiquid, power, control, copper);
            BuildMachine(coldBox, coldBoxBlueprint, frame, body, panel, coldGas, coldLiquid, hotGas, hotLiquid, power, control, copper);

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
                Object.DestroyImmediate(root);
            }
        }

        private static void BuildMachine(
            MachineSpec spec,
            GameObject blueprint,
            Material frame,
            Material body,
            Material panel,
            Material coldGas,
            Material coldLiquid,
            Material hotGas,
            Material hotLiquid,
            Material power,
            Material control,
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
                CreateStateVisuals(spec, root.transform, frame, body, panel, copper, control, out state0, out state1, out state2);

                InteractableColliders interactables = CreateInteractableVisuals(spec, state2.transform, frame, control, power);
                ConfigureSlotsAndInteractables(cooler, interactables);
                ConfigureConnections(cooler, spec, coldGas, coldLiquid, hotGas, hotLiquid, power);
                ConfigureBuildStates(cooler, state0, state1, state2);

                PrefabUtility.SaveAsPrefabAsset(root, PrefabFolder + "/" + spec.PrefabName + ".prefab");
            }
            finally
            {
                Object.DestroyImmediate(root);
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
            Material control,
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

            AddBox(state2.transform, "BasePlate", frame, new Vector3(0f, 0.04f, 0f), new Vector3(w * 0.95f, 0.08f, d * 0.95f));
            if (spec.Industrial)
            {
                AddBox(state2.transform, "CompressorSkidA", panel, new Vector3(-0.52f, 0.42f, 0.32f), new Vector3(0.66f, 0.68f, 0.78f));
                AddBox(state2.transform, "CompressorSkidB", panel, new Vector3(0.52f, 0.38f, 0.34f), new Vector3(0.58f, 0.6f, 0.7f));
                AddBox(state2.transform, "ColdBox", body, new Vector3(0f, 0.85f, -0.35f), new Vector3(0.88f, 1.35f, 0.72f));
                AddCylinder(state2.transform, "HeliumBufferA", body, new Vector3(-0.65f, 0.82f, -0.45f), 0.36f, 1.3f);
                AddCylinder(state2.transform, "HeliumBufferB", body, new Vector3(0.65f, 0.82f, -0.45f), 0.36f, 1.3f);
                AddBox(state2.transform, "RearPipeManifold", copper, new Vector3(0f, 1.26f, 0.72f), new Vector3(1.55f, 0.14f, 0.14f));
                AddBox(state2.transform, "ControlCabinet", control, new Vector3(-0.62f, 0.68f, -0.84f), new Vector3(0.42f, 0.95f, 0.12f));
                AddBox(state2.transform, "HeatExchangerFins", copper, new Vector3(0.48f, 1.12f, -0.22f), new Vector3(0.45f, 0.48f, 0.18f));
            }
            else
            {
                AddBox(state2.transform, "CompressorCabinet", panel, new Vector3(-0.15f, 0.48f, 0.08f), new Vector3(0.55f, 0.78f, 0.62f));
                AddCylinder(state2.transform, "ColdHead", body, new Vector3(0.22f, 0.72f, -0.1f), 0.28f, 1.05f);
                AddCylinder(state2.transform, "PulseTube", copper, new Vector3(0.22f, 1.18f, -0.1f), 0.12f, 0.62f);
                AddBox(state2.transform, "TopPipeManifold", copper, new Vector3(0f, 0.96f, 0.3f), new Vector3(0.7f, 0.1f, 0.1f));
                AddBox(state2.transform, "ControlPanel", control, new Vector3(-0.15f, 0.62f, -0.43f), new Vector3(0.46f, 0.5f, 0.08f));
            }
        }

        private static InteractableColliders CreateInteractableVisuals(MachineSpec spec, Transform parent, Material frame, Material control, Material power)
        {
            InteractableColliders result = new InteractableColliders();
            float frontZ = -spec.Depth * 0.5f - 0.035f;
            float panelX = spec.Industrial ? -0.62f : -0.15f;
            float panelY = spec.Industrial ? 0.68f : 0.62f;
            float panelFaceZ = spec.Industrial ? -0.90f : -0.47f;
            float buttonZ = panelFaceZ - 0.022f;

            GameObject lever = CreateVisualPrimitive(PrimitiveType.Cube, parent, "OnOffLever", power, true);
            lever.transform.localPosition = new Vector3(panelX - 0.15f, panelY, panelFaceZ - 0.025f);
            lever.transform.localScale = new Vector3(0.06f, 0.32f, 0.05f);
            result.OnOff = lever.GetComponent<Collider>();

            result.TargetUp = CreateButton(parent, "TargetUpButton", control, new Vector3(panelX + 0.11f, panelY + 0.06f, buttonZ));
            result.TargetDown = CreateButton(parent, "TargetDownButton", control, new Vector3(panelX + 0.11f, panelY - 0.06f, buttonZ));

            GameObject slotObject = new GameObject("GasCanisterSlot");
            slotObject.transform.SetParent(parent, false);
            float slotX = spec.Industrial ? 0.55f : 0.25f;
            slotObject.transform.localPosition = new Vector3(slotX, 0.34f, frontZ - 0.08f);
            BoxCollider slotCollider = slotObject.AddComponent<BoxCollider>();
            slotCollider.center = new Vector3(0f, 0.18f, 0f);
            slotCollider.size = new Vector3(0.34f, 0.48f, 0.34f);
            result.GasCanisterSlot = slotCollider;
            result.GasCanisterLocation = slotObject.transform;

            AddBox(parent, "CanisterCradleBase", frame, new Vector3(slotX, 0.12f, frontZ - 0.08f), new Vector3(0.42f, 0.08f, 0.42f));
            AddBox(parent, "CanisterCradleBack", frame, new Vector3(slotX, 0.36f, frontZ + 0.08f), new Vector3(0.42f, 0.48f, 0.06f));
            return result;
        }

        private static Collider CreateButton(Transform parent, string name, Material material, Vector3 position)
        {
            GameObject button = CreateVisualPrimitive(PrimitiveType.Cube, parent, name, material, true);
            button.transform.localPosition = position;
            button.transform.localScale = new Vector3(0.09f, 0.07f, 0.045f);
            return button.GetComponent<Collider>();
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
            MachineSpec spec,
            Material coldGas,
            Material coldLiquid,
            Material hotGas,
            Material hotLiquid,
            Material power)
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

            Transform coldGasTransform = CreateConnector(cooler.transform, "ColdGas", new Vector3(x, 0f, -pipeSpread), 270f, coldGas);
            Transform coldLiquidTransform = CreateConnector(cooler.transform, "ColdLiquid", new Vector3(x, 0f, pipeSpread), 270f, coldLiquid);
            Transform hotGasTransform = CreateConnector(cooler.transform, "HotGas", new Vector3(-x, 0f, -pipeSpread), 90f, hotGas);
            Transform hotLiquidTransform = CreateConnector(cooler.transform, "HotLiquid", new Vector3(-x, 0f, pipeSpread), 90f, hotLiquid);
            Transform powerTransform = CreateConnector(cooler.transform, "PowerData", new Vector3(0f, 0f, -z), 0f, power);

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

        private static Transform CreateConnector(Transform parent, string name, Vector3 position, float rotationY, Material material)
        {
            GameObject connector = new GameObject(name);
            connector.transform.SetParent(parent, false);
            connector.transform.localPosition = position;
            connector.transform.localRotation = Quaternion.Euler(0f, rotationY, 0f);
            SphereCollider collider = connector.AddComponent<SphereCollider>();
            collider.radius = 0.14f;
            collider.isTrigger = true;

            GameObject visual = CreateVisualPrimitive(PrimitiveType.Cube, connector.transform, name + "Visual", material, false);
            // The visual must not inflate the device Bounds: CachePrefabBounds() encapsulates every
            // child renderer at prefab load, and the occupancy bounds derive from that. Connector
            // visuals outside the machine body would otherwise extend the blocked small cells into
            // the exact cells where pipes need to be placed. Vanilla uses ExcludeFromBounds for this.
            visual.tag = "ExcludeFromBounds";
            // Stretch the visual inward (local +z faces the machine) so it visibly connects the
            // machine body to the pipe column instead of floating outside the housing.
            visual.transform.localPosition = new Vector3(0f, 0.03f, 0.1f);
            visual.transform.localScale = new Vector3(0.2f, 0.16f, 0.6f);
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
                    Object.DestroyImmediate(collider);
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
