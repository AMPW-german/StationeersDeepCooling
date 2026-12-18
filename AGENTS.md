# AGENTS.md

## Verification

Regenerate the cryocooler FBX assets and verification renders with Blender:

```
"D:\SteamLibrary\steamapps\common\Blender\blender.exe" --background --factory-startup --python tools/generate_cryocooler_models.py
```

Rebuild the Unity prefabs in batch mode:

```
"D:\programms\unity\2022.3.62f3\Editor\Unity.exe" -batchmode -quit -projectPath "C:\Users\AMPW\source\repos\StationeersDeepCooling" -executeMethod StationeersDeepCooling.EditorTools.DeepCoolerPrefabBuilder.BuildAll -logFile tools/unity-build.log
```

Build errors are in `tools/unity-build.log`; Unity can still exit 0 when scripts fail to compile, so inspect the log for `error CS` and exceptions.
