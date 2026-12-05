using System;
using System.ComponentModel;
using System.Diagnostics;

namespace VznBooster.Core.Monitoring;

public sealed class WindowsDiskActivitySource : IDiskActivitySource, IDisposable
{
	private PerformanceCounter? _busy;

	private PerformanceCounter? _read;

	private PerformanceCounter? _write;

	private bool _unavailable;

	public DiskActivitySnapshot? Read()
	{
		if (!OperatingSystem.IsWindows() || _unavailable)
		{
			return null;
		}
		try
		{
			if (_busy == null)
			{
				_busy = new PerformanceCounter("PhysicalDisk", "% Disk Time", "_Total", readOnly: true);
				_read = new PerformanceCounter("PhysicalDisk", "Disk Read Bytes/sec", "_Total", readOnly: true);
				_write = new PerformanceCounter("PhysicalDisk", "Disk Write Bytes/sec", "_Total", readOnly: true);
			}
			return new DiskActivitySnapshot(Math.Clamp(_busy.NextValue(), 0f, 100f), Math.Max(0f, _read.NextValue()), Math.Max(0f, _write.NextValue()));
		}
		catch (Exception ex) when (((ex is InvalidOperationException || ex is UnauthorizedAccessException || ex is Win32Exception || ex is PlatformNotSupportedException) ? 1 : 0) != 0)
		{
			_unavailable = true;
			Dispose();
			return null;
		}
	}

	public void Dispose()
	{
		_busy?.Dispose();
		_read?.Dispose();
		_write?.Dispose();
		_busy = null;
		_read = null;
		_write = null;
	}
}
