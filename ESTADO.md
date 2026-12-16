# Estado do projeto

_Última atualização: 2026-12-16, no Mac._

## Onde fiquei
- A v1.2.0 está escrita no ramo `main` (commit 79a617a), **ainda sem compilar nem testar**. O Mac não tem .NET, por decisão do dono (V-1per). A última release publicada continua a ser a v1.1.0.

## Feito nesta sessão
- Aspeto escuro: cartões arredondados; slider, interruptor e medidor desenhados à mão (`src/MyLifeCamController/Ui/`); barra de título escura.
- Cartão do microfone (`MicrophonePanel.cs`): lista de microfones (por omissão o da câmara), volume, silenciar e medidor de nível. Guarda e reaplica, também no `--apply`. Interop Core Audio em `src/MyLifeCamController.Core/Audio/`.
- "Ao iniciar o Windows" passou a ter três opções: não fazer nada / aplicar sem janela (`--apply`) / abrir a app minimizada (`--minimized`, volta a tentar durante 30 s se a câmara ainda não existir).
- Com a janela minimizada, a pré-visualização e o medidor ficam em pausa. Só abre uma janela de cada vez (abrir outra vez traz a janela existente para a frente).
- Testes novos: `MicrophoneMatcherTests`, `StartupCommandTests` e as definições do microfone em `SettingsTests`. READMEs (inglês e português) atualizados.

## Próximo passo (no Windows)
1. `dotnet build` e corrigir os erros de compilação (o código foi escrito sem compilador).
2. `dotnet test --filter Category!=Hardware`, depois `dotnet test` com a câmara ligada.
3. Abrir a app e verificar:
   - o aspeto (cartões, sliders, listas escuras) a 100 % e a 150 % de escala;
   - o microfone: volume, silenciar, o nível a mexer, e se escolhe sozinho o microfone da LifeCam;
   - mudar de língua (a app reinicia sozinha);
   - as três opções de arranque (reiniciar o PC com "abrir minimizada").

## Pendente / à espera do dono (V-1per)
- Publicar a release v1.2.0: só com o OK dele, depois dos testes.
- Há uma release v1.0.0 em rascunho (Draft) no GitHub: perguntar se é para apagar.

## Atenção
- O .NET 9 SDK não estava no PATH do Windows a 2026-12-15: verificar antes de compilar.
- O medidor de nível abre uma captura do microfone. Por isso o Windows mostra o ícone de microfone em uso enquanto a janela está aberta e não minimizada. Se isso incomodar, o medidor pode passar a ligar-se só com um botão.
- Neste projeto não há nada que exista só no Mac.
