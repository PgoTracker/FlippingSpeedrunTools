using BepInEx;
using BepInEx.Unity.IL2CPP;
using UnityEngine;
using Il2CppInterop.Runtime.Injection;
using Il2CppInterop.Runtime;
using System.IO;
using EHS;
using EHS.Bootstraps;
using EHS.Achievements;
using EHS.Player.HelpBeam;
using TMPro;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HarmonyLib;

namespace com.plixtzlbit.flippingspeedruntools
{
    [BepInPlugin("com.plixtzlbit.flippingspeedruntools", "FlippingSpeedrunTools", "1.0.2")]
    public class FlippingSpeedrunToolsPlugin : BasePlugin
    {
		private static List<string> ModsList = new List<string>();
		public static Harmony HarmonyInstance;
		public static List<MethodInfo> PatchedMethods = new List<MethodInfo>();
		public static List<MethodInfo> StoredAntiCheat = new List<MethodInfo>();

		public static class UniversalMethodBlocker
		{
			public static bool Prefix(ref bool __result)
			{
				__result = false;
				return false;
			}
		}
		public static void BlockMethods()
		{
			var prefix = new HarmonyMethod(typeof(UniversalMethodBlocker).GetMethod(nameof(UniversalMethodBlocker.Prefix)));

			foreach (var method in StoredAntiCheat)
			{
				try
				{
					HarmonyInstance.Patch(method, prefix: prefix);
				}
				catch {}
			}
		}
        private UnityEngine.GameObject _host;

        public override bool Unload()
        {
            if (_host != null)
            {
                _host.SetActive(false);
                UnityEngine.Object.DestroyImmediate(_host);
                _host = null;
            }
            HarmonyInstance?.UnpatchSelf();
            PatchedMethods.Clear();
            StoredAntiCheat.Clear();
            ModsList.Clear();
            HarmonyInstance = null;
            return true;
        }

        public override void Load()
        {
			HarmonyInstance = new Harmony("com.plixtzlbit.flippingspeedruntools");
            ClassInjector.RegisterTypeInIl2Cpp<FlippingSpeedrunToolsBehaviour>();
            GameObject Main = _host = new GameObject("PBR-FlippingSpeedrunTools");
            Main.hideFlags = HideFlags.HideAndDontSave;
            UnityEngine.Object.DontDestroyOnLoad(Main);
            Main.AddComponent<FlippingSpeedrunToolsBehaviour>();
			var assemblies = AppDomain.CurrentDomain.GetAssemblies();

			foreach (var asmb in assemblies)
			{
				Type[] asmbTypes;
				try {asmbTypes = asmb.GetTypes();}
				catch {continue;}
				foreach (var type in asmbTypes)
				{
					foreach (var method in type.GetMethods(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static))
					{
						if (method.Name != "TryUnlock")
						{
							continue;
					}
						var parameters = method.GetParameters();
						if (parameters[0].ParameterType.Name != "AchievementSO")
						{
							continue;
						}
						StoredAntiCheat.Add(method);
					}
				}
			}
			Debug.Log($"Store {StoredAntiCheat.Count} methods");
		}
		public static class ForceTruePatch
		{
			public static bool PrefixBoolTrue(ref bool __result)
			{
				__result = true;
				return false;
			}
		}
		public static IReadOnlyList<string> GetModsList()
		{
			return ModsList.AsReadOnly();
		}
        public class FlippingSpeedrunToolsBehaviour : MonoBehaviour
        {
			int LagReduce = 0;
            Transform LocalPlayer;
            Rigidbody LocalRB;
			PlayerHelpBeamV2 LocalBeam;
            bool ToolsUsed;
            bool FlyMode;
            bool ToolsEnabled;
            float ToolActTimer;
			string BuildIDText = "";
			int BuildInfoRefresh = 15;
			Vector3 StreamerCodeOrigin = new Vector3(-50, -50, -50);
			bool Patched = false;
			bool FindM = true;
			string PluginFolder = Path.GetDirectoryName(System.Reflection.Assembly.GetExecutingAssembly().Location);
            private PlayerMovementJump LocalMJump;
            private TextMeshProUGUI TimeLabel;
            private TextMeshProUGUI TimerText;
            private TextMeshProUGUI BuildInfo;
			private Transform StreamerCode;
			private Transform EndCake;
			private BootstrapGlobal Bootstrap;
			
