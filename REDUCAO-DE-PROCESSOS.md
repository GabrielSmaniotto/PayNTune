# Pay 'n' Tune - Redução de processos – histórico e referência

PC: Ryzen 5 5600X · RTX 4060 · 16 GB · Windows 11 IoT Enterprise LTSC (Evaluation)

## Resultado

| Momento | Processos | svchost | Observação |
|---|---|---|---|
| Início (27/11, recém-ligado) | **173** | 76 | Sem nenhuma otimização de serviços |
| Após desativar serviços (sem reiniciar) | 144 | — | Serviços parados na hora |
| Após reiniciar (agrupamento do svchost ativo) | **124** | 34 | Com o app do Claude aberto (13 processos) |
| Após desligar a VBS (02/12) | **112** | 36 | Com Claude (14), Gerenciador de Tarefas, cmd e PowerShell abertos |

Sem o app do Claude e as janelas de terminal, o PC fica em torno de **95 processos**.

## O que foi feito (e onde está no PayNTune.exe (Pay 'n' Tune))

Grupo **"Serviços e processos em segundo plano"**, salvo indicação.

| # | Medida | Efeito nos processos | Item no programa |
|---|---|---|---|
| 1 | **Agrupar svchost** (`SvcHostSplitThresholdInKB` = 64 GB). Com mais de 3,5 GB de RAM o Windows cria um svchost por serviço; com o limite alto ele junta vários serviços num processo só. | **Maior ganho**: 76 → ~35 svchost | Agrupar serviços em menos processos (svchost) |
| 2 | Telemetria: DiagTrack e dmwappushservice desativados | −1 a 2 | Desativar telemetria |
| 3 | Serviços não essenciais desativados: PcaSvc, InventorySvc, wuqisvc, CDPSvc, MapsBroker, lfsvc, RetailDemo, Fax, WerSvc, diagsvc, WMPNetworkSvc, PhoneSvc, wisvc, SEMgrSvc, WpcMonSvc | −5 a 8 | Desativar serviços não essenciais |
| 4 | SysMain e Windows Search (SearchIndexer, SearchProtocolHost, SearchFilterHost) | −3 a 4 | Desativar SysMain e indexador de pesquisa |
| 5 | Spooler de impressão (spoolsv) | −1 | Desativar serviço de impressão |
| 6 | Diagnóstico: DPS, WdiSystemHost, WdiServiceHost, TrkWks. Protegidos no registro – alterados via `sc.exe` (Gerenciador de Serviços) | −0 a 1 (já estavam agrupados) | Desativar serviços de diagnóstico |
| 7 | Modo manual: TeamViewer, Google Updater (2), WSAIFabricSvc, whesvc | −3 a 5 | Serviços de terceiros e extras no modo manual |
| 8 | 13 tarefas agendadas de telemetria desativadas (Compatibility Appraiser, CEIP, Feedback, Maps, Autochk…) | Evita processos e picos de CPU que surgem no meio do jogo | Desativar tarefas agendadas de telemetria |
| 9 | Edge sem Startup Boost / modo em segundo plano (política) | −6 a 7 msedge | Edge sem rodar em segundo plano |
| 10 | Edge e Opera GX Assistant fora da inicialização | −3 | Tirar Edge e Opera Assistant da inicialização |
| 11 | Dicas do Windows desligadas (SoftLandingTask) | −1 | Desligar dicas e sugestões *(grupo Interface)* |
| 12 | Apps da Loja bloqueados em segundo plano | −0 a 2 | Bloquear apps da Loja em segundo plano *(grupo Interface)* |
| 13 | VBS, Integridade de Memória e Credential Guard desligados | −3 (Secure System, LsaIso, NgcIso) | Desligar VBS… *(grupo Segurança, desmarcado por padrão)* |
| 14 | Fechar na hora: msedge em segundo plano, Opera Assistant, opera_crashreporter, CrossDeviceResume | −10 na hora (não persiste) | Fechar programas desnecessários *(grupo Limpeza)* |

### Novos itens adicionados em 02/12

| # | Medida | Efeito | Padrão no programa |
|---|---|---|---|
| 15 | Desligar o recurso "Continuar" (`IsResumeAllowed` = 0) – o CrossDeviceResume deixa de voltar a cada boot | −1 | Marcado |
| 16 | RmSvc (gerenciamento de rádio / modo avião) desativado – PC de mesa com cabo | −1 | Marcado |
| 17 | cbdhsvc (histórico Win+V) desativado | −1 | Desmarcado (perde o Win+V) |
| 18 | NvContainerLocalSystem em manual | −2 nvcontainer | Desmarcado (perde Alt+Z, gravação e avisos de driver da NVIDIA) |

O log do programa agora mostra **processos antes → depois** de cada execução.

## O que sobra e por que não mexer

| Processos | Motivo para manter |
|---|---|
| ~35 svchost | Serviços do núcleo (RPC, DCOM, rede, áudio, firewall, Windows Update, licenciamento). Vários são marcados pelo Windows para rodar isolados e não agrupam. |
| System, smss, csrss ×2, wininit, winlogon, services, lsass, Registry, dwm, fontdrvhost ×2 | Núcleo do Windows – fechar = tela azul ou logoff |
| explorer, sihost, ShellHost, ShellExperienceHost, StartMenuExperienceHost, SearchHost, TextInputHost, ctfmon, RuntimeBroker, taskhostw, LockApp | Área de trabalho, menu Iniciar, teclado e permissões de apps |
| MsMpEng, NisSrv, MpDefenderCoreService, SecurityHealthService, DefenderSessionHelper, DefenderAiPlatformHost, smartscreen | Antivírus Windows Defender |
| wlms | Licença da edição Evaluation – mexer pode desligar o PC |
| NVDisplay.Container ×2, RtkAudUService64 ×2, audiodg, logi_lamparray_service | Drivers de vídeo, som e iluminação Logitech |
| msedgewebview2 ×6, claude ×14, cowork-svc | App do Claude (fechar o Claude antes de jogar tira ~20 processos) |

**Itens avaliados e descartados:** SSDPSRV e IP Helper (usados por jogos para NAT/UPnP), DusmSvc (quebra a tela de rede), StorSvc (instalação de apps), camsvc (permissões de câmera/microfone), webthreatdefsvc (proteção contra phishing), Delivery Optimization (protegido; já está sem P2P por política).

## Como desfazer

- **PayNTune.exe (Pay 'n' Tune)** → marcar os itens → **Restaurar padrão** (volta ao padrão do Windows).
- **Restauração do Sistema**: pontos "Antes da otimizacao para jogos", "Antes da reducao de processos", "Antes de desligar VBS".

## Observação sobre o Call of Duty (30/11)

O travamento da campanha **não** foi causado por estas otimizações nem pela VBS: começou em 29/11 logo após uma atualização da campanha e foi resolvido renomeando o cache de shaders (`xpak_cache`) e a pasta `players`.
