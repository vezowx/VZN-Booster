using System.Collections.Generic;
using VznBooster.Core.Networking;

namespace VznBooster.Desktop.ViewModels;

public sealed class FindingRow
{
	public string Title { get; }

	public string Evidence { get; }

	public string SeverityKey { get; }

	public string SeverityText { get; }

	public IReadOnlyList<FixOption> Fixes { get; }

	public bool HasFixes => Fixes.Count > 0;

	public FindingRow(NetworkFinding finding, IReadOnlyList<FixOption> fixes)
	{
		Title = finding.Title;
		Evidence = finding.Evidence;
		SeverityKey = finding.Severity.ToString();
		SeverityText = finding.Severity switch
		{
			FindingSeverity.Problem => "Problema", 
			FindingSeverity.Warning => "Atenção", 
			_ => "Informativo", 
		};
		Fixes = fixes;
	}
}
