IMPORTANT: For runs submitted to speedrun.com you should either disable winhttp.dll in the Flipping is Hard folder by renaming it do "winhttp.dll.disabled" or rename FlippingSpeedrunTools.dll to "FlippingSpeedrunTools.dll.disabled" (Only if modded runs are allowed except for this one since it changes mechanics)

# Current controls (Default):
```
L enable tools (Must hold for 1 second on your current run to toggle)
1 load savestate 1
2 load savestate 2
3 load savestate 3
8 create savestate 1
9 create savestate 2
0 create savestate 3
V toggle fly mode
```


# How to Install mods:
If you already have mods installed/Have the correct version of BepInEx for this game, you can skip step 1
https://builds.bepinex.dev/projects/bepinex_be/755/BepInEx-Unity.IL2CPP-win-x64-6.0.0-be.755%2B3fab71a.zip <-- This link will have a .zip file

How to access game folder:

<img width="432" height="373" alt="image" src="https://github.com/user-attachments/assets/ff769855-35e1-49c5-a961-59f7d9078e8a" />


Download and extract it into Flipping Is Hard (NOT Flipping is Hard_Data), run the game once, wait a few minutes and when you see the title screen exit. (When you extract it, if it makes a folder that starts with BepInEx.Il2CPP.Win64 or something just take everything out of that folder and into the Flipping is Hard folder)

Then go into BepInEx > Plugins > and make a new folder named (Insert Mod name) then put the .DLL file inside there. If the mod uploader includes a zip file most likely it will have the folder for you, please follow any extra instructions from the uploader (Such as where to extract it!)

If you installed a mod already but want to update it just remove the old .DLL file, from the same (Insert Mod Name) folder you created (Or add the new zip file from the uploader)

Run the game again and you will have the mod you wanted (hopefully).

Important: If it doesn't work, then if you don't see a black window appear before the game then you didn't put BepInEx in properly. If you do but the mod doesn't work, check that you put the mod in the right place (Flipping Is Hard > BepInEx > Plugins > (Insert Mod Name))
