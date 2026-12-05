using System;
using System.Threading.Tasks;
using VznBooster.Core.Tweaker;
using VznBooster.Desktop.Mvvm;

namespace VznBooster.Desktop.ViewModels;

public sealed class TweakCardViewModel : ObservableObject
{
	private readonly TweakerViewModel _owner;

	private readonly Action<Exception> _onError;

	private bool _isSelected;

	private bool _isExpanded;

	private bool _isToggleProcessing;

	private bool? _pendingToggleState;

	private TweakStatus _status = TweakStatus.Unknown;

	private string _currentText = "Lendo estado atual…";

	private bool _isApplicable = true;

	private string? _notApplicableReason;

	private string? _activeBackupId;

	public TweakDefinition Definition { get; }

	public string Id => Definition.Id;

	public string Name => Definition.Name;

	public string Summary => Definition.Summary;

	public string Technical => Definition.Technical;

	public string Goal => Definition.Goal;

	public string ExpectedBenefit => Definition.ExpectedBenefit;

	public string UsefulWhen => Definition.UsefulWhen;

	public string SideEffects => Definition.SideEffects;

	public string? CompatibilityNote => Definition.CompatibilityNote;

	public bool HasCompatibilityNote => !string.IsNullOrWhiteSpace(Definition.CompatibilityNote);

	public string RiskKey => Definition.Risk.ToString();

	public string RiskText => Definition.Risk switch
	{
		TweakRisk.Low => "Risco baixo", 
		TweakRisk.Moderate => "Risco moderado", 
		_ => "Risco alto", 
	};

	public string BenefitText => Definition.BenefitKind switch
	{
		TweakBenefit.Measured => "verificado por medição", 
		TweakBenefit.Expected => "esperado, mas depende do cenário", 
		TweakBenefit.Visual => "principalmente visual ou comportamental", 
		_ => "não mensurável de forma confiável", 
	};

	public string RestartText => Definition.Restart switch
	{
		RestartRequirement.None => "Não exige reinício.", 
		RestartRequirement.SignOut => "Exige encerrar a sessão do Windows e entrar de novo.", 
		_ => "Exige reiniciar o computador.", 
	};

	public string AdminText
	{
		get
		{
			if (!Definition.NeedsAdmin)
			{
				return "Não requer administrador (altera apenas o seu usuário).";
			}
			return "Requer administrador.";
		}
	}

	public string ReversibleText => "Reversível: o valor anterior é salvo antes de aplicar e restaurado depois; se algo mudar nesse meio tempo, o aplicativo avisa antes de sobrescrever.";

	public string StatusKey => _status.ToString();

	public string StatusText
	{
		get
		{
			if (!_isApplicable)
			{
				return "Indisponível neste Windows";
			}
			return _status switch
			{
				TweakStatus.Applied => "Aplicado", 
				TweakStatus.Partial => "Parcialmente aplicado", 
				TweakStatus.NotApplied => "Não aplicado", 
				_ => "Estado desconhecido", 
			};
		}
	}

	public string CurrentText
	{
		get
		{
			return _currentText;
		}
		private set
		{
			SetProperty(ref _currentText, value, "CurrentText");
		}
	}

	public string? NotApplicableReason => _notApplicableReason;

	public bool HasNotApplicableReason
	{
		get
		{
			if (!_isApplicable)
			{
				return !string.IsNullOrWhiteSpace(_notApplicableReason);
			}
			return false;
		}
	}

	public bool CanApply
	{
		get
		{
			if (_isApplicable && _status != TweakStatus.Applied)
			{
				return _status != TweakStatus.Unknown;
			}
			return false;
		}
	}

	public bool HasActiveBackup => _activeBackupId != null;

	public bool CanRestore => HasActiveBackup;

	public string? ActiveBackupId => _activeBackupId;

	public bool IsToggleOn
	{
		get
		{
			bool? pendingToggleState = _pendingToggleState;
			if (pendingToggleState.HasValue)
			{
				return pendingToggleState.GetValueOrDefault();
			}
			TweakStatus status = _status;
			return (uint)(status - 1) <= 1u;
		}
		set
		{
			TweakStatus status = _status;
			bool flag = (uint)(status - 1) <= 1u;
			bool flag2 = flag;
			if (value == flag2 || _isToggleProcessing)
			{
				OnPropertyChanged("IsToggleOn");
				return;
			}
			_pendingToggleState = value;
			OnPropertyChanged("IsToggleOn");
			ToggleAsync(value);
		}
	}

	public bool IsToggleEnabled
	{
		get
		{
			if (!_isToggleProcessing && !_owner.IsBusy && _isApplicable && _status != TweakStatus.Unknown)
			{
				if (!IsToggleOn)
				{
					return CanApply;
				}
				return HasActiveBackup;
			}
			return false;
		}
	}

	public string RestoreHint
	{
		get
		{
			TweakStatus status = _status;
			bool flag = (uint)(status - 1) <= 1u;
			if (!flag || HasActiveBackup)
			{
				return string.Empty;
			}
			return "Este ajuste está em vigor, mas não há backup do VZN Booster para ele (aplicado fora do aplicativo ou backup removido). Não é possível reverter com segurança por aqui.";
		}
	}

	public bool HasRestoreHint => RestoreHint.Length > 0;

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

	public bool IsExpanded
	{
		get
		{
			return _isExpanded;
		}
		set
		{
			SetProperty(ref _isExpanded, value, "IsExpanded");
		}
	}

	public RelayCommand ToggleDetailsCommand { get; }

	public TweakCardViewModel(TweakDefinition definition, TweakerViewModel owner, Action<Exception> onError)
	{
		Definition = definition;
		_owner = owner;
		_onError = onError;
		ToggleDetailsCommand = new RelayCommand(delegate
		{
			IsExpanded = !IsExpanded;
		});
	}

	private async Task ToggleAsync(bool enabled)
	{
		if (_isToggleProcessing || _owner.IsBusy)
		{
			_pendingToggleState = null;
			OnPropertyChanged("IsToggleOn");
			OnPropertyChanged("IsToggleEnabled");
			return;
		}
		_isToggleProcessing = true;
		OnPropertyChanged("IsToggleEnabled");
		try
		{
			if (enabled)
			{
				if (CanApply)
				{
					await _owner.ApplyOneAsync(this);
				}
			}
			else if (ActiveBackupId != null)
			{
				await _owner.RestoreOneAsync(this);
			}
		}
		catch (Exception obj)
		{
			_onError(obj);
		}
		finally
		{
			_pendingToggleState = null;
			_isToggleProcessing = false;
			OnPropertyChanged("IsToggleOn");
			OnPropertyChanged("IsToggleEnabled");
		}
	}

	public void NotifyToggleAvailability()
	{
		OnPropertyChanged("IsToggleEnabled");
	}

	public void ApplyState(TweakState state, string? activeBackupId)
	{
		_status = state.Status;
		_isApplicable = state.Applicable;
		_notApplicableReason = state.NotApplicableReason;
		_activeBackupId = activeBackupId;
		CurrentText = "Estado atual: " + string.Join("  •  ", state.CurrentValues);
		string[] array = new string[12]
		{
			"StatusKey", "StatusText", "NotApplicableReason", "HasNotApplicableReason", "CanApply", "HasActiveBackup", "CanRestore", "ActiveBackupId", "RestoreHint", "HasRestoreHint",
			"IsToggleOn", "IsToggleEnabled"
		};
		foreach (string name in array)
		{
			OnPropertyChanged(name);
		}
	}
}
