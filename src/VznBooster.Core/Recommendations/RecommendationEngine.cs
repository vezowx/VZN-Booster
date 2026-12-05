using System;
using System.Collections.Generic;
using VznBooster.Core.Formatting;
using VznBooster.Core.Monitoring;

namespace VznBooster.Core.Recommendations;

public static class RecommendationEngine
{
	private const long TenGb = 10737418240L;

	private const long CleanerThreshold = 524288000L;

	public static IReadOnlyList<Recommendation> Evaluate(SystemSnapshot s, long? cleanerEstimateBytes)
	{
		ArgumentNullException.ThrowIfNull(s, "s");
		List<Recommendation> list = new List<Recommendation>();
		foreach (DriveSnapshot drife in s.Drives)
		{
			if (drife.TotalBytes > 0 && (drife.FreePercent < 10.0 || drife.FreeBytes < 10737418240L))
			{
				list.Add(new Recommendation("disk.low:" + drife.Name, "Low free space on " + drife.Name, $"{ByteSize.Format(drife.FreeBytes)} free of {ByteSize.Format(drife.TotalBytes)} ({drife.FreePercent:0.#}%).", "Scan with the Cleaner to see how much can be recovered, and also review large files you no longer use.", "More free space helps Windows updates, caches and temporary files. Any speed gain depends on the situation.", "Low: the scan deletes nothing. Deleting cannot be undone and only happens after you confirm.", NeedsAdmin: false, "Cleaner"));
			}
		}
		MemorySnapshot memory = s.Memory;
		if ((object)memory != null && memory.UsedPercent >= 85.0)
		{
			list.Add(new Recommendation("memory.high", "High memory usage", $"{memory.UsedPercent:0}% of RAM in use ({ByteSize.Format(memory.UsedBytes)} of {ByteSize.Format(memory.TotalBytes)}). " + "The Windows cache is not counted here. This memory is actually in use.", "Check Task Manager to see which apps hold this memory and close the ones you do not need. If usage stays high, consider more RAM.", "Less memory pressure means less disk paging. The gain depends on the apps in use.", "None: this is information only. VZN Booster never ends processes automatically.", NeedsAdmin: false, null));
		}
		if (cleanerEstimateBytes.HasValue)
		{
			long valueOrDefault = cleanerEstimateBytes.GetValueOrDefault();
			if (valueOrDefault >= 524288000)
			{
				list.Add(new Recommendation("cleaner.potential", "The Cleaner found recoverable space", "The last scan estimated " + ByteSize.Format(valueOrDefault) + " (an estimate. The real amount is known only after cleaning).", "Open the Cleaner, review the categories and clean only the ones you choose.", "Frees disk space. No performance gain is promised.", "Low for the default categories. Deleting cannot be undone.", NeedsAdmin: false, "Cleaner"));
			}
		}
		return list;
	}
}
