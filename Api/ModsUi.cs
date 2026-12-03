using System;
using System.Collections.Generic;
using UnityEngine;

namespace ModsPanel
{
    /// <summary>
    /// Entry point for temporary, BOXROOM-styled mod menus. Unlike a settings
    /// section, a ModMenu can be opened from gameplay and closed when its task is
    /// complete.
    /// </summary>
    public static class ModsUi
    {
        public static ModMenu CreateMenu(string ownerId, string title, string subtitle = "")
        {
            if (string.IsNullOrWhiteSpace(ownerId))
                throw new ArgumentException("A stable owner ID is required.", nameof(ownerId));

            return new ModMenu(ownerId, title ?? ownerId, subtitle ?? string.Empty);
        }

        public static bool IsMenuOpen => ModMenuRuntime.HasOpenMenu;

        public static void CloseMenu() => ModMenuRuntime.Ensure().CloseMenu();

        /// <summary>Shows a short BOXROOM-styled notification without opening a menu.</summary>
        public static void ShowToast(string message, float seconds = 4f) =>
            ModMenuRuntime.Ensure().ShowToast(message, seconds);

        /// <summary>Returns a controller-family glyph for an Input System gamepad path.</summary>
        public static Sprite GetControllerGlyph(string controlPath) => ControllerGlyphs.ForPath(controlPath);
    }

    /// <summary>A reusable modal menu definition owned by another mod.</summary>
    public sealed class ModMenu
    {
        private readonly List<ModMenuItem> items = new List<ModMenuItem>();

        internal ModMenu(string ownerId, string title, string subtitle)
        {
            OwnerId = ownerId;
            Title = title;
            Subtitle = subtitle;
        }

        public string OwnerId { get; }
        public string Title { get; set; }
        public string Subtitle { get; set; }
        public string Eyebrow { get; set; } = "MOD MENU";
        public string CloseText { get; set; } = "CLOSE";
        /// <summary>
        /// Presents the first image as a large centered object with compact action
        /// buttons underneath. Input ownership, cursor handling, controller focus,
        /// and close behavior remain managed by ModsUi.
        /// </summary>
        public bool FocusViewer { get; set; }
        /// <summary>
        /// Presents the menu as a compact floating panel without the full-screen
        /// backdrop. Useful for live editors where the game object must stay visible.
        /// </summary>
        public bool CompactWindow { get; set; }
        /// <summary>Allows a compact window to be repositioned by dragging its title bar.</summary>
        public bool Draggable { get; set; }
        public Action Closed { get; set; }
        public bool IsOpen => ModMenuRuntime.IsOpen(this);
        internal IReadOnlyList<ModMenuItem> Items => items;

        public ModMenu Clear()
        {
            items.Clear();
            RefreshIfOpen();
            return this;
        }

        public ModMenu AddHeading(string text)
        {
            items.Add(new ModMenuHeading(text));
            RefreshIfOpen();
            return this;
        }

        public ModMenu AddLabel(string text)
        {
            items.Add(new ModMenuLabel(text));
            RefreshIfOpen();
            return this;
        }

        public ModMenu AddButton(string text, Action pressed, string detail = "")
        {
            items.Add(new ModMenuButton(text, detail, pressed));
            RefreshIfOpen();
            return this;
        }

        /// <summary>Adds one compact primary action with a red trash button on the right.</summary>
        public ModMenu AddDeleteRow(string text, Action pressed, Action deletePressed, string detail = "")
        {
            items.Add(new ModMenuDeleteRow(text, detail, pressed, deletePressed, null));
            RefreshIfOpen();
            return this;
        }

        /// <summary>Adds a compact primary action with a color swatch and red trash button.</summary>
        public ModMenu AddColorDeleteRow(string text, Func<Color> getColor,
            Action pressed, Action deletePressed, string detail = "")
        {
            items.Add(new ModMenuDeleteRow(text, detail, pressed, deletePressed, getColor));
            RefreshIfOpen();
            return this;
        }

