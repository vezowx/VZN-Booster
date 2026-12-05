using System.Collections.Generic;

namespace VznBooster.Core.Tweaker;

public sealed record TweakOutcome(TweakResultKind Kind, string Message, string? BackupId, bool Verified, IReadOnlyList<string> Conflicts)
{
	public bool IsSuccess
	{
		get
		{
			TweakResultKind kind = Kind;
			if ((uint)kind <= 1u)
			{
				return true;
			}
			return false;
		}
	}
}
