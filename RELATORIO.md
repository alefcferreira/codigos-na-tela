# Relatório do projeto, para continuar em outro chat

Cole este texto no novo chat, junto com o zip do código.

## O que é

Programa pequeno para Windows que mostra na tela os códigos de verificação recebidos no iPhone. Foi extraído de um assistente de voz maior, só com a parte de receber códigos. Não tem voz, microfone, IA nem controle do computador, e deve continuar assim.

## Como funciona

1. **iPhone:** uma automação do app Atalhos dispara quando chega um SMS com a palavra "código" e manda o texto para `https://ntfy.sh/<endereço secreto>`, em JSON, com os campos `sms` e, se quiser, `de`.
2. **Computador:** o programa fica ligado a esse endereço, acha o código no texto e abre o painel.
3. **Telegram (opcional):** um bot próprio, emparelhado por senha, recebe um SMS colado na conversa e mostra o código do mesmo jeito.

## Arquivos

| Arquivo | Função |
|---|---|
| `src/Nucleo/CodigoDeAcesso.cs` | Acha o código no texto e ignora pedido, valor, telefone e final de cartão |
| `src/Nucleo/CodigosDoCelular.cs` | Escuta o ntfy.sh, reconecta sozinho e lê o que o Atalhos manda |
| `src/Nucleo/Telegram.cs` | Bot: emparelhamento por senha e leitura das mensagens do dono |
| `src/App/App.xaml.cs` | Bandeja, instância única, área de transferência e início com o Windows |
| `src/App/Dados.cs` | Configuração, com token e endereço cifrados pelo Windows (DPAPI) |
| `src/App/PainelDeCodigo.xaml` | O painel com o código |
| `src/App/Ajustes.xaml` | A janela de configurações |
| `src/App/Tutorial.xaml` | O passo a passo para iPhone, Android e Telegram |
| `testes/` | 70 testes de unidade |

## Decisões

- .NET 10, WPF, sem pacotes de terceiros no programa. `montar.bat` testa e gera o EXE portátil.
- Um bot de Telegram por computador. Dois programas no mesmo bot recebem o erro 409.
- O endereço do ntfy.sh pode ser usado em vários computadores ao mesmo tempo.
- O painel não tira o foco do programa em uso e fica no monitor escolhido.
- Códigos, token e endereço nunca vão para o registro de erros.
- Usa o proxy do Windows com o usuário conectado, comum em redes de trabalho.
- Android: pelo MacroDroid, que manda só o texto do SMS, sem JSON, porque aspas e quebras de linha quebrariam o JSON. Os passos ainda não foram conferidos em um celular.  O envio em texto puro foi testado de verdade pelo ntfy.sh, a partir do PC.
- Autoria: sempre LeFiM, programador independente, não empresa. Aparece nas propriedades do EXE, no rodapé das configurações, em "Sobre" na bandeja e no LEIA-ME. Nunca no painel do código nem no ícone. A versão fica só no `App.csproj`.

## O que foi conferido

- Os 70 testes passaram.
- Recebimento por SMS de um iPhone de verdade, em 28/12/2026.
- O EXE foi aberto em um Windows simulado (Wine): painel, configurações, gravação cifrada, instância única e início na bandeja.

## O que falta conferir em um Windows de verdade

- Recebimento pelo ntfy.sh e pelo Telegram na rede do trabalho.
- Painel com dois monitores e ícone na bandeja.
- Início com o Windows.

## Ideias para depois

- Códigos do Gmail e do Hotmail, que o projeto original já lê.
- Lista dos últimos códigos, só na memória.
