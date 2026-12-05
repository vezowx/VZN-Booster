using System.Collections.Generic;
using VznBooster.Core.Cleaning;
using VznBooster.Desktop.Helpers;
using VznBooster.Desktop.Mvvm;

namespace VznBooster.Desktop.ViewModels;

public sealed class CleanCategoryRow : ObservableObject
{
	private bool _isSelected;

	private string _resultText = "Não analisada";

	private string _sizeText = string.Empty;

	public CleanCategory Category { get; }

	public string Name => Category.Name;

	public string Description => Category.Description;

	public string Notes { get; }

	public bool HasNotes => Notes.Length > 0;

	public string? Warning => Category.Warning;

	public bool HasWarning => !string.IsNullOrWhiteSpace(Category.Warning);

	public string RiskKey => Category.Risk.ToString();

	public string RiskText => Category.Risk switch
	{
		CleanRisk.Low => "Risco baixo", 
		CleanRisk.Moderate => "Risco moderado", 
		_ => "Avançado", 
	};

	public int ItemCount { get; private set; }

	public long TotalBytes { get; private set; }

	public bool Scanned { get; private set; }

	public bool IsSelected
	{
		get
		{
			return _isSelected;
		}
		set
		{
			SetProperty(ref _isSelected, value, "IsSelected");
		}
	}

	public string ResultText
	{
		get
		{
			return _resultText;
		}
		private set
		{
			SetProperty(ref _resultText, value, "ResultText");
		}
	}

	public string SizeText
	{
		get
		{
			return _sizeText;
		}
		private set
		{
			SetProperty(ref _sizeText, value, "SizeText");
		}
	}

	public CleanCategoryRow(CleanCategory category)
	{
		Category = category;
		_isSelected = category.SelectedByDefault;
		List<string> list = new List<string>();
		if (category.NeedsAdmin)
		{
			list.Add("Pode exigir administrador; itens protegidos serão ignorados.");
		}
		if (category.NeedsAppClosed && category.AppHint != null)
		{
			list.Add(category.AppHint);
		}
		Notes = string.Join(" ", list);
	}

	public void MarkWaiting()
	{
		ResultText = "Aguardando…";
		SizeText = string.Empty;
	}

	public void ApplyScan(CategoryScanResult r)
	{
		Scanned = true;
		ItemCount = r.ItemCount;
		TotalBytes = r.TotalBytes;
		if (!r.RootsFound)
		{
			ResultText = "Não encontrada";
			SizeText = string.Empty;
			return;
		}
		ResultText = $"{r.ItemCount} item(ns)" + ((r.SkippedCount > 0) ? $" — {r.SkippedCount} não puderam ser lidos" : "");
		SizeText = ByteFormatter.Format(r.TotalBytes) + " (estimativa)";
	}

	public void ResetScan(string message)
	{
		Scanned = false;
		ItemCount = 0;
		TotalBytes = 0L;
		ResultText = message;
		SizeText = string.Empty;
	}
}
