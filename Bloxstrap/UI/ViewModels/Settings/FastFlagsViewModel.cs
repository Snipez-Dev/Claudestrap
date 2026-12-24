using CommunityToolkit.Mvvm.Input;
using DiscordRPC.Logging;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Input;
using Claudestrap.Enums.FlagPresets;


public static class SystemInfo
{
    // Define the SYSTEM_INFO structure
    [StructLayout(LayoutKind.Sequential)]
    public struct SYSTEM_INFO
    {
        public ushort wProcessorArchitecture;
        public ushort wReserved;
        public uint dwPageSize;
        public IntPtr lpMinimumApplicationAddress;
        public IntPtr lpMaximumApplicationAddress;
        public IntPtr dwActiveProcessorMask;
        public uint dwNumberOfProcessors;
        public uint dwProcessorType;
        public uint dwAllocationGranularity;
        public ushort wProcessorLevel;
        public ushort wProcessorRevision;
    }

    [DllImport("kernel32.dll")]
    private static extern void GetSystemInfo(out SYSTEM_INFO lpSystemInfo);
    public static int GetLogicalProcessorCount()
    {
        GetSystemInfo(out SYSTEM_INFO systemInfo);
        return (int)systemInfo.dwNumberOfProcessors;
    }
}

namespace Claudestrap.UI.ViewModels.Settings
{
    public class FastFlagsViewModel : NotifyPropertyChangedViewModel
    {
        private Dictionary<string, object>? _preResetFlags;
        private readonly FpsBoostController _fpsBoost;

        public FastFlagsViewModel()
        {
            _fpsBoost = new FpsBoostController(App.FastFlags.GetValue, (key, value) => App.FastFlags.SetValue(key, value));
            _fpsBoost.RestoreState(App.Settings.Prop.FpsBoostOriginalValues ?? new(), App.Settings.Prop.FpsBoostAppliedValues ?? new());
        }

        public event EventHandler? RequestPageReloadEvent;
        public const string Enabled = "True";
        public const string Disabled = "False";

        public IReadOnlyList<GraphicsProfile> GraphicsProfileOptions { get; } = Enum.GetValues<GraphicsProfile>();

        public GraphicsProfile? SelectedGraphicsProfile
        {
            get => GraphicsProfiles.GetEffectiveProfile(App.Settings.Prop.SelectedGraphicsProfile, App.FastFlags.GetValue);
            set
            {
                if (!value.HasValue || !Enum.IsDefined(value.Value)) return;

                foreach (var pair in GraphicsProfiles.GetOverrides(value.Value))
                    App.FastFlags.SetValue(pair.Key, pair.Value);

                App.Settings.Prop.UseFastFlagManager = true;
                App.Settings.Prop.SelectedGraphicsProfile = value;
                OnPropertyChanged(nameof(UseFastFlagManager));
                OnPropertyChanged(nameof(SelectedGraphicsProfile));
                OnPropertyChanged(nameof(GraphicsProfileDescription));
                OnPropertyChanged(nameof(SelectedTextureQuality));
                OnPropertyChanged(nameof(SelectedMSAALevel));
                OnPropertyChanged(nameof(MinGrassDistance));
                OnPropertyChanged(nameof(MaxGrassDistance));
                OnPropertyChanged(nameof(LowPolyMeshes));
                OnPropertyChanged(nameof(SelectedFpsBoost));
            }
        }

        public string GraphicsProfileDescription => GraphicsProfiles.Describe(SelectedGraphicsProfile);
        public string FastFlagSupportSummary => FastFlagSupportCatalog.Summary(App.FastFlags.Prop.Keys);
        public string FastFlagSupportSource => FastFlagSupportCatalog.SourceUrl;

        public bool ClientStabilityMode
        {
            get => App.Settings.Prop.ClientStabilityMode;
            set => App.Settings.Prop.ClientStabilityMode = value;
        }

        public bool CaptureHangDiagnostics
        {
            get => App.Settings.Prop.CaptureHangDiagnostics;
            set => App.Settings.Prop.CaptureHangDiagnostics = value;
        }

