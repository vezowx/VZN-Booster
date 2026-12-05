using System;
using System.Threading;
using System.Threading.Tasks;
using VznBooster.Core.Monitoring;
using VznBooster.Desktop.Mvvm;

namespace VznBooster.Desktop.ViewModels;

public abstract class PageViewModel : ObservableObject
{
	public string Title { get; }

	protected AppServices Services { get; }

	protected PageViewModel(string title, AppServices services)
	{
		Title = title;
		Services = services;
	}

	public virtual void OnActivated()
	{
	}

	public virtual void OnDeactivated()
	{
	}

	/// <summary>The monitoring interval from Settings, never below <paramref name="floor"/>.</summary>
	protected TimeSpan MonitorInterval(TimeSpan floor = default)
	{
		var interval = TimeSpan.FromMilliseconds(Services.Settings.Current.MonitorIntervalMs);
		return interval < floor ? floor : interval;
	}

	/// <summary>
	/// Creates a sampling loop that follows the monitoring interval setting live.
	/// Failures go to the error log once per streak and the loop backs off instead of stopping.
	/// </summary>
	protected SamplingLoop CreateMonitorLoop(Func<CancellationToken, Task> sample, TimeSpan floor = default)
	{
		var loop = new SamplingLoop(sample, () => MonitorInterval(floor), Services.ReportBackgroundError);
		int last = Services.Settings.Current.MonitorIntervalMs;
		Services.Settings.Changed += () =>
		{
			int now = Services.Settings.Current.MonitorIntervalMs;
			if (now != last)
			{
				last = now;
				loop.Reschedule();
			}
		};
		return loop;
	}
}
