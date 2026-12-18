using System;
using UnityEngine;

namespace Assets.Scripts.Util;

public static class Defines
{
	public static class Animator
	{
		public static readonly int Vertical = Animator.StringToHash("Vertical");

		public static readonly int Horizontal = Animator.StringToHash("Horizontal");

		public static readonly int TargetVertical = Animator.StringToHash("TargetVertical");

		public static readonly int TargetHorizontal = Animator.StringToHash("TargetHorizontal");

		public static readonly int On = Animator.StringToHash("On");

		public static readonly int Off = Animator.StringToHash("Off");

		public static readonly int NotPowered = Animator.StringToHash("NotPowered");

		public static readonly int Activate = Animator.StringToHash("Activate");

		public static readonly int OnPowered = Animator.StringToHash("OnPowered");

		public static readonly int OffPowered = Animator.StringToHash("OffPowered");

		public static readonly int Error0 = Animator.StringToHash("Error0");

		public static readonly int Error1 = Animator.StringToHash("Error1");

		public static readonly int StartUp = Animator.StringToHash("StartUp");

		public static readonly int Lock = Animator.StringToHash("Lock");

		public static readonly int Active = Animator.StringToHash("Active");

		public static readonly int Powered = Animator.StringToHash("Powered");

		public static readonly int Activate0 = Animator.StringToHash("Activate0");

		public static readonly int Activate1 = Animator.StringToHash("Activate1");

		public static readonly int Activate2 = Animator.StringToHash("Activate2");

		public static readonly int Activate3 = Animator.StringToHash("Activate3");

		public static readonly int Armed = Animator.StringToHash("Armed");

		public static readonly int Disarmed = Animator.StringToHash("Disarmed");

		public static readonly int Outward = Animator.StringToHash("Outward");

		public static readonly int Inward = Animator.StringToHash("Inward");

		public static readonly int Normal = Animator.StringToHash("Normal");

		public static readonly int Critical = Animator.StringToHash("Critical");

		public static readonly int Rpm = Animator.StringToHash("Rpm");

		public static readonly int Stress = Animator.StringToHash("Stress");

		public static readonly int InvalidSmelt = Animator.StringToHash("InvalidSmelt");

		public static readonly int ValidSmelt = Animator.StringToHash("ValidSmelt");

		public static readonly int Idle = Animator.StringToHash("Idle");

		public static readonly int Charging = Animator.StringToHash("Charging");

		public static readonly int Charged = Animator.StringToHash("Charged");

		public static readonly int Discharged = Animator.StringToHash("Discharged");
	}

	public static class Prefabs
	{
		public static readonly int ItemCrowbar = Animator.StringToHash("ItemCrowbar");

		public static readonly int ItemAngleGrinder = Animator.StringToHash("ItemAngleGrinder");
	}

	public static class Color
	{
		public static readonly string Gray = "gray";

		public static readonly string White = "white";

		public static readonly string Red = "red";

		public static readonly string Orange = "orange";

		public static readonly string Green = "green";

		public static readonly string Blue = "blue";
	}

	public static class SoundChannel
	{
		public static readonly int Huge = Animator.StringToHash("Huge");

		public static readonly int Large = Animator.StringToHash("Large");

		public static readonly int Medium = Animator.StringToHash("Medium");

		public static readonly int Small = Animator.StringToHash("Small");

		public static readonly int SmallInternal = Animator.StringToHash("SmallInternal");
	}

	public static class Sounds
	{
		public static readonly int WrenchOneShot = Animator.StringToHash("WrenchOneShot");

		public static readonly int MovingSoundVerticalHash = Animator.StringToHash("MovingSoundVertical");

		public static readonly int MovingSoundVerticalStartHash = Animator.StringToHash("MovingSoundVerticalStart");

		public static readonly int MovingSoundVerticalFinishHash = Animator.StringToHash("MovingSoundVerticalFinish");

		public static readonly int DialTurnHash = Animator.StringToHash("DialTurn");

		public static readonly int MovingSoundHorizontalHash = Animator.StringToHash("MovingSoundHorizontal");