        public bool DisableTelemetry
        {
            get => App.FastFlags?.GetPreset("Telemetry.TelemetryV2Url") == "0.0.0.0";
            set
            {
                if (App.FastFlags == null) return;

                App.FastFlags.SetPreset("Telemetry.TelemetryV2Url", value ? "0.0.0.0" : null);
                App.FastFlags.SetPreset("Telemetry.Protocol", value ? "False" : null);
                App.FastFlags.SetPreset("Telemetry.GraphicsQualityUsage", value ? "False" : null);
                App.FastFlags.SetPreset("Telemetry.GpuVsCpuBound", value ? "False" : null);
                App.FastFlags.SetPreset("Telemetry.RenderFidelity", value ? "False" : null);
                App.FastFlags.SetPreset("Telemetry.RenderDistance", value ? "False" : null);
                App.FastFlags.SetPreset("Telemetry.AudioPlugin", value ? "False" : null);
                App.FastFlags.SetPreset("Telemetry.FmodErrors", value ? "False" : null);
                App.FastFlags.SetPreset("Telemetry.SoundLength", value ? "False" : null);
                App.FastFlags.SetPreset("Telemetry.AssetRequestV1", value ? "False" : null);
                App.FastFlags.SetPreset("Telemetry.DeviceRAM", value ? "False" : null);
                App.FastFlags.SetPreset("Telemetry.V2FrameRateMetrics", value ? "False" : null);
                App.FastFlags.SetPreset("Telemetry.GlobalSkipUpdating", value ? "False" : null);
                App.FastFlags.SetPreset("Telemetry.CallbackSafety", value ? "False" : null);
                App.FastFlags.SetPreset("Telemetry.V2PointEncoding", value ? "False" : null);
                App.FastFlags.SetPreset("Telemetry.ReplaceSeparator", value ? "False" : null);
                App.FastFlags.SetPreset("Telemetry.OpenTelemetry", value ? "False" : null);
                App.FastFlags.SetPreset("Telemetry.FLogTelemetry", value ? "0" : null);
                App.FastFlags.SetPreset("Telemetry.TelemetryService", value ? "False" : null);
                App.FastFlags.SetPreset("Telemetry.PropertiesTelemetry", value ? "False" : null);
            }
        }

        public bool LightCulling
        {
            // The presets are System.*, not Rendering.* -- pointed at the latter, this
            // toggle wrote no flag at all and never stayed on.
            get => App.FastFlags.GetPreset("System.GpuCulling") == "True";
            set
            {
                App.FastFlags.SetPreset("System.GpuCulling", value ? "True" : null);
                App.FastFlags.SetPreset("System.CpuCulling", value ? "True" : null);
            }
        }

        public bool LockDefault
        {
            get => App.Settings.Prop.LockDefault;
            set
            {
                App.Settings.Prop.LockDefault = value;
                System.Windows.Application.Current.Windows.OfType<Claudestrap.UI.Elements.Settings.MainWindow>()
                    .FirstOrDefault()?.UpdateFastFlagEditorVisibility();
            }
        }

        private static readonly string[] LODLevels = { "L0", "L12", "L23", "L34" };

        public bool FRMQualityOverrideEnabled
        {
            get => App.FastFlags.GetPreset("Rendering.FRMQualityOverride") != null;
            set
            {
                if (value)
                    FRMQualityOverride = 21;
                else
                    App.FastFlags.SetPreset("Rendering.FRMQualityOverride", null);

                OnPropertyChanged(nameof(FRMQualityOverride));
                OnPropertyChanged(nameof(FRMQualityOverrideEnabled));
            }
        }

        public int FRMQualityOverride
        {
            get => int.TryParse(App.FastFlags.GetPreset("Rendering.FRMQualityOverride"), out var x) ? x : 21;
            set
            {
                App.FastFlags.SetPreset("Rendering.FRMQualityOverride", value);

                OnPropertyChanged(nameof(FRMQualityOverride));
            }
        }

        public int MeshQuality
        {
            get => int.TryParse(App.FastFlags.GetPreset("Geometry.MeshLOD.Static"), out var x) ? x : 0;
            set
            {
                int clamped = Math.Clamp(value, 0, LODLevels.Length - 1);

                for (int i = 0; i < LODLevels.Length; i++)
                {
                    int lodValue = Math.Clamp(clamped - i, 0, 3);
                    string lodLevel = LODLevels[i];

                    App.FastFlags.SetPreset($"Geometry.MeshLOD.{lodLevel}", lodValue);
                }

                App.FastFlags.SetPreset("Geometry.MeshLOD.Static", clamped);
                OnPropertyChanged(nameof(MeshQuality));
                OnPropertyChanged(nameof(MeshQualityEnabled));
            }
        }

