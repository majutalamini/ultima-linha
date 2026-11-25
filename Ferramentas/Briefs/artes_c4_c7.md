# Fichas de arte — Cenários 4 a 7 (para fazer no Blender)

Este documento é para o Codex montar cada objeto no Blender e renderizar como **pixel art 2D de vista lateral**. Os PNGs entram por cima de fundos que já existem (pixel art pintada, escura, suja). O objetivo é que os objetos pareçam fazer parte do mesmo quadro.

## Regras gerais (valem para todas as fichas)

**Anexe sempre como referência visual:**
- `Assets/Art/Cenarios4a7/c6_meio.png` (túnel)
- `Assets/Art/Cenarios4a7/c5_painel_b.png` (escritório)
- `Assets/Art/Cenarios4a7/c4_painel_b.png` (sala de controle)
- `Assets/Art/Cenarios4a7/c7_painel_b.png` (plataforma final)

**Câmera e render:**
- Câmera **ortográfica**, olhando o objeto **exatamente de lado** (perfil puro), no máximo uns 5° de cima. Sem ponto de fuga, sem perspectiva.
- Render no tamanho final exato da ficha (em px), **fundo transparente** (Film → Transparent), PNG RGBA 8 bits.
- **Sem antialiasing**: filtro de pixel 0 (Cycles: Film → Pixel Filter 0,01; EEVEE: Filter Size 0). Também vale renderizar 4× maior e reduzir com vizinho mais próximo.
- Bordas duras. Nada de sombra projetada no "chão" do PNG, só a sombra no próprio objeto (a não ser que a ficha peça).
- Contorno: **sem** linha preta de contorno. A separação vem do valor (claro/escuro), como nos fundos.

**Escala:** o jogo usa **58 px = 1 unidade**. Um personagem tem ~222 px de altura (~1,75 m), então **1 metro ≈ 127 px**. Os tamanhos de cada ficha já estão em px finais.

**Luz e material:**
- Uma luz fluorescente **fria vinda de cima**, levemente da frente (luz de área branco-azulada, ~6500 K), mais uma luz de preenchimento muito fraca e quente vinda de baixo (rebote do chão sujo).
- Tudo velho: arestas gastas, ferrugem nas quinas, poeira acumulada em cima, manchas de umidade escorrendo para baixo. Nenhuma superfície limpa ou brilhante, com no máximo um brilho especular pequeno em metal molhado.
- Use shader **Toon/Diffuse com 3 a 5 faixas de sombra** (Shader to RGB + Color Ramp constante), não PBR liso. Isso aproxima do sombreamento em blocos dos fundos.
- Textura de sujeira: noise em escala grande, multiplicando a cor base.

**Paleta:** os fundos são muito escuros e dessaturados. Cores-guia (o jogo clareia tudo um pouco por cima):
- Túnel (C6): `#080807 #0f0e0a #15130e #1f1d16 #32322a`, ferrugem `#3a2416`, concreto claro `#4a4a40`
- Escritório (C5): `#070705 #110d0a #191610 #26221c`, madeira `#2a1b12`, vermelho escuro `#3a0e0b`
- Sala de controle (C4): `#0b0a08 #151310 #1b1a17`, verde-oliva `#2c3324`, amarelo de aviso apagado `#6b5a1e`
- Sangue: **escuro**, quase preto quando seco: `#1a0504 #2e0907 #4a0f0b`, com no máximo `#6e1510` no ponto mais fresco/molhado. Nunca vermelho vivo.

Não se preocupe em acertar a paleta: eu reduzo todo PNG para a paleta de 48 cores do cenário depois. Acerte **forma, volume, luz e sujeira**.

**Entrega:** cada PNG com o nome exato da ficha, numa pasta `Ferramentas/Briefs/entrega/`. Se puder, mande também o `.blend`.

---

## Cenário 6 — o túnel

Concreto úmido, cascalho, cabos. O personagem corre da esquerda para a direita, pulando os obstáculos com o trem atrás.

