using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace VznBooster.Core.Commands;

public sealed class ProcessCommandRunner : ICommandRunner
{
	public async Task<CommandResult> RunAsync(string fileName, IReadOnlyList<string> arguments, TimeSpan timeout, CancellationToken ct)
	{
		ArgumentException.ThrowIfNullOrWhiteSpace(fileName, "fileName");
		ArgumentNullException.ThrowIfNull(arguments, "arguments");
		ProcessStartInfo processStartInfo = new ProcessStartInfo(Path.IsPathRooted(fileName) ? fileName : Path.Combine(Environment.SystemDirectory, fileName))
		{
			RedirectStandardOutput = true,
			RedirectStandardError = true,
			UseShellExecute = false,
			CreateNoWindow = true
		};
		Encoding encoding = OemEncoding();
		if (encoding != null)
		{
			processStartInfo.StandardOutputEncoding = encoding;
			processStartInfo.StandardErrorEncoding = encoding;
		}
		foreach (string argument in arguments)
		{
			processStartInfo.ArgumentList.Add(argument);
		}
		Stopwatch sw = Stopwatch.StartNew();
		using Process process = new Process
		{
			StartInfo = processStartInfo
		};
		process.Start();
		Task<string> outTask = process.StandardOutput.ReadToEndAsync();
		Task<string> errTask = process.StandardError.ReadToEndAsync();
		using CancellationTokenSource cts = CancellationTokenSource.CreateLinkedTokenSource(ct);
		cts.CancelAfter(timeout);
		bool timedOut = false;
		try
		{
			await process.WaitForExitAsync(cts.Token).ConfigureAwait(continueOnCapturedContext: false);
		}
		catch (OperationCanceledException)
		{
			try
			{
				process.Kill(entireProcessTree: true);
			}
			catch (InvalidOperationException)
			{
			}
			await process.WaitForExitAsync(CancellationToken.None).ConfigureAwait(continueOnCapturedContext: false);
			if (ct.IsCancellationRequested)
			{
				throw;
			}
			timedOut = true;
		}
		string stdout = (await outTask.ConfigureAwait(continueOnCapturedContext: false)).Replace("\0", string.Empty);
		string stdErr = (await errTask.ConfigureAwait(continueOnCapturedContext: false)).Replace("\0", string.Empty);
		sw.Stop();
		return new CommandResult(timedOut ? (-1) : process.ExitCode, stdout, stdErr, sw.Elapsed, timedOut);
	}

	private static Encoding? OemEncoding()
	{
		try
		{
			Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
			int oEMCodePage = CultureInfo.CurrentCulture.TextInfo.OEMCodePage;
			return (oEMCodePage > 0) ? Encoding.GetEncoding(oEMCodePage) : null;
		}
		catch (ArgumentException)
		{
			return null;
		}
	}
}
