# Histórico do JoyBridge

## 0.2.4 experimental · seleção do Shadow

- A TV apareceu menor durante uma gravação. A leitura da faixa abaixo da primeira capa podia divergir do painel selecionado. O auxiliar passou a comparar a miniatura em sete escalas e a conferir a arte grande.
- Depois de voltar ao GTA, a confirmação da primeira opção volta a funcionar quando o jogador solta o botão. Enquanto a seleção identificada está em transição, o auxiliar tenta bloquear a confirmação nativa.
- O assistente gera a referência do painel na instalação ou atualização. Se o perfil ainda não tiver essa referência, o auxiliar mantém a leitura anterior.
- A ponte e o componente de texturas continuam os mesmos. A versão da ponte é 0.2.2.
- Em um PC com DualSense, o jogador confirmou duas aberturas seguidas do Shadow e o retorno ao GTA pelo controle. O registro também confirmou uma terceira abertura com o emulador visível. O teste local do assistente passou em 147 verificações.

## 0.2.3 experimental · abertura em tela cheia

- Na 0.2.2, a primeira abertura bem-sucedida foi seguida por relatos de que o GTA continuou por cima. O registro confirmava apenas o foco da janela por meio segundo.
- O auxiliar agora solicita a minimização do GTA com o Shadow em foco. Antes de registrar sucesso, exige a janela ativa, três pontos visíveis do emulador e o GTA minimizado durante 1,8 segundo. Ao sair, solicita a restauração do GTA.
- A ponte e o componente de texturas continuam os mesmos da 0.2.2. A mudança está no auxiliar. A capa nativa, a pausa dos comandos do GTA e o retorno por F2 foram observados na versão anterior.
- Passaram 141 verificações locais, incluindo cinco ciclos simulados de foco perdido, janela coberta e recuperação. No teste com DualSense, o Shadow veio para a frente nas três aberturas consecutivas. O jogador confirmou duas voltas ao GTA pelo controle. O registro mostrou três pedidos de restauração. O teste foi feito em um único PC.

## 0.2.2 experimental

- Ao confirmar a primeira capa, o plugin solicita o foco da janela do Shadow. O auxiliar verifica se ela ficou à frente e interrompe as tentativas se o jogador abrir outro aplicativo.
- O auxiliar e o plugin precisam ser atualizados juntos.
- Testado em um PC com DualSense. O GTA leu as três texturas, a seleção funcionou e o Shadow abriu em primeiro plano. Na sequência de testes, o controle voltou ao GTA após a saída e o PCSX2 criou um estado de retomada.
- O processo de compilação passou nas verificações da ponte simulada, nos testes de texturas e em 83 verificações do assistente. A instalação em outros computadores permanece experimental.

## 0.2.1

- Corrigida a busca pelo pacote de interface quando o VODKA fica na subpasta do GTA. Isso evita que o plugin carregue sem encontrar as capas.

## 0.2.0

- Assistente de instalação e remoção, três texturas geradas no PC do jogador, abertura pelo primeiro jogo do console, saída com F2 e opção de retomar a partida.
