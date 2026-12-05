using System;
using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using VznBooster.Desktop.Localization;
using VznBooster.Desktop.ViewModels;

namespace VznBooster.Desktop;

public partial class MainWindow : Window
{
	private const double ExpandedWidth = 248.0;

	private const double CollapsedWidth = 78.0;

	private MainViewModel? _vm;

	public MainWindow()
	{
		InitializeComponent();
		Loc.LanguageChanged += UpdateMaximizeButton;
		base.Loaded += OnLoaded;
	}

	private void OnLoaded(object sender, RoutedEventArgs e)
	{
		UpdateMaximizeButton();
		_vm = base.DataContext as MainViewModel;
		if (_vm != null)
		{
			Sidebar.Width = (_vm.IsSidebarCollapsed ? 78.0 : 248.0);
			_vm.PropertyChanged += OnViewModelPropertyChanged;
		}
	}

	private void OnViewModelPropertyChanged(object? sender, PropertyChangedEventArgs e)
	{
		if (e.PropertyName == "IsSidebarCollapsed")
		{
			AnimateSidebar();
		}
		else if (e.PropertyName == "CurrentPage")
		{
			AnimatePage();
		}
	}

	private void AnimateSidebar()
	{
		if (_vm != null)
		{
			double num = (_vm.IsSidebarCollapsed ? 78.0 : 248.0);
			if (_vm.ReduceAnimations)
			{
				Sidebar.BeginAnimation(FrameworkElement.WidthProperty, null);
				Sidebar.Width = num;
			}
			else
			{
				Sidebar.BeginAnimation(FrameworkElement.WidthProperty, new DoubleAnimation(num, TimeSpan.FromMilliseconds(200.0))
				{
					EasingFunction = new CubicEase
					{
						EasingMode = EasingMode.EaseOut
					}
				});
			}
		}
	}

	private void AnimatePage()
	{
		if (_vm != null && !_vm.ReduceAnimations)
		{
			TimeSpan timeSpan = TimeSpan.FromMilliseconds(240.0);
			CubicEase easingFunction = new CubicEase
			{
				EasingMode = EasingMode.EaseOut
			};
			PageHost.BeginAnimation(UIElement.OpacityProperty, new DoubleAnimation(0.0, 1.0, timeSpan)
			{
				EasingFunction = easingFunction
			});
			PageTranslate.BeginAnimation(TranslateTransform.YProperty, new DoubleAnimation(14.0, 0.0, timeSpan)
			{
				EasingFunction = easingFunction
			});
		}
	}

	private void TitleBar_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
	{
		if (e.ClickCount == 2)
		{
			ToggleMaximize();
		}
		else if (e.ButtonState == MouseButtonState.Pressed)
		{
			DragMove();
		}
	}

	private void Minimize_Click(object sender, RoutedEventArgs e)
	{
		base.WindowState = WindowState.Minimized;
	}

	private void Maximize_Click(object sender, RoutedEventArgs e)
	{
		ToggleMaximize();
	}

	private void Close_Click(object sender, RoutedEventArgs e)
	{
		Close();
	}

	private void ToggleMaximize()
	{
		base.WindowState = ((base.WindowState != WindowState.Maximized) ? WindowState.Maximized : WindowState.Normal);
	}

	private void Window_StateChanged(object? sender, EventArgs e)
	{
		UpdateMaximizeButton();
	}

	private void UpdateMaximizeButton()
	{
		if (MaximizeButton != null)
		{
			bool flag = base.WindowState == WindowState.Maximized;
			MaximizeButton.Content = (flag ? "\ue923" : "\ue922");
			MaximizeButton.ToolTip = Loc.T(flag ? "Shell.Restore" : "Shell.Maximize");
		}
	}

}
