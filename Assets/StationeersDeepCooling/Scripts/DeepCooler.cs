using System;
using Assets.Scripts;
using Assets.Scripts.Atmospherics;
using Assets.Scripts.Inventory;
using Assets.Scripts.Localization2;
using Assets.Scripts.Networking;
using Assets.Scripts.Networks;
using Assets.Scripts.Objects;
using Assets.Scripts.Objects.Items;
using Assets.Scripts.Objects.Motherboards;
using Assets.Scripts.Objects.Pipes;
using Assets.Scripts.Util;
using UnityEngine;
using UnityEngine.UI;

namespace StationeersDeepCooling
{
    public class DeepCooler : Device, ISetable
    {
        private const ushort SyncSettings = 256;
        private const ushort SyncTelemetry = 512;
        private const ushort SyncCharge = 1024;

        private enum HotSinkKind
        {
            None = 0,
            Gas = 1,
            Liquid = 2,
            Ambient = 3
        }

        private enum FaultCode
        {
            None = 0,
            NoColdConnection = 1,
            AmbiguousColdConnection = 2,
            InvalidColdConnection = 3,
            NoHotSink = 4,
            HotTemperatureOutOfRange = 5,
            InvalidTemperatureDifferential = 6,
            InvalidHeliumCharge = 7,
            ThermalStoreFull = 8
        }

        private struct HotSink
        {
            public Atmosphere Atmosphere;
            public HotSinkKind Kind;
            public double RejectionCapacityJoules;
        }

        [Header("Pipe Connections")]
        public Connection ColdGasConnection;
        public Connection ColdLiquidConnection;
        public Connection HotGasConnection;
        public Connection HotLiquidConnection;

        [Header("Temperature Limits")]
        public float MinimumColdTemperature = 20f;
        public float ReferenceColdTemperature = 80f;
        public float MinimumHotTemperature = 120f;
        public float MaximumHotTemperature = 330f;
        public float MinimumApproachTemperature = 5f;

        [Header("Cooling And Power")]
        public float RatedHeatLiftJoulesPerTick = 3000f;
        public float CapacityCurveExponent = 1.5f;
        public float RelativeCarnotEfficiency = 0.35f;
        public float MaximumCoefficientOfPerformance = 4f;
        public float IdlePowerWatts = 1000f;

        [Header("Hot Side Rejection")]
        public bool AllowAmbientHotSide = true;
        public float HotLiquidRejectionJoulesPerTick = 20000f;
        public float HotGasRejectionJoulesPerTick = 8000f;
        public float AmbientRejectionJoulesPerTick = 2000f;
        public float ThermalStoreCapacityJoules = 250000f;

        [Header("Helium Charge")]
        public bool RequiresHeliumCharge = true;
        public float RequiredChargePressureKPa = 2500f;
        public float RequiredHeliumPurity = 0.95f;
        public float ChargeVolumeLitres = 25f;

        [Header("In-world Display")]
        public GameObject ComputerScreen;
        public Text TargetTemperatureText;
        public Text InputTemperatureText;
        public Text OutputTemperatureText;
        public MeshRenderer InfoScreenRenderer;
        public Material InfoScreenDimMaterial;
        public Material InfoScreenBrightMaterial;

        [Header("On/off Switch")]
        public Transform SwitchTransform;
        public MeshRenderer SwitchRenderer;
        public Material SwitchOffMaterial;
        public Material SwitchOnMaterial;
        public Material SwitchOnPoweredMaterial;
        public Material SwitchErrorMaterial;
        public Material SwitchErrorEmissiveMaterial;

        [Header("Cooling Fans")]
        public Transform[] FanTransforms = new Transform[0];
        public float MaximumFanDegreesPerSecond = 720f;
        public float FanAccelerationDegreesPerSecond2 = 540f;

        private float _targetTemperature = 20f;
        private double _heliumMoles;
        private double _contaminantMoles;
        private double _storedHeatJoules;

        private float _powerDemandWatts;
        private float _powerReceivedAccumulatorWatts;
        private float _powerReceivedLastPowerTick;
        private float _lastHeatLiftJoules;
        private float _lastHeatRejectedJoules;
        private float _lastCoefficientOfPerformance;
        private float _lastCapacityFactor;
        private float _coldTemperatureKelvin;
        private float _hotTemperatureKelvin;
        private float _coldPressureKPa;
        private float _hotPressureKPa;
        private float _coldTotalMoles;
        private float _fanSpeedDegreesPerSecond;
        private FaultCode _fault = FaultCode.NoColdConnection;

        private static readonly Quaternion SwitchOffRotation = Quaternion.Euler(-13.5f, 0f, 0f);
        private static readonly Quaternion SwitchOnRotation = Quaternion.Euler(13.5f, 0f, 0f);

        private static float TickSeconds => GameManager.GameTickSpeedSeconds;

        public double StoredHeatJoules => _storedHeatJoules;
        public double HeliumMoles => _heliumMoles;
        public double ContaminantMoles => _contaminantMoles;

        public double Setting
        {
            get => _targetTemperature;
            set => SetTargetTemperature((float)value);
        }

        protected override float EnergyToHeatRatio => 0f;

