# Pay 'n' Tune

Otimizador de jogos para Windows 10/11, com visual neon inspirado no pôr do sol de Vice City.
Você escolhe as otimizações, clica em **Iniciar missão** e acompanha tudo numa tela de log. O botão **Restaurar padrão** volta cada item ao padrão do Windows.

![Pay 'n' Tune](preview.png)

## O que ele faz

32 otimizações em grupos, cada uma com liga/desliga:

- **Energia e processador:** plano Desempenho Máximo, desligar hibernação, prioridade para o programa em primeiro plano.
- **Jogos e placa de vídeo:** Modo de Jogo, desligar Game DVR, HAGS, otimizações para jogos em janela, prioridade no agendador multimídia (MMCSS).
- **Interface e entrada:** sem aceleração do mouse, efeitos visuais leves, apps da Loja sem segundo plano, sem dicas do Windows.
- **Rede:** desligar o algoritmo de Nagle, Windows Update sem P2P.
- **Serviços e processos:** agrupar svchost, telemetria, serviços não essenciais, SysMain/indexador, impressão, diagnóstico (DPS/WDI/TrkWks), tarefas agendadas, Edge em segundo plano, programas na inicialização.
- **Segurança (desligado por padrão):** desligar VBS, Integridade de Memória e Credential Guard. Reduz a segurança do PC.
- **Limpeza:** fechar programas desnecessários, arquivos temporários, limpar a memória RAM em espera.

Detalhes e resultados medidos em [REDUCAO-DE-PROCESSOS.md](REDUCAO-DE-PROCESSOS.md).

## Como usar

1. Baixe o `PayNTune.exe` na página de [Releases](../../releases).
2. Abra (pede permissão de administrador).
3. Deixe ligado **Salvar o jogo antes** para criar um ponto de restauração do Windows.
4. Escolha as missões e clique em **Iniciar missão**. Alguns itens pedem reinício.

Atalho para só limpar a RAM: `PayNTune.exe --limpar-ram`.
Os logs ficam em `C:\ProgramData\PayNTune\logs`.

## Compilar

Não precisa instalar nada: usa o compilador C# que já vem no Windows (.NET Framework 4.x).

```powershell
.\build.ps1
```

`make-icon.ps1` gera o ícone `src\app.ico`.

## Aviso

Use por sua conta e risco. O programa altera registro, serviços e tarefas do Windows. Crie o ponto de restauração antes.
Projeto de fã, sem relação com a Rockstar Games ou a Take-Two. Nenhum logo, fonte ou imagem oficial é usado.
