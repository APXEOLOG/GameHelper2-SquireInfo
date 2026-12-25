namespace SquireInfo
{
    using System.Runtime.CompilerServices;
    using System.Runtime.InteropServices;
    using System.Text.RegularExpressions;
    using GameHelper;
    using GameHelper.RemoteEnums;
    using GameHelper.RemoteObjects.Components;
    using GameHelper.RemoteObjects.States.InGameStateObjects;
    using GameOffsets.Natives;
    using GameOffsets.Objects.Components;
    using GameOffsets.Objects.FilesStructures;

    /// <summary>
    ///     The stats used by name. Their numbers move with game patches and the compiler would copy today's
    ///     into the plugin, so they are looked up in the running GameHelper instead.
    /// </summary>
    internal static class StatIds
    {
        public static readonly GameStats current_rage = Find(nameof(GameStats.current_rage));
        public static readonly GameStats hundred_times_attacks_per_second = Find(nameof(GameStats.hundred_times_attacks_per_second));
        public static readonly GameStats hundred_times_average_damage_per_hit = Find(nameof(GameStats.hundred_times_average_damage_per_hit));
        public static readonly GameStats hundred_times_casts_per_second = Find(nameof(GameStats.hundred_times_casts_per_second));
        public static readonly GameStats hundred_times_damage_per_second = Find(nameof(GameStats.hundred_times_damage_per_second));
        public static readonly GameStats level = Find(nameof(GameStats.level));
        public static readonly GameStats main_hand_maximum_total_damage = Find(nameof(GameStats.main_hand_maximum_total_damage));
        public static readonly GameStats main_hand_minimum_total_damage = Find(nameof(GameStats.main_hand_minimum_total_damage));
        public static readonly GameStats maximum_rage = Find(nameof(GameStats.maximum_rage));
        public static readonly GameStats off_hand_maximum_total_damage = Find(nameof(GameStats.off_hand_maximum_total_damage));
        public static readonly GameStats off_hand_minimum_total_damage = Find(nameof(GameStats.off_hand_minimum_total_damage));
        public static readonly GameStats skill_cooldown_time_ms = Find(nameof(GameStats.skill_cooldown_time_ms));

        // -1 is no stat: a renamed one then reads as 0.
        private static GameStats Find(string name) => Enum.TryParse<GameStats>(name, out var stat) ? stat : (GameStats)(-1);
    }

    /// <summary>One skill, with the numbers the game itself calculated for it.</summary>
    internal sealed record Skill(string Id, string Name, Dictionary<GameStats, int> Stats)
    {
        /// <summary>The internal name of the attack without a skill gem.</summary>
        public const string BasicAttack = "Melee";

        public float Hit => this.Get(StatIds.hundred_times_average_damage_per_hit) / 100f;

        public float Dps => this.Get(StatIds.hundred_times_damage_per_second) / 100f;

        public float Cooldown => this.Get(StatIds.skill_cooldown_time_ms) / 1000f;

        public float Speed
        {
            get
            {
                var attacks = this.Get(StatIds.hundred_times_attacks_per_second);
                return (attacks > 0 ? attacks : this.Get(StatIds.hundred_times_casts_per_second)) / 100f;
            }
        }

        /// <summary>Gets the lowest and highest main hand hit.</summary>
        public (int Min, int Max) MainHand =>
            (this.Get(StatIds.main_hand_minimum_total_damage), this.Get(StatIds.main_hand_maximum_total_damage));

        /// <summary>Gets the lowest and highest off hand hit.</summary>
        public (int Min, int Max) OffHand =>
            (this.Get(StatIds.off_hand_minimum_total_damage), this.Get(StatIds.off_hand_maximum_total_damage));

        private int Get(GameStats stat) => this.Stats.GetValueOrDefault(stat);
    }

    /// <summary>One buff. Unlike the host's list, buffs that share a name are kept apart.</summary>
    internal sealed record Buff(string Name, float Total, float Left, int Charges);

    /// <summary>What the Squire looked like at one moment.</summary>
    internal sealed class Squire
    {
        public bool IsAlive = true;
        public int Level;
        public (int Now, int Max) Life;
        public (int Now, int Max) Shield;
        public (int Now, int Max) Ward;
        public int Rage;
        public int MaxRage;
        public List<Skill> Skills = [];
        public List<Buff> Buffs = [];
        public List<KeyValuePair<GameStats, int>> ItemStats = [];
        public List<KeyValuePair<GameStats, int>> BuffStats = [];

        /// <summary>Gets a value indicating whether a link skill, of any kind, is on the Squire.</summary>
        public bool IsLinked => this.Buffs.Exists(b => b.Name.EndsWith("_link_target", StringComparison.Ordinal));

        /// <summary>Gets the Soul Eater buff: one timer for all souls, restarted by each new one.</summary>
        public Buff? Souls => this.Buffs.Find(b => b.Name == "soul_eater");

        /// <summary>Gets the modifiers stolen from rare monsters, the next to expire first.</summary>
        public List<Buff> Stolen => this.Buffs.Where(b => b.Name == "stolen_mods_buff").OrderBy(b => b.Left).ToList();
    }

    /// <summary>Reads the Squire from the game. It never writes anything.</summary>
    internal sealed class SquireReader
    {
        private const string PathPart = "Companions/SquirePlayerSummoned";

        // Pointer from an active skill to its own stat list, which is stored like the entity's (game 1.0.1).
        private const int SkillStats = 0x108;
        private const int MaxStats = 4000;
        private const int MaxBuffs = 1000;
        private const int MaxSkills = 200;

        private static readonly Dictionary<string, string> KnownSkills = new()
        {
            [Skill.BasicAttack] = "Basic attack",
            ["MoltenForgeFall"] = "Molten Forge",
            ["MoltenForge"] = "Molten Forge (anvil)",
        };

        private readonly Dictionary<nint, string> names = [];

        /// <summary>Forgets cached names: a restarted game can put other data at the same address.</summary>
        public void Reset() => this.names.Clear();

        /// <summary>Finds the player's own Squire, not a party member's.</summary>
        public static Entity? Find(AreaInstance area)
        {
            if (!area.Player.TryGetComponent<Actor>(out var actor)) return null;
            var deployed = actor.DeployedEntityRecords;
            foreach (var entity in area.AwakeEntities.Values)
            {
                if (entity.IsValid && entity.Path.Contains(PathPart, StringComparison.Ordinal) &&
                    deployed.Any(d => (uint)d.EntityId == entity.Id))
                    return entity;
            }

            return null;
        }

        public Squire? Read(Entity entity)
        {
            if (!entity.TryGetComponent<Life>(out var life) || !entity.TryGetComponent<Stats>(out var stats)) return null;
            var squire = new Squire
            {
                IsAlive = life.IsAlive,
                Life = (life.Health.Current, life.Health.Total),
                Shield = (life.EnergyShield.Current, life.EnergyShield.Total),
                Ward = (life.Ward.Current, life.Ward.Total),
                ItemStats = Copy(stats.StatsChangedByItems),
                BuffStats = Copy(stats.StatsChangedByBuffAndActions),
            };
            squire.Level = Stat(squire, StatIds.level);
            squire.Rage = Stat(squire, StatIds.current_rage);
            squire.MaxRage = Stat(squire, StatIds.maximum_rage);
            if (entity.TryGetComponent<Buffs>(out var buffs)) squire.Buffs = this.ReadBuffs(buffs.Address);
            if (entity.TryGetComponent<Actor>(out var actor)) squire.Skills = this.ReadSkills(actor.Address);
            return squire;
        }

        private static int Stat(Squire squire, GameStats stat)
        {
            foreach (var (key, value) in squire.BuffStats)
            {
                if (key == stat) return value;
            }

            return squire.ItemStats.Find(s => s.Key == stat).Value;
        }

        private static List<KeyValuePair<GameStats, int>> Copy(Dictionary<GameStats, int> stats)
        {
            lock (stats)
            {
                return [.. stats];
            }
        }

        private static string Text(nint address)
        {
            if (!Core.Process.TryRead<TextBuffer>(address, out var buffer)) return string.Empty;
            var chars = MemoryMarshal.Cast<ushort, char>((ReadOnlySpan<ushort>)buffer);
            var end = chars.IndexOf('\0');
            return end <= 0 ? string.Empty : new string(chars[..end]);
        }

        private static int Count(StdVector vector, int size, int max)
        {
            var bytes = (long)vector.Last - vector.First;
            return vector.First != 0 && bytes > 0 && bytes % size == 0 && bytes / size <= max ? (int)(bytes / size) : 0;
        }

        private static Dictionary<GameStats, int> ReadStats(nint skill)
        {
            var result = new Dictionary<GameStats, int>();
            if (!Core.Process.TryRead<nint>(skill + SkillStats, out var address) ||
                !Core.Process.TryRead<StatsStructInternal>(address, out var list))
                return result;

            var size = Unsafe.SizeOf<StatArrayStruct>();
            var count = Count(list.Stats, size, MaxStats);
            for (var i = 0; i < count;)
            {
                var at = list.Stats.First + (i * size);
                if (count - i >= StatBlock.Length && Core.Process.TryRead<StatBlock>(at, out var block))
                {
                    foreach (var stat in (ReadOnlySpan<StatArrayStruct>)block) result[(GameStats)stat.key] = stat.value;
                    i += StatBlock.Length;
                    continue;
                }

                if (Core.Process.TryRead<StatArrayStruct>(at, out var single)) result[(GameStats)single.key] = single.value;
                i++;
            }

            return result;
        }

        private static string SkillName(string id)
        {
            if (KnownSkills.TryGetValue(id, out var name)) return name;
            var plain = Regex.Replace(id, "^New(?=[A-Z])|Player$", string.Empty);
            return Regex.Replace(plain, "(?<=[a-z0-9])(?=[A-Z])", " ");
        }

        /// <summary>Reads the text that the first pointer of a data row leads to.</summary>
        private string NameOf(nint row)
        {
            if (this.names.TryGetValue(row, out var name)) return name;
            name = Core.Process.TryRead<nint>(row, out var text) ? Text(text) : string.Empty;
            if (name.Length > 0) this.names[row] = name;
            return name;
        }

        private List<Buff> ReadBuffs(nint component)
        {
            var result = new List<Buff>();
            if (!Core.Process.TryRead<BuffsOffsets>(component, out var data)) return result;
            var count = Count(data.StatusEffectPtr, 8, MaxBuffs);
            for (var i = 0; i < count; i++)
            {
                if (Core.Process.TryRead<nint>(data.StatusEffectPtr.First + (i * 8), out var address) &&
                    Core.Process.TryRead<StatusEffectStruct>(address, out var effect) &&
                    this.NameOf(effect.BuffDefinationPtr) is { Length: > 0 } name)
                    result.Add(new Buff(name, effect.TotalTime, effect.TimeLeft, effect.Charges));
            }

            return result;
        }

        private List<Skill> ReadSkills(nint component)
        {
            var result = new List<Skill>();
            if (!Core.Process.TryRead<ActorOffset>(component, out var data)) return result;
            var size = Unsafe.SizeOf<ActiveSkillStructure>();
            var count = Count(data.ActiveSkillsPtr, size, MaxSkills);
            for (var i = 0; i < count; i++)
            {
                // Ids without the top bit are internal helpers that every creature has.
                if (!Core.Process.TryRead<ActiveSkillStructure>(data.ActiveSkillsPtr.First + (i * size), out var entry) ||
                    !Core.Process.TryRead<ActiveSkillDetails>(entry.ActiveSkillPtr, out var details) ||
                    (details.UnknownIdAndEquipmentInfo & 0x80000000u) == 0 ||
                    this.NameOf(details.GrantedEffectsPerLevelDatRow) is not { Length: > 0 } id)
                    continue;

                result.Add(new Skill(id, SkillName(id), ReadStats(entry.ActiveSkillPtr)));
            }

            return result;
        }

        [InlineArray(Length)]
        private struct StatBlock
        {
            public const int Length = 32;
            private StatArrayStruct first;
        }

        [InlineArray(64)]
        private struct TextBuffer
        {
            private ushort first;
        }
    }

    /// <summary>
    ///     Rage has no timer in the game: it drains when nothing adds to it. This measures the drain and
    ///     estimates when it reaches zero.
    /// </summary>
    internal sealed class RageDrain
    {
        private int last;
        private int startRage;
        private double startTime;
        private double lastDrop = double.NegativeInfinity;

        /// <summary>Gets the estimated seconds until no rage is left; null while it isn't draining.</summary>
        public float? SecondsLeft { get; private set; }

        public void Update(int rage, double now)
        {
            if (rage > this.last || rage == 0)
            {
                this.lastDrop = double.NegativeInfinity;
            }
            else if (rage < this.last)
            {
                if (double.IsNegativeInfinity(this.lastDrop)) (this.startRage, this.startTime) = (rage, now);
                this.lastDrop = now;
            }

            this.last = rage;
            var elapsed = this.lastDrop - this.startTime;
            this.SecondsLeft = now - this.lastDrop < 1.0 && elapsed >= 0.3 && this.startRage > rage
                ? (float)Math.Max(0, (rage / ((this.startRage - rage) / elapsed)) - (now - this.lastDrop))
                : null;
        }
    }
}
