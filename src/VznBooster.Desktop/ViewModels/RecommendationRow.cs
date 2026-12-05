using System.Windows.Input;
using VznBooster.Desktop.Localization;

namespace VznBooster.Desktop.ViewModels;

public sealed record RecommendationRow(string Title, string Evidence, string Action, string Benefit, string Risk, string AdminText, string? TargetSection, ICommand? GoCommand)
{
	public bool HasTarget => GoCommand != null;

	public string TargetLabel
	{
		get
		{
			if (TargetSection != null)
			{
				return Loc.T("Home.Open", Loc.Has("Nav." + TargetSection) ? Loc.T("Nav." + TargetSection) : TargetSection);
			}
			return string.Empty;
		}
	}
}
