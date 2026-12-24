using ChillCore.Gui;
using ChillCore.Logging;
using ChillCore.Services;
using Newtonsoft.Json;
using System.IO;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;

namespace ChillCore.Configuration;

// Ported from ECommons (MIT, NightmareXIV). Same file name (DefaultConfig.json) and format,
// so existing ECommons configs load as-is.
//
// Usage:
//   IceConfig.Migrate<Config>();       // optional, only if moving from Dalamud's built-in IPluginConfiguration file
//   C = IceConfig.Init<Config>();      // load (or create) DefaultConfig.json
//   IceConfig.Save();                  // write it back
//
// Why over Dalamud's config:
//  - No type names in the json, so you can change field types if the data still deserializes (list -> array, etc.)
//  - Writes to a .new file first, then swaps, so a crash mid-save doesn't wipe your config
//  - Collections get replaced on load instead of having defaults + saved values merged together

/// <summary>Marks a config class to skip writing default values to disk.</summary>
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Struct)]
public class IgnoreDefaultValueAttribute : Attribute { }

public interface ISerializationFactory
{
    string DefaultConfigFileName { get; }
    T? Deserialize<T>(string inputData);
    string? Serialize(object config, bool prettyPrint);
    void WriteFile(string fullPath, string data);
    string ReadFileAsText(string fullPath);
    bool FileExists(string fullPath);
}

/// <summary>Newtonsoft JSON serializer. Extend and override to customize.</summary>
public class DefaultSerializationFactory : ISerializationFactory
{
    public virtual string DefaultConfigFileName => "DefaultConfig.json";

    /// <summary>A config class can define a static "JsonSerializerSettings" field/property to override the settings below.</summary>
    private static JsonSerializerSettings? GetCustomSettings(Type type)
    {
        const BindingFlags flags = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
        var value = type.GetField("JsonSerializerSettings", flags)?.GetValue(null)
                 ?? type.GetProperty("JsonSerializerSettings", flags)?.GetValue(null);
        return value as JsonSerializerSettings;
    }

    public virtual T? Deserialize<T>(string inputData)
    {
        var settings = GetCustomSettings(typeof(T)) ?? new JsonSerializerSettings
        {
            ObjectCreationHandling = ObjectCreationHandling.Replace,
        };
        return JsonConvert.DeserializeObject<T>(inputData, settings);
    }

    public virtual string Serialize(object config, bool prettyPrint)
    {
        var settings = GetCustomSettings(config.GetType()) ?? new JsonSerializerSettings
        {
            Formatting = prettyPrint ? Formatting.Indented : Formatting.None,
            DefaultValueHandling = config.GetType().IsDefined(typeof(IgnoreDefaultValueAttribute), false)
                ? DefaultValueHandling.Ignore
                : DefaultValueHandling.Include,
        };
        return JsonConvert.SerializeObject(config, settings);
    }

    public virtual string ReadFileAsText(string fullPath) => File.ReadAllText(fullPath, Encoding.UTF8);
    public virtual bool FileExists(string fullPath) => File.Exists(fullPath);

    /// <summary>Writes to "file.new" then moves it over the real file, so a crash never leaves a half-written config.</summary>
    public virtual void WriteFile(string fullPath, string data)
    {
        var antiCorruptionPath = $"{fullPath}.new";
        if (File.Exists(antiCorruptionPath))
        {
            var saveTo = $"{antiCorruptionPath}.{DateTimeOffset.Now.ToUnixTimeMilliseconds()}";
            IceLog.Warning($"Detected unsuccessfully saved file {antiCorruptionPath}: moving to {saveTo}");
            Notify.Warning("Detected unsuccessfully saved configuration file.");
            File.Move(antiCorruptionPath, saveTo);
            IceLog.Warning($"Success. Please manually check {saveTo} file contents.");
        }
        File.WriteAllText(antiCorruptionPath, data, Encoding.UTF8);
        File.Move(antiCorruptionPath, fullPath, true);
    }
}

public static class IceConfig
{
    /// <summary>Use a sibling folder name instead of the plugin's own config folder.</summary>
    public static string? PluginConfigDirectoryOverride { get; set; } = null;
    /// <summary>When true, file writes happen on a background thread (serialization still happens on the caller).</summary>
    public static bool UseDefaultAsyncSave { get; set; } = false;

    /// <summary>The loaded default config (whatever <see cref="Init{T}"/> returned).</summary>
    public static object? Config { get; private set; }
    public static event Action? OnSave;

    private static bool WasCalled = false;
    private static ISerializationFactory defaultSerializationFactory = new DefaultSerializationFactory();

