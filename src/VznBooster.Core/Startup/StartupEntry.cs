namespace VznBooster.Core.Startup;

public sealed record StartupEntry(string Id, string Name, StartupSource Source, string Command, string? ExecutablePath, bool ExecutableExists, string? Publisher, bool Enabled, bool CanChange, bool LooksSecurityRelated, string? Note)
{
	public string SourceText => Source switch
	{
		StartupSource.CurrentUserRun => "Registry (current user)", 
		StartupSource.MachineRun => "Registry (all users)", 
		StartupSource.MachineRun32 => "Registry (all users, 32-bit)", 
		_ => "User Startup folder", 
	};
}
