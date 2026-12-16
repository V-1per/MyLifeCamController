# My LifeCam Controller

[English](README.md) · **Português**

App para Windows que controla todas as definições de uma webcam (foco, exposição, zoom, brilho, balanço de brancos…) e as definições básicas de um microfone (volume, silenciar), feita para a **Microsoft LifeCam Studio** mas compatível com qualquer webcam USB (UVC).

Nasceu de um problema concreto: o autofoco da LifeCam Studio "procura" o foco e a imagem fica desfocada de vez em quando. Com esta app desligas o **Auto** do foco, fixas o valor à mão e ele fica guardado.

## Download

Descarrega o `MyLifeCamController.exe` da [última versão](https://github.com/V-1per/MyLifeCamController/releases/latest). É um ficheiro único, sem instalação. Precisa do [.NET 9 Desktop Runtime](https://dotnet.microsoft.com/download/dotnet/9.0).

## O que faz

- Aspeto **escuro** moderno, com a pré-visualização, o microfone e os controlos da câmara em cartões separados.
- Lista as câmaras ligadas e mostra **todos os controlos que a câmara suporta**, com slider e interruptor **Auto** quando existe modo automático.
- **Pré-visualização** ao vivo (se outra app estiver a usar a câmara, os controlos continuam a funcionar).
- Mostra em tempo real o que os modos automáticos estão a fazer (por exemplo, o valor do foco a mudar).
- **Guarda automaticamente** as alterações por câmara e volta a aplicá-las quando abres a app.
- **Microfone**: escolhe qualquer microfone (por omissão o da própria câmara, se o encontrar), ajusta o volume de entrada, silencia-o e vê um medidor de nível ao vivo. O volume e o silêncio são os mesmos valores das Definições de som do Windows, e ficam guardados e são reaplicados como as definições da câmara.
- **Ao iniciar o Windows** (canto inferior direito), escolhe:
  - *Não fazer nada*;
  - *Aplicar as minhas definições (sem janela)*: a LifeCam volta ao autofoco quando reinicias o PC; isto reaplica as tuas definições em cada arranque e fecha;
  - *Abrir esta app (minimizada)*: a app abre na barra de tarefas em cada arranque e aplica as tuas definições. Enquanto está minimizada, a pré-visualização e o medidor de nível ficam em pausa, para a câmara e o microfone ficarem livres para outras apps.
- Só uma janela de cada vez: abrir a app outra vez traz a janela que já está aberta para a frente.
- Botão **Definições do driver…** que abre a janela nativa do driver.
- **Repor predefinições** volta tudo aos valores de fábrica.
- **Português / English**: escolhe o idioma no canto superior (por omissão segue o idioma do Windows).

## Requisitos

- Windows 10/11
- [.NET 9 Desktop Runtime](https://dotnet.microsoft.com/download/dotnet/9.0) (para correr)
- .NET 9 SDK (só para compilar)

## Compilar e correr

```powershell
dotnet build -c Release
dotnet run --project src/MyLifeCamController -c Release
```

Gerar um executável único em `publish/`:

```powershell
dotnet publish src/MyLifeCamController -c Release -r win-x64 --self-contained false -p:PublishSingleFile=true -o publish
```

> Escolhe a opção "Ao iniciar o Windows" a partir do executável na pasta onde ele vai ficar: o arranque guarda o caminho do executável.

## Testes

```powershell
dotnet test                                  # todos
dotnet test --filter Category!=Hardware      # só os que não precisam de câmara
```

Os testes de hardware usam a câmara real: leem os controlos e mudam o brilho por um instante, repondo o valor original no fim. Se não houver câmara, passam sem fazer nada.

## Linha de comandos

| Comando | O que faz |
| --- | --- |
| `MyLifeCamController.exe` | Abre a janela. |
| `MyLifeCamController.exe --apply` | Aplica as definições guardadas a todas as câmaras e microfones ligados, sem janela (espera até 30 s que a câmara apareça). Escreve um registo em `%APPDATA%\MyLifeCamController\apply.log`. |
| `MyLifeCamController.exe --minimized` | Abre a janela minimizada (usado por "Abrir esta app" no arranque; volta a tentar durante 30 s se a câmara ainda não estiver lá). |

## Como funciona

A app fala diretamente com o driver através das interfaces DirectShow `IAMCameraControl` (foco, exposição, zoom, pan, tilt…) e `IAMVideoProcAmp` (brilho, contraste, balanço de brancos…). O microfone usa o Core Audio do Windows: `IAudioEndpointVolume` (volume, silenciar) e `IAudioMeterInformation` (nível; a app abre uma captura só para o Windows o medir, e o som é deitado fora, nunca é guardado). A interop COM está escrita à mão em `src/MyLifeCamController.Core/DirectShow/Interop.cs` e `src/MyLifeCamController.Core/Audio/CoreAudioInterop.cs`, sem bibliotecas externas.

```
src/
  MyLifeCamController.Core/   lógica sem interface: interop, câmara, microfone, pré-visualização, definições
  MyLifeCamController/        app WinForms (janela, linhas de controlo, cartão do microfone, modo --apply, arranque)
    Ui/                       tema escuro e controlos desenhados à mão (slider, interruptor, medidor, cartões)
tests/
  MyLifeCamController.Tests/  testes xUnit (lógica pura + câmara real)
```

As definições ficam em `%APPDATA%\MyLifeCamController\settings.json`. Só são guardados os controlos que mudaste.

O medidor de nível precisa de acesso ao microfone para apps de ambiente de trabalho (Definições do Windows > Privacidade > Microfone). Sem isso, o volume e o silenciar continuam a funcionar.

## Limitações conhecidas

- Algumas apps (Discord, browsers) podem repor o autofoco quando começam a usar a câmara. Se acontecer, abre a app e as tuas definições voltam a ser aplicadas.
- As definições são guardadas por porta USB: se ligares a câmara a outra porta, o Windows vê-a como outro dispositivo.

## Inspiração

- [WebCam-Settings](https://github.com/Simon311/WebCam-Settings): janela nativa do driver
- [CameraControlLib](https://github.com/marcellarius/CameraControlLib): controlo via DirectShow
- [cfg-cam](https://github.com/SuslikV/cfg-cam): guardar e repor definições
