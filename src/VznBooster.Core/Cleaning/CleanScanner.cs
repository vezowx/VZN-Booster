using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace VznBooster.Core.Cleaning;

public sealed class CleanScanner
{
	private const int SampleSize = 20;

	private readonly IRecycleBin _recycleBin;

	public CleanScanner(IRecycleBin? recycleBin = null)
	{
		_recycleBin = recycleBin ?? new WindowsRecycleBin();
	}

	public Task<IReadOnlyList<CategoryScanResult>> ScanAsync(IReadOnlyList<CleanCategory> categories, IProgress<string>? progress = null, CancellationToken ct = default(CancellationToken))
	{
		IReadOnlyList<CleanCategory> categories2 = categories;
		IProgress<string> progress2 = progress;
		ArgumentNullException.ThrowIfNull(categories2, "categories");
		return Task.Run((Func<IReadOnlyList<CategoryScanResult>>)delegate
		{
			List<CategoryScanResult> list = new List<CategoryScanResult>();
			foreach (CleanCategory item in categories2)
			{
				ct.ThrowIfCancellationRequested();
				progress2?.Report(item.Name);
				list.Add(ScanOne(item, ct));
			}
			return list;
		}, ct);
	}

	private CategoryScanResult ScanOne(CleanCategory cat, CancellationToken ct)
	{
		Stopwatch stopwatch = Stopwatch.StartNew();
		if (cat.IsRecycleBin)
		{
			RecycleBinInfo recycleBinInfo = _recycleBin.Query();
			if ((object)recycleBinInfo != null)
			{
				return new CategoryScanResult(cat, RootsFound: true, (int)Math.Min(2147483647L, recycleBinInfo.Items), recycleBinInfo.Bytes, 0, Array.Empty<string>(), stopwatch.Elapsed);
			}
			return new CategoryScanResult(cat, RootsFound: false, 0, 0L, 0, Array.Empty<string>(), stopwatch.Elapsed);
		}
		bool flag = cat.Roots.Any(Directory.Exists);
		if (cat.Roots.Count == 0 || !flag)
		{
			return new CategoryScanResult(cat, flag, 0, 0L, 0, Array.Empty<string>(), stopwatch.Elapsed);
		}
		CleanPathValidator validator = new CleanPathValidator(cat.Roots);
		int num = 0;
		int num2 = 0;
		long num3 = 0L;
		List<string> list = new List<string>(20);
		foreach (FileInfo item in CleanEnumerator.EnumerateFiles(cat, validator, ct))
		{
			try
			{
				num3 += item.Length;
				num++;
				if (list.Count < 20)
				{
					list.Add(item.FullName);
				}
			}
			catch (Exception ex) when (((ex is IOException || ex is UnauthorizedAccessException) ? 1 : 0) != 0)
			{
				num2++;
			}
		}
		return new CategoryScanResult(cat, RootsFound: true, num, num3, num2, list, stopwatch.Elapsed);
	}
}