        public override void Awake()
        {
            base.Awake();
            ColdGasConnection = FindOpenEnd("ColdGas");
            ColdLiquidConnection = FindOpenEnd("ColdLiquid");
            HotGasConnection = FindOpenEnd("HotGas");
            HotLiquidConnection = FindOpenEnd("HotLiquid");
        }

        private Connection FindOpenEnd(string connectionName)
        {
            foreach (Connection openEnd in OpenEnds)
            {
                if (openEnd != null && openEnd.Transform != null && openEnd.Transform.name == connectionName)
                {
                    return openEnd;
                }
            }
            return null;
        }

        public override void OnAtmosphericTick()
        {
            if (!GameManager.RunSimulation)
            {
                return;
            }

            ServiceHeliumCharge();

            Atmosphere coldAtmosphere;
            FaultCode coldFault;
            ResolveColdSide(out coldAtmosphere, out coldFault);

            HotSink hotSink;
            FaultCode hotFault;
            ResolveHotSide(out hotSink, out hotFault);

            bool chargeValid = IsChargeValid();
            _fault = coldFault;
            if (_fault == FaultCode.None)
            {
                _fault = hotFault;
            }
            if (_fault == FaultCode.None && !chargeValid)
            {
                _fault = FaultCode.InvalidHeliumCharge;
            }
            if (_fault == FaultCode.None && _storedHeatJoules >= ThermalStoreCapacityJoules)
            {
                _fault = FaultCode.ThermalStoreFull;
            }

            bool configurationValid = coldAtmosphere != null && hotSink.Kind != HotSinkKind.None && chargeValid && _fault == FaultCode.None;
            bool hotSinkAvailable = hotSink.Kind != HotSinkKind.None && hotFault == FaultCode.None;
            double coldTemperature = coldAtmosphere != null ? coldAtmosphere.Temperature.ToDouble() : 0.0;
            double hotTemperature = hotSink.Atmosphere != null ? hotSink.Atmosphere.Temperature.ToDouble() : 0.0;

            if (configurationValid && hotTemperature <= coldTemperature + MinimumApproachTemperature)
            {
                configurationValid = false;
                _fault = FaultCode.InvalidTemperatureDifferential;
            }

            double actualHeatLiftJoules = 0.0;
            float pumpPowerWatts = 0f;
            float coefficientOfPerformance = 0f;
            float capacityFactor = 0f;

            if (configurationValid)
            {
                capacityFactor = CalculateCapacityFactor(coldTemperature);
                double heatLiftLimit = RatedHeatLiftJoulesPerTick * capacityFactor;
                double targetFloor = Math.Max(_targetTemperature, MinimumColdTemperature);
                double sensibleEnergyAboveTarget = 0.0;
                if (coldTemperature > targetFloor)
                {
                    sensibleEnergyAboveTarget = coldAtmosphere.GasMixture.HeatCapacity.ToDouble() * (coldTemperature - targetFloor);
                }

                double desiredHeatLift = Math.Min(heatLiftLimit, sensibleEnergyAboveTarget);
                coefficientOfPerformance = CalculateCoefficientOfPerformance(coldTemperature, hotTemperature);

                double electricalObligation = GetPendingElectricalHeatJoules();
                double rejectionAvailable = Math.Max(0.0, hotSink.RejectionCapacityJoules - electricalObligation);
                desiredHeatLift = Math.Min(desiredHeatLift, rejectionAvailable);
                if (desiredHeatLift > 0.0 && coefficientOfPerformance > 0.0)
                {
                    double idleHeatJoules = IdlePowerWatts * TickSeconds;
                    double heatRejectionPerLiftJoule = 1.0 + 1.0 / coefficientOfPerformance;
                    double sustainableHeatLift = Math.Max(0.0, hotSink.RejectionCapacityJoules - idleHeatJoules) / heatRejectionPerLiftJoule;
                    desiredHeatLift = Math.Min(desiredHeatLift, sustainableHeatLift);
                    pumpPowerWatts = (float)(desiredHeatLift / TickSeconds / coefficientOfPerformance);
                }

                bool canPump = OnOff && Powered && IsOperable && desiredHeatLift > 0.0;
                if (canPump)
                {
                    MoleEnergy removed = coldAtmosphere.GasMixture.RemoveEnergy(new MoleEnergy(desiredHeatLift));
                    actualHeatLiftJoules = removed.ToDouble();
                }
            }

            _powerDemandWatts = CalculatePowerDemand(configurationValid, hotSinkAvailable, pumpPowerWatts);
            RejectHeat(hotSink, hotSinkAvailable, actualHeatLiftJoules);

            _lastHeatLiftJoules = (float)actualHeatLiftJoules;
            _lastCoefficientOfPerformance = coefficientOfPerformance;
            _lastCapacityFactor = capacityFactor;
            _coldTemperatureKelvin = (float)coldTemperature;
            _hotTemperatureKelvin = (float)hotTemperature;
            _coldPressureKPa = coldAtmosphere != null ? coldAtmosphere.PressureGassesAndLiquids.ToFloat() : 0f;
            _hotPressureKPa = hotSink.Atmosphere != null ? hotSink.Atmosphere.PressureGassesAndLiquids.ToFloat() : 0f;
            _coldTotalMoles = coldAtmosphere != null ? coldAtmosphere.TotalMoles.ToFloat() : 0f;

            SetErrorState();
            if (NetworkManager.IsServer)
            {
                NetworkUpdateFlags |= SyncTelemetry;
            }
        }