    /// <summary>Swap the serializer. Must be done before any config is loaded or saved.</summary>
    public static ISerializationFactory DefaultSerializationFactory
    {
        get => defaultSerializationFactory;
        set
        {
            if (WasCalled) throw new InvalidOperationException("Can not change DefaultSerializationFactory after any configurations has been loaded or saved");
            defaultSerializationFactory = value;
        }
    }

    public static string GetPluginConfigDirectory()
    {
        if (PluginConfigDirectoryOverride == null) return Svc.PluginInterface.GetPluginConfigDirectory();
        var d = new DirectoryInfo(Svc.PluginInterface.GetPluginConfigDirectory());
        var path = Path.Combine(d.Parent!.FullName, PluginConfigDirectoryOverride);
        Directory.CreateDirectory(path);
        return path;
    }

    /// <summary>Full path to the default configuration file.</summary>
    public static string DefaultConfigurationFileName => Path.Combine(GetPluginConfigDirectory(), DefaultSerializationFactory.DefaultConfigFileName);

    public static T Get<T>() => (T)Config!;
    public static T Set<T>(T newReference) where T : notnull
    {
        Config = newReference;
        return newReference;
    }

    /// <summary>Loads (or creates) the default config file and keeps a reference for <see cref="Save"/>.</summary>
    public static T Init<T>() where T : new()
    {
        var cfg = LoadConfiguration<T>(DefaultSerializationFactory.DefaultConfigFileName);
        Config = cfg;
        return cfg;
    }

    /// <summary>
    /// Moves Dalamud's built-in "&lt;PluginName&gt;.json" config into IceConfig's file, if IceConfig's file doesn't exist yet.
    /// Must be called before <see cref="Init{T}"/>.
    /// </summary>
    public static void Migrate<T>() where T : new()
    {
        if (Config != null)
            throw new InvalidOperationException("Migrate must be called before initialization");
        WasCalled = true;
        var path = DefaultConfigurationFileName;
        var configFile = PluginConfigDirectoryOverride == null
            ? Svc.PluginInterface.ConfigFile
            : new FileInfo(Path.Combine(new DirectoryInfo(Svc.PluginInterface.GetPluginConfigDirectory()).Parent!.FullName, PluginConfigDirectoryOverride + ".json"));
        if (!DefaultSerializationFactory.FileExists(path) && configFile.Exists)
        {
            IceLog.Warning($"Migrating {configFile} into IceConfig system");
            Config = LoadConfiguration<T>(configFile.FullName, false);
            Save();
            Config = null;
            File.Move(configFile.FullName, $"{configFile}.old");
        }
        else
        {
            IceLog.Information("Migrating conditions are not met, skipping...");
        }
    }

    /// <summary>Saves the default config, if one was loaded.</summary>
    public static void Save()
    {
        if (Config == null) return;
        SaveConfiguration(Config, DefaultSerializationFactory.DefaultConfigFileName, true);
        if (OnSave != null)
            GenericHelpers.Safe(OnSave.Invoke);
    }

    /// <summary>Saves any object to a file (relative to the plugin config folder by default).</summary>
    public static void SaveConfiguration(this object configuration, string path, bool prettyPrint = false, bool appendConfigDirectory = true, ISerializationFactory? serializationFactory = null, bool? writeFileAsync = null)
    {
        WasCalled = true;
        serializationFactory ??= DefaultSerializationFactory;
        writeFileAsync ??= UseDefaultAsyncSave;
        var serialized = serializationFactory.Serialize(configuration, prettyPrint) ?? throw new NullReferenceException();
        if (appendConfigDirectory) path = Path.Combine(GetPluginConfigDirectory(), path);

        void Write()
        {
            try
            {
                lock (configuration)
                    serializationFactory.WriteFile(path, serialized);
            }
            catch (Exception e)
            {
                e.Log();
            }
        }

        if (writeFileAsync.Value)
            Task.Run(Write);
        else
            Write();
    }

    /// <summary>Loads any file into <typeparamref name="T"/>, or returns a fresh instance if it doesn't exist.</summary>
    public static T LoadConfiguration<T>(string path, bool appendConfigDirectory = true, ISerializationFactory? serializationFactory = null) where T : new()
    {
        WasCalled = true;
        serializationFactory ??= DefaultSerializationFactory;
        if (appendConfigDirectory) path = Path.Combine(GetPluginConfigDirectory(), path);
        if (!serializationFactory.FileExists(path))
            return new T();
        return serializationFactory.Deserialize<T>(serializationFactory.ReadFileAsText(path)) ?? new T();
    }

    internal static void Dispose()
    {
        OnSave = null;
    }
}