        public bool MeshQualityEnabled
        {
            get => App.FastFlags.GetPreset("Geometry.MeshLOD.Static") != null;
            set
            {
                if (value)
                {
                    MeshQuality = 3;
                }
                else
                {
                    foreach (string level in LODLevels)
                        App.FastFlags.SetPreset($"Geometry.MeshLOD.{level}", null);

                    App.FastFlags.SetPreset("Geometry.MeshLOD.Static", null);
                }

                OnPropertyChanged(nameof(MeshQualityEnabled));
            }
        }


        public bool MemoryCacheBudgetEnabled
        {
            get => App.FastFlags.GetPreset("Memory.MaxRamMB") != null;
            set
            {
                if (value)
                    App.FastFlags.SetPreset("Memory.MaxRamMB", (MemoryCacheBudgetGB * 1024).ToString());
                else
                    App.FastFlags.SetPreset("Memory.MaxRamMB", null);
                OnPropertyChanged(nameof(MemoryCacheBudgetEnabled));
            }
        }

        private int _memoryCacheBudgetGB = 4;
        public int MemoryCacheBudgetGB
        {
            get
            {
                var raw = App.FastFlags.GetPreset("Memory.MaxRamMB");
                if (raw != null && int.TryParse(raw, out int mb))
                    _memoryCacheBudgetGB = Math.Clamp(mb / 1024, 1, 32);
                return _memoryCacheBudgetGB;
            }
            set
            {
                _memoryCacheBudgetGB = Math.Clamp(value, 1, 32);
                if (MemoryCacheBudgetEnabled)
                    App.FastFlags.SetPreset("Memory.MaxRamMB", (_memoryCacheBudgetGB * 1024).ToString());
                OnPropertyChanged(nameof(MemoryCacheBudgetGB));
                OnPropertyChanged(nameof(MemoryCacheBudgetLabel));
            }
        }

        public string MemoryCacheBudgetLabel => $"{MemoryCacheBudgetGB} GB Cache-Ziel; kein Limit für den gesamten Prozess";

        public bool NoGuiBlur
        {
            get => App.FastFlags.GetPreset("UI.NoGuiBlur") == "0";
            set => App.FastFlags.SetPreset("UI.NoGuiBlur", value ? "0" : null);
        }

        public bool Layered
        {
            get => App.FastFlags.GetPreset("Layered.Clothing") == "-1";
            set => App.FastFlags.SetPreset("Layered.Clothing", value ? "-1" : null);
        }

        public bool Preload
        {
            get => App.FastFlags.GetPreset("Preload.Preload2") == "True";
            set
            {
                App.FastFlags.SetPreset("Preload.Preload2", value ? "True" : null);
                App.FastFlags.SetPreset("Preload.SoundPreload", value ? "True" : null);
                App.FastFlags.SetPreset("Preload.Texture", value ? "True" : null);
                App.FastFlags.SetPreset("Preload.TeleportPreload", value ? "True" : null);
                App.FastFlags.SetPreset("Preload.FontsPreload", value ? "True" : null);
                App.FastFlags.SetPreset("Preload.ItemPreload", value ? "True" : null);
                App.FastFlags.SetPreset("Preload.Teleport2", value ? "True" : null);
            }
        }
        public bool OptimizeCFrameUpdates
        {
            get => App.FastFlags.GetPreset("OptimizeCFrameUpdates") == "True";
            set
            {
                App.FastFlags.SetPreset("OptimizeCFrameUpdates", value ? "True" : null);
                App.FastFlags.SetPreset("OptimizeCFrameUpdatesIC", value ? "True" : null);
            }
        }

        public bool Threading
        {
            get => App.FastFlags.GetPreset("Hyper.Threading1") == "True";
            set
            {
                App.FastFlags.SetPreset("Hyper.Threading1", value ? "True" : null);
            }
        }

        public bool LessLagSpikes
        {
            get => App.FastFlags.GetPreset("Network.DefaultBps") == "796850000";
            set
            {
                App.FastFlags.SetPreset("Network.DefaultBps", value ? "796850000" : null);
                App.FastFlags.SetPreset("Network.MaxWorkCatchupMs", value ? "5" : null);
            }
        }

        public bool EnableLargeReplicator
        {
            get => App.FastFlags.GetPreset("Network.EnableLargeReplicator") == "True";
            set
            {
                App.FastFlags.SetPreset("Network.EnableLargeReplicator", value ? "True" : null);
                App.FastFlags.SetPreset("Network.LargeReplicatorWrite", value ? "True" : null);
                App.FastFlags.SetPreset("Network.LargeReplicatorRead", value ? "True" : null);
                App.FastFlags.SetPreset("Network.EngineModule1", value ? "False" : null);
                App.FastFlags.SetPreset("Network.EngineModule2", value ? "True" : null);
                App.FastFlags.SetPreset("Network.SerializeRead", value ? "True" : null);
                App.FastFlags.SetPreset("Network.SerializeWrite", value ? "True" : null);
            }
        }

