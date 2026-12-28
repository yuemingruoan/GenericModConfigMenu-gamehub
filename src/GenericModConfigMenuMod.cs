using System;
using System.Reflection;
using GameHub.ModRuntime;
using HarmonyLib;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewValley;
using StardewValley.Menus;

namespace GameHub.Stardew.GenericModConfigMenu;

public sealed class GenericModConfigMenuMod : IGameHubMod
{
    private static GenericModConfigMenuMod? _instance;

    private IGameHubHost _host = null!;
    private GmcmConfig _config = new();
    private readonly ConfigRegistry _registry = new();
    private Harmony? _harmony;

    public void Initialize(IGameHubHost host)
    {
        _instance = this;
        _host = host;
        ModI18n.Initialize(host.ModDirectory);
        _config = host.Config.Read<GmcmConfig>();

        var api = new GenericModConfigMenuApiImpl(this);
        host.Registry.RegisterApi(api);

        // Register GMCM's own settings so the Mod Config menu is always populated and testable.
        api.Register(
            modId: host.ModId,
            modName: host.ModName,
            reset: () => _config = new GmcmConfig(),
            save: () => host.Config.Write(_config));
        api.AddSectionTitle(host.ModId, () => ModI18n.Get("gmcm.section", "Generic Mod Config Menu"));
        api.AddBoolOption(
            host.ModId,
            getValue: () => _config.ShowTitleScreenButton,
            setValue: v => _config.ShowTitleScreenButton = v,
            name: () => ModI18n.Get("gmcm.show_title_button.name", "Show Title Screen Button"),
            tooltip: () => ModI18n.Get("gmcm.show_title_button.tooltip", "Show the clickable Mod Config button on the Stardew Valley title screen."));
        api.AddKeybind(
            host.ModId,
            getValue: () => _config.OpenMenuKey,
            setValue: v => _config.OpenMenuKey = v,
            name: () => ModI18n.Get("gmcm.open_hotkey.name", "Open Config Menu Hotkey"),
            tooltip: () => ModI18n.Get("gmcm.open_hotkey.tooltip", "Press this key in-game to open the GameHub Mod Configuration menu."));

        InstallOptionsPagePatch();

        host.Events.RenderedActiveMenu += OnRenderedActiveMenu;
        host.Events.ButtonPressed += OnButtonPressed;

        host.Log.Info($"Generic Mod Config Menu (GameHub) v{host.ModVersion} initialized.");
    }

    public void Shutdown()
    {
        _harmony?.UnpatchAll("com.gamehub.stardew.gmcm");
        _instance = null;
    }

    private void InstallOptionsPagePatch()
    {
        try
        {
            _harmony = new Harmony("com.gamehub.stardew.gmcm");
            ConstructorInfo? ctor = AccessTools.DeclaredConstructor(
                typeof(OptionsPage),
                new[] { typeof(int), typeof(int), typeof(int), typeof(int) });

            if (ctor == null)
            {
                _host.Log.Warn("OptionsPage constructor not found; in-game OptionsPage button skipped.");
                return;
            }

            _harmony.Patch(
                ctor,
                postfix: new HarmonyMethod(typeof(GenericModConfigMenuMod), nameof(OptionsPage_Ctor_Postfix)));
            _host.Log.Info("Installed OptionsPage Mod Options button hook.");
        }
        catch (Exception ex)
        {
            _host.Log.Error("Failed to patch OptionsPage constructor", ex);
        }
    }

    private static void OptionsPage_Ctor_Postfix(OptionsPage __instance)
    {
        try
        {
            __instance.options.Add(new OptionsElement(ModI18n.Get("options.section", "GameHub Mods")));
            __instance.options.Add(new OptionsButton(ModI18n.Get("options.button", "Mod Options"), () => _instance?.OpenModListMenu()));
        }
        catch (Exception ex)
        {
            _instance?._host.Log.Warn($"Failed to add Mod Options button to OptionsPage: {ex.Message}");
        }
    }

    private Rectangle GetTitleButtonBounds()
    {
        int x = 14;
        int y = Math.Max(14, Game1.uiViewport.Height - 102);
        return new Rectangle(x, y, 210, 50);
    }

    private bool IsTitleScreenReady()
    {
        return _config.ShowTitleScreenButton
            && Game1.activeClickableMenu is TitleMenu tm
            && TitleMenu.subMenu == null
            && tm.titleInPosition
            && !tm.isTransitioningButtons;
    }

    private void OnRenderedActiveMenu(object? sender, GhRenderedEventArgs e)
    {
        if (!IsTitleScreenReady() || e.SpriteBatch is not SpriteBatch b || Game1.smallFont == null)
            return;

        Rectangle rect = GetTitleButtonBounds();
        bool hovered = rect.Contains(Game1.getMouseX(true), Game1.getMouseY(true));

        IClickableMenu.drawTextureBox(
            b,
            Game1.menuTexture,
            new Rectangle(0, 256, 60, 60),
            rect.X, rect.Y, rect.Width, rect.Height,
            hovered ? Color.Wheat : Color.White,
            0.85f,
            drawShadow: true);

        string label = ModI18n.Get("title.button", "Mod Config");
        Vector2 size = Game1.smallFont.MeasureString(label);
        Utility.drawTextWithShadow(
            b,
            label,
            Game1.smallFont,
            new Vector2(rect.X + (rect.Width - size.X) / 2f, rect.Y + (rect.Height - size.Y) / 2f + 2),
            Game1.textColor);

        if (hovered && Game1.activeClickableMenu is TitleMenu titleMenu)
            titleMenu.drawMouse(b);
    }

