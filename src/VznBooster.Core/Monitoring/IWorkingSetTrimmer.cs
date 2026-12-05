namespace VznBooster.Core.Monitoring;

public interface IWorkingSetTrimmer
{
	bool TryTrim(int pid);
}