        public override float GetUsedPower(CableNetwork cableNetwork)
        {
            if (cableNetwork != PowerCableNetwork || PowerCableNetwork == null || !OnOff || !IsOperable)
            {
                return 0f;
            }
            return _powerDemandWatts;
        }

        public override void ReceivePower(CableNetwork cableNetwork, float powerAdded)
        {
            base.ReceivePower(cableNetwork, powerAdded);
            if (cableNetwork == PowerCableNetwork)
            {
                _powerReceivedAccumulatorWatts += powerAdded;
            }
        }

        public override void OnPowerTick()
        {
            base.OnPowerTick();
            _powerReceivedLastPowerTick = _powerReceivedAccumulatorWatts;
            _powerReceivedAccumulatorWatts = 0f;
        }

        public override void UpdateEachFrame()
        {
            base.UpdateEachFrame();
            UpdateFans();
        }

        private void UpdateFans()
        {
            float targetSpeed = 0f;
            if (OnOff && IsOperable && _powerDemandWatts > 0f)
            {
                float supplyFraction = Mathf.Clamp01(_powerReceivedLastPowerTick / Mathf.Max(1f, _powerDemandWatts));
                if (supplyFraction <= 0f && Powered)
                {
                    supplyFraction = 1f;
                }
                float loadFraction = Mathf.Clamp01(_powerDemandWatts / Mathf.Max(1f, UsedPower));
                targetSpeed = MaximumFanDegreesPerSecond * supplyFraction * loadFraction;
            }

            _fanSpeedDegreesPerSecond = Mathf.MoveTowards(
                _fanSpeedDegreesPerSecond,
                targetSpeed,
                FanAccelerationDegreesPerSecond2 * Time.deltaTime);
            if (_fanSpeedDegreesPerSecond <= 0.001f)
            {
                return;
            }

            float rotationDelta = _fanSpeedDegreesPerSecond * Time.deltaTime;
            foreach (Transform fanTransform in FanTransforms)
            {
                if (fanTransform != null)
                {
                    fanTransform.Rotate(0f, 0f, rotationDelta, Space.Self);
                }
            }
        }

        public override void Update100MS(float deltaTime)
        {
            base.Update100MS(deltaTime);
            RefreshInworldUi();
        }

        public override void OnFinishedLoad()
        {
            base.OnFinishedLoad();
            RefreshInworldUi();
        }

        protected override void RefreshAnimState(bool skipAnimation = false)
        {
            base.RefreshAnimState(skipAnimation);
            RefreshInworldUi();
        }

        private void RefreshInworldUi()
        {
            Quaternion switchRotation = OnOff ? SwitchOnRotation : SwitchOffRotation;
            if (SwitchTransform != null && SwitchTransform.localRotation != switchRotation)
            {
                SwitchTransform.localRotation = switchRotation;
            }

            Material switchMaterial;
            if (Error != 0 && Powered && SwitchErrorMaterial != null && SwitchErrorEmissiveMaterial != null)
            {
                switchMaterial = Mathf.PingPong(Time.time * 4f, 1f) < 0.5f ? SwitchErrorMaterial : SwitchErrorEmissiveMaterial;
            }
            else if (!OnOff)
            {
                switchMaterial = SwitchOffMaterial;
            }
            else
            {
                switchMaterial = Powered ? SwitchOnPoweredMaterial : SwitchOnMaterial;
            }
            SetMaterial(SwitchRenderer, switchMaterial);
            SetMaterial(InfoScreenRenderer, Powered ? InfoScreenBrightMaterial : InfoScreenDimMaterial);

            bool showScreen = Powered && OnOff;
            if (ComputerScreen != null && ComputerScreen.activeSelf != showScreen)
            {
                ComputerScreen.SetActive(showScreen);
            }
            if (!showScreen)
            {
                return;
            }
            SetText(TargetTemperatureText, "TARGET " + _targetTemperature.ToString("0.0") + " K");
            SetText(InputTemperatureText, "IN     " + _coldTemperatureKelvin.ToString("0.0") + " K");
            SetText(OutputTemperatureText, "OUT    " + _hotTemperatureKelvin.ToString("0.0") + " K");
        }

        private static void SetMaterial(MeshRenderer renderer, Material material)
        {
            if (renderer != null && material != null && renderer.sharedMaterial != material)
            {
                renderer.sharedMaterial = material;
            }
        }

        private static void SetText(Text text, string value)
        {
            if (text != null && text.text != value)
            {
                text.text = value;
            }
        }

        public override DelayedActionInstance InteractWith(Interactable interactable, Interaction interaction, bool doAction = true)
        {
            DelayedActionInstance result = base.InteractWith(interactable, interaction, doAction);
            switch (interactable.Action)
            {
                case InteractableType.Button3:
                case InteractableType.Button4:
                    Labeller labeller = interaction.SourceSlot.Get<Labeller>();
                    if ((bool)labeller)
                    {
                        result.ActionMessage = ActionStrings.Set;
                        result.AppendStateMessage(GameStrings.DeviceManualInputWindow);
                        if (!labeller.OnOff)
                        {
                            return result.Fail(GameStrings.DeviceNotOn);
                        }
                        if (!labeller.IsOperable)
                        {
                            return result.Fail(GameStrings.DeviceNoPower);
                        }
                        if (!doAction)
                        {
                            return result.Succeed();
                        }
                        labeller.Set(this);
                        return result.Succeed();
                    }
                    if (doAction && GameManager.RunSimulation)
                    {
                        float adjustment = interaction.AltKey ? 1f : 10f;
                        SetTargetTemperature(_targetTemperature + (interactable.Action == InteractableType.Button3 ? adjustment : -adjustment));
                    }
                    return result.Succeed();
                default:
                    return result;
            }
        }

