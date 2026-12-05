namespace VznBooster.Core.Hardware;

public sealed record HardwareValue(string Label, string Value, ValueSource Source)
{
	public string SourceText => Source switch
	{
		ValueSource.Measured => "measured", 
		ValueSource.SystemReported => "reported by the system", 
		_ => "unavailable", 
	};
}
