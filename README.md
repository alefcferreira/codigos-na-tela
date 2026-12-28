# Códigos na Tela

Programa pequeno para Windows que mostra na tela do computador os códigos de verificação que chegam por SMS no celular, já copiados para colar com **Ctrl+V**.

Chega de pegar o celular para ler um código de seis números: o SMS chega, o painel aparece no canto da tela e o código já está copiado.

## O que ele faz

- Fica na bandeja do Windows e abre um painel quando chega um código.
- Copia o código sozinho e o tira da área de transferência depois de 2 minutos.
- Acha o código no meio do texto e ignora valores, telefones, pedidos e finais de cartão.
- Funciona com iPhone, Android e, se quiser, com um bot seu no Telegram.
- Permite escolher o monitor e iniciar com o Windows.
- Traz este mesmo tutorial dentro do programa, no botão **Tutorial**.

Não tem voz, microfone nem IA. É gratuito e não usa serviço pago.

## Como funciona

```mermaid
flowchart LR
    A[SMS no celular] --> B[Automação do celular]
    B --> C[Endereço secreto no ntfy.sh]
    C --> D[Códigos na Tela]
    E[Conversa com o seu bot no Telegram] -.-> D
    D --> F[Painel na tela e código copiado]
```

## Situação dos testes

| Caminho | Situação |
|---|---|
| iPhone, app Atalhos | Testado e funcionando em um aparelho de verdade |
| Android, MacroDroid | O programa recebe e reconhece o formato usado; a macro ainda não foi testada em um aparelho |
| Telegram | Coberto por testes automáticos |

## Instalar

1. Baixe `CodigosNaTela.exe` e copie para uma pasta sua. Não precisa instalar nada. Funciona no Windows de 64 bits.
2. Abra. Como o programa não tem assinatura digital, o Windows pode mostrar um aviso azul: **Mais informações**, **Executar assim mesmo**.
3. Clique em **Ver um exemplo** para conferir onde o painel aparece.

