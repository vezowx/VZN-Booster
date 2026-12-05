namespace VznBooster.Core.Commands;

public sealed class ValidatedOperation
{
	public AllowedOperation Operation { get; }

	internal ValidatedOperation(AllowedOperation op)
	{
		Operation = op;
	}
}