            KeyCode Load1 = KeyCode.Alpha1;
            KeyCode Load2 = KeyCode.Alpha2;
            KeyCode Load3 = KeyCode.Alpha3;
            KeyCode Save1 = KeyCode.Alpha8;
            KeyCode Save2 = KeyCode.Alpha9;
            KeyCode Save3 = KeyCode.Alpha0;
            KeyCode FlyBind = KeyCode.V;
            KeyCode EnableBind = KeyCode.L;

            void Start()
            {
                if(!File.Exists(Path.Combine(PluginFolder, "ControlsPreset.txt")))
                {
                    File.WriteAllText("ControlsPreset.txt","1 - Load Preset 1\n2 - Load Preset 2\n3 - Load Preset 3\n8 - Save Preset 1\n9 - Save Preset 2\n0 - Save Preset 3\nV - Fly Mode\nL - Enable Tools (Must hold for 1 second)\nLetter keys must be capitalized to work!");
                }
                string[] L = File.ReadAllLines(Path.Combine(PluginFolder, "ControlsPreset.txt"));
				string GetKey(string line)
				{
					return line.Split(' ')[0].Trim();
				}

				if (L.Length > 0) Load1 = Parse(GetKey(L[0]));
				if (L.Length > 1) Load2 = Parse(GetKey(L[1]));
				if (L.Length > 2) Load3 = Parse(GetKey(L[2]));
				if (L.Length > 3) Save1 = Parse(GetKey(L[3]));
				if (L.Length > 4) Save2 = Parse(GetKey(L[4]));
				if (L.Length > 5) Save3 = Parse(GetKey(L[5]));
				if (L.Length > 6) FlyBind = Parse(GetKey(L[6]));
				if (L.Length > 7) EnableBind = Parse(GetKey(L[7]));
            }

			KeyCode Parse(string input)
			{
				input = input.Trim();
				if(input.Equals("Mouse0", StringComparison.OrdinalIgnoreCase)){return KeyCode.Mouse0;}
				if(input.Equals("Mouse1", StringComparison.OrdinalIgnoreCase)){return KeyCode.Mouse1;}
				if(input.Equals("Mouse2", StringComparison.OrdinalIgnoreCase)){return KeyCode.Mouse2;}
				if(input.Length == 1 && char.IsDigit(input[0]))
				{
					return (KeyCode)Enum.Parse(typeof(KeyCode), "Alpha" + input);
				}
				if(input.Length == 1 && char.IsLetter(input[0]))
				{
					return (KeyCode)Enum.Parse(typeof(KeyCode), input.ToUpper());
				}
				return (KeyCode)Enum.Parse(typeof(KeyCode), input, true);
			}

            float[] TryParse(string s)
            {
                try
                {
                    string[] p = s.Replace(" ", "").Split(',');
                    if(p.Length != 3) return null;
                    return System.Array.ConvertAll(p, float.Parse);
                }
                catch{return null;}
            }

            Il2CppSystem.Type GetIl2CppType(string name)
            {
                var t = System.Type.GetType(name);
                return t != null ? Il2CppType.From(t) : null;
            }

