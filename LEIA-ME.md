# Códigos na Tela

Mostra no canto da tela do computador os códigos de verificação que chegam no celular, já copiados para colar com Ctrl+V. Fica na bandeja do Windows, sem microfone, sem IA e sem assistente.

## Instalar

1. Copie `CodigosNaTela.exe` para uma pasta sua, como Documentos. Não precisa instalar nada.
2. Abra. Como o programa não tem assinatura digital, o Windows pode mostrar um aviso azul: "Mais informações", "Executar assim mesmo".
3. Clique em **Ver um exemplo** para conferir onde o painel aparece.

O passo a passo completo, para iPhone, Android e Telegram, está dentro do programa: botão **Tutorial** nas configurações ou no menu da bandeja.

## Ligar o iPhone

**Se o iPhone já manda códigos para outro computador:** no app Atalhos, abra a automação, copie o URL da ação "Obter Conteúdo de URL" e cole em **Endereço secreto**. Os dois computadores passam a receber, sem mudar nada no celular.

**Se é a primeira vez:** clique em **Criar um endereço novo**, depois em **Copiar endereço**, e siga o **Tutorial**.

O botão **Testar** manda um código de mentira pelo mesmo caminho.

## Ligar o Android

Use o app gratuito MacroDroid, com um gatilho de SMS recebido e uma ação de solicitação HTTP. Os passos estão na aba Android do **Tutorial**. O Android 17 pode segurar por 3 horas os SMS com código; nesse caso, use o Telegram.

## Ligar o Telegram (opcional)

O bot serve para colar um SMS na conversa e ver o código no computador. Ele não lê os SMS sozinho: quem faz isso é a automação do celular.

1. No Telegram, abra o @BotFather, mande `/newbot` e escolha um nome.
2. Cole o token no programa e clique em **Conectar**.
3. Mande para o bot a senha que aparece na tela.

Use um bot diferente em cada computador. O Telegram só entrega as mensagens de um bot a um programa por vez.

## Privacidade

- O SMS passa pelo [ntfy.sh](https://ntfy.sh) por um endereço secreto, com o pedido de não guardar a mensagem. Quem tiver o endereço consegue ler o que passar por ele.
- O token e o endereço ficam em `%LOCALAPPDATA%\CodigosNaTela`, cifrados pelo Windows para a sua conta.
- O código sai da área de transferência depois de 2 minutos e não entra no histórico do Win+V.
- Nenhum código é gravado em disco.

## Não conecta?

A rede do trabalho pode bloquear `ntfy.sh` ou `api.telegram.org`. A janela mostra qual dos dois está sem conexão.

## Remover

Desmarque **Iniciar com o Windows**, saia pelo menu da bandeja e apague o EXE e a pasta `%LOCALAPPDATA%\CodigosNaTela`.

Desenvolvido por LeFiM. © 2026 LeFiM
