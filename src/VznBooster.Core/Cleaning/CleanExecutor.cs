using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Security;
using System.Threading;
using System.Threading.Tasks;
using VznBooster.Core.Logging;

namespace VznBooster.Core.Cleaning;

public sealed class CleanExecutor
{
	private const int MaxLoggedNames = 50;

	private static readonly Dictionary<string, string> BrowserProcesses = new Dictionary<string, string>
	{
		["chrome"] = "chrome",
		["edge"] = "msedge",
		["brave"] = "brave",
		["vivaldi"] = "vivaldi",
		["firefox"] = "firefox"
	};

	private readonly CleanEnvironment _env;

	private readonly IOperationLog _log;

	private readonly Func<string, bool> _isProcessRunning;

	private readonly IRecycleBin _recycleBin;

	private readonly SemaphoreSlim _gate = new SemaphoreSlim(1, 1);

	public CleanExecutor(CleanEnvironment env, IOperationLog log, Func<string, bool>? isProcessRunning = null, IRecycleBin? recycleBin = null)
	{
		_env = env ?? throw new ArgumentNullException("env");
		_log = log ?? throw new ArgumentNullException("log");
		_isProcessRunning = isProcessRunning ?? new Func<string, bool>(DefaultIsRunning);
		_recycleBin = recycleBin ?? new WindowsRecycleBin();
	}

	public async Task<CleanReport> CleanAsync(IReadOnlyList<string> categoryIds, bool userConfirmed, IProgress<CleanProgress>? progress = null, CancellationToken ct = default(CancellationToken), IReadOnlyCollection<string>? acknowledgedAdvancedIds = null)
	{
		IProgress<CleanProgress> progress2 = progress;
		ArgumentNullException.ThrowIfNull(categoryIds, "categoryIds");
		if (categoryIds.Count == 0)
		{
			throw new ArgumentException("Selecione ao menos uma categoria.", "categoryIds");
		}
		IReadOnlyList<CleanCategory> source = CleanCategoryCatalog.Build(_env);
		List<CleanCategory> selected = new List<CleanCategory>();
		foreach (string id in categoryIds.Distinct())
		{
			selected.Add(source.FirstOrDefault((CleanCategory c) => c.Id == id) ?? throw new ArgumentException("Categoria desconhecida: " + id, "categoryIds"));
		}
		if (!userConfirmed)
		{
			return new CleanReport(Executed: false, "Confirmação explícita ausente; nada foi apagado.", Array.Empty<CategoryCleanResult>(), null, Cancelled: false, TimeSpan.Zero);
		}
		if (!(await _gate.WaitAsync(0).ConfigureAwait(continueOnCapturedContext: false)))
		{
			throw new InvalidOperationException("Já existe uma limpeza em andamento.");
		}
		try
		{
			Stopwatch total = Stopwatch.StartNew();
			Dictionary<string, long> before = SnapshotFreeSpace(selected);
			List<CategoryCleanResult> results = new List<CategoryCleanResult>();
			bool cancelled = false;
			foreach (CleanCategory cat in selected)
			{
				if (ct.IsCancellationRequested)
				{
					cancelled = true;
					break;
				}
				Stopwatch sw = Stopwatch.StartNew();
				bool acknowledged = acknowledgedAdvancedIds?.Contains(cat.Id) ?? false;
				CategoryCleanResult res = await Task.Run(() => CleanOne(cat, acknowledged, progress2, ct), CancellationToken.None).ConfigureAwait(continueOnCapturedContext: false);
				results.Add(res);
				await LogAsync(res, sw.Elapsed).ConfigureAwait(continueOnCapturedContext: false);
				if (res.Status == CleanStatus.Cancelled)
				{
					cancelled = true;
					break;
				}
			}
			Dictionary<string, long> dictionary = SnapshotFreeSpace(selected);
			long? freeSpaceDeltaBytes = null;
			foreach (var (key, num2) in before)
			{
				if (dictionary.TryGetValue(key, out var value))
				{
					freeSpaceDeltaBytes = freeSpaceDeltaBytes.GetValueOrDefault() + (value - num2);
				}
			}
			return new CleanReport(Executed: true, null, results, freeSpaceDeltaBytes, cancelled, total.Elapsed);
		}
		finally
		{
			_gate.Release();
		}
	}

