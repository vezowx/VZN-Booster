using System.ComponentModel;
using System.Globalization;

namespace VznBooster.Desktop.Localization;

/// <summary>
/// Lightweight string lookup. XAML binds to the indexer through <see cref="TrExtension"/>, so a language
/// change raises one "Item[]" notification and every bound string refreshes without a restart.
/// </summary>
public sealed class Loc : INotifyPropertyChanged
{
	private static readonly PropertyChangedEventArgs IndexerChanged = new("Item[]");
	private static readonly PropertyChangedEventArgs LanguageChangedArgs = new(nameof(Language));

	private IReadOnlyDictionary<string, string> _current = Strings.En;

	public static Loc Instance { get; } = new();

	/// <summary>The active culture name, such as "en".</summary>
	public string Language { get; private set; } = "en";

	public string this[string key] => Get(key);

	public event PropertyChangedEventHandler? PropertyChanged;

	/// <summary>Raised after the language changes, for text built in code.</summary>
	public static event Action? LanguageChanged;

	private Loc()
	{
	}

	public static string T(string key) => Instance.Get(key);

	public static string T(string key, params object?[] args) =>
		string.Format(CultureInfo.CurrentCulture, Instance.Get(key), args);

	public static bool Has(string key) => Strings.En.ContainsKey(key);

	private string Get(string key)
	{
		if (_current.TryGetValue(key, out var value) || Strings.En.TryGetValue(key, out value))
		{
			return value;
		}
#if DEBUG
		System.Diagnostics.Debug.WriteLine("Missing UI string: " + key);
#endif
		return key;
	}

	/// <summary>Applies a language setting: a registered culture name, or "auto" to follow Windows.</summary>
	public void SetLanguage(string? setting)
	{
		var (code, table) = Resolve(setting);
		if (code == Language)
		{
			return;
		}
		Language = code;
		_current = table;
		PropertyChanged?.Invoke(this, IndexerChanged);
		PropertyChanged?.Invoke(this, LanguageChangedArgs);
		LanguageChanged?.Invoke();
	}

	private static (string Code, IReadOnlyDictionary<string, string> Table) Resolve(string? setting)
	{
		var languages = Strings.Languages;
		string wanted = string.IsNullOrWhiteSpace(setting) || setting == "auto"
			? CultureInfo.CurrentUICulture.Name
			: setting;
		foreach (var lang in languages)
		{
			if (string.Equals(lang.Code, wanted, StringComparison.OrdinalIgnoreCase))
			{
				return (lang.Code, lang.Table);
			}
		}
		string twoLetter = wanted.Split('-')[0];
		foreach (var lang in languages)
		{
			if (string.Equals(lang.Code.Split('-')[0], twoLetter, StringComparison.OrdinalIgnoreCase))
			{
				return (lang.Code, lang.Table);
			}
		}
		return (languages[0].Code, languages[0].Table);
	}
}
