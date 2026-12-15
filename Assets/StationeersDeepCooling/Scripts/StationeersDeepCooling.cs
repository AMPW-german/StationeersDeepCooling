using System.Collections.Generic;
using LaunchPadBooster;
using UnityEngine;

namespace StationeersDeepCooling
{
    public class StationeersDeepCooling : MonoBehaviour
    {
        public static readonly Mod MOD = new Mod("Stationeers Deep Cooling", "0.1.0");

        public void OnLoaded(List<GameObject> prefabs)
        {
            MOD.AddPrefabs(prefabs);
            MOD.AddSaveDataType<DeepCoolerSaveData>();

            MOD.SetupPrefabs("DeepCoolerPulseTube")
                .SetBlueprintMaterials()
                .SetEntryTool("ItemScrewdriver", 1)
                .SetEntry2Tool("ItemCableCoil", 1)
                .SetExitTool("ItemWireCutters", 1)
                .SetEntryTool("ItemWeldingTorch", 2)
                .SetEntry2Tool("ItemSteelSheets", 2)
                .SetExitTool("ItemAngleGrinder", 2)
                .AddToMultiConstructorKit("ItemKitAtmospherics");

            MOD.SetupPrefabs("DeepCoolerHydrogenColdBox")
                .SetBlueprintMaterials()
                .SetEntryTool("ItemScrewdriver", 1)
                .SetEntry2Tool("ItemCableCoil", 1)
                .SetExitTool("ItemWireCutters", 1)
                .SetEntryTool("ItemWeldingTorch", 2)
                .SetEntry2Tool("ItemSteelSheets", 2)
                .SetExitTool("ItemAngleGrinder", 2)
                .AddToMultiConstructorKit("ItemKitAtmospherics");
        }
    }
}
