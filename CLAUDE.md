# My LifeCam Controller: regras do projeto

Lido pelo Claude no Windows e no Mac. As regras gerais estão no `~/.claude/CLAUDE.md` global.

## Ao começar
- Lê `ESTADO.md` e diz ao dono (V-1per) em duas linhas onde ficou e qual é o próximo passo.
- Ao acabar, ou quando o dono (V-1per) disser que vai sair: `/fecho`.

## Projeto
- App Windows (.NET 9, WinForms, `net9.0-windows`) que controla as definições de webcams UVC (feita para a Microsoft LifeCam Studio).
- Repositório **público por escolha do dono (V-1per)**: `V-1per/MyLifeCamController`. Cuidado com o que entra (nada pessoal, nada de segredos). Publicar uma release só com o OK do dono (V-1per).
- Conversa em português; tudo o que vai para o GitHub em inglês. Há dois READMEs (`README.md` em inglês, `README.pt.md` em português): mantém os dois iguais.
- **Só compila e corre no Windows** (precisa do .NET 9 SDK). No Mac dá para ler e editar o código, mas não para testar.
