namespace SquireInfo
{
    using System.Globalization;
    using System.Numerics;
    using GameHelper.RemoteEnums;
    using ImGuiNET;

    /// <content>The two windows.</content>
    public sealed partial class SquireInfoCore
    {
        private const string DetailsButton = "Details";
        private static readonly Vector4 TextColor = new(1f, 1f, 1f, 1f);
        private static readonly Vector4 LifeColor = new(1f, 0.40f, 0.40f, 1f);
        private static readonly Vector4 ShieldColor = new(0.45f, 0.70f, 1f, 1f);
        private static readonly Vector4 WardColor = new(0.75f, 0.65f, 1f, 1f);
        private static readonly Vector4 LinkedColor = new(0.45f, 0.90f, 0.45f, 1f);
        private static readonly Vector4 UnlinkedColor = new(1f, 0.35f, 0.30f, 1f);
        private static readonly Vector4 RageColor = new(1f, 0.45f, 0.25f, 1f);
        private static readonly Vector4 SoulColor = new(0.55f, 0.85f, 1f, 1f);
        private static readonly Vector4 StolenColor = new(1f, 0.85f, 0.35f, 1f);
        private float compactWidth;
        private string filter = string.Empty;

        private static string Number(double value) => value.ToString("#,0", CultureInfo.InvariantCulture);

        private static string Seconds(float value) =>
            float.IsFinite(value) ? value.ToString(value < 10f ? "0.0" : "0", CultureInfo.InvariantCulture) + " s" : string.Empty;

        private static string Range((int Min, int Max) damage) =>
            damage.Max > 0 ? $"{Number(damage.Min)} - {Number(damage.Max)}" : "-";

        private static void Cell(string text)
        {
            ImGui.TableNextColumn();
            ImGui.TextUnformatted(text);
        }

        // Continues the current line, except for the first part.
        private static void Part(ref bool first, Vector4 color, string label, string text)
        {
            if (!first) ImGui.SameLine(0f, ImGui.GetTextLineHeight());
            first = false;
            ImGui.TextColored(color, label);
            ImGui.SameLine(0f, ImGui.CalcTextSize(" ").X);
            ImGui.TextUnformatted(text);
        }

        private static string Pool((int Now, int Max) value) => $"{Number(value.Now)}/{Number(value.Max)}";

        private void DrawCompact(Squire s)
        {
            ImGui.SetNextWindowPos(new Vector2(20f, ImGui.GetIO().DisplaySize.Y * 0.35f), ImGuiCond.FirstUseEver);
            ImGui.SetNextWindowBgAlpha(this.Settings.Opacity);
            var flags = ImGuiWindowFlags.NoDecoration | ImGuiWindowFlags.AlwaysAutoResize |
                        ImGuiWindowFlags.NoFocusOnAppearing | ImGuiWindowFlags.NoNav;
            if (this.Settings.Locked) flags |= ImGuiWindowFlags.NoInputs;
            ImGui.Begin("##SquireInfoCompact", flags);

            var line = ImGui.GetTextLineHeight();
            var corner = ImGui.GetWindowPos();
            var width = MathF.Max(this.compactWidth, line * 20f);
            var level = s.Level > 0 ? $" (lvl {s.Level})" : string.Empty;
            var row = this.Settings.ShowIcons ? line * 1.5f : line * 1.1f;
            var top = ImGui.GetCursorPosY();
            this.Icon("squire", row);
            RowText(top, row, TextColor, $"Squire{level}{(s.IsAlive ? string.Empty : " - dead")}");
            if (this.Settings.ShowLink && s.IsAlive)
            {
                ImGui.SameLine(0f, line);
                RowText(top, row, s.IsLinked ? LinkedColor : UnlinkedColor, s.IsLinked ? "Linked" : "Not linked");
            }

            ImGui.SameLine(ImGui.GetStyle().WindowPadding.X + width - ButtonWidth());
            if (ImGui.SmallButton(DetailsButton)) this.Settings.ShowDetails = !this.Settings.ShowDetails;
            var buttonSize = ImGui.GetItemRectSize();

            // The width of everything below the header places the button in the next frame.
            ImGui.BeginGroup();
            var first = true;
            Part(ref first, LifeColor, "HP:", Pool(s.Life));
            if (s.Shield.Max > 0) Part(ref first, ShieldColor, "ES:", Pool(s.Shield));
            if (s.Ward.Max > 0) Part(ref first, WardColor, "Ward:", Pool(s.Ward));
            this.DrawCompactSkills(s, line);

            first = true;
            top = ImGui.GetCursorPosY();
            if (s.Rage > 0) this.Stack(ref first, top, row, "rage", RageColor, "Rage:", this.rage.SecondsLeft is { } left ? $"{s.Rage} (~{Seconds(left)})" : $"{s.Rage}");
            if (s.Souls is { } souls) this.Stack(ref first, top, row, "souls", SoulColor, "Souls:", $"{souls.Charges} ({Seconds(souls.Left)})");
            var stolen = s.Stolen;
            if (stolen.Count > 0)
            {
                var next = Seconds(stolen[0].Left);
                var last = Seconds(stolen[^1].Left);
                this.Stack(ref first, top, row, "stolen", StolenColor, "Mods:", $"{stolen.Count} ({(next == last ? last : $"{next.Replace(" s", string.Empty)}-{last}")})");
            }

            ImGui.EndGroup();
            this.compactWidth = ImGui.GetItemRectSize().X;
            var size = ImGui.GetWindowSize();
            ImGui.End();
            if (this.Settings.Locked) this.DrawLockedButton(corner + new Vector2(size.X, 0f), buttonSize);
        }