        public bool PingBreakdown
        {
            get => App.FastFlags.GetPreset("Debug.PingBreakdown") == "True";
            set => App.FastFlags.SetPreset("Debug.PingBreakdown", value ? "True" : null);
        }

        public bool EnableDarkMode
        {
            get => App.FastFlags.GetPreset("DarkMode.BlueMode") == "False";
            set => App.FastFlags.SetPreset("DarkMode.BlueMode", value ? "False" : null);
        }


        public bool DisplayFps
        {
            get => App.FastFlags.GetPreset("Rendering.DisplayFps") == "True";
            set => App.FastFlags.SetPreset("Rendering.DisplayFps", value ? "True" : null);
        }

        public bool GrayAvatar
        {
            get => App.FastFlags.GetPreset("Rendering.GrayAvatar") == "0";
            set => App.FastFlags.SetPreset("Rendering.GrayAvatar", value ? "0" : null);
        }

        public bool UseFastFlagManager
        {
            get => App.Settings.Prop.UseFastFlagManager;
            set => App.Settings.Prop.UseFastFlagManager = value;
        }




        public bool BGRA
        {
            get => App.FastFlags.GetPreset("Rendering.BGRA") == "True";
            set => App.FastFlags.SetPreset("Rendering.BGRA", value ? "True" : null);
        }

        public bool NewFpsSystem
        {
            get => App.FastFlags.GetPreset("Rendering.NewFpsSystem") == "True";
            set => App.FastFlags.SetPreset("Rendering.NewFpsSystem", value ? "True" : null);
        }


        public bool WorserParticles
        {
            get => App.FastFlags?.GetPreset("Rendering.WorserParticles1") == "False";
            set
            {
                App.FastFlags.SetPreset("Rendering.WorserParticles1", value ? "False" : null);
                App.FastFlags.SetPreset("Rendering.WorserParticles2", value ? "False" : null);
                App.FastFlags.SetPreset("Rendering.WorserParticles3", value ? "False" : null);
                App.FastFlags.SetPreset("Rendering.WorserParticles4", value ? "False" : null);
            }
        }

        public bool LowPolyMeshes
        {
            get => App.FastFlags.GetPreset("Rendering.LowPolyMeshes1") == "0";
            set
            {
                App.FastFlags.SetPreset("Rendering.LowPolyMeshes1", value ? "0" : null);
                App.FastFlags.SetPreset("Rendering.LowPolyMeshes2", value ? "0" : null);
                App.FastFlags.SetPreset("Rendering.LowPolyMeshes3", value ? "0" : null);
                App.FastFlags.SetPreset("Rendering.LowPolyMeshes4", value ? "0" : null);
                OnPropertyChanged(nameof(SelectedGraphicsProfile));
                OnPropertyChanged(nameof(GraphicsProfileDescription));
            }
        }
        public bool CacheSizeImprovement
        {
            get => App.FastFlags.GetPreset("Cache.Increase1") == "True";
            set
            {
                App.FastFlags.SetPreset("Cache.Increase1", value ? "True" : null);
                App.FastFlags.SetPreset("Cache.Increase2", value ? "False" : null);
                App.FastFlags.SetPreset("Cache.Increase3", value ? "True" : null);
                App.FastFlags.SetPreset("Cache.Increase4", value ? "1" : null);
                App.FastFlags.SetPreset("Cache.Increase5", value ? "1036372536" : null);
                App.FastFlags.SetPreset("Cache.Increase6", value ? "1036372536" : null);
                App.FastFlags.SetPreset("Cache.Increase7", value ? "1036372536" : null);
                App.FastFlags.SetPreset("Cache.Increase8", value ? "1036372536" : null);
                App.FastFlags.SetPreset("Cache.Increase9", value ? "1036372536" : null);
                // The separate cache-budget control owns this flag.
                App.FastFlags.SetPreset("Cache.Increase11", value ? "1036372536" : null);
                App.FastFlags.SetPreset("Cache.Increase12", value ? "1036372536" : null);
                App.FastFlags.SetPreset("Cache.Increase13", value ? "1036372536" : null);
                App.FastFlags.SetPreset("Cache.Increase14", value ? "1036372536" : null);
                App.FastFlags.SetPreset("Cache.Increase15", value ? "2147483647" : null);
                App.FastFlags.SetPreset("Cache.Increase16", value ? "True" : null);
                App.FastFlags.SetPreset("Cache.Increase17", value ? "1036372536" : null);
                App.FastFlags.SetPreset("Cache.Increase18", value ? "1036372536" : null);
                App.FastFlags.SetPreset("Cache.Increase19", value ? "1036372536" : null);
            }
        }