            void LateUpdate()
            {
                if(ToolsEnabled && Input.GetKeyDown(FlyBind) && LocalRB != null)
                {
                    FlyMode = !FlyMode;
                }
				if(ToolsUsed && LocalBeam != null)
				{
					LocalBeam.beamSpawnPos = new Vector3(-8000, -200000, -8000);
				}
                void LoadPreset(KeyCode key, string file)
                {
                    if(ToolsEnabled && Input.GetKeyDown(key) && LocalPlayer != null && LocalRB != null && File.Exists(file))
                    {
                        string[] L = File.ReadAllLines(file);
                        if(L.Length > 0){ var v = TryParse(L[0]); if(v != null){Vector3 p = new Vector3(v[0],v[1],v[2]); LocalPlayer.position = p; LocalRB.position = p;}}
                        if(L.Length > 1){ var v = TryParse(L[1]); if(v != null){Vector3 r = new Vector3(v[0],v[1],v[2]); LocalPlayer.eulerAngles = r; LocalRB.rotation = Quaternion.Euler(r);}}
                        LocalRB.velocity = Vector3.zero;
                        if(L.Length > 2){ var v = TryParse(L[2]); if(v != null) LocalRB.velocity = new Vector3(v[0],v[1],v[2]);}
                        if(L.Length > 3){ var v = TryParse(L[3]); if(v != null) LocalRB.angularVelocity = new Vector3(v[0],v[1],v[2]);}
                    }
                }

                LoadPreset(Load1, Path.Combine(PluginFolder, "Preset1.txt"));
                LoadPreset(Load2, Path.Combine(PluginFolder, "Preset2.txt"));
                LoadPreset(Load3, Path.Combine(PluginFolder, "Preset3.txt"));

                void SavePreset(KeyCode key, string file)
                {
                    if(ToolsEnabled && Input.GetKeyDown(key) && LocalPlayer != null && LocalRB != null)
                    {
                        File.WriteAllText(file,$"{LocalPlayer.position.x}, {LocalPlayer.position.y}, {LocalPlayer.position.z}\n{LocalPlayer.eulerAngles.x}, {LocalPlayer.eulerAngles.y}, {LocalPlayer.eulerAngles.z}\n{LocalRB.velocity.x}, {LocalRB.velocity.y}, {LocalRB.velocity.z}\n{LocalRB.angularVelocity.x}, {LocalRB.angularVelocity.y}, {LocalRB.angularVelocity.z}");
                    }
                }

                SavePreset(Save1, Path.Combine(PluginFolder, "Preset1.txt"));
                SavePreset(Save2, Path.Combine(PluginFolder, "Preset2.txt"));
                SavePreset(Save3, Path.Combine(PluginFolder, "Preset3.txt"));
            }

