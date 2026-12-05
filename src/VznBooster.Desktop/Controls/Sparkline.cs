using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Media;

namespace VznBooster.Desktop.Controls;

public sealed class Sparkline : FrameworkElement
{
	public static readonly DependencyProperty ValuesProperty = DependencyProperty.Register("Values", typeof(IReadOnlyList<double>), typeof(Sparkline), new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsRender));

	public static readonly DependencyProperty StrokeProperty = DependencyProperty.Register("Stroke", typeof(Brush), typeof(Sparkline), new FrameworkPropertyMetadata(Brushes.DeepSkyBlue, FrameworkPropertyMetadataOptions.AffectsRender));

	public static readonly DependencyProperty MaximumProperty = DependencyProperty.Register("Maximum", typeof(double), typeof(Sparkline), new FrameworkPropertyMetadata(100.0, FrameworkPropertyMetadataOptions.AffectsRender));

	public static readonly DependencyProperty CapacityProperty = DependencyProperty.Register("Capacity", typeof(int), typeof(Sparkline), new FrameworkPropertyMetadata(60, FrameworkPropertyMetadataOptions.AffectsRender));

	public IReadOnlyList<double>? Values
	{
		get
		{
			return (IReadOnlyList<double>)GetValue(ValuesProperty);
		}
		set
		{
			SetValue(ValuesProperty, value);
		}
	}

	public Brush Stroke
	{
		get
		{
			return (Brush)GetValue(StrokeProperty);
		}
		set
		{
			SetValue(StrokeProperty, value);
		}
	}

	public double Maximum
	{
		get
		{
			return (double)GetValue(MaximumProperty);
		}
		set
		{
			SetValue(MaximumProperty, value);
		}
	}

	public int Capacity
	{
		get
		{
			return (int)GetValue(CapacityProperty);
		}
		set
		{
			SetValue(CapacityProperty, value);
		}
	}

	protected override void OnRender(DrawingContext dc)
	{
		double actualWidth = base.ActualWidth;
		double actualHeight = base.ActualHeight;
		if (actualWidth < 4.0 || actualHeight < 4.0)
		{
			return;
		}
		Pen pen = new Pen(new SolidColorBrush(Color.FromArgb(34, byte.MaxValue, byte.MaxValue, byte.MaxValue)), 1.0);
		pen.Freeze();
		for (int i = 1; i <= 3; i++)
		{
			double y = Math.Round(actualHeight * (double)i / 4.0) + 0.5;
			dc.DrawLine(pen, new Point(0.0, y), new Point(actualWidth, y));
		}
		IReadOnlyList<double> values = Values;
		if (values == null || values.Count < 2)
		{
			return;
		}
		double num = ((Maximum > 0.0) ? Maximum : 100.0);
		int num2 = Math.Max(2, Capacity);
		int num3 = Math.Min(values.Count, num2);
		int num4 = values.Count - num3;
		double num5 = actualWidth / (double)(num2 - 1);
		Point[] array = new Point[num3];
		for (int j = 0; j < num3; j++)
		{
			double x = actualWidth - (double)(num3 - 1 - j) * num5;
			double num6 = Math.Clamp(values[num4 + j] / num, 0.0, 1.0);
			array[j] = new Point(x, actualHeight - 2.0 - num6 * (actualHeight - 4.0));
		}
		if (Stroke is SolidColorBrush solidColorBrush)
		{
			StreamGeometry streamGeometry = new StreamGeometry();
			using (StreamGeometryContext streamGeometryContext = streamGeometry.Open())
			{
				streamGeometryContext.BeginFigure(new Point(array[0].X, actualHeight), isFilled: true, isClosed: true);
				Point[] array2 = array;
				foreach (Point point in array2)
				{
					streamGeometryContext.LineTo(point, isStroked: true, isSmoothJoin: false);
				}
				streamGeometryContext.LineTo(new Point(array[num3 - 1].X, actualHeight), isStroked: true, isSmoothJoin: false);
			}
			streamGeometry.Freeze();
			Color color = solidColorBrush.Color;
			LinearGradientBrush linearGradientBrush = new LinearGradientBrush(Color.FromArgb(80, color.R, color.G, color.B), Color.FromArgb(0, color.R, color.G, color.B), 90.0);
			linearGradientBrush.Freeze();
			dc.DrawGeometry(linearGradientBrush, null, streamGeometry);
		}
		StreamGeometry streamGeometry2 = new StreamGeometry();
		using (StreamGeometryContext streamGeometryContext2 = streamGeometry2.Open())
		{
			streamGeometryContext2.BeginFigure(array[0], isFilled: false, isClosed: false);
			for (int l = 1; l < num3; l++)
			{
				streamGeometryContext2.LineTo(array[l], isStroked: true, isSmoothJoin: true);
			}
		}
		streamGeometry2.Freeze();
		dc.DrawGeometry(null, new Pen(Stroke, 2.0)
		{
			LineJoin = PenLineJoin.Round
		}, streamGeometry2);
	}
}
