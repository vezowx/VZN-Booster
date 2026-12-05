namespace VznBooster.Core.Startup;

public sealed record StartupEntry(string Id, string Name, StartupSource Source, string Command, string? ExecutablePath, bool ExecutableExists, string? Publisher, bool Enabled, bool CanChange, bool LooksSecurityRelated, string? Note)
{
	public string SourceText => Source switch
	{
		StartupSource.CurrentUserRun => "Registro (usuário atual)", 
		StartupSource.MachineRun => "Registro (todos os usuários)", 
		StartupSource.MachineRun32 => "Registro (todos os usuários, 32 bits)", 
		_ => "Pasta Inicializar do usuário", 
	};
}