        public bool AndroidVfs
        {
            get => App.FastFlags.GetPreset("Rendering.AndroidVfs") == "{\"and\":[ {\"=\":[\"app_bitness()\",32]}, {\"not\":[ {\"is_any_of\":[\"manufacturer()\",\"samsung\",\"amazon\",\"lge\",\"lg\",\"lg electronics\",\"vivo\"]} ]} ]}";
            set => App.FastFlags.SetPreset("Rendering.AndroidVfs", value ? "{\"and\":[ {\"=\":[\"app_bitness()\",32]}, {\"not\":[ {\"is_any_of\":[\"manufacturer()\",\"samsung\",\"amazon\",\"lge\",\"lg\",\"lg electronics\",\"vivo\"]} ]} ]}" : null);
        }

        public bool FasterLoading
        {
            get => App.FastFlags.GetPreset("Network.MaxAssetPreload") == "2147483647";
            set
            {
                App.FastFlags.SetPreset("Network.MaxAssetPreload", value ? "2147483647" : null);
                App.FastFlags.SetPreset("Network.PlayerImageDefault", value ? "1" : null);
                App.FastFlags.SetPreset("Network.MeshPreloadding", value ? "True" : null);
            }
        }
        
        public IReadOnlyDictionary<MSAAMode, string?> MSAALevels => FastFlagManager.MSAAModes;

        public MSAAMode SelectedMSAALevel
        {
            get => MSAALevels.FirstOrDefault(x => x.Value == App.FastFlags.GetPreset("Rendering.MSAA1")).Key;
            set
            {
                App.FastFlags.SetPreset("Rendering.MSAA1", MSAALevels[value]);
                App.FastFlags.SetPreset("Rendering.MSAA2", MSAALevels[value]);
                OnPropertyChanged(nameof(SelectedGraphicsProfile));
                OnPropertyChanged(nameof(GraphicsProfileDescription));
            }
        }

        public IReadOnlyDictionary<TextureQuality, string?> TextureQualities => FastFlagManager.TextureQualityLevels;

        public TextureQuality SelectedTextureQuality
        {
            get => TextureQualities.FirstOrDefault(x => x.Value == App.FastFlags.GetPreset("Rendering.TextureQuality.Level")).Key;
            set
            {
                if (value == TextureQuality.Default)
                {
                    App.FastFlags.SetPreset("Rendering.TextureQuality", null);
                }
                else
                {
                    App.FastFlags.SetPreset("Rendering.TextureQuality.OverrideEnabled", "True");
                    App.FastFlags.SetPreset("Rendering.TextureQuality.Level", TextureQualities[value]);
                }
                OnPropertyChanged(nameof(SelectedGraphicsProfile));
                OnPropertyChanged(nameof(GraphicsProfileDescription));
            }
        }

        public IReadOnlyDictionary<RenderingMode, string> RenderingModes => FastFlagManager.RenderingModes;

        public RenderingMode SelectedRenderingMode
        {
            get => App.FastFlags.GetPresetEnum(RenderingModes, "Rendering.Mode", "True");
            set
            {
                RenderingMode[] DisableD3D11 = new RenderingMode[]
                {
                    RenderingMode.Vulkan,
                    RenderingMode.OpenGL
                };

                App.FastFlags.SetPresetEnum("Rendering.Mode", value.ToString(), "True");
                App.FastFlags.SetPreset("Rendering.Mode.DisableD3D11", DisableD3D11.Contains(value) ? "True" : null);
            }
        }

        public bool FixDisplayScaling
        {
            get => App.FastFlags.GetPreset("Rendering.DisableScaling") == "True";
            set => App.FastFlags.SetPreset("Rendering.DisableScaling", value ? "True" : null);
        }

        private const int DefaultMinGrassDistance = 100;
        private const int DefaultMaxGrassDistance = 290;

        public int MinGrassDistance
        {
            get
            {
                var value = App.FastFlags.GetPreset("Rendering.Nograss1");
                return int.TryParse(value, out var result)
                    ? result
                    : DefaultMinGrassDistance;
            }
            set
            {
                App.FastFlags.SetPreset("Rendering.Nograss1", value.ToString());
                OnPropertyChanged();
                OnPropertyChanged(nameof(SelectedGraphicsProfile));
                OnPropertyChanged(nameof(GraphicsProfileDescription));
            }
        }