### `c6_caixa.png` — 64×64 px, pivô no pé (centro de baixo)
Caixote de madeira de manutenção ferroviária, cúbico, ~0,5 m. Tábuas horizontais grossas com frestas, duas ripas diagonais em X na face lateral, cantoneiras de metal enferrujado nas quinas e pregos. Madeira escura e úmida (marrom acinzentado), a de baixo mais escura e apodrecida. Um estêncil de tinta branca meio apagado (só manchas, sem letras legíveis). Poeira clara em cima. Ele é empilhado de 2 em 2, então a face de cima precisa ser plana.

### `c6_cavalete.png` — 112×72 px, pivô no pé
Cavalete de bloqueio de obra ferroviária, ~0,9 m de largura × 0,55 m de altura. Uma tábua horizontal larga pintada em faixas diagonais **amarelo e preto**, muito descascada e encardida (amarelo quase ocre `#6b5a1e`), sobre dois pés de metal em A, enferrujados. Um dos pés levemente torto. Uma luz de aviso redonda, apagada e rachada, presa no canto de cima.

### `c6_entulho.png` — 132×70 px, pivô no pé
Monte de entulho que caiu do teto do túnel: blocos de concreto quebrados de tamanhos variados, com vergalhões enferrujados saindo dobrados, pó cinza em volta e um pedaço de cano. Silhueta irregular, mais alta à esquerda (70 px) e caindo para a direita (~35 px). Base achatada no chão.

### `c6_buraco.png` — 238×72 px, pivô em cima (centro do topo)
**Este é o mais importante.** Um trecho onde o passadiço de concreto desabou e abriu um vão. Visto de lado:
- Nas pontas esquerda e direita, a **beirada quebrada** do passadiço (concreto rachado, vergalhões pendurados).
- No meio, o vão: **escuro quase preto**, descendo até a borda de baixo do PNG.
- **Os dois trilhos continuam por cima do vão**, suspensos, contínuos de ponta a ponta: o perfil do trilho é um "I" de aço escuro, ~6 px de altura, na faixa dos 10 px de cima.
- Embaixo deles, **2 ou 3 dormentes de madeira quebrados** pendurados tortos, e o resto caiu.

A leitura tem que ser "o chão cedeu, mas os trilhos ainda estão lá", porque o trem passa por cima sem problema e o personagem cai entre os dormentes.

### `c6_trilho.png` — 116×24 px, pivô em cima, **emendável na horizontal** (a borda esquerda encaixa na direita)
O trilho visto de lado, deitado no passadiço por onde o personagem anda, repetido ao longo do túnel:
- Faixa de cima: o trilho de aço (perfil, ~6 px), topo um pouco mais claro e gasto (brilho de uso).
- Embaixo: dormentes de madeira escura vistos de lado (blocos ~20 px de largura, um a cada 58 px), com placas de fixação e grampos enferrujados.
- Entre eles, cascalho.

O topo do trilho fica na linha onde o pé do personagem pisa.

### `c6_trem.png` — 973×325 px, pivô no pé
Um trem de metrô japonês antigo (anos 70–80), visto **de lado**, vindo da esquerda para a direita (a frente fica à **direita** do PNG). Deve ter:
- Frente: cabine com para-brisa escuro, **farol aceso** (um disco branco-amarelado, com o brilho em si saindo do jogo), placa de destino apagada.
- O primeiro vagão inteiro, com o começo do segundo cortado na borda esquerda.
- Lataria de aço inox encardida com uma faixa colorida desbotada (verde ou laranja, bem dessaturada).
- Janelas escuras com um reflexo frio, portas duplas, rodas e truques escuros embaixo, saias com sujeira e ferrugem.

As rodas apoiam no trilho, na borda de baixo do PNG.

---

## Cenário 5 — o escritório do chefe

Carpete escuro, madeira escura, papel de parede bege descascando. Um homem enforcado no meio da sala, com uma cadeira caída embaixo e sangue no chão.

