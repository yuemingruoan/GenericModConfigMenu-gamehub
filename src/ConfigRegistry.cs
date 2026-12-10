using System;
using System.Collections.Generic;
using System.Linq;
using GameHub.ModRuntime;

namespace GameHub.Stardew.GenericModConfigMenu;

public sealed class GmcmConfig
{
    public bool ShowTitleScreenButton { get; set; } = true;
    public GhButton OpenMenuKey { get; set; } = GhButton.F10;
}

internal enum ConfigOptionKind
{
    SectionTitle,
    Paragraph,
    Bool,
    Int,
    Float,
    Text,
    Keybind
}

internal sealed class RegisteredOption
{
    public ConfigOptionKind Kind { get; init; }
    public string? FieldId { get; init; }
    public Func<string> Name { get; init; } = () => "";
    public Func<string>? Tooltip { get; init; }

    // Bool
    public Func<bool>? GetBool { get; init; }
    public Action<bool>? SetBool { get; init; }

    // Int
    public Func<int>? GetInt { get; init; }
    public Action<int>? SetInt { get; init; }
    public int? MinInt { get; init; }
    public int? MaxInt { get; init; }
    public int IntervalInt { get; init; } = 1;
    public Func<int, string>? FormatInt { get; init; }

    // Float
    public Func<float>? GetFloat { get; init; }
    public Action<float>? SetFloat { get; init; }
    public float? MinFloat { get; init; }
    public float? MaxFloat { get; init; }
    public float IntervalFloat { get; init; } = 0.1f;
    public Func<float, string>? FormatFloat { get; init; }

    // Text
    public Func<string>? GetText { get; init; }
    public Action<string>? SetText { get; init; }
    public string[]? AllowedValues { get; init; }
    public Func<string, string>? FormatAllowedValue { get; init; }

    // Keybind
    public Func<GhButton>? GetKeybind { get; init; }
    public Action<GhButton>? SetKeybind { get; init; }
}

internal sealed class ModConfigEntry
{
    public string ModId { get; init; } = "";
    public string ModName { get; init; } = "";
    public Action Reset { get; init; } = () => { };
    public Action Save { get; init; } = () => { };
    public bool TitleScreenOnly { get; init; }
    public List<RegisteredOption> Options { get; } = new();
}

internal sealed class ConfigRegistry
{
    private readonly Dictionary<string, ModConfigEntry> _entries = new(StringComparer.OrdinalIgnoreCase);

    public void Register(string modId, string modName, Action reset, Action save, bool titleScreenOnly)
    {
        _entries[modId] = new ModConfigEntry
        {
            ModId = modId,
            ModName = string.IsNullOrWhiteSpace(modName) ? modId : modName,
            Reset = reset ?? (() => { }),
            Save = save ?? (() => { }),
            TitleScreenOnly = titleScreenOnly
        };
    }

    public void Unregister(string modId) => _entries.Remove(modId);

    public ModConfigEntry? Get(string modId) =>
        _entries.TryGetValue(modId, out var entry) ? entry : null;

    public List<ModConfigEntry> GetAllOrdered(bool isTitleScreen)
    {
        return _entries.Values
            .Where(e => isTitleScreen || !e.TitleScreenOnly)
            .OrderBy(e => e.ModName, StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    public void AddOption(string modId, RegisteredOption option)
    {
        if (!_entries.TryGetValue(modId, out var entry))
            throw new InvalidOperationException($"Mod '{modId}' must call Register(...) before adding options.");
        entry.Options.Add(option);
    }
}
