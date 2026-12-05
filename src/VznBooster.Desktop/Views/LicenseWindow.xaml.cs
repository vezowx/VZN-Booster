using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using VznBooster.Desktop.Localization;
using VznBooster.Desktop.Services;

namespace VznBooster.Desktop.Views;

public partial class LicenseWindow : Window
{
	private readonly LicenseService _license;

	public LicenseWindow(LicenseService license, string? chave, string? aviso)
	{
		InitializeComponent();
		_license = license;
		KeyBox.Text = chave ?? "";
		SetStatus(aviso ?? "", erro: true);
		base.Loaded += delegate
		{
			KeyBox.Focus();
			KeyBox.CaretIndex = KeyBox.Text.Length;
		};
	}

	private void TitleBar_MouseDown(object sender, MouseButtonEventArgs e)
	{
		if (e.ChangedButton == MouseButton.Left && e.ButtonState == MouseButtonState.Pressed)
		{
			DragMove();
		}
	}

	private void Close_Click(object sender, RoutedEventArgs e)
	{
		Close();
	}

	private void SetStatus(string texto, bool erro)
	{
		StatusText.Text = texto;
		StatusText.Foreground = (Brush)FindResource(erro ? "ErrorBrush" : "MutedBrush");
	}

	private async void Ativar_Click(object sender, RoutedEventArgs e)
	{
		string text = KeyBox.Text.Trim();
		if (text.Length == 0)
		{
			SetStatus(Loc.T("Lic.EnterKey"), erro: true);
			return;
		}
		EnterButton.IsEnabled = false;
		SetStatus(Loc.T("Lic.Checking"), erro: false);
		try
		{
			var (flag, texto) = await _license.LoginAsync(text, (string motivo) => MessageBox.Show(this, motivo + "\n\n" + Loc.T("Lic.MoveQuestion"), "VZN Booster", MessageBoxButton.YesNo, MessageBoxImage.Question) == MessageBoxResult.Yes);
			if (flag)
			{
				base.DialogResult = true;
			}
			else
			{
				SetStatus(texto, erro: true);
			}
		}
		catch (Exception)
		{
			SetStatus(Loc.T("Lic.NoConnection"), erro: true);
		}
		finally
		{
			EnterButton.IsEnabled = true;
		}
	}

}
