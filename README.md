# NAORIKY FILTRO DE IA MODELOS ALLINONE

Busca modelos, LoRAs, plugins e ferramentas de IA e diz qual arquivo baixar para a sua placa de vídeo.

**Abrir:** https://naoriky-vfx.github.io/naoriky-filtro-de-ia/

## Como usar

1. Escolha a sua placa de vídeo, da RTX 3060 à RTX 5090.
2. Digite a sua memória RAM, por exemplo 32, e salve.
3. Digite o que procura, por exemplo "cinema krea 2", e escolha o tipo ao lado: LoRA, modelo, plugin, ferramenta e outros. Também dá para colar um link do Hugging Face, do Civitai ou do GitHub.
4. Clique em **Analisar** no resultado. O melhor arquivo aparece marcado.

## Prompts e skills prontos

No tipo, escolha **Prompt de imagem**, **Prompt de vídeo**, **Prompt de texto** ou **Skill**. Cada resultado mostra o exemplo, o texto e, quando o autor publicou, a seed e as LoRAs. Clique em **Copiar prompt**, ou em **Adaptar com a IA** para reescrever o texto para outro modelo. Todo resultado tem o link do site de origem. Alguns sites só mostram o texto completo na página deles.

## Scanner (opcional, só no computador)

Clique em **Buscar no meu PC** e escolha a pasta ou o disco onde estão os seus modelos. Todas as subpastas entram na busca. O navegador não abre o disco inteiro nem as pastas do Windows: para isso, deixe o **Conectar-IA** ligado, e a janela do Windows abre com todos os discos. O site mostra o que você já tem e quais LoRAs combinam com os seus modelos. Só nomes e tamanhos dos arquivos são lidos, e a lista fica no seu navegador.

## Chat com IA (opcional)

No chat você pode pedir um modelo ou LoRA, e a IA procura e mostra os melhores para a sua placa. Ela também filtra a lista da tela, acha modelos para uma LoRA e monta um conjunto, por exemplo modelo de vídeo, LoRA, voz e upscale. Se a combinação não funciona, ela avisa e sugere outra. Também pode colar o print da página de um modelo e perguntar qual arquivo baixar. Para isso, clique em **Configurar IA** e use a sua própria chave do Claude, Gemini, OpenAI ou OpenRouter.

A chave fica no seu navegador e vai direto para o serviço escolhido. Ela não passa por este site. O uso é cobrado na sua conta. Só marque **Lembrar a chave** em um computador seu.

### Usar a IA do seu PC, sem chave (Windows)

Se você já usa o Claude, o Codex ou o Antigravity no computador, clique em **Configurar IA** e em **Conectar IA do meu PC**. Na primeira vez, o programa **Conectar-IA** é baixado: abra o arquivo e clique em **Pronto**. Ele fica no ícone perto do relógio e, se você deixar marcado, liga junto com o Windows.

- As perguntas usam a sua conta e o seu limite de uso.
- O programa também busca em sites que o navegador não acessa sozinho, como ModelScope, CivArchive, PixAI, RunComfy, SandBase e Voice Models. A partir da versão 1.4 ele se atualiza sozinho: confere neste site se saiu versão nova e só troca se o arquivo for igual ao publicado. Quem tem uma versão anterior precisa baixar uma última vez.

Em Configurar IA dá para escolher o modelo de cada IA; o mais leve já vem escolhido. A busca da IA na internet só é ligada quando a pessoa pede um vídeo de exemplo no chat.
- A busca no PC só começa depois que você escolhe a pasta, e lê apenas nomes e tamanhos.
- O programa só atende este site. A IA recebe a pergunta e responde, sem executar comandos.
- O Windows pode avisar que o programa é desconhecido, porque ele não tem assinatura digital. O código está na pasta `conectar`.
- Para parar, clique com o botão direito no ícone e escolha **Desligar**. Para não ligar mais com o Windows, desmarque a opção no mesmo menu.

## Limites

- As indicações usam o tamanho do arquivo e o nome do formato. São estimativas, não testes na placa.
- Sem a memória RAM preenchida, a conta usa apenas a memória da placa.
- O GitHub aceita poucas buscas por minuto. O site avisa quando isso acontece.
- As imagens de exemplo pertencem aos autores dos modelos.

## Direitos autorais

© 2026 Naoriky. Todos os direitos reservados. Criado por [Evandro Tavares, NET&TEC INFORM@TIC@](https://portfolio.programer.site/).
