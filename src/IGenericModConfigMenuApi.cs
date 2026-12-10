using System;
using GameHub.ModRuntime;

namespace GameHub.Stardew.GenericModConfigMenu;

/// <summary>
/// Public GameHub inter-mod API exposed by com.gamehub.stardew.gmcm
/// via IGameHubModRegistry.RegisterApi.
/// </summary>
public interface IGenericModConfigMenuApi
{
    void Register(string modId, string modName, Action reset, Action save, bool titleScreenOnly = false);
    void Unregister(string modId);

    void AddSectionTitle(string modId, Func<string> text, Func<string>? tooltip = null);
    void AddParagraph(string modId, Func<string> text);

    void AddBoolOption(
        string modId,
        Func<bool> getValue,
        Action<bool> setValue,
        Func<string> name,
        Func<string>? tooltip = null,
        string? fieldId = null);

    void AddNumberOption(
        string modId,
        Func<int> getValue,
        Action<int> setValue,
        Func<string> name,
        Func<string>? tooltip = null,
        int? min = null,
        int? max = null,
        int? interval = null,
        Func<int, string>? formatValue = null,
        string? fieldId = null);

    void AddNumberOption(
        string modId,
        Func<float> getValue,
        Action<float> setValue,
        Func<string> name,
        Func<string>? tooltip = null,
        float? min = null,
        float? max = null,
        float? interval = null,
        Func<float, string>? formatValue = null,
        string? fieldId = null);

    void AddTextOption(
        string modId,
        Func<string> getValue,
        Action<string> setValue,
        Func<string> name,
        Func<string>? tooltip = null,
        string[]? allowedValues = null,
        Func<string, string>? formatAllowedValue = null,
        string? fieldId = null);

    void AddKeybind(
        string modId,
        Func<GhButton> getValue,
        Action<GhButton> setValue,
        Func<string> name,
        Func<string>? tooltip = null,
        string? fieldId = null);

    void OpenModMenu(string modId);
    void OpenModListMenu();
}
