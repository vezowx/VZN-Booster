using System.Collections.Generic;

namespace VznBooster.Desktop.ViewModels;

public sealed record ConfirmRequest(string Title, string Heading, IReadOnlyList<string> Lines, string ConfirmLabel, string? AcknowledgeText = null)
{
	public bool HasAcknowledge => AcknowledgeText != null;
}