	private CategoryCleanResult CleanOne(CleanCategory cat, bool acknowledged, IProgress<CleanProgress>? progress, CancellationToken ct)
	{
		if (cat.Risk == CleanRisk.Advanced && !acknowledged)
		{
			return new CategoryCleanResult(cat, CleanStatus.Refused, 0, 0L, 0, 0, "Categoria avançada: exige confirmação adicional explícita.");
		}
		if (cat.IsRecycleBin)
		{
			return CleanRecycleBin(cat);
		}
		if (cat.Roots.Count == 0 || !cat.Roots.Any(Directory.Exists))
		{
			return new CategoryCleanResult(cat, CleanStatus.NotFound, 0, 0L, 0, 0, "Pasta não encontrada.");
		}
		if (LockingProcessesOf(cat).FirstOrDefault(_isProcessRunning) != null)
		{
			return new CategoryCleanResult(cat, CleanStatus.AppRunning, 0, 0L, 0, 0, cat.AppHint ?? "Feche o aplicativo antes de limpar.");
		}
		CleanPathValidator validator = new CleanPathValidator(cat.Roots);
		int num = 0;
		int num2 = 0;
		int dirsRemoved = 0;
		long num3 = 0L;
		List<string> list = new List<string>();
		try
		{
			foreach (FileInfo item in CleanEnumerator.EnumerateFiles(cat, validator, ct))
			{
				try
				{
					long length = item.Length;
					string name = item.Name;
					item.Delete();
					num++;
					num3 += length;
					if (list.Count < 50)
					{
						list.Add(name);
					}
				}
				catch (Exception ex) when (((ex is IOException || ex is UnauthorizedAccessException || ex is SecurityException) ? 1 : 0) != 0)
				{
					num2++;
				}
				if ((num + num2) % 50 == 0)
				{
					progress?.Report(new CleanProgress(cat.Name, num, num3));
				}
			}
			if (cat.Recursive)
			{
				dirsRemoved = RemoveEmptyDirectories(cat, validator, ct);
			}
		}
		catch (OperationCanceledException)
		{
			return new CategoryCleanResult(cat, CleanStatus.Cancelled, num, num3, num2, dirsRemoved, "Cancelado pelo usuário.", list);
		}
		catch (Exception ex3) when (((ex3 is IOException || ex3 is UnauthorizedAccessException) ? 1 : 0) != 0)
		{
			return new CategoryCleanResult(cat, CleanStatus.Failed, num, num3, num2, dirsRemoved, "Erro inesperado: " + ex3.GetType().Name + ".", list);
		}
		progress?.Report(new CleanProgress(cat.Name, num, num3));
		return new CategoryCleanResult(cat, CleanStatus.Cleaned, num, num3, num2, dirsRemoved, (num2 > 0) ? $"{num2} item(ns) ignorado(s): em uso, somente leitura ou sem permissão." : "Concluído.", list);
	}

	private CategoryCleanResult CleanRecycleBin(CleanCategory cat)
	{
		RecycleBinInfo recycleBinInfo = _recycleBin.Query();
		if ((object)recycleBinInfo == null)
		{
			return new CategoryCleanResult(cat, CleanStatus.Failed, 0, 0L, 0, 0, "Não foi possível consultar a Lixeira.");
		}
		if (recycleBinInfo.Items == 0L)
		{
			return new CategoryCleanResult(cat, CleanStatus.Cleaned, 0, 0L, 0, 0, "A Lixeira já estava vazia.");
		}
		int num = _recycleBin.Empty();
		RecycleBinInfo recycleBinInfo2 = _recycleBin.Query();
		int filesDeleted = (int)Math.Min(2147483647L, Math.Max(0L, recycleBinInfo.Items - (recycleBinInfo2?.Items ?? 0)));
		long bytesDeleted = Math.Max(0L, recycleBinInfo.Bytes - (recycleBinInfo2?.Bytes ?? 0));
		if (num != 0 && ((object)recycleBinInfo2 == null || recycleBinInfo2.Items != 0))
		{
			return new CategoryCleanResult(cat, CleanStatus.Failed, filesDeleted, bytesDeleted, 0, 0, $"A Lixeira não foi esvaziada por completo (código 0x{num:X8}).");
		}
		return new CategoryCleanResult(cat, CleanStatus.Cleaned, filesDeleted, bytesDeleted, 0, 0, "Lixeira esvaziada.");
	}

