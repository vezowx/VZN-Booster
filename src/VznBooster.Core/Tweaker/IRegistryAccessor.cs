namespace VznBooster.Core.Tweaker;

public interface IRegistryAccessor
{
	ValueSnapshot Read(string keyPath, string valueName);

	void Write(string keyPath, string valueName, RegKind kind, string value);

	void Delete(string keyPath, string valueName);
}
