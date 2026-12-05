using System;
using System.Collections.Generic;
using System.Linq;

namespace VznBooster.Core.Tweaker;

public static class TweakCatalog
{
	public const string Gaming = "Gaming";

	public const string Interface = "Interface do Windows";

	public const string Privacy = "Privacidade e segundo plano";

	public static IReadOnlyList<string> CategoryOrder { get; } = new string[3] { "Gaming", "Interface do Windows", "Privacidade e segundo plano" };


	public static IReadOnlyList<string> UnavailableCategories { get; } = Array.Empty<string>();


	public static IReadOnlyList<TweakDefinition> All { get; }

	public static IReadOnlyList<TweakProfile> Profiles { get; }

	public static TweakDefinition? Find(string id)
	{
		string id2 = id;
		return All.FirstOrDefault((TweakDefinition t) => string.Equals(t.Id, id2, StringComparison.Ordinal));
	}

	static TweakCatalog()
	{
		TweakDefinition[] obj = new TweakDefinition[17]
		{
			new TweakDefinition("gaming.gamemode", "Modo de Jogo", "Gaming", "Mantém o Modo de Jogo do Windows explicitamente ligado.", "Define AutoGameModeEnabled e AllowAutoGameMode = 1 em HKCU\\Software\\Microsoft\\GameBar. O Modo de Jogo prioriza o jogo em primeiro plano e reduz atividade de tarefas em segundo plano durante a partida.", "Garantir que o recurso nativo de priorização de jogos esteja ativo.", "Pode ajudar a manter o desempenho estável em PCs com poucos recursos. O ganho varia por jogo e hardware e não é garantido.", "PCs modestos com muitos programas em segundo plano durante partidas.", "Em casos raros o Modo de Jogo causa engasgos em alguns jogos; basta restaurar para voltar ao estado anterior.", TweakRisk.Low, TweakBenefit.Expected, RestartRequirement.None, new RegistryChange[2]
			{
				new RegistryChange("Software\\Microsoft\\GameBar", "AutoGameModeEnabled", RegKind.DWord, "1"),
				new RegistryChange("Software\\Microsoft\\GameBar", "AllowAutoGameMode", RegKind.DWord, "1")
			}, null, null, "Em instalações recentes o Modo de Jogo já vem ativado; se o valor não existir, o Windows usa o padrão. Este ajuste apenas o torna explícito."),
			new TweakDefinition("gaming.gamedvr", "Gravação em segundo plano (captura de jogos)", "Gaming", "Desativa a gravação contínua de clipes da Barra de Jogos.", "Define GameDVR_Enabled = 0 (HKCU\\System\\GameConfigStore) e AppCaptureEnabled = 0 (HKCU\\Software\\Microsoft\\Windows\\CurrentVersion\\GameDVR).", "Evitar a captura em segundo plano enquanto você joga.", "Reduz a atividade de captura em segundo plano. O impacto em FPS costuma ser pequeno e depende do hardware; não é garantido.", "Quando você não usa a captura de clipes da Barra de Jogos e quer menos atividade durante jogos.", "A Barra de Jogos deixa de gravar clipes automaticamente (\"gravar os últimos minutos\"). Gravadores de outros programas continuam funcionando. Feche e abra os jogos para aplicar.", TweakRisk.Low, TweakBenefit.Expected, RestartRequirement.None, new RegistryChange[2]
			{
				new RegistryChange("System\\GameConfigStore", "GameDVR_Enabled", RegKind.DWord, "0"),
				new RegistryChange("Software\\Microsoft\\Windows\\CurrentVersion\\GameDVR", "AppCaptureEnabled", RegKind.DWord, "0")
			}),
			new TweakDefinition("ui.transparency", "Efeitos de transparência", "Interface do Windows", "Desativa a transparência de menus, barra de tarefas e janelas.", "Define EnableTransparency = 0 em HKCU\\Software\\Microsoft\\Windows\\CurrentVersion\\Themes\\Personalize.", "Interface mais sólida e, em PCs modestos, um pequeno alívio de GPU.", "Principalmente visual. Pode reduzir levemente o uso de GPU em computadores modestos; não é mensurável de forma confiável em todos.", "PCs com GPU integrada fraca ou preferência por visual sem translucidez.", "Menu Iniciar, barra de tarefas e janelas perdem o efeito translúcido.", TweakRisk.Low, TweakBenefit.Visual, RestartRequirement.None, new RegistryChange[1]
			{
				new RegistryChange("Software\\Microsoft\\Windows\\CurrentVersion\\Themes\\Personalize", "EnableTransparency", RegKind.DWord, "0")
			}),
			new TweakDefinition("ui.minanimate", "Animação ao minimizar e maximizar", "Interface do Windows", "Desativa a animação de janelas ao minimizar e maximizar.", "Define MinAnimate = \"0\" (texto) em HKCU\\Control Panel\\Desktop\\WindowMetrics.", "Janelas respondem sem esperar a animação.", "Principalmente visual/comportamental; a sensação de rapidez varia de pessoa para pessoa.", "Quando você prefere uma interface mais direta.", "Janelas minimizam e maximizam sem animação, o que pode parecer abrupto. Pode ser necessário encerrar a sessão do Windows e entrar de novo para aplicar.", TweakRisk.Low, TweakBenefit.Visual, RestartRequirement.SignOut, new RegistryChange[1]
			{
				new RegistryChange("Control Panel\\Desktop\\WindowMetrics", "MinAnimate", RegKind.String, "0")
			}),
			new TweakDefinition("ui.menudelay", "Atraso para abrir submenus", "Interface do Windows", "Reduz o atraso de abertura de submenus de 400 ms (padrão) para 100 ms.", "Define MenuShowDelay = \"100\" (texto) em HKCU\\Control Panel\\Desktop.", "Menus respondem mais rápido ao passar o mouse.", "Principalmente comportamental: submenus abrem mais cedo.", "Quando os menus parecem lentos para abrir.", "Submenus podem abrir sem querer ao passar o mouse rapidamente. Pode ser necessário encerrar a sessão e entrar de novo para aplicar.", TweakRisk.Low, TweakBenefit.Visual, RestartRequirement.SignOut, new RegistryChange[1]
			{
				new RegistryChange("Control Panel\\Desktop", "MenuShowDelay", RegKind.String, "100")
			}),
			new TweakDefinition("privacy.adid", "ID de publicidade", "Privacidade e segundo plano", "Impede que aplicativos usem o ID de publicidade da sua conta.", "Define Enabled = 0 em HKCU\\Software\\Microsoft\\Windows\\CurrentVersion\\AdvertisingInfo.", "Reduzir o rastreamento entre aplicativos para anúncios.", "Comportamental, sem efeito de desempenho. Anúncios continuam aparecendo, apenas menos direcionados.", "Quando você prefere menos personalização de anúncios.", "Aplicativos deixam de usar o ID para anúncios personalizados; nenhum recurso do Windows deixa de funcionar.", TweakRisk.Low, TweakBenefit.NotMeasurable, RestartRequirement.None, new RegistryChange[1]
			{
				new RegistryChange("Software\\Microsoft\\Windows\\CurrentVersion\\AdvertisingInfo", "Enabled", RegKind.DWord, "0")
			}),
			new TweakDefinition("privacy.tailored", "Experiências personalizadas com dados de diagnóstico", "Privacidade e segundo plano", "Impede o uso de dados de diagnóstico para dicas e anúncios personalizados.", "Define TailoredExperiencesWithDiagnosticDataEnabled = 0 em HKCU\\Software\\Microsoft\\Windows\\CurrentVersion\\Privacy.", "Reduzir a personalização baseada em diagnóstico.", "Comportamental, sem efeito de desempenho. Não desativa a telemetria em si.", "Quando você prefere sugestões menos personalizadas do Windows.", "Dicas, sugestões e anúncios do Windows ficam menos personalizados.", TweakRisk.Low, TweakBenefit.NotMeasurable, RestartRequirement.None, new RegistryChange[1]
			{
				new RegistryChange("Software\\Microsoft\\Windows\\CurrentVersion\\Privacy", "TailoredExperiencesWithDiagnosticDataEnabled", RegKind.DWord, "0")
			}),
			new TweakDefinition("gaming.fullscreenoptimizations", "Otimizações de tela inteira", "Gaming", "Desativa globalmente as otimizações de tela inteira do Windows para jogos.", "Define GameDVR_FSEBehavior = 2 em HKCU\\System\\GameConfigStore.", "Permitir comparar o comportamento de jogos com o modo de tela inteira clássico.", "Pode melhorar compatibilidade ou latência em alguns jogos, mas também pode piorar desempenho em outros. O resultado depende do jogo e do hardware.", "Somente para testar jogos que apresentam engasgos, problemas de captura ou comportamento estranho em tela inteira.", "Alt+Tab e captura de tela podem mudar de comportamento; alguns jogos podem perder desempenho. Restaure se notar piora.", TweakRisk.Moderate, TweakBenefit.Expected, RestartRequirement.None, new RegistryChange[1]
			{
				new RegistryChange("System\\GameConfigStore", "GameDVR_FSEBehavior", RegKind.DWord, "2")
			}),
			new TweakDefinition("ui.taskbaranimations", "Animações da barra de tarefas", "Interface do Windows", "Desativa animações visuais da barra de tarefas.", "Define TaskbarAnimations = 0 em HKCU\\Software\\Microsoft\\Windows\\CurrentVersion\\Explorer\\Advanced.", "Deixar a barra de tarefas com resposta mais direta.", "Principalmente visual; pode reduzir animações, sem promessa de ganho de desempenho.", "Quando você prefere menos movimento na interface.", "A barra de tarefas e seus controles ficam sem algumas animações. Pode ser necessário reiniciar o Explorer ou encerrar a sessão.", TweakRisk.Low, TweakBenefit.Visual, RestartRequirement.SignOut, new RegistryChange[1]
			{
				new RegistryChange("Software\\Microsoft\\Windows\\CurrentVersion\\Explorer\\Advanced", "TaskbarAnimations", RegKind.DWord, "0")
			}),
			new TweakDefinition("ui.dragfullwindows", "Mostrar conteúdo ao arrastar janelas", "Interface do Windows", "Exibe apenas o contorno da janela enquanto ela é arrastada.", "Define DragFullWindows = \"0\" (texto) em HKCU\\Control Panel\\Desktop.", "Reduzir o trabalho de redesenho ao mover janelas.", "Pode deixar o arrasto mais leve em GPUs muito modestas; o benefício varia e não é garantido.", "PCs antigos ou quando arrastar janelas apresenta travamentos visuais.", "Durante o arrasto você verá somente o contorno, não o conteúdo da janela. Pode exigir encerrar a sessão.", TweakRisk.Low, TweakBenefit.Visual, RestartRequirement.SignOut, new RegistryChange[1]
			{
				new RegistryChange("Control Panel\\Desktop", "DragFullWindows", RegKind.String, "0")
			}),
			new TweakDefinition("ui.listviewalphaselect", "Seleção translúcida no Explorer", "Interface do Windows", "Desativa o efeito translúcido ao selecionar itens no Explorador de Arquivos.", "Define ListviewAlphaSelect = 0 em HKCU\\Software\\Microsoft\\Windows\\CurrentVersion\\Explorer\\Advanced.", "Simplificar efeitos visuais do Explorer.", "Principalmente visual, sem promessa de ganho mensurável de desempenho.", "Quando você prefere seleção sólida e menos efeitos na interface.", "A caixa de seleção e itens selecionados perdem o efeito translúcido. Pode ser necessário reiniciar o Explorer ou encerrar a sessão.", TweakRisk.Low, TweakBenefit.Visual, RestartRequirement.SignOut, new RegistryChange[1]
			{
				new RegistryChange("Software\\Microsoft\\Windows\\CurrentVersion\\Explorer\\Advanced", "ListviewAlphaSelect", RegKind.DWord, "0")
			}),
			new TweakDefinition("privacy.searchsuggestions", "Sugestões e pesquisa online no menu Iniciar", "Privacidade e segundo plano", "Desativa sugestões online e resultados da web na pesquisa do Windows.", "Define BingSearchEnabled = 0 e DisableSearchBoxSuggestions = 1 em HKCU\\Software\\Microsoft\\Windows\\CurrentVersion\\Search.", "Limitar a pesquisa do menu Iniciar ao conteúdo local e reduzir sugestões online.", "Privacidade e comportamento; não é um ajuste de desempenho.", "Quando você não usa resultados da web na pesquisa do Windows.", "A pesquisa deixa de mostrar resultados e sugestões da web. Alguns recursos online de pesquisa ficam indisponíveis.", TweakRisk.Low, TweakBenefit.NotMeasurable, RestartRequirement.None, new RegistryChange[2]
			{
				new RegistryChange("Software\\Microsoft\\Windows\\CurrentVersion\\Search", "BingSearchEnabled", RegKind.DWord, "0"),
				new RegistryChange("Software\\Microsoft\\Windows\\CurrentVersion\\Search", "DisableSearchBoxSuggestions", RegKind.DWord, "1")
			}, 19041, null, "Disponível no Windows 10 versão 2004 ou superior e no Windows 11; a apresentação dos resultados pode variar por versão."),
			new TweakDefinition("privacy.toastnotifications", "Notificações de aplicativos", "Privacidade e segundo plano", "Desativa as notificações popup de aplicativos para a sua conta.", "Define ToastEnabled = 0 em HKCU\\Software\\Microsoft\\Windows\\CurrentVersion\\PushNotifications.", "Evitar interrupções e atividade visual de notificações.", "Comportamental; não promete melhoria de FPS ou desempenho.", "Durante jogos ou quando você prefere não receber avisos popup.", "Você pode perder avisos importantes de aplicativos, mensagens e lembretes. A restauração devolve a configuração anterior.", TweakRisk.Moderate, TweakBenefit.NotMeasurable, RestartRequirement.None, new RegistryChange[1]
			{
				new RegistryChange("Software\\Microsoft\\Windows\\CurrentVersion\\PushNotifications", "ToastEnabled", RegKind.DWord, "0")
			}),
			new TweakDefinition("privacy.startsuggestions", "Sugestões de aplicativos no menu Iniciar", "Privacidade e segundo plano", "Desativa sugestões e aplicativos promovidos no menu Iniciar.", "Define SubscribedContent-338389Enabled = 0 em HKCU\\Software\\Microsoft\\Windows\\CurrentVersion\\ContentDeliveryManager.", "Reduzir recomendações e conteúdo promocional do Windows.", "Privacidade e preferência visual, sem efeito de desempenho.", "Quando você quer um menu Iniciar sem sugestões de aplicativos.", "Aplicativos e conteúdos sugeridos deixam de aparecer; aplicativos já instalados não são removidos.", TweakRisk.Low, TweakBenefit.NotMeasurable, RestartRequirement.None, new RegistryChange[1]
			{
				new RegistryChange("Software\\Microsoft\\Windows\\CurrentVersion\\ContentDeliveryManager", "SubscribedContent-338389Enabled", RegKind.DWord, "0")
			}),
			null,
			null,
			null
		};
		RegistryChange[] changes = new RegistryChange[2]
		{
			new RegistryChange("Software\\Microsoft\\Windows\\CurrentVersion\\BackgroundAccessApplications", "GlobalUserDisabled", RegKind.DWord, "1"),
			new RegistryChange("Software\\Microsoft\\Windows\\CurrentVersion\\Search", "BackgroundAppGlobalToggle", RegKind.DWord, "0")
		};
		int? maxBuild = 21999;
		obj[14] = new TweakDefinition("privacy.bgapps", "Aplicativos da Microsoft Store em segundo plano", "Privacidade e segundo plano", "Impede que aplicativos da Store executem em segundo plano (Windows 10).", "Define GlobalUserDisabled = 1 (HKCU\\Software\\Microsoft\\Windows\\CurrentVersion\\BackgroundAccessApplications) e BackgroundAppGlobalToggle = 0 (HKCU\\Software\\Microsoft\\Windows\\CurrentVersion\\Search), os valores usados pela página de Configurações do Windows 10. No Windows 11 a configuração é por aplicativo, por isso este ajuste fica indisponível.", "Menos atividade de aplicativos da Store quando fechados.", "Esperado, dependente do cenário: menos tarefas em segundo plano e, em notebooks, possível economia de bateria. Não verificado por medição neste PC.", "PCs com muitos aplicativos da Store instalados e poucos recursos.", "Aplicativos da Store deixam de atualizar blocos, sincronizar e receber notificações em segundo plano; e-mail, calendário e mensageiros da Store podem atrasar avisos.", TweakRisk.Moderate, TweakBenefit.Expected, RestartRequirement.None, changes, null, maxBuild, "Disponível apenas no Windows 10. No Windows 11 a permissão é configurada por aplicativo.");
		obj[15] = new TweakDefinition("gaming.mouseprecision", "Aceleração do mouse (precisão do ponteiro)", "Gaming", "Desativa a aceleração do ponteiro para manter um movimento mais consistente.", "Define MouseSpeed, MouseThreshold1 e MouseThreshold2 como \"0\" em HKCU\\Control Panel\\Mouse, equivalente a desmarcar \"Aprimorar precisão do ponteiro\".", "Manter a mesma relação entre movimento físico e deslocamento do cursor, útil para memória muscular em jogos.", "Muda consistência e controle; não reduz a latência elétrica do mouse nem garante menor input lag.", "Jogadores que preferem mira sem aceleração do Windows. Jogos com entrada raw podem ignorar essa configuração.", "O cursor pode parecer mais lento ou diferente fora dos jogos. Pode ser necessário encerrar a sessão para todos os programas reconhecerem a mudança.", TweakRisk.Low, TweakBenefit.Visual, RestartRequirement.SignOut, new RegistryChange[3]
		{
			new RegistryChange("Control Panel\\Mouse", "MouseSpeed", RegKind.String, "0"),
			new RegistryChange("Control Panel\\Mouse", "MouseThreshold1", RegKind.String, "0"),
			new RegistryChange("Control Panel\\Mouse", "MouseThreshold2", RegKind.String, "0")
		});
		obj[16] = new TweakDefinition("gaming.keyboardrepeat", "Resposta de repetição do teclado", "Gaming", "Reduz o atraso antes de repetir uma tecla pressionada e aumenta a velocidade da repetição.", "Define KeyboardDelay = \"0\" e KeyboardSpeed = \"31\" em HKCU\\Control Panel\\Keyboard.", "Fazer a repetição de caracteres começar antes, preferência útil em menus e digitação.", "Altera a repetição de teclas, não o tempo de resposta do primeiro toque nem a taxa de polling do teclado.", "Quando você quer repetição mais rápida ao segurar uma tecla.", "Caracteres podem se repetir antes do esperado. Não é um ajuste de input delay para jogos.", TweakRisk.Low, TweakBenefit.Visual, RestartRequirement.SignOut, new RegistryChange[2]
		{
			new RegistryChange("Control Panel\\Keyboard", "KeyboardDelay", RegKind.String, "0"),
			new RegistryChange("Control Panel\\Keyboard", "KeyboardSpeed", RegKind.String, "31")
		});
		All = obj;
		Profiles = new TweakProfile[4]
		{
			new TweakProfile("balanced", "Equilibrado", "Ajustes simples e de baixo risco: Modo de Jogo explícito e menos personalização de anúncios.", new string[3] { "gaming.gamemode", "privacy.adid", "privacy.tailored" }),
			new TweakProfile("gaming", "Gaming", "Reduz atividade em segundo plano durante jogos. Não toca em Defender, firewall nem atualizações e não promete mais FPS ou menos ping.", new string[3] { "gaming.gamemode", "gaming.gamedvr", "privacy.bgapps" }),
			new TweakProfile("lowbackground", "Baixa interferência em segundo plano", "Menos captura, personalização e atividade de aplicativos em segundo plano.", new string[4] { "gaming.gamedvr", "privacy.adid", "privacy.tailored", "privacy.bgapps" }),
			new TweakProfile("custom", "Personalizado", "Escolha manualmente os ajustes que deseja.", Array.Empty<string>())
		};
	}
}