		public static readonly int MovingSoundHorizontalStartHash = Animator.StringToHash("MovingSoundHorizontalStart");

		public static readonly int MovingSoundHorizontalFinishHash = Animator.StringToHash("MovingSoundHorizontalFinish");

		public static readonly int RobotArmAnimate = Animator.StringToHash("RobotArmAnimate");

		public static int RobotArmMoving = Animator.StringToHash("RobotArmMoving");

		public static int RobotArmStop = Animator.StringToHash("RobotArmStop");

		public static readonly int ToiletFlush = Animator.StringToHash("ToiletFlush");

		public static readonly int SanitationBag = Animator.StringToHash("SanitationBag");

		public static readonly int InjectorUse = Animator.StringToHash("InjectorUse");

		public static readonly int LogicOnBeep = Animator.StringToHash("LogicOnBeep");

		public static readonly int LogicOffBeep = Animator.StringToHash("LogicOffBeep");

		public static readonly int LogicErrorBeep = Animator.StringToHash("LogicError");

		public static readonly int LogicOn = Animator.StringToHash("LogicOn");

		public static readonly int LogicOff = Animator.StringToHash("LogicOff");

		public static readonly int PipeDeviceOn = Animator.StringToHash("PipeDeviceOn");

		public static readonly int PipeDeviceOff = Animator.StringToHash("PipeDeviceOff");

		public static readonly int LogicRead = Animator.StringToHash("LogicRead");

		public static readonly int LogicWrite = Animator.StringToHash("LogicWrite");

		public static readonly int LogicMath = Animator.StringToHash("LogicMath");

		public static readonly int SwitchOn = Animator.StringToHash("SwitchOn");

		public static readonly int SwitchOff = Animator.StringToHash("SwitchOff");

		public static readonly int Error = Animator.StringToHash("Error");

		public static readonly int DialTurn = Animator.StringToHash("DialTurn");

		public static readonly int GrinderActiveOff = Animator.StringToHash("GrinderActiveOff");

		public static readonly int Label = Animator.StringToHash("Label");

		public static readonly int LabelConfirm = Animator.StringToHash("LabelConfirm");

		public static readonly int LabelCancel = Animator.StringToHash("LabelCancel");

		public static readonly int AtmosphereFireStart = Animator.StringToHash("AtmosphereFireStart");

		public static readonly int AtmosphereFire = Animator.StringToHash("AtmosphereFire");

		public static readonly int ScrewdriverSound = Animator.StringToHash("ScrewDriverOneShot");

		public static readonly int ThrottleLeverDown = Animator.StringToHash("ThrottleLeverDown");

		public static readonly int ThrottleLeverUp = Animator.StringToHash("ThrottleLeverUp");

		public static readonly int LeverDown = Animator.StringToHash("LeverDown");

		public static readonly int LeverUp = Animator.StringToHash("LeverUp");

		public static readonly int HarvestPlantActive = Animator.StringToHash("HarvestPlantActive");

		public static readonly int HarvestPlant = Animator.StringToHash("HarvestPlant");

		public static readonly int PlantingPlant = Animator.StringToHash("PlantingPlant");

		public static readonly int PlantingFinished = Animator.StringToHash("PlantingFinished");

		public static readonly int ActivateButton = Animator.StringToHash("ActivateButton");

		public static readonly int DirectionNextButton = Animator.StringToHash("DirectionNextButton");

		public static readonly int DirectionPreviousButton = Animator.StringToHash("DirectionPreviousButton");

		public static readonly int CompletedChime = Animator.StringToHash("CompletedChime");

		public static readonly int Splice = Animator.StringToHash("splice");

		public static readonly int VolumePumpRunnningHash = Animator.StringToHash("VolumePumpRunning");

		public static readonly int PipeFailHash = Animator.StringToHash("PipeFail");

		public static readonly int ShuttleSmallSonicBoom = Animator.StringToHash("ShuttleSmallSonicBoom");

		public static readonly int ApcOpen = Animator.StringToHash("ApcOpen");

		public static readonly int ApcClose = Animator.StringToHash("ApcClose");

