using System.Windows.Input;
using VznBooster.Core.Tweaker;

namespace VznBooster.Desktop.ViewModels;

public sealed record ProfileItem(TweakProfile Profile, ICommand SelectCommand)
{
	public string Name => Profile.Name;
}