        public void OnButtonTargetIncrease()
        {
            if (GameManager.RunSimulation)
            {
                SetTargetTemperature(_targetTemperature + 1f);
            }
        }

        public void OnButtonTargetDecrease()
        {
            if (GameManager.RunSimulation)
            {
                SetTargetTemperature(_targetTemperature - 1f);
            }
        }

        private void ResolveColdSide(out Atmosphere atmosphere, out FaultCode fault)
        {
            PipeNetwork gasNetwork;
            PipeNetwork liquidNetwork;
            bool gasConnected = TryGetPipeNetwork(ColdGasConnection, "coldGas", out gasNetwork);
            bool liquidConnected = TryGetPipeNetwork(ColdLiquidConnection, "coldLiquid", out liquidNetwork);
            atmosphere = null;

            if (gasConnected && liquidConnected)
            {
                fault = FaultCode.AmbiguousColdConnection;
                return;
            }
            if (!gasConnected && !liquidConnected)
            {
                fault = FaultCode.NoColdConnection;
                return;
            }

            PipeNetwork selectedNetwork = gasConnected ? gasNetwork : liquidNetwork;
            Atmosphere selectedAtmosphere = selectedNetwork.Atmosphere;
            if (!HasWorkingFluid(selectedAtmosphere))
            {
                fault = FaultCode.InvalidColdConnection;
                return;
            }

            atmosphere = selectedAtmosphere;
            fault = FaultCode.None;
        }

        private void ResolveHotSide(out HotSink sink, out FaultCode fault)
        {
            PipeNetwork gasNetwork;
            PipeNetwork liquidNetwork;
            TryGetPipeNetwork(HotGasConnection, "hotGas", out gasNetwork);
            TryGetPipeNetwork(HotLiquidConnection, "hotLiquid", out liquidNetwork);
            sink = new HotSink();

            if (TryCreateNetworkHotSink(liquidNetwork, HotSinkKind.Liquid, HotLiquidRejectionJoulesPerTick, out sink))
            {
                fault = ValidateHotSink(sink);
                return;
            }
            if (TryCreateNetworkHotSink(gasNetwork, HotSinkKind.Gas, HotGasRejectionJoulesPerTick, out sink))
            {
                fault = ValidateHotSink(sink);
                return;
            }
            if (AllowAmbientHotSide && TryCreateAmbientHotSink(out sink))
            {
                fault = ValidateHotSink(sink);
                return;
            }
            fault = FaultCode.NoHotSink;
        }

        // Temporary diagnostics: log connection scan results when they change so grid
        // quantization or geometry problems are visible in Player.log with exact positions.
        private readonly System.Collections.Generic.Dictionary<Connection, int> _scanStates = new System.Collections.Generic.Dictionary<Connection, int>();

        private bool TryGetPipeNetwork(Connection connection, out PipeNetwork network)
        {
            return TryGetPipeNetwork(connection, null, out network);
        }

        private bool TryGetPipeNetwork(Connection connection, string label, out PipeNetwork network)
        {
            network = null;
            if (connection == null)
            {
                return false;
            }
            Pipe pipe = connection.GetPipe();
            if (pipe != null)
            {
                network = pipe.PipeNetwork;
            }
            LogScanStateChange(connection, label, pipe, network);
            return network != null;
        }

        private void LogScanStateChange(Connection connection, string label, Pipe pipe, PipeNetwork network)
        {
            int state = pipe == null ? 0 : (network != null ? 2 : 1);
            int previous;
            if (_scanStates.TryGetValue(connection, out previous) && previous == state)
            {
                return;
            }
            _scanStates[connection] = state;
            Pipe cellPipe = null;
            try
            {
                cellPipe = Assets.Scripts.GridSystem.SmallCell.Get<Pipe>(connection.GetLocalGrid());
            }
            catch (System.Exception)
            {
            }
            string pipeInfo = cellPipe == null ? "no pipe in local cell" : "pipe in local cell " + (object)cellPipe.GetHashCode();
            Debug.Log(string.Format(
                "[DeepCooling] {0} scan '{1}': state={2} pos={3} local={4} facing={5} ({6}, connectedPipe={7})",
                DisplayName,
                label ?? (connection.Transform != null ? connection.Transform.name : "?"),
                state == 0 ? "no pipe" : (state == 1 ? "pipe, no network" : "network"),
                connection.Transform != null ? connection.Transform.position.ToString("F3") : "?",
                connection.GetLocalGrid(),
                connection.GetFacingGrid(),
                pipeInfo,
                pipe != null ? (object)pipe.GetHashCode() : null));
            if (state == 0)
            {
                if (cellPipe != null)
                {
                    LogPipeDetails(cellPipe, "localcell");
                }
                LogNeighborPipes(connection);
            }
        }

