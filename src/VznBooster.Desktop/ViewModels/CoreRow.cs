using VznBooster.Desktop.Mvvm;

namespace VznBooster.Desktop.ViewModels;

public sealed class CoreRow : ObservableObject
{
	private double _percent;

	private string _text = "—";

	public string Name { get; }

	public double Percent
	{
		get
		{
			return _percent;
		}
		private set
		{
			SetProperty(ref _percent, value, "Percent");
		}
	}

	public string Text
	{
		get
		{
			return _text;
		}
		private set
		{
			SetProperty(ref _text, value, "Text");
		}
	}

	public CoreRow(string name)
	{
		Name = name;
	}

	public void Update(double? percent)
	{
		Percent = percent.GetValueOrDefault();
		object text;
		if (percent.HasValue)
		{
			double valueOrDefault = percent.GetValueOrDefault();
			text = $"{valueOrDefault:0}%";
		}
		else
		{
			text = "—";
		}
		Text = (string)text;
	}
}
