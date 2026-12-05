using System.Collections.Generic;

namespace VznBooster.Core.Hardware;

public interface IWmiQuery
{
	IReadOnlyList<WmiRow> Query(string className, string scope = "root\\cimv2");
}
