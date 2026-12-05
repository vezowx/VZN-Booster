using System.Windows.Input;

namespace VznBooster.Desktop.ViewModels;

public sealed record ToolItem(string Name, string Description, ICommand OpenCommand);
