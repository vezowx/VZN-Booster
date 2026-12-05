using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;

namespace VznBooster.Core.Backup;

public sealed class BackupStore
{
	public const int CurrentFormatVersion = 1;

	private static readonly JsonSerializerOptions Json = new JsonSerializerOptions
	{
		WriteIndented = true
	};

	private static readonly Regex IdPattern = new Regex("^[0-9a-f]{32}$", RegexOptions.Compiled);

	private readonly string _dir;

	private readonly SemaphoreSlim _gate = new SemaphoreSlim(1, 1);

	public BackupStore(string directory)
	{
		ArgumentException.ThrowIfNullOrWhiteSpace(directory, "directory");
		_dir = Path.GetFullPath(directory);
	}

	public async Task<BackupRecord> CreateAsync(string operation, IReadOnlyDictionary<string, string> before, string restoreMethod, CancellationToken ct = default(CancellationToken))
	{
		ArgumentException.ThrowIfNullOrWhiteSpace(operation, "operation");
		ArgumentNullException.ThrowIfNull(before, "before");
		ArgumentException.ThrowIfNullOrWhiteSpace(restoreMethod, "restoreMethod");
		BackupRecord rec = new BackupRecord(1, Guid.NewGuid().ToString("N"), DateTimeOffset.UtcNow, operation, new Dictionary<string, string>(before), null, restoreMethod, "Created");
		await WriteAsync(rec, ct).ConfigureAwait(continueOnCapturedContext: false);
		return rec;
	}

	public async Task<BackupRecord> CompleteAsync(string id, IReadOnlyDictionary<string, string> after, string status, CancellationToken ct = default(CancellationToken))
	{
		ArgumentNullException.ThrowIfNull(after, "after");
		ArgumentException.ThrowIfNullOrWhiteSpace(status, "status");
		BackupRecord backupRecord = (await GetAsync(id, ct).ConfigureAwait(continueOnCapturedContext: false)) ?? throw new KeyNotFoundException("Backup not found: " + id);
		BackupRecord updated = backupRecord with
		{
			After = new Dictionary<string, string>(after),
			Status = status
		};
		await WriteAsync(updated, ct).ConfigureAwait(continueOnCapturedContext: false);
		return updated;
	}

	public async Task<BackupRecord?> GetAsync(string id, CancellationToken ct = default(CancellationToken))
	{
		if (id == null || !IdPattern.IsMatch(id))
		{
			return null;
		}
		string path = PathFor(id);
		if (!File.Exists(path))
		{
			return null;
		}
		BackupRecord backupRecord = JsonSerializer.Deserialize<BackupRecord>(await File.ReadAllTextAsync(path, ct).ConfigureAwait(continueOnCapturedContext: false), Json) ?? throw new InvalidDataException("Backup is unreadable: " + id);
		if (backupRecord.FormatVersion > 1)
		{
			throw new NotSupportedException($"Backup format {backupRecord.FormatVersion} is newer than this version supports.");
		}
		return backupRecord;
	}

	public async Task<IReadOnlyList<BackupRecord>> ListAsync(CancellationToken ct = default(CancellationToken))
	{
		if (!Directory.Exists(_dir))
		{
			return Array.Empty<BackupRecord>();
		}
		List<BackupRecord> list = new List<BackupRecord>();
		foreach (string item in Directory.EnumerateFiles(_dir, "*.json"))
		{
			BackupRecord backupRecord = await GetAsync(Path.GetFileNameWithoutExtension(item), ct).ConfigureAwait(continueOnCapturedContext: false);
			if ((object)backupRecord != null)
			{
				list.Add(backupRecord);
			}
		}
		return list.OrderByDescending((BackupRecord r) => r.CreatedUtc).ToList();
	}

	private string PathFor(string id)
	{
		return Path.Combine(_dir, id + ".json");
	}

	private async Task WriteAsync(BackupRecord rec, CancellationToken ct)
	{
		await _gate.WaitAsync(ct).ConfigureAwait(continueOnCapturedContext: false);
		try
		{
			Directory.CreateDirectory(_dir);
			string path = PathFor(rec.Id);
			string tmp = path + ".tmp";
			await File.WriteAllTextAsync(tmp, JsonSerializer.Serialize(rec, Json), ct).ConfigureAwait(continueOnCapturedContext: false);
			File.Move(tmp, path, overwrite: true);
		}
		finally
		{
			_gate.Release();
		}
	}
}