            void FixedUpdate()
            {
                if(Input.GetKey(EnableBind))
                {
                    ToolActTimer += Time.deltaTime;
                    if(ToolActTimer >= 0.75f)
					{
						ToolsUsed = true;
						ToolActTimer = -200;
						ToolsEnabled = !ToolsEnabled;
					}
                }
                else
                {
                    ToolActTimer = 0f;
                }
                if(FlyMode && LocalRB != null && LocalMJump != null && ToolsEnabled)
                {
					LocalRB.useGravity = false;
                    LocalMJump.canJump = true;
                }
                else if(LocalRB != null)
				{
					FlyMode = false;
					LocalRB.useGravity = true;
				}
				LagReduce += 1;
				if(LagReduce < 5)
				{
					return;
				}
                if(TimeLabel != null && ToolsUsed)
				{
					TimeLabel.text = "Tools Used";
				}
                if(TimerText != null && ToolsUsed)
				{
					TimerText.text = "Time Unavailable";
				}
				if(BuildInfo == null)
				{
					BuildInfoRefresh = 15;
					GameObject Obj = GameObject.Find("BuildInfoText");
					if(Obj != null)
					{
						BuildInfo = Obj.GetComponent<TextMeshProUGUI>();
						if(BuildIDText == "")
						{
							BuildIDText = BuildInfo.text;
						}
					}
				}
				else if(BuildInfoRefresh > 3 && BuildInfo != null && ToolsUsed)
				{
					string Mods = "";
					float CodePush = 40.6f;
					foreach(string ModName in ModsList)
					{
						Mods += ModName + "\n";
						CodePush += 20.3f;
					}
					BuildInfo.text = $"{Mods}\nFly:  {FlyBind}   Save:  {Save1},{Save2},{Save3}\nTools:  {EnableBind}   Load:  {Load1},{Load2},{Load3}\nTools Enabled:  {ToolsEnabled}  ||  Fly:  {FlyMode}   [FST]\n*Modded | {ModsList.Count} Mods loaded | " + BuildIDText;
					BuildInfoRefresh = 0;
					if(StreamerCode != null && StreamerCodeOrigin.x > -45)
					{
						StreamerCode.transform.localPosition = StreamerCodeOrigin + new Vector3(0, CodePush, 0);
					}
				}
				BuildInfoRefresh += 1;
				if(LagReduce < 15)
				{
					return;
				}
				if (LocalPlayer == null)
				{
					ToolsUsed = false;
					ToolsEnabled = false;
					if (PlayerRef.LocalPlayer != null)
					{
						LocalPlayer = PlayerRef.LocalPlayer.transform;
						if(FindM)
						{
							foreach (var plugin in BepInEx.Unity.IL2CPP.IL2CPPChainloader.Instance.Plugins)
							{
								try
								{
									var meta = plugin.Value.Metadata;
									FlippingSpeedrunToolsPlugin.ModsList.Add($"{string.Join(".", meta.GUID.Split('.').Where(p => !string.IsNullOrEmpty(p)).Select(p => p[0]))} | {meta.Name} - V{meta.Version}");
								}
								catch{}
							}
							FindM = false;
							Debug.Log($"Store {FlippingSpeedrunToolsPlugin.ModsList.Count} Mods.");
						}
					}
				}
                else if(LocalRB == null)
                {
                    LocalRB = LocalPlayer.GetComponent<Rigidbody>();
                }
                if(LocalMJump == null && LocalPlayer != null)
                {
                    LocalMJump = LocalPlayer.GetComponent<PlayerMovementJump>();
                }
                if(EndCake == null)
                {
                    GameObject Obj = GameObject.Find("Endcake");
                    if(Obj != null)
					{
						EndCake = Obj.transform;
					}
                }
				if(LocalBeam == null && LocalPlayer != null)
				{
					LocalBeam = LocalPlayer.GetComponent<PlayerHelpBeamV2>();
				}
				if (Bootstrap == null)
				{
					Bootstrap = GameObject.FindObjectOfType<BootstrapGlobal>();
				}
                if(TimeLabel == null)
                {
                    GameObject P = GameObject.Find("YourTimeLabel");
                    if(P != null) TimeLabel = P.GetComponent<TextMeshProUGUI>();
                }
                if(TimerText == null)
                {
                    GameObject Tm = GameObject.Find("TimerText");
                    if(Tm != null) TimerText = Tm.GetComponent<TextMeshProUGUI>();
                }
				if (ToolsUsed)
				{
					if(Bootstrap != null && !Patched)
					{
						FlippingSpeedrunToolsPlugin.BlockMethods();
						Patched = true;
					}
				}
				else
				{
					if (TimeLabel != null)
					{
						TimeLabel.text = "Your Time";
					}
					if (Bootstrap != null && Patched)
					{
						FlippingSpeedrunToolsPlugin.HarmonyInstance.UnpatchSelf();
						Patched = false;
					}
				}
				if(StreamerCode == null)
				{
					GameObject Obj = GameObject.Find("StreamerModeCanvas/Panel");
					if(Obj != null)
					{
						StreamerCode = Obj.transform;
						if(StreamerCodeOrigin.x < -45)
						{
							StreamerCodeOrigin = StreamerCode.transform.localPosition;
						}
					}
				}
				LagReduce = 0;
			}
        }
    }
}