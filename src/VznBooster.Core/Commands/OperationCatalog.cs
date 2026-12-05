using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Linq;

namespace VznBooster.Core.Commands;

public static class OperationCatalog
{
	private const string PowerShell = "WindowsPowerShell\\v1.0\\powershell.exe";

	public static IReadOnlyList<AllowedOperation> All { get; } = new AllowedOperation[9]
	{
		new AllowedOperation("net.info", "Rede", "Exibe a configuração de rede (somente leitura).", "ipconfig.exe", new string[1] { "/all" }, RiskLevel.ReadOnly, RequiresAdmin: false, RequiresRestart: false, "Somente leitura.", TimeSpan.FromSeconds(30.0)),
		new AllowedOperation("net.dns-flush", "Rede", "Limpa o cache do resolvedor DNS.", "ipconfig.exe", new string[1] { "/flushdns" }, RiskLevel.LowImpact, RequiresAdmin: true, RequiresRestart: false, "Limpa apenas o cache DNS local; as próximas consultas podem ser um pouco mais lentas. Requer administrador.", TimeSpan.FromSeconds(30.0)),
		new AllowedOperation("net.dhcp-renew", "Rede", "Renova a concessão DHCP dos adaptadores configurados por DHCP.", "ipconfig.exe", new string[1] { "/renew" }, RiskLevel.ReversibleChange, RequiresAdmin: true, RequiresRestart: false, "A conexão pode cair por alguns segundos e o endereço IP local pode mudar. Requer administrador.", TimeSpan.FromSeconds(90.0)),
		new AllowedOperation("tool.sfc-verify", "Ferramentas", "Verifica a integridade dos arquivos protegidos do Windows (SFC /verifyonly). Não repara nada.", "sfc.exe", new string[1] { "/verifyonly" }, RiskLevel.ReadOnly, RequiresAdmin: true, RequiresRestart: false, "Pode levar vários minutos e usar bastante disco e CPU. Requer administrador. Apenas verifica; nenhum reparo é feito.", TimeSpan.FromMinutes(45.0)),
		new AllowedOperation("tool.dism-check", "Ferramentas", "Verifica se a imagem do Windows está marcada como corrompida (DISM /CheckHealth). Não repara nada.", "Dism.exe", new string[3] { "/Online", "/Cleanup-Image", "/CheckHealth" }, RiskLevel.ReadOnly, RequiresAdmin: true, RequiresRestart: false, "Requer administrador. Apenas consulta o estado já registrado; nenhum reparo é feito.", TimeSpan.FromMinutes(10.0)),
		new AllowedOperation("restorepoint.count", "Restauração", "Conta os pontos de restauração criados pelo VZN Booster (somente leitura).", "WindowsPowerShell\\v1.0\\powershell.exe", new string[4] { "-NoProfile", "-NonInteractive", "-Command", "(Get-ComputerRestorePoint -ErrorAction SilentlyContinue | Where-Object { $_.Description -like 'VZN Booster*' } | Measure-Object).Count" }, RiskLevel.ReadOnly, RequiresAdmin: true, RequiresRestart: false, "Somente leitura. Requer administrador.", TimeSpan.FromSeconds(60.0)),
		new AllowedOperation("restorepoint.create", "Restauração", "Cria um ponto de restauração do Windows chamado \"VZN Booster\".", "WindowsPowerShell\\v1.0\\powershell.exe", new string[4] { "-NoProfile", "-NonInteractive", "-Command", "Checkpoint-Computer -Description 'VZN Booster' -RestorePointType MODIFY_SETTINGS -ErrorAction Stop" }, RiskLevel.LowImpact, RequiresAdmin: true, RequiresRestart: false, "Requer administrador e a Proteção do Sistema ativada. O Windows costuma limitar a criação a um ponto a cada 24 horas. Um ponto de restauração não cobre todos os arquivos, aplicativos ou configurações.", TimeSpan.FromSeconds(180.0)),
		new AllowedOperation("net.winsock-reset", "Rede", "Redefine o catálogo Winsock.", "netsh.exe", new string[2] { "winsock", "reset" }, RiskLevel.HighImpact, RequiresAdmin: true, RequiresRestart: true, "Pode causar perda temporária de conectividade e remove LSPs de VPN/antivírus. Requer administrador e reinicialização.", TimeSpan.FromSeconds(60.0)),
		new AllowedOperation("net.ip-reset", "Rede", "Redefine parâmetros TCP/IP.", "netsh.exe", new string[3] { "int", "ip", "reset" }, RiskLevel.HighImpact, RequiresAdmin: true, RequiresRestart: true, "Redefine configurações TCP/IP e pode desconectar a rede. Requer administrador e reinicialização.", TimeSpan.FromSeconds(60.0))
	};


	public static bool TryGet(string id, [NotNullWhen(true)] out AllowedOperation? op)
	{
		string id2 = id;
		op = All.FirstOrDefault((AllowedOperation o) => string.Equals(o.Id, id2, StringComparison.Ordinal));
		return (object)op != null;
	}
}
