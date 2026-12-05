using System;
using System.Windows;
using System.Windows.Controls;
using VznBooster.Desktop.ViewModels;

namespace VznBooster.Desktop.Views;

public partial class ConfirmDialog : Window
{
	public ConfirmDialog(ConfirmRequest request)
	{
		InitializeComponent();
		base.DataContext = request;
		ConfirmButton.Content = request.ConfirmLabel;
		ConfirmButton.IsEnabled = !request.HasAcknowledge;
	}

	private void OnAckChanged(object sender, RoutedEventArgs e)
	{
		ConfirmButton.IsEnabled = AckBox.IsChecked.GetValueOrDefault();
	}

	private void OnConfirm(object sender, RoutedEventArgs e)
	{
		base.DialogResult = true;
	}

	private void OnCancel(object sender, RoutedEventArgs e)
	{
		base.DialogResult = false;
	}

}