        private void LogPipeDetails(Pipe pipe, string context)
        {
            System.Text.StringBuilder sb = new System.Text.StringBuilder();
            foreach (Connection end in pipe.OpenEnds)
            {
                if (end.Transform != null)
                {
                    sb.Append(" endpos=").Append(end.Transform.position.ToString("F3"));
                    sb.Append(" endgrid=").Append(end.GetLocalGrid());
                    sb.Append(" type=").Append(end.ConnectionType);
                }
            }
            Debug.Log(string.Format(
                "[DeepCooling] {0} pipe detail ({1}) pos={2} type={3}{4}",
                DisplayName,
                context,
                pipe.Position.ToString("F3"),
                pipe.GetConnectionType(),
                sb));
        }

        private void LogNeighborPipes(Connection connection)
        {
            if (connection.Transform == null)
            {
                return;
            }
            Vector3 pos = connection.Transform.position;
            Vector3[] offsets =
            {
                new Vector3(0.5f, 0f, 0f), new Vector3(-0.5f, 0f, 0f),
                new Vector3(0f, 0f, 0.5f), new Vector3(0f, 0f, -0.5f),
                new Vector3(0f, 0.5f, 0f), new Vector3(0f, -0.5f, 0f)
            };
            for (int i = 0; i < offsets.Length; i++)
            {
                Pipe found = null;
                Assets.Scripts.GridSystem.Grid3 grid = new Assets.Scripts.GridSystem.Grid3(pos + offsets[i], SmallGrid.SmallGridSize, SmallGrid.SmallGridOffset);
                try
                {
                    found = Assets.Scripts.GridSystem.SmallCell.Get<Pipe>(grid);
                }
                catch (System.Exception)
                {
                }
                if (found == null)
                {
                    continue;
                }
                Debug.Log(string.Format("[DeepCooling] {0} neighbor pipe in grid {1}", DisplayName, grid));
                LogPipeDetails(found, "neighbor");
            }
        }

        private static bool TryCreateNetworkHotSink(PipeNetwork network, HotSinkKind kind, float capacity, out HotSink sink)
        {
            sink = new HotSink();
            Atmosphere atmosphere = network != null ? network.Atmosphere : null;
            if (!HasWorkingFluid(atmosphere))
            {
                return false;
            }
            sink.Atmosphere = atmosphere;
            sink.Kind = kind;
            sink.RejectionCapacityJoules = capacity;
            return true;
        }

        private bool TryCreateAmbientHotSink(out HotSink sink)
        {
            sink = new HotSink();
            Atmosphere atmosphere = AtmosphericsController.SampleGlobalAtmosphere(WorldGrid);
            if (atmosphere == null || atmosphere.TotalMoles < Chemistry.MINIMUM_WORLD_VALID_TOTAL_MOLES || !atmosphere.IsAboveArmstrong())
            {
                return false;
            }
            sink.Atmosphere = atmosphere;
            sink.Kind = HotSinkKind.Ambient;
            sink.RejectionCapacityJoules = AmbientRejectionJoulesPerTick;
            return true;
        }

        private FaultCode ValidateHotSink(HotSink sink)
        {
            if (sink.Atmosphere == null)
            {
                return FaultCode.NoHotSink;
            }
            double temperature = sink.Atmosphere.Temperature.ToDouble();
            if (temperature < MinimumHotTemperature || temperature > MaximumHotTemperature)
            {
                return FaultCode.HotTemperatureOutOfRange;
            }
            return FaultCode.None;
        }

        private static bool HasWorkingFluid(Atmosphere atmosphere)
        {
            return atmosphere != null && atmosphere.TotalMoles >= Chemistry.MINIMUM_VALID_TOTAL_MOLES;
        }

        private float CalculateCapacityFactor(double coldTemperature)
        {
            double denominator = Math.Max(1.0, ReferenceColdTemperature - MinimumColdTemperature);
            double normalized = Math.Max(0.0, coldTemperature - MinimumColdTemperature) / denominator;
            return Mathf.Clamp01((float)Math.Pow(normalized, CapacityCurveExponent));
        }

        private float CalculateCoefficientOfPerformance(double coldTemperature, double hotTemperature)
        {
            double delta = hotTemperature - coldTemperature;
            if (coldTemperature <= 0.0 || delta < MinimumApproachTemperature)
            {
                return 0f;
            }
            double carnot = coldTemperature / delta;
            return (float)Math.Min(RelativeCarnotEfficiency * carnot, MaximumCoefficientOfPerformance);
        }

        private float CalculatePowerDemand(bool configurationValid, bool hotSinkAvailable, float pumpPowerWatts)
        {
            if (!configurationValid || !hotSinkAvailable)
            {
                return 0f;
            }
            return IdlePowerWatts + pumpPowerWatts;
        }

        private double GetPendingElectricalHeatJoules()
        {
            return _storedHeatJoules + _powerReceivedLastPowerTick * TickSeconds;
        }