### `c5_corda.png` — 24×190 px, pivô em cima (centro do topo)
Corda grossa de sisal/cânhamo, **trançada** (as espirais da trança visíveis em blocos de 2–3 px), cor palha velha e encardida `#5a4a30` → `#2e2618` na sombra:
- Em cima, amarrada num cano/viga com 2 voltas e um nó.
- **Não é reta**: tem uma curva leve, como corda real esticada por peso com uma pequena torção.
- Fiapos soltos saindo aqui e ali.

Embaixo, a corda termina no **nó de forca** (as voltas enroladas, ~40 px de altura), mas **sem a laçada**, porque o pescoço do corpo entra por baixo no jogo.

### `cadeira_caida.png` — 110×60 px, pivô no pé
Uma cadeira de madeira de escritório antiga (encosto de ripas, assento de madeira, pés torneados), **tombada de lado no chão**, com o encosto para a esquerda e os pés apontando para a direita, um deles quebrado. Madeira escura com verniz descascado `#2a1b12`. Bate com a mesa do diretor.

### `sangue_chefe.png` — 140×26 px, pivô no centro
Poça de sangue no carpete, embaixo dos pés do enforcado, vista quase de lado (bem achatada):
- Forma irregular, mais grossa no centro, com bordas que **entram nas fibras do carpete** (não é uma elipse lisa).
- Sangue **escuro**: centro um pouco mais brilhante e molhado (`#4a0f0b` com um reflexo pequeno), bordas quase pretas e secas (`#1a0504`).
- Algumas **gotas** isoladas em volta e um pequeno rastro de pingos para a direita (por onde o personagem pisa).

### `sangue_pegadas.png` — 160×14 px, pivô no centro
Pegadas de sapato de sangue no carpete, saindo da poça para a direita, cada vez mais fracas (5 ou 6 pegadas, a última quase invisível). Mesma cor de sangue escuro.

### `gaveta_frente.png` — 88×55 px, pivô em cima
A frente da gaveta de um arquivo de aço alto: chapa cinza-esverdeada amassada, puxador de metal, porta-etiqueta vazio, ferrugem nas bordas. Ela desliza para fora no jogo.

### `gaveta_dentro.png` — 88×34 px, pivô em cima
O interior da gaveta aberta, visto **um pouco de cima** (15–20°, a única exceção à vista lateral): pastas suspensas de papel pardo amassadas, folhas saindo, poeira. **No meio, um espaço vazio** de ~30×10 px na frente das pastas, onde a chave aparece.

### `chave.png` — 30×12 px, pivô no centro
Chave antiga de latão, deitada: cabeça redonda com furo, haste, dentes simples. Latão escurecido, com o brilho só num pixel ou dois. Pequena e discreta (a atual é grande e amarelo-vivo demais).

---

## Cenário 4 — a sala de controle

### `c4_gaveta_frente.png` — 72×22 px, pivô em cima
A frente da gaveta de cima do gaveteiro da mesa de supervisor (metal cinza escuro, puxador comprido, um **cadeado de código de 4 dígitos** pendurado/embutido à direita).

### `c4_gaveta_dentro.png` — 72×28 px, pivô em cima
Interior da gaveta visto um pouco de cima: papéis velhos, um grampeador, canetas. **Espaço livre no meio** para a alavanca.

### `c4_alavanca.png` — 46×12 px, pivô no centro
A alavanca solta, que é a 4ª alavanca do painel de energia, **deitada** dentro da gaveta: um cabo de metal reto com manopla de borracha vermelha gasta numa ponta e o encaixe quadrado/garfo na outra. Mesmo estilo das alavancas que já estão no painel (anexe `Assets/Art/Cenario1/Objetos/alavanca_cabo.png` como referência).

### Painel de luzes (tela do puzzle, aparece por cima do jogo, 2× maior)
São quatro arquivos, todos sem perspectiva, de frente:
- **`painel_luzes_fundo.png` — 300×180 px.** Uma caixa de controle de metal verde-oliva escuro, vista de frente, aparafusada, com ferrugem nas bordas. Em cima, uma fileira de 4 lâmpadas (encaixes redondos vazios, para as lâmpadas entrarem por cima). Embaixo, 4 fendas verticais com marcação "LIGA" em cima e "DESL" embaixo (pode deixar só as marcas, sem letra legível). Plaquinha de aviso amarelo e preta.
- **`painel_lampada_acesa.png` / `painel_lampada_apagada.png` — 32×32 px.** Lâmpada de sinalização com grade de proteção. Acesa: âmbar quente com brilho. Apagada: vidro escuro e sujo.
- **`painel_alavanca.png` — 20×56 px.** A manopla e a haste de uma alavanca vista de frente. O jogo vira ela para cima ou para baixo.