        /// <summary>Adds a non-interactive image preview to the menu.</summary>
        public ModMenu AddImage(Func<Texture> getTexture, float preferredHeight = 430f)
        {
            items.Add(new ModMenuImage(getTexture, preferredHeight, null));
            RefreshIfOpen();
            return this;
        }

        /// <summary>Adds an image that reports normalized click coordinates from bottom-left.</summary>
        public ModMenu AddImage(Func<Texture> getTexture, Action<Vector2> clicked, float preferredHeight = 430f)
        {
            items.Add(new ModMenuImage(getTexture, preferredHeight, clicked));
            RefreshIfOpen();
            return this;
        }

        public ModMenu AddToggle(string text, Func<bool> getValue, Action<bool> setValue)
        {
            items.Add(new ModMenuToggle(text, getValue, setValue));
            RefreshIfOpen();
            return this;
        }

        /// <summary>Adds a controller-friendly slider to a temporary gameplay menu.</summary>
        public ModMenu AddSlider(string text, Func<float> getValue, Action<float> setValue,
            float minimum, float maximum, bool wholeNumbers = false,
            Func<float, string> formatValue = null)
        {
            items.Add(new ModMenuSlider(text, getValue, setValue, minimum, maximum,
                wholeNumbers, formatValue));
            RefreshIfOpen();
            return this;
        }

        /// <summary>Adds a dropdown backed by a selected option index.</summary>
        public ModMenu AddDropdown(string text, Func<IReadOnlyList<string>> getOptions,
            Func<int> getSelectedIndex, Action<int> setSelectedIndex)
        {
            items.Add(new ModMenuDropdown(text, getOptions, getSelectedIndex, setSelectedIndex));
            RefreshIfOpen();
            return this;
        }

        public ModMenu AddTextInput(string label, Func<string> getValue,
            Action<string> setValue, string placeholder = "")
        {
            items.Add(new ModMenuTextInput(label, getValue, setValue, placeholder, false));
            RefreshIfOpen();
            return this;
        }

        /// <summary>Adds a single-line input that can submit its value with Enter.</summary>
        public ModMenu AddTextInput(string label, Func<string> getValue,
            Action<string> setValue, string placeholder, Action<string> submitted)
        {
            items.Add(new ModMenuTextInput(label, getValue, setValue, placeholder, false, submitted));
            RefreshIfOpen();
            return this;
        }

        /// <summary>Adds a masked single-line input for credentials or other sensitive values.</summary>
        public ModMenu AddPasswordInput(string label, Func<string> getValue,
            Action<string> setValue, string placeholder = "")
        {
            items.Add(new ModMenuTextInput(label, getValue, setValue, placeholder, true));
            RefreshIfOpen();
            return this;
        }

        public ModMenu AddSpacer(float height = 24f)
        {
            items.Add(new ModMenuSpacer(Math.Max(0f, height)));
            RefreshIfOpen();
            return this;
        }

        public void Show() => ModMenuRuntime.Ensure().ShowMenu(this);
        public void Close() => ModMenuRuntime.Ensure().CloseMenu(this);

        private void RefreshIfOpen()
        {
            if (ModMenuRuntime.IsOpen(this))
                ModMenuRuntime.Ensure().ShowMenu(this);
        }
    }

    internal abstract class ModMenuItem { }

    internal sealed class ModMenuHeading : ModMenuItem
    {
        internal ModMenuHeading(string text) { Text = text ?? string.Empty; }
        internal string Text { get; }
    }

    internal sealed class ModMenuLabel : ModMenuItem
    {
        internal ModMenuLabel(string text) { Text = text ?? string.Empty; }
        internal string Text { get; }
    }

    internal sealed class ModMenuButton : ModMenuItem
    {
        internal ModMenuButton(string text, string detail, Action pressed)
        {
            Text = text ?? string.Empty;
            Detail = detail ?? string.Empty;
            Pressed = pressed ?? (() => { });
        }

        internal string Text { get; }
        internal string Detail { get; }
        internal Action Pressed { get; }
    }