Baixe o `CodigosNaTela.exe` em [Releases](https://github.com/alefcferreira/codigos-na-tela/releases/latest). Para gerar o seu, veja [Compilar](#compilar).

## Tutorial

### Primeiro: o endereço secreto

É o caminho entre o celular e o computador. Quem cria é o próprio programa, não o Telegram.

1. Abra o **Tutorial** no programa e clique em **Copiar meu endereço**. Se ainda não existir, ele é criado na hora.
2. Passe para o celular do jeito que preferir, como nas Mensagens Salvas do Telegram.

> **Não mostre esse endereço a ninguém.** Quem tiver consegue ler os SMS que passarem por ele.

### iPhone, jeito rápido

Para iPhone com iOS 27 e Apple Intelligence (iPhone 15 Pro ou mais novo).

1. No **Tutorial**, clique em **Copiar pedido pronto**. O seu endereço já vai dentro dele.
2. No app Atalhos, crie um atalho novo, escolha a opção de descrever o que você quer e cole o pedido.
3. Confira antes de salvar: os dois gatilhos, o método POST e os campos `sms` e `de`.

O pedido é este, com o seu endereço no lugar indicado:

```text
Crie uma automação que execute imediatamente, sem pedir confirmação e sem me notificar. Gatilho: quando eu receber uma mensagem de qualquer remetente que contenha "código". Adicione também um segundo gatilho igual, para mensagens que contenham "cod". Ação única: Obter Conteúdo de URL, com o endereço https://ntfy.sh/SEU-ENDEREÇO-SECRETO , método POST, corpo do pedido em JSON, com dois campos de texto: "sms" com o conteúdo da mensagem recebida e "de" com o remetente da mensagem recebida. Não mostre nenhum resultado.
```

### iPhone, passo a passo

Os nomes podem mudar um pouco conforme a versão do iOS.

**O gatilho**

1. No app Atalhos, toque em **Automação** e depois no **+**. No iOS 27, as automações ficam junto dos atalhos.
2. Toque em **Mensagem**.
3. Toque no **Remetente** em azul-claro, à esquerda do "é", e troque por **Mensagem**. O da direita abre os contatos.
4. Deve ficar: *Mensagem contém código*.
5. Deixe **Confirmar Antes de Executar** desligado. Em versões antigas, marque **Executar Imediatamente**.

**A ação**

1. Toque em **Buscar**, digite URL e escolha **Obter Conteúdo de URL**.
2. Toque em **URL** e cole o endereço secreto.
3. Toque na setinha ao lado para abrir os detalhes. Em **Método**, escolha **POST**.
4. Em **Corpo do Pedido**, deixe **JSON** e adicione um campo de **Texto**.
5. À esquerda, escreva `sms`. À direita, escolha a variável **Entrada do Atalho**.
6. Para ver quem mandou, adicione outro campo de **Texto** chamado `de`, com **Entrada do Atalho**, toque na etiqueta e escolha **Remetente**.

Depois, crie outra automação igual com a palavra `cod`. Ela pega "codigo", sem acento, e "code".

### Android

Usa o MacroDroid, um app gratuito com anúncios. Uma macro só resolve. Os nomes podem mudar um pouco conforme a versão.

**O gatilho**

1. Instale o MacroDroid pela Play Store, abra e toque em **Adicionar Macro**.
2. Em **Gatilhos**, toque no **+** e escolha **SMS Recebido** (SMS Received).
3. Escolha **Qualquer Número** (Any Number).
4. No conteúdo da mensagem, escolha **Contém** (Contains) e escreva `código`.
5. Adicione um segundo gatilho igual, com `cod`.
6. Autorize o app a ler SMS quando o celular pedir.

**A ação**

1. Em **Ações**, toque no **+** e escolha **Solicitação HTTP** (HTTP Request).
2. Em método, escolha **POST**. Em URL, cole o endereço secreto.
3. No corpo do conteúdo (Content Body), escolha `text/plain` e escreva só `{sms_message}`.
4. Salve e deixe a macro ligada.
5. Nas configurações do Android, em **Aplicativos**, **MacroDroid**, **Bateria**, escolha **Sem restrições**.

> **Android 17:** o sistema pode segurar por 3 horas os SMS com código antes de liberar para outros apps. O programa não tem como mudar isso. Se acontecer, use o Telegram.

### Telegram (opcional)

Funciona em qualquer celular. Você cola um SMS na conversa com o seu bot e o código aparece no computador. O bot não lê os SMS sozinho.

1. No Telegram, procure por **@BotFather**, com o selo azul de verificado, e mande `/newbot`.
2. Escolha um nome e um nome de usuário que termine em `bot`.
3. Ele responde com o link do bot, como `t.me/meus_codigos_123_bot`, e com o token.
4. No programa, cole o token em **Telegram** e clique em **Conectar**.
5. Clique em **Copiar senha**, abra o link do bot, toque em **Começar** e mande a senha.

O token é a chave do bot: não mostre a ninguém. Se vazar, mande `/revoke` ao @BotFather. Use um bot diferente em cada computador.

### Testar

1. Nas configurações, clique em **Testar**. Se o código aparecer, o computador está pronto.
2. Peça para alguém mandar um SMS para o celular: *Seu código é 482913*.
3. Se só o primeiro funcionar, o problema está na automação do celular. Confira o endereço e o método POST.

Se nada conectar, a rede pode estar bloqueando `ntfy.sh` ou `api.telegram.org`.

## Privacidade

- O SMS passa pelo [ntfy.sh](https://ntfy.sh) por um endereço secreto, com o pedido de não guardar a mensagem.
- O token e o endereço ficam em `%LOCALAPPDATA%\CodigosNaTela`, cifrados pelo Windows para a sua conta.
- Nenhum código é gravado em disco, nem entra no histórico do Win+V.
- O registro de erros guarda só o tipo e o lugar do erro, nunca códigos, token ou endereço.

## Compilar

Precisa do [SDK do .NET 10](https://dotnet.microsoft.com/download) no Windows.

```powershell
cd codigo
.\montar.bat
```

O script roda os testes e gera o EXE portátil em `codigo\pronto`.

| Pasta | O que tem |
|---|---|
| `codigo/src/Nucleo` | Acha o código no texto e recebe do ntfy.sh e do Telegram |
| `codigo/src/App` | Bandeja, painel, configurações e tutorial, em WPF |
| `codigo/testes` | Testes automáticos |

As decisões do projeto estão no [RELATORIO.md](RELATORIO.md).

## Autoria

Desenvolvido por LeFiM. © 2026 LeFiM