        private void RejectHeat(HotSink sink, bool hotSinkAvailable, double coldHeatJoules)
        {
            double pendingHeat = GetPendingElectricalHeatJoules() + coldHeatJoules;
            if (pendingHeat <= 0.0)
            {
                _lastHeatRejectedJoules = 0f;
                return;
            }

            double rejected = 0.0;
            if (hotSinkAvailable)
            {
                rejected = Math.Min(pendingHeat, sink.RejectionCapacityJoules);
                if (rejected > 0.0)
                {
                    Atmosphere writableAtmosphere = sink.Kind == HotSinkKind.Ambient
                        ? AtmosphericsController.CloneGlobalAtmosphere(WorldGrid, 0L)
                        : sink.Atmosphere;
                    if (writableAtmosphere != null && HasWorkingFluid(writableAtmosphere))
                    {
                        writableAtmosphere.GasMixture.AddEnergy(new MoleEnergy(rejected));
                    }
                    else
                    {
                        rejected = 0.0;
                    }
                }
            }

            _storedHeatJoules = Math.Max(0.0, pendingHeat - rejected);
            _lastHeatRejectedJoules = (float)rejected;
            if (NetworkManager.IsServer)
            {
                NetworkUpdateFlags |= SyncCharge;
            }
        }

        private bool IsChargeValid()
        {
            if (!RequiresHeliumCharge)
            {
                return true;
            }
            return GetChargePressureKPa() >= RequiredChargePressureKPa && GetHeliumPurity() >= RequiredHeliumPurity;
        }

        private double GetChargePressureKPa()
        {
            double totalMoles = _heliumMoles + _contaminantMoles;
            if (totalMoles <= 0.0 || ChargeVolumeLitres <= 0f)
            {
                return 0.0;
            }
            return IdealGas.Pressure(new MoleQuantity(totalMoles), new TemperatureKelvin(293.15), new VolumeLitres(ChargeVolumeLitres)).ToDouble();
        }

        private double GetHeliumPurity()
        {
            double totalMoles = _heliumMoles + _contaminantMoles;
            return totalMoles > 0.0 ? _heliumMoles / totalMoles : 0.0;
        }

        private void ServiceHeliumCharge()
        {
            if (!RequiresHeliumCharge || Slots == null || ChargeVolumeLitres <= 0f)
            {
                return;
            }

            double targetMoles = IdealGas.Quantity(
                new PressurekPa(RequiredChargePressureKPa),
                new VolumeLitres(ChargeVolumeLitres),
                new TemperatureKelvin(293.15)).ToDouble();
            double missingMoles = targetMoles - (_heliumMoles + _contaminantMoles);
            if (missingMoles <= 0.0)
            {
                return;
            }

            for (int i = 0; i < Slots.Count && missingMoles > 0.0; i++)
            {
                GasCanister canister = Slots[i].Get() as GasCanister;
                if (canister == null || canister.InternalAtmosphere == null)
                {
                    continue;
                }
                double availableMoles = canister.InternalAtmosphere.TotalMolesGases.ToDouble();
                double molesToTake = Math.Min(missingMoles, availableMoles);
                if (molesToTake <= 0.0)
                {
                    continue;
                }

                GasMixture removed = canister.InternalAtmosphere.Remove(new MoleQuantity(molesToTake), AtmosphereHelper.MatterState.Gas);
                double helium = removed.Helium.Quantity.ToDouble();
                double total = removed.GetTotalMolesGasses.ToDouble();
                if (total <= 0.0)
                {
                    continue;
                }

                _heliumMoles += helium;
                _contaminantMoles += Math.Max(0.0, total - helium);
                missingMoles -= total;
                if (NetworkManager.IsServer)
                {
                    NetworkUpdateFlags |= SyncCharge;
                }
            }
        }

        private void SetTargetTemperature(float value)
        {
            value = Mathf.Clamp(value, MinimumColdTemperature, 400f);
            if (Mathf.Approximately(_targetTemperature, value))
            {
                return;
            }
            _targetTemperature = value;
            MarkSettingsDirty();
        }

        private void MarkSettingsDirty()
        {
            if (NetworkManager.IsServer)
            {
                NetworkUpdateFlags |= SyncSettings;
            }
        }

        private void SetErrorState()
        {
            if (!GameManager.RunSimulation || !HasErrorState)
            {
                return;
            }
            int desired = (int)_fault;
            if (Error != desired)
            {
                OnServer.Interact(InteractError, desired);
            }
        }

        private static string FormatKelvin(double kelvin)
        {
            return string.Format("{0:0.0} K ({1:0.0} C)", kelvin, kelvin - 273.15);
        }

        private string GetFaultText()
        {
            switch (_fault)
            {
                case FaultCode.NoColdConnection:
                    return "No cold-side pipe network detected. Connect a gas pipe to the light-blue port or a liquid pipe to the dark-blue port.";
                case FaultCode.AmbiguousColdConnection:
                    return "Both cold-side gas and liquid pipes are connected. Disconnect one cold-side network.";
                case FaultCode.InvalidColdConnection:
                    return "The selected cold-side network is empty or contains too little gas/liquid.";
                case FaultCode.NoHotSink:
                    return "No usable hot-side sink. Connect a hot-side pipe network" + (AllowAmbientHotSide ? " or place the machine in a suitable atmosphere." : " (this machine cannot reject heat to ambient air).");
                case FaultCode.HotTemperatureOutOfRange:
                    return string.Format("Hot-side temperature {0} is outside the allowed range {1:0} K to {2:0} K.", FormatKelvin(_hotTemperatureKelvin), MinimumHotTemperature, MaximumHotTemperature);
                case FaultCode.InvalidTemperatureDifferential:
                    return string.Format("Hot side ({0}) must be at least {1:0} K warmer than cold side ({2}).", FormatKelvin(_hotTemperatureKelvin), MinimumApproachTemperature, FormatKelvin(_coldTemperatureKelvin));
                case FaultCode.InvalidHeliumCharge:
                    return string.Format("Helium charge invalid: {0:0} of {1:0} kPa required, purity {2:0}% of {3:0}% required. Insert a gas canister containing enough pure helium.", GetChargePressureKPa(), RequiredChargePressureKPa, GetHeliumPurity() * 100.0, RequiredHeliumPurity * 100f);
                case FaultCode.ThermalStoreFull:
                    return "Internal thermal buffer is full because the hot side cannot accept heat fast enough. Improve hot-side heat rejection.";
                default:
                    return string.Empty;
            }
        }

