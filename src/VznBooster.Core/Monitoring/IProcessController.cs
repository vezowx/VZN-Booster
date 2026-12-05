namespace VznBooster.Core.Monitoring;

public interface IProcessController
{
	ProcessSnapshot? Find(int pid);

	bool IsRunning(int pid);

	bool RequestClose(int pid);

	bool Kill(int pid);
}