    internal sealed class ModMenuDeleteRow : ModMenuItem
    {
        internal ModMenuDeleteRow(string text, string detail, Action pressed, Action deletePressed,
            Func<Color> getColor)
        {
            Text = text ?? string.Empty;
            Detail = detail ?? string.Empty;
            Pressed = pressed ?? (() => { });
            DeletePressed = deletePressed ?? (() => { });
            GetColor = getColor;
        }

        internal string Text { get; }
        internal string Detail { get; }
        internal Action Pressed { get; }
        internal Action DeletePressed { get; }
        internal Func<Color> GetColor { get; }
    }

    internal sealed class ModMenuImage : ModMenuItem
    {
        internal ModMenuImage(Func<Texture> getTexture, float preferredHeight, Action<Vector2> clicked)
        {
            GetTexture = getTexture ?? (() => null);
            PreferredHeight = Math.Max(80f, preferredHeight);
            Clicked = clicked;
        }

        internal Func<Texture> GetTexture { get; }
        internal float PreferredHeight { get; }
        internal Action<Vector2> Clicked { get; }
    }

    internal sealed class ModMenuToggle : ModMenuItem
    {
        internal ModMenuToggle(string text, Func<bool> getValue, Action<bool> setValue)
        {
            Text = text ?? string.Empty;
            GetValue = getValue ?? (() => false);
            SetValue = setValue ?? (_ => { });
        }

        internal string Text { get; }
        internal Func<bool> GetValue { get; }
        internal Action<bool> SetValue { get; }
    }

    internal sealed class ModMenuSlider : ModMenuItem
    {
        internal ModMenuSlider(string text, Func<float> getValue, Action<float> setValue,
            float minimum, float maximum, bool wholeNumbers, Func<float, string> formatValue)
        {
            Text = text ?? string.Empty;
            GetValue = getValue ?? (() => minimum);
            SetValue = setValue ?? (_ => { });
            Minimum = minimum;
            Maximum = Math.Max(minimum, maximum);
            WholeNumbers = wholeNumbers;
            FormatValue = formatValue ?? (value => value.ToString(wholeNumbers ? "0" : "0.##"));
        }

        internal string Text { get; }
        internal Func<float> GetValue { get; }
        internal Action<float> SetValue { get; }
        internal float Minimum { get; }
        internal float Maximum { get; }
        internal bool WholeNumbers { get; }
        internal Func<float, string> FormatValue { get; }
    }

    internal sealed class ModMenuDropdown : ModMenuItem
    {
        internal ModMenuDropdown(string text, Func<IReadOnlyList<string>> getOptions,
            Func<int> getSelectedIndex, Action<int> setSelectedIndex)
        {
            Text = text ?? string.Empty;
            GetOptions = getOptions ?? (() => Array.Empty<string>());
            GetSelectedIndex = getSelectedIndex ?? (() => 0);
            SetSelectedIndex = setSelectedIndex ?? (_ => { });
        }
        internal string Text { get; }
        internal Func<IReadOnlyList<string>> GetOptions { get; }
        internal Func<int> GetSelectedIndex { get; }
        internal Action<int> SetSelectedIndex { get; }
    }

    internal sealed class ModMenuSpacer : ModMenuItem
    {
        internal ModMenuSpacer(float height) { Height = height; }
        internal float Height { get; }
    }

    internal sealed class ModMenuTextInput : ModMenuItem
    {
        internal ModMenuTextInput(string label, Func<string> getValue,
            Action<string> setValue, string placeholder, bool isPassword, Action<string> submitted = null)
        {
            Label = label ?? string.Empty;
            GetValue = getValue ?? (() => string.Empty);
            SetValue = setValue ?? (_ => { });
            Placeholder = placeholder ?? string.Empty;
            IsPassword = isPassword;
            Submitted = submitted;
        }
        internal string Label { get; }
        internal Func<string> GetValue { get; }
        internal Action<string> SetValue { get; }
        internal string Placeholder { get; }
        internal bool IsPassword { get; }
        internal Action<string> Submitted { get; }
    }
}