    private void OnButtonPressed(object? sender, GhButtonEventArgs e)
    {
        if (e.Button == GhButton.MouseLeft && IsTitleScreenReady())
        {
            Rectangle rect = GetTitleButtonBounds();
            if (rect.Contains((int)e.Cursor.ScreenX, (int)e.Cursor.ScreenY))
            {
                _host.Input.Suppress(GhButton.MouseLeft);
                Game1.playSound("bigSelect");
                OpenModListMenu();
                return;
            }
        }

        if (_config.OpenMenuKey != GhButton.None
            && e.Button == _config.OpenMenuKey
            && Game1.activeClickableMenu == null
            && Game1.gameMode == Game1.playingGameMode)
        {
            _host.Input.Suppress(e.Button);
            Game1.playSound("bigSelect");
            OpenModListMenu();
        }
    }

    internal void OpenModListMenu()
    {
        bool isTitle = Game1.activeClickableMenu is TitleMenu;
        var menu = new ModListMenu(_registry, isTitle, () =>
        {
            if (isTitle) TitleMenu.subMenu = null;
            else Game1.activeClickableMenu = null;
        });

        if (isTitle)
            TitleMenu.subMenu = menu;
        else
            Game1.activeClickableMenu = menu;
    }

    internal void OpenModMenu(string modId)
    {
        ModConfigEntry? entry = _registry.Get(modId);
        if (entry == null)
        {
            _host.Log.Warn($"OpenModMenu: no config registered for '{modId}'.");
            return;
        }

        bool isTitle = Game1.activeClickableMenu is TitleMenu;
        var menu = new ModConfigMenu(
            entry,
            onBack: () => OpenModListMenu(),
            onCloseAll: () =>
            {
                if (isTitle) TitleMenu.subMenu = null;
                else Game1.activeClickableMenu = null;
            });

        if (isTitle)
            TitleMenu.subMenu = menu;
        else
            Game1.activeClickableMenu = menu;
    }

    private sealed class GenericModConfigMenuApiImpl : IGenericModConfigMenuApi
    {
        private readonly GenericModConfigMenuMod _owner;
        public GenericModConfigMenuApiImpl(GenericModConfigMenuMod owner) => _owner = owner;

        public void Register(string modId, string modName, Action reset, Action save, bool titleScreenOnly = false)
            => _owner._registry.Register(modId, modName, reset, save, titleScreenOnly);

        public void Unregister(string modId)
            => _owner._registry.Unregister(modId);

        public void AddSectionTitle(string modId, Func<string> text, Func<string>? tooltip = null)
            => _owner._registry.AddOption(modId, new RegisteredOption { Kind = ConfigOptionKind.SectionTitle, Name = text, Tooltip = tooltip });

        public void AddParagraph(string modId, Func<string> text)
            => _owner._registry.AddOption(modId, new RegisteredOption { Kind = ConfigOptionKind.Paragraph, Name = text });

        public void AddBoolOption(string modId, Func<bool> getValue, Action<bool> setValue, Func<string> name, Func<string>? tooltip = null, string? fieldId = null)
            => _owner._registry.AddOption(modId, new RegisteredOption
            {
                Kind = ConfigOptionKind.Bool,
                FieldId = fieldId,
                Name = name,
                Tooltip = tooltip,
                GetBool = getValue,
                SetBool = setValue
            });

        public void AddNumberOption(string modId, Func<int> getValue, Action<int> setValue, Func<string> name, Func<string>? tooltip = null, int? min = null, int? max = null, int? interval = null, Func<int, string>? formatValue = null, string? fieldId = null)
            => _owner._registry.AddOption(modId, new RegisteredOption
            {
                Kind = ConfigOptionKind.Int,
                FieldId = fieldId,
                Name = name,
                Tooltip = tooltip,
                GetInt = getValue,
                SetInt = setValue,
                MinInt = min,
                MaxInt = max,
                IntervalInt = interval ?? 1,
                FormatInt = formatValue
            });

        public void AddNumberOption(string modId, Func<float> getValue, Action<float> setValue, Func<string> name, Func<string>? tooltip = null, float? min = null, float? max = null, float? interval = null, Func<float, string>? formatValue = null, string? fieldId = null)
            => _owner._registry.AddOption(modId, new RegisteredOption
            {
                Kind = ConfigOptionKind.Float,
                FieldId = fieldId,
                Name = name,
                Tooltip = tooltip,
                GetFloat = getValue,
                SetFloat = setValue,
                MinFloat = min,
                MaxFloat = max,
                IntervalFloat = interval ?? 0.1f,
                FormatFloat = formatValue
            });

        public void AddTextOption(string modId, Func<string> getValue, Action<string> setValue, Func<string> name, Func<string>? tooltip = null, string[]? allowedValues = null, Func<string, string>? formatAllowedValue = null, string? fieldId = null)
            => _owner._registry.AddOption(modId, new RegisteredOption
            {
                Kind = ConfigOptionKind.Text,
                FieldId = fieldId,
                Name = name,
                Tooltip = tooltip,
                GetText = getValue,
                SetText = setValue,
                AllowedValues = allowedValues,
                FormatAllowedValue = formatAllowedValue
            });

        public void AddKeybind(string modId, Func<GhButton> getValue, Action<GhButton> setValue, Func<string> name, Func<string>? tooltip = null, string? fieldId = null)
            => _owner._registry.AddOption(modId, new RegisteredOption
            {
                Kind = ConfigOptionKind.Keybind,
                FieldId = fieldId,
                Name = name,
                Tooltip = tooltip,
                GetKeybind = getValue,
                SetKeybind = setValue
            });

        public void OpenModMenu(string modId) => _owner.OpenModMenu(modId);
        public void OpenModListMenu() => _owner.OpenModListMenu();
    }
}
