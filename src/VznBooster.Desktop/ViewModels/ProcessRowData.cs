using System.Windows.Input;

namespace VznBooster.Desktop.ViewModels;

public sealed record ProcessRowData(int Pid, string Name, string KindText, string CpuText, string RamText, string PathText, ICommand? CloseCommand)
{
	public bool HasClose => CloseCommand != null;
}
