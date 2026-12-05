using System;
using System.Threading;
using System.Threading.Tasks;

namespace VznBooster.Core.Monitoring;

/// <summary>
/// Runs a sampling callback on a fixed cadence without overlap.
/// The next delay starts only after the previous sample completes, so a slow sample never stacks up.
/// The interval is read before every delay, so a settings change applies on the next cycle.
/// After a failure the loop backs off and keeps going instead of stopping for good.
/// Only the first failure of a streak is reported, so a broken sensor does not flood the log.
/// Continuations run on the caller's synchronization context, so a loop started on the UI thread
/// updates bound properties on the UI thread.
/// </summary>
public sealed class SamplingLoop : IAsyncDisposable
{
	public static readonly TimeSpan MaxBackoff = TimeSpan.FromSeconds(30);

	private readonly Func<CancellationToken, Task> _sample;
	private readonly Func<TimeSpan> _interval;
	private readonly Action<Exception>? _onError;
	private readonly TimeProvider _time;

	private CancellationTokenSource? _cts;
	private Task _running = Task.CompletedTask;
	private CancellationTokenSource? _delayCts;

	public int ConsecutiveFailures { get; private set; }

	public bool IsRunning => _cts is not null;

	public SamplingLoop(Func<CancellationToken, Task> sample, Func<TimeSpan> interval, Action<Exception>? onError = null, TimeProvider? time = null)
	{
		_sample = sample ?? throw new ArgumentNullException(nameof(sample));
		_interval = interval ?? throw new ArgumentNullException(nameof(interval));
		_onError = onError;
		_time = time ?? TimeProvider.System;
	}

	/// <summary>Starts the loop. The first sample runs at once. Calling Start on a running loop does nothing.</summary>
	public void Start()
	{
		if (_cts is not null)
		{
			return;
		}
		var cts = new CancellationTokenSource();
		_cts = cts;
		ConsecutiveFailures = 0;
		_running = RunAsync(_running, cts.Token);
	}

	/// <summary>Stops the loop and waits for the sample in flight, so callers can dispose what it uses.</summary>
	public async Task StopAsync()
	{
		var cts = _cts;
		if (cts is null)
		{
			await _running.ConfigureAwait(true);
			return;
		}
		_cts = null;
		cts.Cancel();
		try
		{
			await _running.ConfigureAwait(true);
		}
		finally
		{
			cts.Dispose();
		}
	}

	/// <summary>
	/// Cuts the current wait short so the next sample runs now and the new interval applies at once.
	/// Use it when the interval setting changes. Does nothing while a sample is running.
	/// </summary>
	public void Reschedule()
	{
		try
		{
			_delayCts?.Cancel();
		}
		catch (ObjectDisposedException)
		{
		}
	}

	public ValueTask DisposeAsync() => new(StopAsync());

	/// <summary>The delay before the next sample, given the base interval and the failure streak.</summary>
	public static TimeSpan NextDelay(TimeSpan interval, int consecutiveFailures)
	{
		if (interval <= TimeSpan.Zero)
		{
			interval = TimeSpan.FromMilliseconds(250);
		}
		if (consecutiveFailures <= 0)
		{
			return interval;
		}
		// Doubles per failure: 2x, 4x, 8x ... capped at MaxBackoff.
		int shift = Math.Min(consecutiveFailures, 8);
		double ms = interval.TotalMilliseconds * (1 << shift);
		return TimeSpan.FromMilliseconds(Math.Min(ms, Math.Max(MaxBackoff.TotalMilliseconds, interval.TotalMilliseconds)));
	}

	private async Task RunAsync(Task previous, CancellationToken ct)
	{
		// A quick Stop then Start must not run two loops at once.
		try
		{
			await previous.ConfigureAwait(true);
		}
		catch
		{
		}
		while (!ct.IsCancellationRequested)
		{
			try
			{
				await _sample(ct).ConfigureAwait(true);
				ConsecutiveFailures = 0;
			}
			catch (OperationCanceledException) when (ct.IsCancellationRequested)
			{
				return;
			}
			catch (Exception ex)
			{
				ConsecutiveFailures++;
				if (ConsecutiveFailures == 1)
				{
					try
					{
						_onError?.Invoke(ex);
					}
					catch
					{
					}
				}
			}
			using var delayCts = CancellationTokenSource.CreateLinkedTokenSource(ct);
			_delayCts = delayCts;
			try
			{
				await Task.Delay(NextDelay(_interval(), ConsecutiveFailures), _time, delayCts.Token).ConfigureAwait(true);
			}
			catch (OperationCanceledException) when (ct.IsCancellationRequested)
			{
				return;
			}
			catch (OperationCanceledException)
			{
				// Rescheduled: sample now.
			}
			finally
			{
				_delayCts = null;
			}
		}
	}
}
