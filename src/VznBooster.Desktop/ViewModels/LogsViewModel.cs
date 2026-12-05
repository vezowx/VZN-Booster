using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Input;
using Microsoft.Win32;
using VznBooster.Core.Logging;
using VznBooster.Core.Privacy;
using VznBooster.Desktop.Mvvm;

namespace VznBooster.Desktop.ViewModels;

public sealed class LogsViewModel : PageViewModel
{
	private const int MaxRows = 300;

	private List<OperationLogEntry> _entries = new List<OperationLogEntry>();

	private List<OperationLogEntry> _filtered = new List<OperationLogEntry>();

	private string _searchText = string.Empty;

	private string _info = "Carregando…";

	private bool _includePersonal;

	private OperationResult? _result;

	private string? _category;

	private TimeSpan? _period;

	public SensitiveField PathsField { get; }

	public ObservableCollection<LogRowViewModel> Rows { get; } = new ObservableCollection<LogRowViewModel>();


	public ObservableCollection<FilterOption<OperationResult?>> ResultOptions { get; } = new ObservableCollection<FilterOption<OperationResult?>>();


	public ObservableCollection<FilterOption<TimeSpan?>> PeriodOptions { get; } = new ObservableCollection<FilterOption<TimeSpan?>>();


	public ObservableCollection<FilterOption<string?>> CategoryOptions { get; } = new ObservableCollection<FilterOption<string>>();


	public AsyncRelayCommand RefreshCommand { get; }

	public AsyncRelayCommand ExportTextCommand { get; }

	public AsyncRelayCommand ExportJsonCommand { get; }

	public string Info
	{
		get
		{
			return _info;
		}
		private set
		{
			SetProperty(ref _info, value, "Info");
		}
	}

	public bool IncludePersonal
	{
		get
		{
			return _includePersonal;
		}
		set
		{
			SetProperty(ref _includePersonal, value, "IncludePersonal");
		}
	}

	public string SearchText
	{
		get
		{
			return _searchText;
		}
		set
		{
			if (SetProperty(ref _searchText, value, "SearchText"))
			{
				ApplyFilter();
			}
		}
	}

	public LogsViewModel(AppServices services)
		: base("Logs", services)
	{
		PathsField = new SensitiveField(services.Privacy, SensitiveCategory.FilePath, () => (string?)null);
		services.Privacy.Changed += delegate
		{
			foreach (LogRowViewModel row in Rows)
			{
				row.RefreshText();
			}
		};
		ResultOptions.Add(new FilterOption<OperationResult?>("Todos", null, delegate(FilterOption<OperationResult?> o)
		{
			Pick(ResultOptions, o, delegate(OperationResult? v)
			{
				_result = v;
			});
		}, selected: true));
		ResultOptions.Add(new FilterOption<OperationResult?>("Sucesso", OperationResult.Success, delegate(FilterOption<OperationResult?> o)
		{
			Pick(ResultOptions, o, delegate(OperationResult? v)
			{
				_result = v;
			});
		}));
		ResultOptions.Add(new FilterOption<OperationResult?>("Falhou", OperationResult.Failed, delegate(FilterOption<OperationResult?> o)
		{
			Pick(ResultOptions, o, delegate(OperationResult? v)
			{
				_result = v;
			});
		}));
		ResultOptions.Add(new FilterOption<OperationResult?>("Recusada", OperationResult.Refused, delegate(FilterOption<OperationResult?> o)
		{
			Pick(ResultOptions, o, delegate(OperationResult? v)
			{
				_result = v;
			});
		}));
		ResultOptions.Add(new FilterOption<OperationResult?>("Cancelada", OperationResult.Cancelled, delegate(FilterOption<OperationResult?> o)
		{
			Pick(ResultOptions, o, delegate(OperationResult? v)
			{
				_result = v;
			});
		}));
		PeriodOptions.Add(new FilterOption<TimeSpan?>("Todo o período", null, delegate(FilterOption<TimeSpan?> o)
		{
			Pick(PeriodOptions, o, delegate(TimeSpan? v)
			{
				_period = v;
			});
		}, selected: true));
		PeriodOptions.Add(new FilterOption<TimeSpan?>("Últimas 24 h", TimeSpan.FromHours(24.0), delegate(FilterOption<TimeSpan?> o)
		{
			Pick(PeriodOptions, o, delegate(TimeSpan? v)
			{
				_period = v;
			});
		}));
		PeriodOptions.Add(new FilterOption<TimeSpan?>("Últimos 7 dias", TimeSpan.FromDays(7.0), delegate(FilterOption<TimeSpan?> o)
		{
			Pick(PeriodOptions, o, delegate(TimeSpan? v)
			{
				_period = v;
			});
		}));
		PeriodOptions.Add(new FilterOption<TimeSpan?>("Últimos 30 dias", TimeSpan.FromDays(30.0), delegate(FilterOption<TimeSpan?> o)
		{
			Pick(PeriodOptions, o, delegate(TimeSpan? v)
			{
				_period = v;
			});
		}));
		RefreshCommand = new AsyncRelayCommand(RefreshAsync, services.ReportError);
		ExportTextCommand = new AsyncRelayCommand(() => ExportAsync(json: false), services.ReportError, () => _filtered.Count > 0);
		ExportJsonCommand = new AsyncRelayCommand(() => ExportAsync(json: true), services.ReportError, () => _filtered.Count > 0);
	}

