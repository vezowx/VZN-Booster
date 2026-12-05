using System.Windows.Input;

namespace VznBooster.Desktop.ViewModels;

public sealed record FixOption(string Id, string Name, string Description, string Warning, string RiskText, ICommand Command);