        private string BuildStatusText()
        {
            System.Text.StringBuilder sb = new System.Text.StringBuilder();
            if (_fault != FaultCode.None)
            {
                sb.Append("<color=red>").Append(GetFaultText()).AppendLine("</color>");
            }
            sb.Append("Cold side: Auto");
            sb.Append(", ").Append(FormatKelvin(_coldTemperatureKelvin));
            sb.Append(", ").Append(_coldPressureKPa.ToString("0")).AppendLine(" kPa");
            sb.Append("Hot side: Auto");
            sb.Append(", ").Append(FormatKelvin(_hotTemperatureKelvin)).AppendLine();
            sb.Append("Target: ").Append(FormatKelvin(_targetTemperature));
            sb.Append(" | Heat lift: ").Append((_lastHeatLiftJoules / 1000f).ToString("0.0")).Append(" kJ/tick");
            sb.Append(" | Rejected: ").Append((_lastHeatRejectedJoules / 1000f).ToString("0.0")).AppendLine(" kJ/tick");
            sb.Append("Power: ").Append((_powerReceivedLastPowerTick / 1000f).ToString("0.0")).Append(" of ").Append((_powerDemandWatts / 1000f).ToString("0.0")).AppendLine(" kW");
            if (RequiresHeliumCharge)
            {
                sb.Append("Helium charge: ").Append(GetChargePressureKPa().ToString("0")).Append(" of ").Append(RequiredChargePressureKPa.ToString("0")).Append(" kPa");
                sb.Append(", purity ").Append((GetHeliumPurity() * 100.0).ToString("0")).AppendLine("%");
            }
            sb.Append("Thermal buffer: ").Append((_storedHeatJoules / 1000.0).ToString("0")).Append(" of ").Append((ThermalStoreCapacityJoules / 1000f).ToString("0")).Append(" kJ");
            return sb.ToString();
        }

        public override PassiveTooltip GetPassiveTooltip(Collider hitCollider)
        {
            PassiveTooltip tooltip = base.GetPassiveTooltip(hitCollider);
            if (hitCollider != null)
            {
                foreach (Connection openEnd in OpenEnds)
                {
                    if (openEnd != null && hitCollider == openEnd.Collider)
                    {
                        return tooltip;
                    }
                }
            }
            if (string.IsNullOrEmpty(tooltip.Title))
            {
                tooltip.Title = DisplayName;
            }
            tooltip.Extended = BuildStatusText();
            return tooltip;
        }

        public override bool CanLogicRead(LogicType logicType)
        {
            switch (logicType)
            {
                case LogicType.Setting:
                case LogicType.Temperature:
                case LogicType.Pressure:
                case LogicType.TotalMoles:
                case LogicType.TemperatureInput:
                case LogicType.PressureInput:
                case LogicType.TemperatureOutput:
                case LogicType.PressureOutput:
                case LogicType.PowerActual:
                case LogicType.PowerPotential:
                case LogicType.OperationalTemperatureEfficiency:
                case LogicType.TemperatureDifferentialEfficiency:
                case LogicType.PressureEfficiency:
                case LogicType.RatioHelium:
                    return IsStructureCompleted;
                default:
                    return base.CanLogicRead(logicType);
            }
        }

        public override bool CanLogicWrite(LogicType logicType)
        {
            if (logicType == LogicType.Setting)
            {
                return IsStructureCompleted;
            }
            return base.CanLogicWrite(logicType);
        }

        public override double GetLogicValue(LogicType logicType)
        {
            switch (logicType)
            {
                case LogicType.Setting:
                    return _targetTemperature;
                case LogicType.Temperature:
                case LogicType.TemperatureInput:
                    return _coldTemperatureKelvin;
                case LogicType.Pressure:
                case LogicType.PressureInput:
                    return _coldPressureKPa;
                case LogicType.TotalMoles:
                    return _coldTotalMoles;
                case LogicType.TemperatureOutput:
                    return _hotTemperatureKelvin;
                case LogicType.PressureOutput:
                    return _hotPressureKPa;
                case LogicType.PowerActual:
                    return _powerReceivedLastPowerTick;
                case LogicType.PowerPotential:
                    return _powerDemandWatts;
                case LogicType.OperationalTemperatureEfficiency:
                    return _lastCapacityFactor;
                case LogicType.TemperatureDifferentialEfficiency:
                    return MaximumCoefficientOfPerformance > 0f ? Mathf.Clamp01(_lastCoefficientOfPerformance / MaximumCoefficientOfPerformance) : 0f;
                case LogicType.PressureEfficiency:
                    return RequiredChargePressureKPa > 0f ? Mathf.Clamp01((float)(GetChargePressureKPa() / RequiredChargePressureKPa)) : 1f;
                case LogicType.RatioHelium:
                    return GetHeliumPurity();
                default:
                    return base.GetLogicValue(logicType);
            }
        }

