# Componentes e referências

A versão 0.2.1 adapta a busca da pasta de dados do vise-textures durante a compilação. Se o VODKA estiver numa subpasta do jogo, o componente procura o pacote de interface na pasta superior. A alteração é feita numa cópia local de runtime.cpp.

- [VISE, SDK 1.6](https://github.com/letilav0/VISE/tree/81f76bf3e4a48b5b092cae2b6a53da9c9bdb5ca2) e [vise-textures](https://github.com/letilav0/VISE/tree/9fea479fcf67e9f4b1d04b67640e50acb59873b8/plugins/vise-textures). Os dois componentes usam a mesma revisão do SDK. A licença MIT está em LICENSE-VISE.txt.
- [Estrutura das texturas](https://github.com/holdmysocks/SixNG/blob/HEAD/crates/sixng-core/src/ttpf.rs) e [disposição dos blocos RDNA2](https://github.com/holdmysocks/SixNG/blob/HEAD/crates/sixng-core/src/gfx10.rs). Referência de formato para o leitor local em C#. Nenhum executável do SixNG acompanha o projeto.
- [Guia oficial do PCSX2](https://pcsx2.net/docs/setup/running/) e [FAQ sobre BIOS e jogos](https://github.com/PCSX2/pcsx2/blob/master/pcsx2/Docs/PCSX2_FAQ.md). O aplicativo não inclui o PCSX2. A opção de instalação usa [PCSX2Team.PCSX2](https://github.com/microsoft/winget-pkgs/tree/master/manifests/p/PCSX2Team/PCSX2).
- A paisagem é uma ilustração original gerada para a interface. O logotipo da Retrofy e as texturas resultantes da combinação com os arquivos locais ficam fora do pacote.

A licença de terceiros se refere aos respectivos componentes. Nenhuma licença para o código próprio foi escolhida nesta prévia.
