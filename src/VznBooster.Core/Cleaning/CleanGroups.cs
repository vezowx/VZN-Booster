using System.Collections.Generic;

namespace VznBooster.Core.Cleaning;

public static class CleanGroups
{
	public const string Temporary = "Arquivos temporários";

	public const string WindowsCache = "Cache do Windows";

	public const string Browsers = "Navegadores";

	public const string GpuCaches = "Caches de placa de vídeo";

	public const string Apps = "Aplicativos";

	public const string System = "Sistema e armazenamento";

	public const string Advanced = "Limpeza avançada";

	public static IReadOnlyList<string> Order { get; } = new string[7] { "Arquivos temporários", "Cache do Windows", "Navegadores", "Caches de placa de vídeo", "Aplicativos", "Sistema e armazenamento", "Limpeza avançada" };

}