		public static readonly int ApcOn = Animator.StringToHash("ApcOn");

		public static readonly int ApcOff = Animator.StringToHash("ApcOff");

		public static readonly int EggCartonOpen = Animator.StringToHash("EggCartonOpen");

		public static readonly int EggCartonClose = Animator.StringToHash("EggCartonClose");

		public static readonly int ShuttleSmallMainEngine = Animator.StringToHash("ShuttleSmallMainEngine");

		public static readonly int ShuttleSmallMainEngineDepart = Animator.StringToHash("ShuttleSmallMainEngineDepart");

		public static readonly int ShuttleSmallMainEngineStart = Animator.StringToHash("ShuttleSmallMainEngineStart");

		public static readonly int ShuttleSmallMainEngineEnd = Animator.StringToHash("ShuttleSmallMainEngineEnd");

		public static readonly int ShuttleSmallMainEngineDistant = Animator.StringToHash("ShuttleSmallMainEngineDistant");

		public static readonly int ShuttleSmallMainEngineDistantDepart = Animator.StringToHash("ShuttleSmallMainEngineDistantDepart");

		public static readonly int ShuttleMediumMainEngine = Animator.StringToHash("ShuttleMediumMainEngine");

		public static readonly int ShuttleMediumMainEngineDepart = Animator.StringToHash("ShuttleMediumMainEngineDepart");

		public static readonly int ShuttleMediumMainEngineStart = Animator.StringToHash("ShuttleMediumMainEngineStart");

		public static readonly int ShuttleMediumMainEngineEnd = Animator.StringToHash("ShuttleMediumMainEngineEnd");

		public static readonly int ShuttleMediumMainEngineDistant = Animator.StringToHash("ShuttleMediumMainEngineDistant");

		public static readonly int ShuttleMediumMainEngineDistantDepart = Animator.StringToHash("ShuttleMediumMainEngineDistantDepart");

		public static readonly int ShuttleLargeMainEngine = Animator.StringToHash("ShuttleLargeMainEngine");

		public static readonly int ShuttleLargeMainEngineDepart = Animator.StringToHash("ShuttleLargeMainEngineDepart");

		public static readonly int ShuttleLargeMainEngineL = Animator.StringToHash("ShuttleLargeMainEngineL");

		public static readonly int ShuttleLargeMainEngineLDepart = Animator.StringToHash("ShuttleLargeMainEngineLDepart");

		public static readonly int ShuttleLargeMainEngineR = Animator.StringToHash("ShuttleLargeMainEngineR");

		public static readonly int ShuttleLargeMainEngineRDepart = Animator.StringToHash("ShuttleLargeMainEngineRDepart");

		public static readonly int ShuttleLargeMainEngineDistant = Animator.StringToHash("ShuttleLargeMainEngineDistant");

		public static readonly int ShuttleLargeMainEngineDistantDepart = Animator.StringToHash("ShuttleLargeMainEngineDistantDepart");

		public static readonly int DisposableBatteryChargerHash = Animator.StringToHash("DisposableBatteryCharger");

		public static readonly int DisposableBatteryChargerFinishedHash = Animator.StringToHash("DisposableBatteryChargerFinished");

		public static readonly int HemDroidRepairKitHash = Animator.StringToHash("HemDroidRepairKit");

		public static readonly int HemDroidRepairKitFinishedHash = Animator.StringToHash("HemDroidRepairKitFinished");

		public static readonly int DeviceExportHash = Animator.StringToHash("DeviceExport");

		public static readonly int DeviceImportHash = Animator.StringToHash("DeviceImport");

		public static readonly int ChuteBinOpenHash = Animator.StringToHash("ChuteBinOpen");

		public static readonly int ChuteBinCloseHash = Animator.StringToHash("ChuteBinClose");

		public static readonly int PipeValveOnHash = Animator.StringToHash("PipeValveOn");

		public static readonly int PipeValveOffHash = Animator.StringToHash("PipeValveOff");

		public static readonly int StorageLockerOpenHash = Animator.StringToHash("StorageLockerOpen");

