using System;
using VznBooster.Core.Gaming;
using VznBooster.Desktop.Mvvm;

namespace VznBooster.Desktop.ViewModels;

public sealed class GameServiceCardViewModel : ObservableObject
{
	private string _stateText = "Consultando…";

	public GameServiceDefinition Definition { get; }

	public string Name => Definition.DisplayName;

	public string Description => Definition.Description;

	public string SideEffect => Definition.SideEffect;

	public string StateText
	{
		get
		{
			return _stateText;
		}
		private set
		{
			SetProperty(ref _stateText, value, "StateText");
		}
	}

	public AsyncRelayCommand StopCommand { get; }

	public AsyncRelayCommand StartCommand { get; }

	public GameServiceCardViewModel(GameServiceDefinition definition, TweakerViewModel owner, Action<Exception> onError) : base()
	{
		TweakerViewModel owner2 = owner;
		GameServiceCardViewModel card = this;
		Definition = definition;
		StopCommand = new AsyncRelayCommand(() => owner2.ChangeServiceAsync(card, start: false), onError, () => !owner2.IsBusy);
		StartCommand = new AsyncRelayCommand(() => owner2.ChangeServiceAsync(card, start: true), onError, () => !owner2.IsBusy);
	}

	public void ApplyState(GameServiceState state)
	{
		StateText = state switch
		{
			GameServiceState.Running => "Em execução", 
			GameServiceState.Stopped => "Parado", 
			_ => "Estado indisponível", 
		};
	}
}