        private void DrawCompactSkills(Squire s, float line)
        {
            var rows = s.Skills
                .Where(k => k.Hit > 0f && (k.Id != Skill.BasicAttack || this.Settings.ShowBasicAttack))
                .Select(k => (k.Name, Hit: Number(k.Hit), Rate: k.Cooldown > 0f
                    ? $"every {k.Cooldown.ToString("0.#", CultureInfo.InvariantCulture)} s"
                    : $"{k.Speed.ToString("0.00", CultureInfo.InvariantCulture)}/s"))
                .ToList();
            if (rows.Count == 0) return;

            var gap = line * 1.5f;
            var hitRight = rows.Max(r => ImGui.CalcTextSize(r.Name).X) + gap + MathF.Max(line * 4f, rows.Max(r => ImGui.CalcTextSize(r.Hit).X));
            var row = line * 1.3f;
            var left = ImGui.GetCursorPosX();
            ImGui.Dummy(new Vector2(0f, line * 0.15f));
            foreach (var (name, hit, rate) in rows)
            {
                var top = ImGui.GetCursorPosY();
                RowText(top, row, TextColor, name);
                ImGui.SameLine(left + hitRight - ImGui.CalcTextSize(hit).X);
                RowText(top, row, TextColor, hit);
                ImGui.SameLine(left + hitRight + gap);
                RowText(top, row, TextColor, rate);
            }

            ImGui.Dummy(new Vector2(0f, line * 0.15f));
        }

        private void Stack(ref bool first, float top, float row, string icon, Vector4 color, string label, string text)
        {
            if (!first)
            {
                ImGui.SameLine(0f, ImGui.GetTextLineHeight());
                ImGui.SetCursorPosY(top);
            }

            first = false;
            this.Icon(icon, row);
            RowText(top, row, color, label);
            ImGui.SameLine(0f, ImGui.CalcTextSize(" ").X);
            RowText(top, row, TextColor, text);
        }

        private static float ButtonWidth() => ImGui.CalcTextSize(DetailsButton).X + (ImGui.GetStyle().FramePadding.X * 2f);

        // The locked window lets clicks through, so an invisible button in a window of its own takes them.
        private void DrawLockedButton(Vector2 topRight, Vector2 buttonSize)
        {
            ImGui.SetNextWindowPos(topRight, ImGuiCond.Always, new Vector2(1f, 0f));
            const ImGuiWindowFlags flags = ImGuiWindowFlags.NoDecoration | ImGuiWindowFlags.AlwaysAutoResize | ImGuiWindowFlags.NoBackground |
                                           ImGuiWindowFlags.NoMove | ImGuiWindowFlags.NoSavedSettings |
                                           ImGuiWindowFlags.NoFocusOnAppearing | ImGuiWindowFlags.NoNav;
            ImGui.Begin("##SquireInfoButton", flags);
            if (ImGui.InvisibleButton("##details", buttonSize)) this.Settings.ShowDetails = !this.Settings.ShowDetails;
            ImGui.End();
        }

        private void DrawDetails(Squire? s)
        {
            ImGui.SetNextWindowSize(new Vector2(720f, 560f), ImGuiCond.FirstUseEver);
            if (!ImGui.Begin("Squire details###SquireInfoDetails", ref this.Settings.ShowDetails))
            {
                ImGui.End();
                return;
            }

            if (s == null)
            {
                ImGui.TextUnformatted("Your Squire isn't near you.");
                ImGui.End();
                return;
            }

            ImGui.TextUnformatted($"Life {Number(s.Life.Now)} / {Number(s.Life.Max)}   ES {Number(s.Shield.Now)} / {Number(s.Shield.Max)}   Ward {Number(s.Ward.Now)} / {Number(s.Ward.Max)}");
            ImGui.SetNextItemWidth(260f);
            ImGui.InputTextWithHint("##filter", "Filter by name", ref this.filter, 100);
            if (ImGui.BeginTabBar("##tabs"))
            {
                if (ImGui.BeginTabItem("Skills"))
                {
                    this.DrawSkills(s.Skills);
                    ImGui.EndTabItem();
                }

                if (ImGui.BeginTabItem($"Buffs ({s.Buffs.Count})###Buffs"))
                {
                    this.DrawBuffs(s.Buffs);
                    ImGui.EndTabItem();
                }

                if (ImGui.BeginTabItem($"Stats from items ({s.ItemStats.Count})###Items"))
                {
                    this.DrawStats("##items", s.ItemStats, true);
                    ImGui.EndTabItem();
                }

                if (ImGui.BeginTabItem($"Stats from buffs and actions ({s.BuffStats.Count})###BuffStats"))
                {
                    this.DrawStats("##buffstats", s.BuffStats, true);
                    ImGui.EndTabItem();
                }

                ImGui.EndTabBar();
            }

            ImGui.End();
        }

