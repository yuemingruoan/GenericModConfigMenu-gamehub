using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Text.Json;
using StardewValley;

namespace GameHub.Stardew.GenericModConfigMenu;

internal static class ModI18n
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        ReadCommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true
    };

    private static readonly Dictionary<string, string> DefaultTable = new(StringComparer.Ordinal);
    private static readonly Dictionary<string, string> ZhTable = new(StringComparer.Ordinal);
    private static bool _embeddedLoaded;

    public static bool IsZh => LocalizedContentManager.CurrentLanguageCode == LocalizedContentManager.LanguageCode.zh;

    public static void Initialize(string? modDirectory)
    {
        EnsureEmbeddedLoaded();

        if (!string.IsNullOrWhiteSpace(modDirectory))
        {
            string i18nDir = Path.Combine(modDirectory, "i18n");
            LoadJsonFile(Path.Combine(i18nDir, "default.json"), DefaultTable);
            LoadJsonFile(Path.Combine(i18nDir, "zh.json"), ZhTable);
        }
    }

    public static string Get(string key, string fallback)
    {
        EnsureEmbeddedLoaded();

        if (IsZh && ZhTable.TryGetValue(key, out string? zhVal) && !string.IsNullOrEmpty(zhVal))
            return zhVal;

        if (DefaultTable.TryGetValue(key, out string? defVal) && !string.IsNullOrEmpty(defVal))
            return defVal;

        return fallback;
    }

    public static string Format(string key, string fallback, params object?[] args)
    {
        string template = Get(key, fallback);
        try
        {
            return string.Format(CultureInfo.InvariantCulture, template, args);
        }
        catch
        {
            return string.Format(CultureInfo.InvariantCulture, fallback, args);
        }
    }

    public static string LocalizeModName(string modId, string fallbackName)
    {
        if (!IsZh)
            return fallbackName;

        return modId switch
        {
            "com.gamehub.stardew.gmcm" => Get("mod_name.gmcm", fallbackName),
            "com.gamehub.stardew.content_patcher" => Get("mod_name.content_patcher", fallbackName),
            "com.gamehub.stardew.spacecore" => Get("mod_name.spacecore", fallbackName),
            "com.gamehub.stardew.cjb_cheats_menu" => Get("mod_name.cjb_cheats_menu", fallbackName),
            "com.gamehub.stardew.lookup_anything" => Get("mod_name.lookup_anything", fallbackName),
            "com.gamehub.stardew.npc_map_locations" => Get("mod_name.npc_map_locations", fallbackName),
            "com.gamehub.stardew.tractor_mod" => Get("mod_name.tractor_mod", fallbackName),
            "com.gamehub.stardew.automate" => Get("mod_name.automate", fallbackName),
            _ => fallbackName
        };
    }

    private static void EnsureEmbeddedLoaded()
    {
        if (_embeddedLoaded)
            return;

        _embeddedLoaded = true;
        Assembly asm = typeof(ModI18n).Assembly;
        LoadEmbeddedResource(asm, "i18n/default.json", DefaultTable);
        LoadEmbeddedResource(asm, "i18n/zh.json", ZhTable);
    }

    private static void LoadEmbeddedResource(Assembly asm, string resourceName, Dictionary<string, string> target)
    {
        try
        {
            using Stream? stream = asm.GetManifestResourceStream(resourceName);
            if (stream == null)
                return;

            using var reader = new StreamReader(stream);
            MergeJson(reader.ReadToEnd(), target);
        }
        catch
        {
            // Fall back to inline defaults.
        }
    }

    private static void LoadJsonFile(string path, Dictionary<string, string> target)
    {
        try
        {
            if (!File.Exists(path))
                return;

            MergeJson(File.ReadAllText(path), target);
        }
        catch
        {
            // Keep embedded/inline fallback.
        }
    }

    private static void MergeJson(string json, Dictionary<string, string> target)
    {
        var parsed = JsonSerializer.Deserialize<Dictionary<string, string>>(json, JsonOptions);
        if (parsed == null)
            return;

        foreach (var kv in parsed)
        {
            if (!string.IsNullOrEmpty(kv.Key) && !string.IsNullOrEmpty(kv.Value))
                target[kv.Key] = kv.Value;
        }
    }
}