		public static readonly int StorageLockerCloseHash = Animator.StringToHash("StorageLockerClose");

		public static readonly int StorageLockerSmallOpenHash = Animator.StringToHash("StorageLockerSmallOpen");

		public static readonly int StorageLockerSmallCloseHash = Animator.StringToHash("StorageLockerSmallClose");

		public static readonly int CornerLockerOpenHash = Animator.StringToHash("CornerLockerOpen");

		public static readonly int CornerLockerCloseHash = Animator.StringToHash("CornerLockerClose");

		public static readonly int PipeLeakHash = Animator.StringToHash("PipeLeak");

		public static readonly int PipeDamageHash = Animator.StringToHash("PipeDamage");

		public static readonly int RocketCloseHash = Animator.StringToHash("RocketClose");

		public static readonly int RocketDistantHash = Animator.StringToHash("RocketDistant");

		public static readonly int RocketStartHash = Animator.StringToHash("RocketStart");

		public static readonly int RocketAmbienceHash = Animator.StringToHash("RocketAmbience");

		public static readonly int DryFireHash = Animator.StringToHash("DryFire");

		public static readonly int FlareAirBurstHash = Animator.StringToHash("FlareAirBurst");

		public static readonly int EnginesInternal = Animator.StringToHash("EnginesInternal");

		public static readonly int EnginesExternal = Animator.StringToHash("EnginesExternal");

		public static readonly int CapsuleImpact = Animator.StringToHash("CapsuleImpact");

		public static readonly int ShutterOpen = Animator.StringToHash("ShutterOpen");

		public static readonly int ShutterClose = Animator.StringToHash("ShutterClose");

		public static readonly int ShutterOpenStop = Animator.StringToHash("ShutterOpenStop");

		public static readonly int ShutterCloseStop = Animator.StringToHash("ShutterCloseStop");

		public static readonly int BobbleHead = Animator.StringToHash("BobbleHead");

		public static readonly int CollectorInwardsLoop = Animator.StringToHash("CollectorInwardsLoop");

		public static readonly int CollectorOutwardsLoop = Animator.StringToHash("CollectorOutwardsLoop");

		public static readonly int CollectorInwardsStart = Animator.StringToHash("CollectorInwardsStart");

		public static readonly int CollectorOutwardsStart = Animator.StringToHash("CollectorOutwardsStart");

		public static readonly int CollectorIngest = Animator.StringToHash("CollectorIngest");

		public static readonly int RobotArmAnimateDown = Animator.StringToHash("RobotArmAnimateDown");

		public static readonly int RobotArmAnimateUp = Animator.StringToHash("RobotArmAnimateUp");

		public static readonly int VentInwards = Animator.StringToHash("VentInwards");

		public static readonly int VentOutwards = Animator.StringToHash("VentOutwards");

		public static readonly int EquipHeavyMiningTool = Animator.StringToHash("EquipHeavyMiningTool");

		public static readonly int UnEquipHeavyMiningTool = Animator.StringToHash("UnEquipHeavyMiningTool");

		public static readonly int FootstepWater = Animator.StringToHash("FootstepWater");

		public static readonly int ElectricalFailure = Animator.StringToHash("ElectricalFailure");

		public static readonly int ApcCharged = Animator.StringToHash("ApcCharged");

		public static readonly int ApcDischarged = Animator.StringToHash("ApcDischarged");

		public static readonly int ApcCharging = Animator.StringToHash("ApcCharging");

		public static readonly int ApcDischarging = Animator.StringToHash("ApcDischarging");
	}

	public class Paths
	{
		private static string _baseFolder = "\\My Games\\Stationeers\\";

		public static string LocalData = Environment.GetFolderPath(Environment.SpecialFolder.Personal) + _baseFolder;
	}

	public class Trading
	{
		public static readonly int GasTrader = Animator.StringToHash("GasTrader");

		public static readonly int LiquidTrader = Animator.StringToHash("LiquidTrader");
	}

	public class Version
	{
		public const int ROCKET_PART_BUILD_STATES_ADDED = 25553;

		public const int STOMACHS_ADDED = 27309;
	}
}