        private bool Matches(string name)
        {
            var query = this.filter.Trim();
            return name.Contains(query, StringComparison.OrdinalIgnoreCase) ||
                   name.Contains(query.Replace(' ', '_'), StringComparison.OrdinalIgnoreCase);
        }

        private void DrawSkills(List<Skill> skills)
        {
            ImGui.BeginChild("##skilllist");
            const ImGuiTableFlags flags = ImGuiTableFlags.RowBg | ImGuiTableFlags.BordersInnerH | ImGuiTableFlags.SizingStretchProp;
            if (ImGui.BeginTable("##skilltable", 7, flags))
            {
                foreach (var header in new[] { "Skill", "Average hit", "Per second", "DPS", "Cooldown", "Main hand", "Off hand" })
                    ImGui.TableSetupColumn(header);
                ImGui.TableHeadersRow();
                foreach (var skill in skills)
                {
                    ImGui.TableNextRow();
                    Cell(skill.Name);
                    Cell(skill.Hit > 0f ? Number(skill.Hit) : "-");
                    Cell(skill.Speed > 0f ? skill.Speed.ToString("0.00", CultureInfo.InvariantCulture) : "-");
                    Cell(skill.Dps > 0f ? Number(skill.Dps) : "-");
                    Cell(skill.Cooldown > 0f ? Seconds(skill.Cooldown) : "-");
                    Cell(Range(skill.MainHand));
                    Cell(Range(skill.OffHand));
                }

                ImGui.EndTable();
            }

            for (var i = 0; i < skills.Count; i++)
            {
                var skill = skills[i];
                if (ImGui.TreeNode($"All stats of {skill.Name} ({skill.Stats.Count})###{skill.Id}{i}"))
                {
                    this.DrawStats("##skillstats", skill.Stats, false);
                    ImGui.TreePop();
                }
            }

            ImGui.EndChild();
        }

        private void DrawBuffs(List<Buff> buffs)
        {
            const ImGuiTableFlags flags = ImGuiTableFlags.RowBg | ImGuiTableFlags.BordersInnerH | ImGuiTableFlags.ScrollY;
            if (!ImGui.BeginTable("##buffs", 4, flags)) return;
            ImGui.TableSetupScrollFreeze(0, 1);
            ImGui.TableSetupColumn("Buff", ImGuiTableColumnFlags.WidthStretch);
            ImGui.TableSetupColumn("Stacks", ImGuiTableColumnFlags.WidthFixed);
            ImGui.TableSetupColumn("Left", ImGuiTableColumnFlags.WidthFixed, 70f);
            ImGui.TableSetupColumn("Of", ImGuiTableColumnFlags.WidthFixed, 70f);
            ImGui.TableHeadersRow();
            foreach (var buff in buffs.Where(b => this.Matches(b.Name)).OrderBy(b => b.Name, StringComparer.Ordinal).ThenBy(b => b.Left))
            {
                ImGui.TableNextRow();
                Cell(buff.Name);
                Cell(buff.Charges > 0 ? $"{buff.Charges}" : string.Empty);
                Cell(Seconds(buff.Left));
                Cell(Seconds(buff.Total));
            }

            ImGui.EndTable();
        }

        private void DrawStats(string id, IEnumerable<KeyValuePair<GameStats, int>> stats, bool scroll)
        {
            var flags = ImGuiTableFlags.RowBg | ImGuiTableFlags.BordersInnerH;
            if (scroll) flags |= ImGuiTableFlags.ScrollY;
            if (!ImGui.BeginTable(id, 2, flags)) return;
            ImGui.TableSetupColumn("Stat", ImGuiTableColumnFlags.WidthStretch);
            ImGui.TableSetupColumn("Value", ImGuiTableColumnFlags.WidthFixed, 110f);
            foreach (var (name, value) in stats.Select(s => (Name: s.Key.ToString(), s.Value)).Where(s => this.Matches(s.Name)).OrderBy(s => s.Name, StringComparer.Ordinal))
            {
                ImGui.TableNextRow();
                Cell(name);
                Cell(value.ToString(CultureInfo.InvariantCulture));
            }

            ImGui.EndTable();
        }
    }
}