---

## Comuns — sangue na tela e no jornal

### `sangue_tela_1.png` a `sangue_tela_4.png` — 480×270 px cada, transparente
Respingos de sangue **na lente/na tela**, para o momento do atropelamento e do tiro (o jogo amplia 4× para 1920×1080). Cada um com um formato diferente:
1. Respingo grande vindo do canto inferior esquerdo, com gotas voando.
2. Respingo do canto superior direito, com uma gota escorrendo.
3. Gotas espalhadas finas, mais leve, para o tiro.
4. Mancha grande no centro-baixo, com escorridos verticais.

Regras:
- Sangue escuro e espesso, com bordas que viram gotas pequenas.
- Cada mancha tem um núcleo opaco e bordas um pouco translúcidas (alpha 60–80 %).
- Feito como **pixel art**, com blocos visíveis (não fotográfico).
- Sem nada além do sangue: o resto é transparente.

### `jornal_manchas.png` — 600×520 px, transparente (mesmo tamanho de `Assets/Art/Cenario7/jornal_papel.png`)
Manchas de sangue **seco e escuro** sobre o jornal, para os finais violentos:
- Uma marca de dedo/mão parcial num canto.
- Duas ou três gotas secas.
- Um respingo atravessando a borda.

A cor é marrom-avermelhado quase preto (`#2e0907` → `#1a0504`), absorvido no papel (bordas irregulares e um pouco mais claras onde secou). Não cobrir a manchete nem o centro da foto.

---

## Personagens (não fazer no Blender)

Os quadros de animação dos personagens seguem o caminho de sempre: imagem gerada pelo ChatGPT, folha de fundo verde, cortada pelo `Ferramentas/PixelArt/fatia.py`.

Anexe sempre a folha `parado` do personagem como referência de estilo. Texto base de cada folha:

> Folha de animação em pixel art, mesmo personagem, roupa, traço, tamanho de pixel e paleta da imagem anexa, vista de perfil virado para a direita, N poses lado a lado da esquerda para a direita com espaço entre elas, todas na mesma escala e com os pés na mesma linha, fundo verde chapado #00FF00, sem sombra no chão, sem texto.

Salve em `Ferramentas/PixelArt/folhas/<personagem>/` com o nome indicado:

| Arquivo | Poses | Descrição |
|---|---|---|
| `kai/kai empurra.png` | 6 | Kai empurra alguém com as duas mãos: prepara (recua o tronco), avança, braços esticados no impacto, segue o movimento desequilibrado, recupera, fica parado olhando para baixo. |
| `ren/ren queda.png` | 6 | Ren é empurrado pelas costas: tranco para frente, perde o equilíbrio na beirada com os braços abertos, o tronco inclina para frente, um pé sai do chão, cai para frente quase deitado no ar, com os braços tentando agarrar. |
| `kai/kai briga.png` | 6 | Kai agarrando o pulso armado de outra pessoa (só o Kai, de perfil): puxa, empurra, torce, escorrega, recupera, arranca. |
| `souta/souta briga.png` | 6 | Souta segurando uma arma com as duas mãos enquanto é puxado (de perfil, virado para a **esquerda**): resiste, puxa de volta, perde o equilíbrio, firma o pé, aponta para cima, solta. |
| `souta/souta morre.png` | 6 | Souta leva um tiro no peito: impacto (tronco vai para trás, a mão vai ao peito), cambaleia, cai de joelhos, tomba para frente/lado, deitado de lado, deitado imóvel. |

Quando as folhas chegarem, eu corto e ligo nas animações do Cenário 7.
