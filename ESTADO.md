# Estado do projeto

_Última atualização: 2026-12-16, no Mac._

## Onde fiquei
- Última release publicada: v1.1.0 (2026-11-17).
- No Mac (2026-12-16) ficou escrita a v1.2.0 (versão já subida no `.csproj`), **ainda sem compilar nem testar** (o Mac não tem .NET, por decisão do dono (V-1per)):
  - aspeto escuro novo: cartões arredondados, slider, interruptor e medidor desenhados à mão (`src/MyLifeCamController/Ui/`), barra de título escura;
  - cartão do microfone: lista de microfones (por omissão o da câmara), volume, silenciar, medidor de nível; guarda e reaplica (também no `--apply`). Interop Core Audio em `src/MyLifeCamController.Core/Audio/`;
  - "Ao iniciar o Windows": não fazer nada / aplicar sem janela (`--apply`) / abrir a app minimizada (`--minimized`, volta a tentar 30 s se a câmara ainda não existir);
  - minimizada: pré-visualização e medidor em pausa; só uma janela de cada vez (abrir outra vez traz a janela para a frente);
  - testes novos: `MicrophoneMatcherTests`, `StartupCommandTests`, definições do microfone em `SettingsTests`. READMEs atualizados.

## Próximo passo (no Windows)
1. `dotnet build` e corrigir erros de compilação (código escrito sem compilador).
2. `dotnet test --filter Category!=Hardware`, depois `dotnet test` com a câmara ligada.
3. Abrir a app e verificar: aspeto (cartões, sliders, combos escuros, a 100 % e a 150 % de escala), microfone (volume, silenciar, nível a mexer, escolhe o micro da LifeCam), mudar de língua (reinicia sozinha), as três opções de arranque (reiniciar o PC com "abrir minimizada").
4. Se tudo estiver bem: publicar a release v1.2.0 só com o OK do dono (V-1per).

## Pendente / à espera do dono (V-1per)
- Há uma release v1.0.0 em rascunho (Draft) no GitHub: perguntar se é para apagar.

## Atenção
- O .NET 9 SDK não estava no PATH do Windows a 2026-12-15: verificar antes de compilar.
- O medidor de nível abre uma captura do microfone (o Windows mostra o ícone de microfone em uso enquanto a janela está aberta e não minimizada). Se isso incomodar, pode passar a ligar-se só com um botão.
