using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Globalization;

namespace VznBooster.Desktop.Localization;

public sealed class Loc : INotifyPropertyChanged
{
	private IReadOnlyDictionary<string, string> _current = Strings.PtBr;

	public static Loc Instance { get; } = new Loc();


	public string Language { get; private set; } = "pt-BR";


	public string this[string key] => Get(key);

	public event PropertyChangedEventHandler? PropertyChanged;

	public static event Action? LanguageChanged;

	private Loc()
	{
	}

	public static string T(string key)
	{
		return Instance.Get(key);
	}

	public static string T(string key, params object[] args)
	{
		return string.Format(CultureInfo.CurrentCulture, Instance.Get(key), args);
	}

	public static bool Has(string key)
	{
		return Strings.En.ContainsKey(key);
	}

	private string Get(string key)
	{
		if (_current.TryGetValue(key, out string value))
		{
			return value;
		}
		if (Strings.En.TryGetValue(key, out value))
		{
			return value;
		}
		return key;
	}

	public void SetLanguage(string? setting)
	{
		string text = Resolve(setting);
		if (!(text == Language))
		{
			Language = text;
			_current = ((text == "en") ? Strings.En : Strings.PtBr);
			this.PropertyChanged?.Invoke(this, new PropertyChangedEventArgs("Item[]"));
			this.PropertyChanged?.Invoke(this, new PropertyChangedEventArgs("Language"));
			Loc.LanguageChanged?.Invoke();
		}
	}

	private static string Resolve(string? setting)
	{
		if (!(setting == "pt-BR"))
		{
			if (setting == "en")
			{
				return "en";
			}
			return (CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "pt") ? "pt-BR" : "en";
		}
		return "pt-BR";
	}
}