        public override void SetLogicValue(LogicType logicType, double value)
        {
            if (logicType == LogicType.Setting)
            {
                SetTargetTemperature((float)value);
                return;
            }
            base.SetLogicValue(logicType, value);
        }

        public override void BuildUpdate(RocketBinaryWriter writer, ushort networkUpdateType)
        {
            base.BuildUpdate(writer, networkUpdateType);
            if (Thing.IsNetworkUpdateRequired(SyncSettings, networkUpdateType))
            {
                writer.WriteSingle(_targetTemperature);
            }
            if (Thing.IsNetworkUpdateRequired(SyncTelemetry, networkUpdateType))
            {
                writer.WriteSingle(_powerReceivedLastPowerTick);
                writer.WriteSingle(_powerDemandWatts);
                writer.WriteSingle(_lastHeatLiftJoules);
                writer.WriteSingle(_lastHeatRejectedJoules);
                writer.WriteSingle(_coldTemperatureKelvin);
                writer.WriteSingle(_hotTemperatureKelvin);
                writer.WriteSingle(_coldPressureKPa);
                writer.WriteSingle(_hotPressureKPa);
                writer.WriteInt32((int)_fault);
            }
            if (Thing.IsNetworkUpdateRequired(SyncCharge, networkUpdateType))
            {
                writer.WriteDouble(_heliumMoles);
                writer.WriteDouble(_contaminantMoles);
                writer.WriteDouble(_storedHeatJoules);
            }
        }

        public override void ProcessUpdate(RocketBinaryReader reader, ushort networkUpdateType)
        {
            base.ProcessUpdate(reader, networkUpdateType);
            if (Thing.IsNetworkUpdateRequired(SyncSettings, networkUpdateType))
            {
                _targetTemperature = reader.ReadSingle();
            }
            if (Thing.IsNetworkUpdateRequired(SyncTelemetry, networkUpdateType))
            {
                _powerReceivedLastPowerTick = reader.ReadSingle();
                _powerDemandWatts = reader.ReadSingle();
                _lastHeatLiftJoules = reader.ReadSingle();
                _lastHeatRejectedJoules = reader.ReadSingle();
                _coldTemperatureKelvin = reader.ReadSingle();
                _hotTemperatureKelvin = reader.ReadSingle();
                _coldPressureKPa = reader.ReadSingle();
                _hotPressureKPa = reader.ReadSingle();
                _fault = (FaultCode)reader.ReadInt32();
            }
            if (Thing.IsNetworkUpdateRequired(SyncCharge, networkUpdateType))
            {
                _heliumMoles = reader.ReadDouble();
                _contaminantMoles = reader.ReadDouble();
                _storedHeatJoules = reader.ReadDouble();
            }
        }

        public override void SerializeOnJoin(RocketBinaryWriter writer)
        {
            base.SerializeOnJoin(writer);
            writer.WriteSingle(_targetTemperature);
            writer.WriteDouble(_heliumMoles);
            writer.WriteDouble(_contaminantMoles);
            writer.WriteDouble(_storedHeatJoules);
        }

        public override void DeserializeOnJoin(RocketBinaryReader reader)
        {
            base.DeserializeOnJoin(reader);
            _targetTemperature = reader.ReadSingle();
            _heliumMoles = reader.ReadDouble();
            _contaminantMoles = reader.ReadDouble();
            _storedHeatJoules = reader.ReadDouble();
        }

        public override ThingSaveData SerializeSave()
        {
            ThingSaveData saveData = new DeepCoolerSaveData();
            InitialiseSaveData(ref saveData);
            return saveData;
        }

        public override void DeserializeSave(ThingSaveData savedData)
        {
            base.DeserializeSave(savedData);
            DeepCoolerSaveData deepCoolerSaveData = savedData as DeepCoolerSaveData;
            if (deepCoolerSaveData == null)
            {
                return;
            }
            _targetTemperature = Mathf.Clamp(deepCoolerSaveData.TargetTemperature, MinimumColdTemperature, 400f);
            _heliumMoles = Math.Max(0.0, deepCoolerSaveData.HeliumMoles);
            _contaminantMoles = Math.Max(0.0, deepCoolerSaveData.ContaminantMoles);
            _storedHeatJoules = Math.Max(0.0, deepCoolerSaveData.StoredHeatJoules);
        }

        protected override void InitialiseSaveData(ref ThingSaveData savedData)
        {
            base.InitialiseSaveData(ref savedData);
            DeepCoolerSaveData deepCoolerSaveData = savedData as DeepCoolerSaveData;
            if (deepCoolerSaveData == null)
            {
                return;
            }
            deepCoolerSaveData.TargetTemperature = _targetTemperature;
            deepCoolerSaveData.HeliumMoles = _heliumMoles;
            deepCoolerSaveData.ContaminantMoles = _contaminantMoles;
            deepCoolerSaveData.StoredHeatJoules = _storedHeatJoules;
        }
    }
}
