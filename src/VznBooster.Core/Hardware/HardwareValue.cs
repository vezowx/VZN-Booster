namespace VznBooster.Core.Hardware;

public sealed record HardwareValue(string Label, string Value, ValueSource Source)
{
	public string SourceText => Source switch
	{
		ValueSource.Measured => "medido", 
		ValueSource.SystemReported => "informado pelo sistema", 
		_ => "indisponível", 
	};
}