        public int MaxGrassDistance
        {
            get
            {
                var value = App.FastFlags.GetPreset("Rendering.Nograss2");
                return int.TryParse(value, out var result)
                    ? result
                    : DefaultMaxGrassDistance;
            }
            set
            {
                App.FastFlags.SetPreset("Rendering.Nograss2", value.ToString());
                OnPropertyChanged();
                OnPropertyChanged(nameof(SelectedGraphicsProfile));
                OnPropertyChanged(nameof(GraphicsProfileDescription));
            }
        }

        public string? FlagState
        {
            get => App.FastFlags.GetPreset("Debug.FlagState");
            set => App.FastFlags.SetPreset("Debug.FlagState", value);
        }

        public IReadOnlyDictionary<LightingMode, string> LightingModes => FastFlagManager.LightingModes;

        public LightingMode SelectedLightingMode
        {
            get => App.FastFlags.GetPresetEnum(LightingModes, "Rendering.Lighting", "True");
            set => App.FastFlags.SetPresetEnum("Rendering.Lighting", LightingModes[value], "True");
        }

        public IReadOnlyDictionary<int, string?> GrassMovementOptions => new Dictionary<int, string?>
{
    { 0, "No Movement" },
    { 1, "Minimal Movement" },
    { 2, "Medium Movement" },
    { 3, "High Movement" },
    { 4, "Ultra Movement" },
    { 5, "Default Movement" }
};

        public int SelectedGrassMovementFactor
        {
            get
            {
                string? flagValue = App.FastFlags.GetPreset("Grass.Movement");
                if (int.TryParse(flagValue, out int value) && GrassMovementOptions.ContainsKey(value))
                {
                    return value;
                }
                return 5;
            }
            set
            {
                if (value == 5)
                {
                    App.FastFlags.SetPreset("Grass.Movement", null);
                }
                else
                {
                    App.FastFlags.SetPreset("Grass.Movement", value.ToString());
                }

                OnPropertyChanged(nameof(SelectedGrassMovementFactor));
            }
        }

        /// <summary>
        /// One-click FPS preset. Every flag it writes is one the settings page already
        /// exposes individually -- this just applies a coherent set of them, since
        /// hunting down a dozen switches across the page is how most people give up.
        /// </summary>
        public IReadOnlyList<string> FpsBoostLevels { get; } = new[] { "Off", "Balanced", "Maximum" };

        public string SelectedFpsBoost
        {
            get => _fpsBoost.Detect();
            set
            {
                _fpsBoost.Select(value);
                App.Settings.Prop.FpsBoostOriginalValues = new(_fpsBoost.PreviousValues);
                App.Settings.Prop.FpsBoostAppliedValues = new(_fpsBoost.AppliedValues);
                OnPropertyChanged(nameof(SelectedFpsBoost));
                OnPropertyChanged(nameof(SelectedGraphicsProfile));
                OnPropertyChanged(nameof(GraphicsProfileDescription));
                OnPropertyChanged(nameof(LightCulling));
                OnPropertyChanged(nameof(DisablePostFX));
                OnPropertyChanged(nameof(TaskSchedulerAvoidingSleep));
                OnPropertyChanged(nameof(DisablePlayerShadows));
                OnPropertyChanged(nameof(LowPolyMeshes));
                OnPropertyChanged(nameof(SelectedTextureQuality));
                OnPropertyChanged(nameof(SelectedMSAALevel));
                OnPropertyChanged(nameof(SelectedLightingMode));
                OnPropertyChanged(nameof(MinGrassDistance));
                OnPropertyChanged(nameof(MaxGrassDistance));
            }
        }
        public bool DisablePostFX
        {
            get => App.FastFlags.GetPreset("Rendering.DisablePostFX") == "True";
            set => App.FastFlags.SetPreset("Rendering.DisablePostFX", value ? "True" : null);
        }

        public bool TaskSchedulerAvoidingSleep
        {
            get => App.FastFlags.GetPreset("Rendering.AvoidSleep") == "True";
            set => App.FastFlags.SetPreset("Rendering.AvoidSleep", value ? "True" : null);
        }

        public bool DisablePlayerShadows
        {
            get => App.FastFlags.GetPreset("Rendering.ShadowIntensity") == "0";
            set
            {
                App.FastFlags.SetPreset("Rendering.ShadowIntensity", value ? "0" : null);
                App.FastFlags.SetPreset("Rendering.Pause.Voxelizer", value ? "True" : null);
                App.FastFlags.SetPreset("Rendering.ShadowMapBias", value ? "-1" : null);
            }
        }

