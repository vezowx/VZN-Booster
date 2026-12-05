using System;
using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace VznBooster.Core.Settings;

public sealed class SettingsStore
{
	private static readonly JsonSerializerOptions Json = new JsonSerializerOptions
	{
		WriteIndented = true,
		Converters = { (JsonConverter)new JsonStringEnumConverter() }
	};

	private readonly string _path;

	public string? LastLoadWarning { get; private set; }

	public SettingsStore(string path)
	{
		ArgumentException.ThrowIfNullOrWhiteSpace(path, "path");
		_path = path;
	}

	public AppSettings Load()
	{
		LastLoadWarning = null;
		if (!File.Exists(_path))
		{
			return AppSettings.Default;
		}
		try
		{
			AppSettings appSettings = JsonSerializer.Deserialize<AppSettings>(File.ReadAllText(_path), Json);
			if ((object)appSettings != null)
			{
				return appSettings.Normalize();
			}
			LastLoadWarning = "The settings file was empty. Defaults were used.";
		}
		catch (JsonException)
		{
			LastLoadWarning = "The settings file was corrupted. Defaults were used.";
		}
		catch (Exception ex2) when (((ex2 is IOException || ex2 is UnauthorizedAccessException) ? 1 : 0) != 0)
		{
			LastLoadWarning = "Could not read the settings file. Defaults were used.";
		}
		return AppSettings.Default;
	}

	public void Save(AppSettings settings)
	{
		ArgumentNullException.ThrowIfNull(settings, "settings");
		string directoryName = Path.GetDirectoryName(Path.GetFullPath(_path));
		if (!string.IsNullOrEmpty(directoryName))
		{
			Directory.CreateDirectory(directoryName);
		}
		string text = _path + ".tmp";
		File.WriteAllText(text, JsonSerializer.Serialize(settings.Normalize(), Json));
		File.Move(text, _path, overwrite: true);
	}
}
