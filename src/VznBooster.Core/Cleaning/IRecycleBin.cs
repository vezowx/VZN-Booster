namespace VznBooster.Core.Cleaning;

public interface IRecycleBin
{
	RecycleBinInfo? Query();

	int Empty();
}