        public bool RenderOcclusion
        {
            get => App.FastFlags.GetPreset("Rendering.Occlusion1") == "True";
            set
            {
                App.FastFlags.SetPreset("Rendering.Occlusion1", value ? "True" : null);
                App.FastFlags.SetPreset("Rendering.Occlusion2", value ? "True" : null);
                App.FastFlags.SetPreset("Rendering.Occlusion3", value ? "True" : null);
            }
        }

        public bool EnableGraySky
        {
            get => App.FastFlags.GetPreset("Graphic.GraySky") == "True";
            set => App.FastFlags.SetPreset("Graphic.GraySky", value ? "True" : null);
        }

        public int? FontSize
        {
            get => int.TryParse(App.FastFlags.GetPreset("UI.FontSize"), out int x) ? x : 1;
            set => App.FastFlags.SetPreset("UI.FontSize", value == 1 ? null : value);
        }

        public bool RedFont
        {
            get => App.FastFlags.GetPreset("UI.RedFont") == "rbxasset://fonts/families/BuilderSans.json";
            set => App.FastFlags.SetPreset("UI.RedFont", value ? "rbxasset://fonts/families/BuilderSans.json" : null);
        }

        public bool DisableTerrainTextures
        {
            get => App.FastFlags.GetPreset("Rendering.TerrainTextureQuality") == "0";
            set
            {
                App.FastFlags.SetPreset("Rendering.TerrainTextureQuality", value ? "0" : null);
            }
        }

        public bool Prerender
        {
            get => App.FastFlags.GetPreset("Rendering.Prerender") == "True" && App.FastFlags.GetPreset("Rendering.PrerenderV2") == "True";
            set
            {
                App.FastFlags.SetPreset("Rendering.Prerender", value ? "True" : null);
                App.FastFlags.SetPreset("Rendering.PrerenderV2", value ? "True" : null);
            }
        }

        public bool GetFlagAsBool(string flagKey, string falseValue = "False")
        {
            return App.FastFlags.GetPreset(flagKey) != falseValue;
        }

        public void SetFlagFromBool(string flagKey, bool value, string falseValue = "False")
        {
            App.FastFlags.SetPreset(flagKey, value ? null : falseValue);
        }

        public bool ChromeUI
        {
            get => App.FastFlags.GetPreset("UI.Menu.ChromeUI") == "True" && App.FastFlags.GetPreset("UI.Menu.ChromeUI2") == "True";
            set
            {
                App.FastFlags.SetPreset("UI.Menu.ChromeUI", value ? "True" : null);
                App.FastFlags.SetPreset("UI.Menu.ChromeUI2", value ? "True" : null);
            }
        }

        public bool VRToggle
        {
            get => GetFlagAsBool("Menu.VRToggles");
            set => SetFlagFromBool("Menu.VRToggles", value);
        }

        public bool SoothsayerCheck
        {
            get => GetFlagAsBool("Menu.Feedback");
            set => SetFlagFromBool("Menu.Feedback", value);
        }

        public bool LanguageSelector
        {
            get => App.FastFlags.GetPreset("Menu.LanguageSelector") != "0";
            set => SetFlagFromBool("Menu.LanguageSelector", value, "0");
        }

        public bool Haptics
        {
            get => GetFlagAsBool("Menu.Haptics");
            set => SetFlagFromBool("Menu.Haptics", value);
        }

        public bool ChatTranslation
        {
            get => GetFlagAsBool("Menu.ChatTranslation");
            set => SetFlagFromBool("Menu.ChatTranslation", value);
        }

        public bool WhiteSky
        {
            get => App.FastFlags.GetPreset("Graphic.WhiteSky") == "True";
            set
            {
                App.FastFlags.SetPreset("Graphic.WhiteSky", value ? "True" : null);
                App.FastFlags.SetPreset("Graphic.GraySky", value ? "True" : null);
            }
        }

        public bool Pseudolocalization
        {
            get => App.FastFlags.GetPreset("UI.Pseudolocalization") == "True";
            set => App.FastFlags.SetPreset("UI.Pseudolocalization", value ? "True" : null);
        }


        public bool ResetConfiguration
        {
            get => _preResetFlags is not null;
            set
            {
                if (value)
                {
                    _preResetFlags = new(App.FastFlags.Prop);
                    App.FastFlags.Prop.Clear();
                }
                else
                {
                    App.FastFlags.Prop = _preResetFlags!;
                    _preResetFlags = null;
                }

                RequestPageReloadEvent?.Invoke(this, EventArgs.Empty);
            }
        }

