namespace SquireInfo
{
    using System.Numerics;
    using GameHelper;
    using ImGuiNET;
    using SkiaSharp;

    /// <content>The icons, taken from the game's own files and embedded in the plugin.</content>
    public sealed partial class SquireInfoCore
    {
        private const string IconKey = "SquireInfo/";
        private readonly Dictionary<string, IntPtr> icons = [];
        private bool iconsLoaded;

        // Icons are optional: a missing one leaves its place empty.
        private void LoadIcons()
        {
            if (this.iconsLoaded) return;
            this.iconsLoaded = true;
            var assembly = typeof(SquireInfoCore).Assembly;
            foreach (var name in assembly.GetManifestResourceNames())
            {
                try
                {
                    using var stream = assembly.GetManifestResourceStream(name);
                    using var codec = SKCodec.Create(stream);
                    if (codec == null) continue;
                    var info = new SKImageInfo(codec.Info.Width, codec.Info.Height, SKColorType.Rgba8888, SKAlphaType.Unpremul);
                    using var image = SKBitmap.Decode(codec, info);
                    Core.Overlay.AddOrGetImagePointer(IconKey + name, image, false, out var handle);
                    this.icons[name] = handle;
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"[SquireInfo] icon {name} could not be loaded: {ex.Message}");
                }
            }
        }

        private void UnloadIcons()
        {
            foreach (var name in this.icons.Keys) Core.Overlay.RemoveImage(IconKey + name);
            this.icons.Clear();
            this.iconsLoaded = false;
        }

        /// <summary>Draws an icon as the start of a line; text after it goes through <see cref="RowText" />.</summary>
        private void Icon(string name, float size)
        {
            if (!this.Settings.ShowIcons) return;
            if (this.icons.TryGetValue(name, out var handle) && handle != IntPtr.Zero) ImGui.Image(handle, new Vector2(size));
            else ImGui.Dummy(new Vector2(size));
            ImGui.SameLine(0f, ImGui.GetTextLineHeight() * 0.4f);
        }

        /// <summary>Writes text in the middle of a row that starts at <paramref name="top" />.</summary>
        private static void RowText(float top, float height, Vector4 color, string text)
        {
            ImGui.SetCursorPosY(top + ((height - ImGui.GetTextLineHeight()) * 0.5f));
            ImGui.TextColored(color, text.Replace("%", "%%", StringComparison.Ordinal));
        }
    }
}
