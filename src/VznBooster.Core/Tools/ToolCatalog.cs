using System.Collections.Generic;
using System.Linq;

namespace VznBooster.Core.Tools;

public static class ToolCatalog
{
	public const string Diagnostics = "Diagnóstico e monitoramento";

	public const string Storage = "Armazenamento";

	public const string Connectivity = "Rede e atualizações";

	public const string Power = "Energia e dispositivos";

	public static IReadOnlyList<string> GroupOrder { get; } = new string[4] { "Diagnóstico e monitoramento", "Armazenamento", "Rede e atualizações", "Energia e dispositivos" };


	public static IReadOnlyList<ToolShortcut> Shortcuts { get; } = new ToolShortcut[14]
	{
		new ToolShortcut("taskmgr", "Gerenciador de Tarefas", "Processos, desempenho e inicialização.", "taskmgr.exe", "Diagnóstico e monitoramento"),
		new ToolShortcut("msinfo32", "Informações do sistema", "Resumo detalhado de hardware e software.", "msinfo32.exe", "Diagnóstico e monitoramento"),
		new ToolShortcut("resmon", "Monitor de Recursos", "CPU, memória, disco e rede por processo.", "resmon.exe", "Diagnóstico e monitoramento"),
		new ToolShortcut("perfmon", "Monitor de Desempenho", "Contadores de desempenho do Windows.", "perfmon.exe", "Diagnóstico e monitoramento"),
		new ToolShortcut("eventvwr", "Visualizador de Eventos", "Registros de eventos do Windows (somente consulta aqui).", "eventvwr.msc", "Diagnóstico e monitoramento"),
		new ToolShortcut("dxdiag", "Diagnóstico do DirectX", "Informações de vídeo, som e DirectX.", "dxdiag.exe", "Diagnóstico e monitoramento"),
		new ToolShortcut("diskmgmt", "Gerenciamento de Disco", "Volumes e partições. Cuidado: permite apagar partições.", "diskmgmt.msc", "Armazenamento"),
		new ToolShortcut("storagesense", "Armazenamento (Configurações)", "Uso de espaço e Sensor de Armazenamento do Windows.", "ms-settings:storagesense", "Armazenamento"),
		new ToolShortcut("cleanmgr", "Limpeza de Disco", "Ferramenta nativa de limpeza do Windows.", "cleanmgr.exe", "Armazenamento"),
		new ToolShortcut("netstatus", "Status da rede (Configurações)", "Estado e propriedades das conexões.", "ms-settings:network-status", "Rede e atualizações"),
		new ToolShortcut("winupdate", "Windows Update (Configurações)", "Atualizações do Windows. O VZN Booster nunca desativa atualizações.", "ms-settings:windowsupdate", "Rede e atualizações"),
		new ToolShortcut("powercfg", "Opções de Energia", "Planos de energia do Windows.", "powercfg.cpl", "Energia e dispositivos"),
		new ToolShortcut("devmgmt", "Gerenciador de Dispositivos", "Dispositivos e drivers instalados.", "devmgmt.msc", "Energia e dispositivos"),
		new ToolShortcut("mdsched", "Diagnóstico de Memória do Windows", "Testa a RAM. Pede para reiniciar o computador para executar o teste.", "mdsched.exe", "Energia e dispositivos")
	};


	public static ToolShortcut? Find(string id)
	{
		string id2 = id;
		return Shortcuts.FirstOrDefault((ToolShortcut t) => t.Id == id2);
	}
}
