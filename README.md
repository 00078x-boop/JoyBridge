# JoyBridge · Shadow of the Colossus no console do Jason

**Windows x64 · 0.2.4 experimental · Modo história offline**

> **Atualizando da 0.2.3?** Feche os jogos e encerre o JoyBridge na bandeja. Extraia o novo ZIP, abra o assistente e clique em **Atualizar e iniciar**. Esse passo cria a referência do painel grande. **Usar perfil salvo** sozinho mantém a leitura antiga se essa referência estiver ausente.

Em um PC com DualSense, o jogador confirmou duas aberturas seguidas do Shadow e o retorno ao GTA pelo controle. O registro também confirmou uma terceira abertura com o emulador visível.

Na casa do Jason em GTA VI, sente no sofá, abra o console e selecione **Shadow of the Colossus**. Use **X** no DualSense para abrir o jogo de PS2 em tela cheia e **F2** para encerrar o emulador e retornar ao GTA.

[**Baixar JoyBridge para Windows x64**](https://github.com/00078x-boop/JoyBridge/releases/download/v0.2.4-preview/JoyBridge-0.2.4-preview-Windows-x64.zip) · [Versão e arquivos](https://github.com/00078x-boop/JoyBridge/releases/tag/v0.2.4-preview) · [SHA-256](https://github.com/00078x-boop/JoyBridge/releases/download/v0.2.4-preview/SHA256SUMS-0.2.4.txt)

Extraia o ZIP de Windows e abra **`JoyBridge.exe`**. O botão **Code → Download ZIP** baixa apenas o projeto para compilação.

![Panorama original incluído no JoyBridge](assets/paisagem.png)

*Arte de fundo do mod. As capas são geradas no seu PC durante a instalação.*

## 1. Separe os arquivos

| Componente | Onde obter | O que fazer |
| --- | --- | --- |
| JoyBridge | [Releases](https://github.com/00078x-boop/JoyBridge/releases/tag/v0.2.4-preview) | Extraia o ZIP de Windows inteiro em uma pasta gravável. |
| [VODKA 0.8.1](https://github.com/skuza-oss/vodka/releases/tag/v0.8.1) | Projeto do VODKA | Use a versão Windows x64. Confirme que sua cópia do GTA abre no modo história antes de instalar o mod. |
| [VISE 0.7.1](https://github.com/letilav0/VISE/releases/tag/v0.7.1) | Projeto do VISE | Procure o pacote **Runner Bundle** para Windows x64. Se já estiver funcionando nessa versão, mantenha sua instalação. |
| [PCSX2 2.6.3](https://github.com/PCSX2/pcsx2/releases/tag/v2.6.3) | Projeto do PCSX2 | Versão usada no teste. Há também a [página de downloads](https://pcsx2.net/downloads/). O botão **Instalar PCSX2** pode obter outra versão pelo WinGet. |
| GTA VI, Shadow of the Colossus de PS2 e BIOS do PS2 | Seus próprios arquivos | Use a imagem do seu disco e a BIOS do seu console. Consulte o [guia do PCSX2](https://pcsx2.net/docs/setup/running/). |

O ZIP contém o assistente, dois plugins, um panorama original e documentação. Os jogos, a BIOS, os saves, o emulador, o VODKA, o núcleo do VISE e as texturas prontas do GTA ficam de fora. A Retrofy é opcional.

**Ambiente testado** — GTA VI 1.0.2.1, VODKA 0.8.1, VISE 0.7.1, PCSX2 2.6.3 e DualSense. Outros conjuntos de versões, monitores, proporções, HDR e controles ainda precisam de testes. Projeto independente, experimental e sem vínculo com os fabricantes. Os binários do JoyBridge não têm assinatura digital.

<details>
<summary>Como conferir se o ZIP chegou intacto</summary>

Baixe também `SHA256SUMS-0.2.4.txt` nos arquivos da versão. Abra o PowerShell na pasta dos downloads e rode o comando abaixo.

```powershell
Get-FileHash -Algorithm SHA256 -LiteralPath '.\JoyBridge-0.2.4-preview-Windows-x64.zip' | Format-List Hash
```

Compare o resultado inteiro com a linha do ZIP de Windows. Se houver diferença, descarte o download e confira a origem antes de executar.

</details>

## 2. Prepare os dois jogos

### No GTA

1. Abra o GTA do jeito que costuma abrir. Confira se consegue carregar um save com o console na casa do Jason. No teste usamos **Feng Shui** com cerca de **11%**. Em outro trecho da campanha, a casa ou o console podem estar indisponíveis.
2. Anote qual instalação do VODKA e qual perfil de saves você usa. Feche os jogos e faça uma cópia dos seus saves e do cartão do PCSX2 antes de instalar.
3. Se o VISE ainda estiver ausente, extraia o pacote da versão indicada. Siga o [guia de instalação do VISE](https://github.com/letilav0/VISE/blob/v0.7.1/docs/getting-started.md). No instalador `Install-VISE.cmd`, confirme a pasta que contém **`vodka.exe`**. Verifique se `vise_core.dll` ficou ao lado dele.
4. Confira a estrutura abaixo. O assistente procura a pasta `data` **um nível acima** da pasta do executável. Use uma pasta local com permissão de gravação e sem links de diretório.

```text
Pasta do GTA/
├── data/ttdb/ui/ttdb_ui.ttpf
├── pack/
└── vodka/
    ├── vodka.exe
    ├── vise_core.dll
    └── plugins/
```

Se já existir `texswap.asi`, outro `vise-textures.asi` ou um protótipo antigo de `ConsolePS2.asi`, confira a origem e os backups antes de continuar. O instalador preserva arquivos desconhecidos e pode recusar a instalação. Evite misturar o auxiliar antigo com esta versão.

### No PCSX2

1. Abra `pcsx2-qt.exe`. Configure a BIOS, ative o **cartão de memória do slot 1** e teste o controle. Um perfil portátil dedicado evita que os ajustes do JoyBridge afetem outros jogos.
2. Abra seu Shadow diretamente no emulador. Teste o controle, faça um save e confirme que ele aparece em **Load Game**. Feche o PCSX2.
3. Se precisar instalar o emulador pelo próprio assistente, use **Instalar PCSX2**, selecione `pcsx2-qt.exe` e clique em **Configurar PCSX2**. Faça o teste acima antes de continuar.

## 3. Instale o mod

Abra **`JoyBridge.exe`** na pasta extraída. Mantenha `assets` e `components` ao lado dele.

| Campo do assistente | Selecione |
| --- | --- |
| GTA | O **`vodka.exe`** da instalação que já abre seu GTA com VISE. |
| Emulador | O mesmo **`pcsx2-qt.exe`** usado no teste. |
| Disco | A imagem local de Shadow of the Colossus para PS2. O seletor aceita CSO, CHD, ISO, ISO.GZ, BIN, CUE, MDF e ZSO. Use um arquivo que o seu PCSX2 já abre. |
| Fundo personalizado | Deixe em branco para usar o panorama incluído ou escolha uma imagem PNG ou JPEG sua. |
| Salvar ao sair | Opcional. Ativa a retomada e desliga a confirmação de saída **para todo o perfil selecionado do PCSX2**. O assistente guarda uma cópia das opções antes de alterá-las. |

Com os dois jogos fechados, clique em **Instalar e iniciar**. Aguarde a mensagem de instalação. O JoyBridge fica na bandeja do Windows, perto do relógio. Depois abra o GTA pelo **mesmo launcher e perfil de sempre**, com VISE ativo e em janela sem bordas.

## 4. Jogue no console

1. Carregue o save, vá à casa do Jason e abra o console pelo sofá.
2. Passe pelas três opções. A miniatura do Shadow deve continuar no primeiro lugar. O painel grande muda conforme a seleção. Se ainda estiver vendo a arte do Street Trash, consulte a tabela de problemas antes de confirmar.
3. Volte à primeira capa. Espere a borda branca na primeira opção e o painel grande do Shadow aparecerem juntos. Solte os botões de navegação e pressione **X uma vez**. A miniatura sozinha permanece visível mesmo quando outro jogo está selecionado. Aguarde o PCSX2 vir para a frente. O GTA deve ficar minimizado até a saída. O auxiliar tenta bloquear os comandos enviados a ele enquanto você joga.
4. Salve no Shadow. Pressione **F2** para sair e espere a gravação terminar. Se continuar na seleção dos jogos, use **Voltar** no GTA.

| Ação | Comando |
| --- | --- |
| Abrir o Shadow | **X** no DualSense. Também há suporte previsto para **A** no Xbox, **Enter** ou clique na primeira capa. |
| Voltar ao GTA | **F2** com o Shadow em primeiro plano. Na bandeja há também **Sair do Shadow (F2)**. |
| Sair pelo DualSense | No perfil testado, **Create + Options** juntos. Depende do atalho de desligar a máquina virtual configurado no PCSX2. O instalador não cria essa combinação. |
| Escolher outro save | Segure **Shift** ao abrir o Shadow ou use **Abrir o menu do Shadow na próxima vez** na bandeja. No jogo, selecione **Load Game**. |

**Nas próximas sessões**, abra o JoyBridge, clique em **Usar perfil salvo** e inicie o GTA como de costume. O auxiliar também aceita `JoyBridge.exe --play`.

## 5. Preserve o progresso

- **Cartão virtual** — salve depois de derrotar um colosso ou use Círculo diante de um altar de pedra. Para continuar, abra **Load Game** no Shadow. O save do GTA é independente.
- **Retomada rápida** — com **Salvar ao sair** ativo, o PCSX2 tenta criar um ponto ao fechar normalmente. Na abertura seguinte, o JoyBridge tenta usar o ponto encontrado para aquele disco e emulador. O atalho F2 por si só não garante um save no cartão.
- **Antes de atualizar o emulador**, salve no cartão e copie o cartão e os estados com o PCSX2 fechado. Estados rápidos podem ser incompatíveis entre versões. **Pasta dos saves** na bandeja abre a pasta dos estados, que é diferente da pasta dos cartões.

## Se algo der errado

| Sintoma | O que conferir |
| --- | --- |
| A lista de saves do GTA está vazia | Use o mesmo launcher, perfil e diretório de dados de antes. Abrir o executável diretamente pode usar outra pasta. Evite iniciar uma partida nova ou substituir o automático. |
| Falta a BIOS, o cartão ou o arquivo de configuração | Abra o PCSX2 selecionado, conclua a configuração, ative o slot 1, rode o jogo e saia normalmente. |
| O instalador acusa arquivo modificado | Confira a instalação anterior e outros plugins de texturas. Guarde um backup. Não force a substituição. |
| Aparece a arte original nas três telas | Confira `vise.log` na pasta do VODKA. Procure `vise-textures`, o arquivo `ttdb_ui.ttpf` e a leitura das três texturas. Se aparecer `standby`, confira a estrutura da etapa 2. Reinicie o GTA após corrigir. |
| A capa aparece, mas o X abre o minigame antigo | Confira se o auxiliar 0.2.4 está na bandeja e o GTA em foco. Se veio de outra versão, rode **Atualizar e iniciar** para gerar a referência do painel. Aguarde o fim da troca de capa antes de confirmar. Use a casa do Jason do teste. HDR e filtros de cor podem afetar a leitura da seleção. |
| O Shadow ficou atrás | Selecione a janela do PCSX2 pela barra de tarefas. Confira se o auxiliar é o 0.2.4. O plugin da ponte continua na versão 0.2.2. Se o foco continuar com um dos jogos, F2 também pode encerrar o Shadow. |
| O GTA também recebe comandos | Saia com F2, confira o VISE e a versão do plugin antes de retomar. |
| A retomada não abriu | Verifique **Salvar ao sair**, use o mesmo disco e perfil ou carregue o cartão pelo menu inicial. |

## Teste opcional de cinco aberturas

Repita este ciclo cinco vezes na mesma sessão do GTA. Entre no console, selecione a capa do Shadow e aperte **X** uma vez. Sem mudar de janela, confira se a imagem veio para a frente, se o GTA ficou minimizado e se apenas o Shadow responde. Salve, aperte **F2** e confira se a imagem e os controles do GTA voltaram. Se precisar selecionar o PCSX2 na barra de tarefas, anote a tentativa como falha, mesmo que o registro tenha indicado sucesso.

O auxiliar só marca a abertura como confirmada após observar o foco, a minimização do GTA e três pontos da janela por pelo menos 1,8 segundo. Essa verificação não confirma o que o monitor mostrou depois desse período. Se alternar para outro aplicativo durante a abertura, o auxiliar interrompe a tentativa de trazer a janela para a frente.

## Atualizar, trocar a arte ou remover

Feche o PCSX2 e o GTA. Se o auxiliar estiver na bandeja, selecione **Encerrar JoyBridge**. Para atualizar, extraia o novo ZIP numa pasta nova. Abra o assistente, confira os caminhos, escolha novamente seu fundo personalizado se quiser mantê-lo e use **Atualizar e iniciar**. Para remover, clique em **Remover mod**. O assistente verifica os arquivos antes de removê-los. As opções antigas do PCSX2 só são restauradas automaticamente se o arquivo continuar igual ao gravado pelo assistente.

A personalização é local. Na subpasta `images` ao lado da imagem do disco, o mod procura o nome-base do arquivo seguido de `-cover.png`, `-cover.jpg`, `-image.png` ou `-marquee.png`, nessa ordem. Sem imagem, usa o título em texto. Use apenas arte que você possa utilizar.

## Como funciona e o que compartilhar

O mod monta três texturas no seu computador e o VISE as aplica durante o carregamento. O arquivo original do GTA permanece intacto. A arte é nativa do menu, mas o Shadow roda em uma janela separada do PCSX2. O nome antigo ainda pode aparecer no texto externo do HUD.

O assistente gerencia `plugins/ConsolePS2.asi`, `plugins/vise-textures.asi` e três arquivos `JoyBridge-*.dgtex` em `mods/textures`. O auxiliar verifica a posição do personagem e amostras de cor da miniatura e do painel grande com o GTA ativo. As referências locais são `shadow.rgb` e `painel.rgb`. O perfil, o registro `session.log` e os backups ficam em `%LOCALAPPDATA%\PDA_3D\JoyBridge`.

Para [relatar um erro](https://github.com/00078x-boop/JoyBridge/issues/new/choose), informe versões, resolução, controle e o passo em que ocorreu. Compartilhe apenas as linhas relevantes, sem caminhos pessoais. Não publique a pasta do perfil, discos, BIOS, saves, cartões, texturas geradas ou arquivos do GTA.

## Código e créditos

O código está no repositório e no ZIP **fontes**. Para compilar, use Visual Studio 2022 com C++ x64, .NET Framework 4.8 e PowerShell no Windows. As revisões exatas das duas dependências do VISE estão em [SOURCES.md](SOURCES.md). Com as duas pastas locais, execute na raiz dos fontes.

```powershell
.\build.ps1 -Sdk 'D:\VISE-SDK' -TexturesRepo 'D:\VISE-Textures'
```

O script produz os binários em `release` e executa os testes locais. A [licença do VISE](LICENSE-VISE.txt) acompanha os pacotes e se aplica aos componentes desse projeto de terceiros.
