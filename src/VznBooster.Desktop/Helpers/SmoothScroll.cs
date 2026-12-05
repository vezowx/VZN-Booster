using System;
using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Threading;

namespace VznBooster.Desktop.Helpers;

public static class SmoothScroll
{
	private sealed class State
	{
		public readonly DispatcherTimer Timer = new DispatcherTimer
		{
			Interval = TimeSpan.FromMilliseconds(16.0)
		};

		public double Target;
	}

	private static readonly ConditionalWeakTable<ScrollViewer, State> States = new ConditionalWeakTable<ScrollViewer, State>();

	public static readonly DependencyProperty IsEnabledProperty = DependencyProperty.RegisterAttached("IsEnabled", typeof(bool), typeof(SmoothScroll), new FrameworkPropertyMetadata(false, FrameworkPropertyMetadataOptions.Inherits, OnEnabledChanged));

	public static void SetIsEnabled(DependencyObject element, bool value)
	{
		element.SetValue(IsEnabledProperty, value);
	}

	public static bool GetIsEnabled(DependencyObject element)
	{
		return (bool)element.GetValue(IsEnabledProperty);
	}

	private static void OnEnabledChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
	{
		if (d is ScrollViewer scrollViewer)
		{
			scrollViewer.Loaded -= OnLoaded;
			scrollViewer.Loaded += OnLoaded;
			Attach(scrollViewer, (bool)e.NewValue);
		}
	}

	private static void OnLoaded(object sender, RoutedEventArgs e)
	{
		if (sender is ScrollViewer scrollViewer)
		{
			Attach(scrollViewer, GetIsEnabled(scrollViewer));
		}
	}

	private static void Attach(ScrollViewer viewer, bool enabled)
	{
		viewer.RemoveHandler(Mouse.MouseWheelEvent, new MouseWheelEventHandler(OnMouseWheel));
		State value;
		if (enabled)
		{
			viewer.AddHandler(Mouse.MouseWheelEvent, new MouseWheelEventHandler(OnMouseWheel), handledEventsToo: true);
		}
		else if (States.TryGetValue(viewer, out value))
		{
			value.Timer.Stop();
		}
	}

	private static void OnMouseWheel(object sender, MouseWheelEventArgs e)
	{
		if (sender is ScrollViewer { ScrollableHeight: 0 } scrollViewer)
		{
			State orCreateValue = States.GetOrCreateValue(scrollViewer);
			if (!orCreateValue.Timer.IsEnabled)
			{
				orCreateValue.Timer.Tick -= Tick;
				orCreateValue.Timer.Tick += Tick;
			}
			double num = (double)e.Delta / 120.0 * (double)Math.Max(1, SystemParameters.WheelScrollLines) * 34.0;
			double num2 = (orCreateValue.Timer.IsEnabled ? orCreateValue.Target : scrollViewer.VerticalOffset);
			orCreateValue.Target = Math.Clamp(num2 - num, 0.0, scrollViewer.ScrollableHeight);
			orCreateValue.Timer.Tag = scrollViewer;
			orCreateValue.Timer.Start();
			e.Handled = true;
		}
	}

	private static void Tick(object? sender, EventArgs e)
	{
		if (!(sender is DispatcherTimer dispatcherTimer))
		{
			return;
		}
		if (!(dispatcherTimer.Tag is ScrollViewer scrollViewer))
		{
			dispatcherTimer.Stop();
			return;
		}
		if (!States.TryGetValue(scrollViewer, out State value))
		{
			dispatcherTimer.Stop();
			return;
		}
		double verticalOffset = scrollViewer.VerticalOffset;
		double num = value.Target - verticalOffset;
		if (Math.Abs(num) < 0.5)
		{
			scrollViewer.ScrollToVerticalOffset(value.Target);
			dispatcherTimer.Stop();
		}
		else
		{
			scrollViewer.ScrollToVerticalOffset(verticalOffset + num * 0.22);
		}
	}
}