	internal static IReadOnlyList<string> LockingProcessesOf(CleanCategory cat)
	{
		IReadOnlyList<string> lockingProcesses = cat.LockingProcesses;
		if (lockingProcesses != null && lockingProcesses.Count > 0)
		{
			return cat.LockingProcesses;
		}
		string[] array = cat.Id.Split('.', 3);
		if (array.Length < 2 || !(array[0] == "browser") || !BrowserProcesses.TryGetValue(array[1], out string value))
		{
			return Array.Empty<string>();
		}
		return new string[1] { value };
	}

	private static int RemoveEmptyDirectories(CleanCategory cat, CleanPathValidator validator, CancellationToken ct)
	{
		EnumerationOptions enumerationOptions = new EnumerationOptions
		{
			RecurseSubdirectories = true,
			IgnoreInaccessible = true,
			AttributesToSkip = (FileAttributes.System | FileAttributes.ReparsePoint)
		};
		int num = 0;
		foreach (string root in cat.Roots)
		{
			if (!Directory.Exists(root) || (File.GetAttributes(root) & FileAttributes.ReparsePoint) != 0)
			{
				continue;
			}
			foreach (string item in (from d in Directory.EnumerateDirectories(root, "*", enumerationOptions)
				orderby d.Length descending
				select d).ToList())
			{
				ct.ThrowIfCancellationRequested();
				if (validator.IsAllowed(item, out string _))
				{
					try
					{
						Directory.Delete(item, recursive: false);
						num++;
					}
					catch (Exception ex) when (((ex is IOException || ex is UnauthorizedAccessException) ? 1 : 0) != 0)
					{
					}
				}
			}
		}
		return num;
	}

	private Task LogAsync(CategoryCleanResult r, TimeSpan duration)
	{
		OperationResult operationResult;
		switch (r.Status)
		{
		case CleanStatus.Cleaned:
		case CleanStatus.NotFound:
			operationResult = OperationResult.Success;
			break;
		case CleanStatus.Cancelled:
			operationResult = OperationResult.Cancelled;
			break;
		case CleanStatus.AppRunning:
		case CleanStatus.Refused:
			operationResult = OperationResult.Refused;
			break;
		default:
			operationResult = OperationResult.Failed;
			break;
		}
		OperationResult result = operationResult;
		string text = $"Status={r.Status}; removidos={r.FilesDeleted}; ignorados={r.FilesSkipped}; bytes={r.BytesDeleted}; pastasVazias={r.DirsRemoved}. {r.Message}";
		IReadOnlyList<string> removedNames = r.RemovedNames;
		if (removedNames != null && removedNames.Count > 0)
		{
			text += $" Itens removidos (até {50}, somente nomes): {string.Join("; ", r.RemovedNames)}";
		}
		OperationLogEntry entry = new OperationLogEntry(Guid.NewGuid(), DateTimeOffset.UtcNow, "Cleaner", "cleaner." + r.Category.Id, null, Array.Empty<string>(), null, text, null, duration, result, RestartRequired: false, null, Redacted: false);
		return _log.WriteAsync(entry, CancellationToken.None);
	}

	private static Dictionary<string, long> SnapshotFreeSpace(IEnumerable<CleanCategory> cats)
	{
		Dictionary<string, long> dictionary = new Dictionary<string, long>(StringComparer.OrdinalIgnoreCase);
		foreach (string item in cats.SelectMany((CleanCategory c) => c.Roots))
		{
			try
			{
				string pathRoot = Path.GetPathRoot(item);
				if (!string.IsNullOrEmpty(pathRoot) && !dictionary.ContainsKey(pathRoot))
				{
					dictionary[pathRoot] = new DriveInfo(pathRoot).AvailableFreeSpace;
				}
			}
			catch (Exception ex) when (((ex is ArgumentException || ex is IOException || ex is UnauthorizedAccessException) ? 1 : 0) != 0)
			{
			}
		}
		return dictionary;
	}

	private static bool DefaultIsRunning(string name)
	{
		Process[] processesByName = Process.GetProcessesByName(name);
		try
		{
			return processesByName.Length != 0;
		}
		finally
		{
			Process[] array = processesByName;
			for (int i = 0; i < array.Length; i++)
			{
				array[i].Dispose();
			}
		}
	}
}