	public override void OnActivated()
	{
		RefreshCommand.Execute(null);
	}

	private void Pick<T>(IEnumerable<FilterOption<T>> group, FilterOption<T> chosen, Action<T> assign)
	{
		foreach (FilterOption<T> item in group)
		{
			if (item != chosen)
			{
				item.IsSelected = false;
			}
		}
		assign(chosen.Value);
		ApplyFilter();
	}

	private async Task RefreshAsync()
	{
		_entries = (await base.Services.Log.ReadAllAsync()).OrderByDescending((OperationLogEntry e) => e.TimestampUtc).ToList();
		List<string> list = _entries.Select((OperationLogEntry e) => e.Category).Distinct<string>(StringComparer.OrdinalIgnoreCase).OrderBy<string, string>((string c) => c, StringComparer.OrdinalIgnoreCase)
			.ToList();
		if (_category != null && !list.Contains<string>(_category, StringComparer.OrdinalIgnoreCase))
		{
			_category = null;
		}
		CategoryOptions.Clear();
		CategoryOptions.Add(new FilterOption<string>("Todas", null, delegate(FilterOption<string?> o)
		{
			Pick<string>(CategoryOptions, o, delegate(string v)
			{
				_category = v;
			});
		}, _category == null));
		foreach (string item in list)
		{
			CategoryOptions.Add(new FilterOption<string>(item, item, delegate(FilterOption<string?> o)
			{
				Pick<string>(CategoryOptions, o, delegate(string v)
				{
					_category = v;
				});
			}, string.Equals(item, _category, StringComparison.OrdinalIgnoreCase)));
		}
		ApplyFilter();
	}

	private LogFilter CurrentFilter()
	{
		string searchText = SearchText;
		OperationResult? result = _result;
		string? category = _category;
		TimeSpan? period = _period;
		DateTimeOffset? sinceUtc;
		if (period.HasValue)
		{
			TimeSpan valueOrDefault = period.GetValueOrDefault();
			sinceUtc = DateTimeOffset.UtcNow - valueOrDefault;
		}
		else
		{
			sinceUtc = null;
		}
		return new LogFilter(searchText, result, category, sinceUtc);
	}

	private void ApplyFilter()
	{
		_filtered = CurrentFilter().Apply(_entries).ToList();
		Rows.Clear();
		foreach (OperationLogEntry item in _filtered.Take(300))
		{
			Rows.Add(new LogRowViewModel(item, (string s) => base.Services.Privacy.Display(SensitiveCategory.FilePath, s)));
		}
		Info = ((_entries.Count == 0) ? "Nenhuma operação registrada ainda." : $"{_filtered.Count} de {_entries.Count} registro(s) atendem aos filtros; exibindo {Rows.Count} (máximo de {300} mais recentes). A exportação inclui todos os {_filtered.Count}.");
		CommandManager.InvalidateRequerySuggested();
	}

	private async Task ExportAsync(bool json)
	{
		if (_filtered.Count == 0)
		{
			return;
		}
		if (IncludePersonal)
		{
			ConfirmRequest arg = new ConfirmRequest("Exportar logs", "Incluir dados pessoais na exportação?", new string[3] { "O arquivo conterá o nome do usuário em caminhos e o nome do computador, quando aparecerem nos registros.", "Endereços IP, MAC e segredos já são ocultados na gravação e continuarão ocultos.", "Para uma exportação sem dados pessoais, cancele e desmarque a opção." }, "Incluir e exportar");
			if (!base.Services.Confirm(arg))
			{
				return;
			}
		}
		SaveFileDialog saveFileDialog = new SaveFileDialog
		{
			Title = "Exportar logs",
			Filter = (json ? "JSON (*.json)|*.json" : "Texto (*.txt)|*.txt"),
			FileName = (json ? "VZN-Booster-logs.json" : "VZN-Booster-logs.txt")
		};
		if (saveFileDialog.ShowDialog().GetValueOrDefault())
		{
			DateTimeOffset now = DateTimeOffset.Now;
			string contents = (json ? LogExporter.ToJson(_filtered, now, IncludePersonal, Environment.UserName, Environment.MachineName) : LogExporter.ToText(_filtered, now, IncludePersonal, Environment.UserName, Environment.MachineName));
			await File.WriteAllTextAsync(saveFileDialog.FileName, contents, new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
			base.Services.SetStatus(IncludePersonal ? $"{_filtered.Count} registro(s) exportados, incluindo dados pessoais por sua escolha." : $"{_filtered.Count} registro(s) exportados sem dados pessoais.");
		}
	}
}
