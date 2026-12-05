using System;
using System.Windows.Data;
using System.Windows.Markup;

namespace VznBooster.Desktop.Localization;

[MarkupExtensionReturnType(typeof(object))]
public sealed class TrExtension : MarkupExtension
{
	[ConstructorArgument("key")]
	public string Key { get; set; } = string.Empty;


	public TrExtension()
	{
	}

	public TrExtension(string key)
	{
		Key = key;
	}

	public override object ProvideValue(IServiceProvider serviceProvider)
	{
		// With a single language the text never changes, so skip the binding entirely.
		if (Strings.Languages.Count == 1)
		{
			return Loc.T(Key);
		}
		return new Binding("[" + Key + "]")
		{
			Source = Loc.Instance,
			Mode = BindingMode.OneWay
		}.ProvideValue(serviceProvider);
	}
}