        public bool BetterPacketSending
        {
            get => App.FastFlags?.GetPreset("Network.BetterPacketSending1") == "0";
            set
            {
                App.FastFlags.SetPreset("Network.BetterPacketSending1", value ? "0" : null);
                App.FastFlags.SetPreset("Network.BetterPacketSending2", value ? "1" : null);
                App.FastFlags.SetPreset("Network.BetterPacketSending3", value ? "1" : null);
                App.FastFlags.SetPreset("Network.BetterPacketSending4", value ? "1" : null);
                App.FastFlags.SetPreset("Network.BetterPacketSending5", value ? "1" : null);
                App.FastFlags.SetPreset("Network.BetterPacketSending6", value ? "1047483647" : null);
                App.FastFlags.SetPreset("Network.BetterPacketSending7", value ? "5000000" : null);
                App.FastFlags.SetPreset("Network.BetterPacketSending8", value ? "1" : null);
                App.FastFlags.SetPreset("Network.BetterPacketSending9", value ? "1047483647" : null);
            }
        }

        public bool MinimalRendering
        {
            get => App.FastFlags.GetPreset("Rendering.MinimalRendering") == "True";
            set => App.FastFlags.SetPreset("Rendering.MinimalRendering", value ? "True" : null);
        }

        public bool PhysicsSkipStep
        {
            get => App.FastFlags.GetPreset("Physics.SkipRenderedStep") == "True";
            set => App.FastFlags.SetPreset("Physics.SkipRenderedStep", value ? "True" : null);
        }

        public bool DisableAmbientOcclusion
        {
            get => App.FastFlags.GetPreset("Rendering.NoAmbientOcclusion") == "True";
            set => App.FastFlags.SetPreset("Rendering.NoAmbientOcclusion", value ? "True" : null);
        }

        public bool DisableSky
        {
            get => App.FastFlags.GetPreset("Rendering.NoFrmBloom") == "False";
            set
            {
                App.FastFlags.SetPreset("Rendering.NoFrmBloom", value ? "False" : null);
                App.FastFlags.SetPreset("Rendering.FRMRefactor", value ? "False" : null);
            }
        }




        public static IReadOnlyDictionary<string, string?> GetCpuThreads()
        {
            const string LOG_IDENT = "FFlagPresets::GetCpuThreads";
            var cpuThreads = new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase)
            {
                ["Automatic"] = null
            };

            try
            {
                int logicalProcessorCount = SystemInfo.GetLogicalProcessorCount();

                if (logicalProcessorCount > 0)
                {
                    for (int i = 1; i <= logicalProcessorCount; i++)
                    {
                        string key = i.ToString();
                        cpuThreads[key] = key;
                    }
                }
                else
                {
                    App.Logger.WriteLine(LOG_IDENT, "Logical processor count returned 0.");
                }
            }
            catch (Exception ex)
            {
                App.Logger.WriteLine(LOG_IDENT, $"Failed to get CPU thread count: {ex.Message}");
            }

            return cpuThreads;
        }


        public string BypassVulkan
        {
            get => App.FastFlags.GetPreset("System.BypassVulkan") ?? "Automatic";
            set => App.FastFlags.SetPreset("System.BypassVulkan", value == "Automatic" ? null : value);
        }


        public IReadOnlyDictionary<string, string?>? CpuThreads => GetCpuThreads();
        public static IReadOnlyDictionary<string, string?> GetCpuCoreMinThreadCount()
        {
            const string LOG_IDENT = "FFlagPresets::GetCpuCoreMinThreadCount";
            Dictionary<string, string?> cpuThreads = new();

            // Add the "Automatic" option
            cpuThreads.Add("Automatic", null);

            try
            {
                // Use physical core count or logical, whichever you want:
                int coreCount = SystemInfo.GetLogicalProcessorCount();

                // Add options for 1, 2, ..., coreCount
                for (int i = 1; i <= coreCount; i++)
                {
                    cpuThreads.Add(i.ToString(), i.ToString());
                }
            }
            catch (Exception ex)
            {
                App.Logger.WriteLine(LOG_IDENT, $"Failed to get CPU thread count: {ex.Message}");
            }

            return cpuThreads;
        }

        public IReadOnlyDictionary<string, string?>? CpuCoreMinThreadCount => GetCpuCoreMinThreadCount();


    }
}
