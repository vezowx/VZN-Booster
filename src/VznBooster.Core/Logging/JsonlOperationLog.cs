using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading;
using System.Threading.Tasks;

namespace VznBooster.Core.Logging;

public sealed class JsonlOperationLog : IOperationLog
{
	private static readonly JsonSerializerOptions Json = new JsonSerializerOptions
	{
		Converters = { (JsonConverter)new JsonStringEnumConverter() }
	};

	private readonly string _path;

	private readonly SemaphoreSlim _gate = new SemaphoreSlim(1, 1);

	public JsonlOperationLog(string path)
	{
		ArgumentException.ThrowIfNullOrWhiteSpace(path, "path");
		_path = path;
	}

	public async Task WriteAsync(OperationLogEntry entry, CancellationToken ct = default(CancellationToken))
	{
		ArgumentNullException.ThrowIfNull(entry, "entry");
		string line = JsonSerializer.Serialize(entry.RedactSensitiveData(), Json) + Environment.NewLine;
		await _gate.WaitAsync(ct).ConfigureAwait(continueOnCapturedContext: false);
		try
		{
			string directoryName = Path.GetDirectoryName(Path.GetFullPath(_path));
			if (!string.IsNullOrEmpty(directoryName))
			{
				Directory.CreateDirectory(directoryName);
			}
			await File.AppendAllTextAsync(_path, line, ct).ConfigureAwait(continueOnCapturedContext: false);
		}
		finally
		{
			_gate.Release();
		}
	}

	public async Task<IReadOnlyList<OperationLogEntry>> ReadAllAsync(CancellationToken ct = default(CancellationToken))
	{
		if (!File.Exists(_path))
		{
			return Array.Empty<OperationLogEntry>();
		}
		await _gate.WaitAsync(ct).ConfigureAwait(continueOnCapturedContext: false);
		try
		{
			string[] obj = await File.ReadAllLinesAsync(_path, ct).ConfigureAwait(continueOnCapturedContext: false);
			List<OperationLogEntry> list = new List<OperationLogEntry>();
			string[] array = obj;
			foreach (string text in array)
			{
				if (string.IsNullOrWhiteSpace(text))
				{
					continue;
				}
				try
				{
					OperationLogEntry operationLogEntry = JsonSerializer.Deserialize<OperationLogEntry>(text, Json);
					if ((object)operationLogEntry != null)
					{
						list.Add(operationLogEntry);
					}
				}
				catch (JsonException)
				{
				}
			}
			return list;
		}
		finally
		{
			_gate.Release();
		}
	}
}
