namespace SquireInfo
{
    using System.Runtime.InteropServices;
    using GameHelper;
    using GameHelper.Plugin;
    using GameHelper.RemoteEnums;
    using ImGuiNET;
    using Newtonsoft.Json;

    /// <summary>
    ///     Shows the state of the player's Squire companion. It only reads the game and draws; it never
    ///     clicks or types. The windows are in SquireInfoCore.Windows.cs.
    /// </summary>
    public sealed partial class SquireInfoCore : PCore<SquireInfoSettings>
    {
        private static readonly TimeSpan RefreshInterval = TimeSpan.FromMilliseconds(100);
        private static readonly TimeSpan ErrorPause = TimeSpan.FromSeconds(30);
        private readonly SquireReader reader = new();
        private RageDrain rage = new();
        private Squire? squire;
        private string areaHash = string.Empty;
        private string lastError = string.Empty;
        private DateTime nextRefresh = DateTime.MinValue;
        private DateTime pausedUntil = DateTime.MinValue;

        private string SettingPathname => Path.Join(this.DllDirectory, "config", "settings.txt");

        /// <inheritdoc />
        public override void OnEnable(bool isGameOpened)
        {
            if (File.Exists(this.SettingPathname))
            {
                this.Settings = JsonConvert.DeserializeObject<SquireInfoSettings>(File.ReadAllText(this.SettingPathname)) ?? new SquireInfoSettings();
            }
        }

        /// <inheritdoc />
        public override void OnDisable()
        {
            this.Clear();
            this.UnloadIcons();
        }

        /// <inheritdoc />
        public override void SaveSettings()
        {
            Directory.CreateDirectory(Path.GetDirectoryName(this.SettingPathname)!);
            File.WriteAllText(this.SettingPathname, JsonConvert.SerializeObject(this.Settings, Formatting.Indented));
        }

        /// <inheritdoc />
        public override void DrawSettings()
        {
            ImGui.TextWrapped("Shows your Squire's life, skills, rage, souls and stolen modifiers.");
            ImGui.Checkbox("Show the small window", ref this.Settings.ShowCompact);
            ImGui.Checkbox("Lock it (clicks go through to the game)", ref this.Settings.Locked);
            ImGui.Checkbox("Show it in towns and hideouts", ref this.Settings.ShowInTown);
            ImGui.Checkbox("Show the basic attack in it", ref this.Settings.ShowBasicAttack);
            ImGui.Checkbox("Show in it whether the Squire is linked", ref this.Settings.ShowLink);
            ImGui.Checkbox("Show icons in it", ref this.Settings.ShowIcons);
            ImGui.SliderFloat("Background opacity", ref this.Settings.Opacity, 0f, 1f);
            ImGui.Checkbox("Show the details window (all buffs and stats)", ref this.Settings.ShowDetails);
            if (this.lastError.Length > 0) ImGui.TextUnformatted($"Last error: {this.lastError}");
        }

        /// <inheritdoc />
        public override void DrawUI()
        {
            var now = DateTime.UtcNow;
            if (now < this.pausedUntil || !(this.Settings.ShowCompact || this.Settings.ShowDetails)) return;

            // Also while paused: that is the best time to study the numbers.
            if (Core.States.GameCurrentState is not (GameStateTypes.InGameState or GameStateTypes.EscapeState) || !IsGameOrOverlayFocused()) return;

            bool compact;
            try
            {
                if (this.Settings.ShowIcons) this.LoadIcons();
                var game = Core.States.InGameStateObject;
                if (now >= this.nextRefresh)
                {
                    this.nextRefresh = now + RefreshInterval;
                    this.Refresh();
                }

                var details = game.CurrentWorldInstance.AreaDetails;
                compact = this.Settings.ShowCompact && this.squire != null && !game.GameUi.IsAnyLargePanelOpen &&
                          (this.Settings.ShowInTown || !(details.IsTown || details.IsHideout));
            }
            catch (Exception ex)
            {
                // Never let a layout change break the overlay: pause this plugin and log once.
                this.lastError = ex.Message;
                this.pausedUntil = now + ErrorPause;
                Console.WriteLine($"[SquireInfo] paused for {ErrorPause.TotalSeconds:0} s after an error: {ex}");
                return;
            }

            if (compact) this.DrawCompact(this.squire!);
            if (this.Settings.ShowDetails) this.DrawDetails(this.squire);
        }

        /// <summary>The overlay counts too: clicking one of its windows takes the focus from the game.</summary>
        private static bool IsGameOrOverlayFocused()
        {
            if (Core.Process.Foreground) return true;
            _ = GetWindowThreadProcessId(GetForegroundWindow(), out var pid);
            return pid == (uint)Environment.ProcessId;
        }

        [DllImport("user32.dll")]
        private static extern IntPtr GetForegroundWindow();

        [DllImport("user32.dll")]
        private static extern uint GetWindowThreadProcessId(IntPtr window, out uint processId);

        private void Refresh()
        {
            var area = Core.States.InGameStateObject.CurrentAreaInstance;
            if (area.AreaHash != this.areaHash)
            {
                this.Clear();
                this.areaHash = area.AreaHash;
            }

            this.squire = SquireReader.Find(area) is { } entity ? this.reader.Read(entity) : null;
            this.rage.Update(this.squire?.Rage ?? 0, Environment.TickCount64 / 1000.0);
        }

        private void Clear()
        {
            this.squire = null;
            this.rage = new RageDrain();
            this.reader.Reset();
        }
    }
}
