using ChillCore.Gui;
using ChillCore.Logging;
using ChillCore.Services;
using Newtonsoft.Json;
using System.IO;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;

namespace ChillCore.Configuration;

// Ported from ECommons (MIT, NightmareXIV)
// Uses the same file name (DefaultConfig.json) + format, so if you already have a config from ECommons then it just loads
//
// How to use it:
//   IceConfig.Migrate<Config>();       // optional, only need this if you're moving over from Dalamud's IPluginConfiguration
//   C = IceConfig.Init<Config>();      // loads DefaultConfig.json (or makes it)
//   IceConfig.Save();                  // saves it
//
// Why use this over Dalamud's config:
//  - Doesn't put type names in the json, so you can change a type and it's fine as long as it still loads (list -> array, etc.)
//  - Writes to a .new file first and then swaps it, that way crashing mid-save doesn't nuke your config
//  - Lists and such get replaced when it loads, instead of the defaults + what you saved getting mashed together

/// <summary>Put this on your config class if you don't want it to save the default values</summary>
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

/// <summary>Turns the config into json (w/ Newtonsoft). You can inherit from this if you need to change how it does it</summary>
public class DefaultSerializationFactory : ISerializationFactory
{
    public virtual string DefaultConfigFileName => "DefaultConfig.json";

    /// <summary>If your config class has a static "JsonSerializerSettings" field/property, it'll use that one instead of the settings below</summary>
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

    /// <summary>Writes to "file.new" and then moves it over the real one. That way if you crash, you don't end up with half of a config</summary>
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

public static partial class IceConfig
{
    /// <summary>If you want to use another folder name (next to your plugin's config folder) instead of your own</summary>
    public static string? PluginConfigDirectoryOverride { get; set; } = null;
    /// <summary>If true, writing the file happens in the background (turning it into json is still done wherever you called it from)</summary>
    public static bool UseDefaultAsyncSave { get; set; } = false;

    /// <summary>The config that got loaded, so whatever <see cref="Init{T}"/> gave back</summary>
    public static object? Config { get; private set; }
    public static event Action? OnSave;

    private static bool WasCalled = false;
    private static ISerializationFactory defaultSerializationFactory = new DefaultSerializationFactory();

    /// <summary>Swaps out the serializer. NEEDS to be done before any config is loaded or saved</summary>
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

    /// <summary>Full path to the default config file</summary>
    public static string DefaultConfigurationFileName => Path.Combine(GetPluginConfigDirectory(), DefaultSerializationFactory.DefaultConfigFileName);

    public static T Get<T>() => (T)Config!;
    public static T Set<T>(T newReference) where T : notnull
    {
        Config = newReference;
        return newReference;
    }

    /// <summary>Loads the default config file (or makes one), and holds onto it for <see cref="Save"/></summary>
    public static T Init<T>() where T : new()
    {
        var cfg = LoadConfiguration<T>(DefaultSerializationFactory.DefaultConfigFileName);
        Config = cfg;
        return cfg;
    }

    /// <summary>
    /// Moves the "&lt;PluginName&gt;.json" config that Dalamud makes over to the one that IceConfig uses (only if IceConfig doesn't have one already) <br></br>
    /// Need to call this BEFORE <see cref="Init{T}"/>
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

    /// <summary>Saves the default config, as long as one was loaded</summary>
    public static void Save()
    {
        if (Config == null) return;
        CancelPendingSave(); // already saving everything here, so the waiting one isn't needed
        SaveDefault(UseDefaultAsyncSave);
    }

    /// <summary>Saves any object to a file (goes in the plugin's config folder by default)</summary>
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

    /// <summary>Loads any file as a <typeparamref name="T"/>, or just gives you a new one if the file doesn't exist</summary>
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
        GenericHelpers.Safe(FlushPendingSave);
        OnSave = null;
    }
}
