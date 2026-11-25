# Prompts para o Gemini — objetos e animações dos Cenários 4 a 7

As artes do Blender ficaram limpas e "de plástico" demais perto dos fundos pintados. Estes prompts são para gerar de novo como **pixel art pintada**, no mesmo nível dos fundos.

## Como usar

1. Em **cada** pedido, cole primeiro o **Contexto do jogo** (logo abaixo) e depois o bloco do objeto.
2. Anexe as imagens de referência indicadas em cada bloco. Elas são o mais importante: o Gemini copia o estilo delas melhor do que segue texto.
3. Peça **uma imagem por objeto**. Se sair bom, peça "mais 2 variações" e escolha a melhor.
4. Salve com o nome indicado em `Ferramentas/Briefs/gemini/`. Não precisa acertar o tamanho: eu recorto, reduzo e ajusto a paleta com `Ferramentas/Briefs/importa.py`.

---

## Contexto do jogo (colar no começo de todo pedido)

> Estou fazendo **Última Linha**, um jogo 2D de terror psicológico em pixel art, de vista lateral (como Little Misfortune, Fran Bow, Lone Survivor e Sally Face). O jogo se passa numa estação de metrô japonesa antiga, abandonada e suja, de madrugada. Um rapaz, Kai, tenta fugir com dois colegas e aos poucos descobre que matou o chefe.
>
> **Estilo:** pixel art **pintada à mão**, com blocos de pixel visíveis e sombreamento em vários tons, textura de sujeira, ferrugem, umidade e desgaste. Nada de 3D renderizado, plástico, brilho liso ou vetor. Paleta escura e dessaturada: cinzas frios, marrom, verde-oliva apagado, sombras quase pretas, e vermelho só no sangue e em detalhes. Luz fluorescente fria vinda de cima. **Siga o estilo, o traço, o tamanho de pixel e as cores das imagens anexadas: os objetos vão ficar por cima desses fundos e precisam parecer pintados juntos.**
>
> **Formato da imagem:** um único objeto, inteiro, centralizado, visto **exatamente de lado** (perfil, sem perspectiva de cima e sem ponto de fuga), sobre **fundo verde chapado #00FF00** em toda a volta, sem sombra no chão, sem moldura, sem texto e sem outros objetos. Deixe uma margem de verde em volta.

**Referências para anexar em todos:** `Assets/Art/Cenarios4a7/c6_meio.png` e `Assets/Art/Cenarios4a7/c5_painel_b.png`. Cada bloco diz se há mais alguma.

---

## Prioridade 1 — Cenário 6, o túnel (os que ficaram ruins)

O Kai corre pelo passadiço de concreto de um túnel de metrô, pulando obstáculos, com um trem vindo atrás. Anexe também `Assets/Art/Cenarios4a7/c6_inicio.png`.

### `c6_caixa` — caixote de madeira
**No jogo:** cubo de ~0,5 m (altura do joelho do Kai), empilhado de dois em dois; a face de cima precisa ser plana.
> Um caixote velho de madeira de manutenção ferroviária, visto de lado. Tábuas grossas e escuras, empenadas, com frestas, inchadas de umidade; a de baixo apodrecendo e mais escura. Cantoneiras de ferro enferrujado nas quinas, pregos tortos. Restos de estêncil branco descascado (sem letras legíveis) e poeira acumulada na tampa.

**Liberdade:** pode acrescentar o que contar história. Exemplos: uma etiqueta rasgada, uma corda amarrada, uma tábua lascada, mofo esverdeado, uma mancha escura escorrendo.

### `c6_cavalete` — cavalete de bloqueio
**No jogo:** ~0,9 m de largura × 0,55 m de altura; o Kai pula por cima.
> Um cavalete de bloqueio de obra ferroviária, de lado: uma tábua larga pintada em faixas diagonais amarelo e preto, muito descascada, sobre dois pés de metal em "A", enferrujados, um deles torto. Uma lanterna de aviso redonda, apagada e rachada, presa na ponta. O amarelo é um ocre sujo, não vivo.

**Liberdade:** fita de isolamento rasgada pendurada, um saco de areia no pé, uma placa amassada, pichação apagada.

### `c6_buraco` — chão desabado com os trilhos suspensos
**No jogo:** ~4 m de largura; o Kai cai se não pular, e o trem passa por cima sem problema. **É o mais importante.**
> Um trecho em que o passadiço de concreto do túnel desabou, visto de lado:
> - Nas pontas esquerda e direita, beiradas de concreto quebradas, com vergalhões retorcidos pendurados.
> - No meio, um vão fundo e escuro, quase preto, com um brilho fraco de água lá embaixo.
> - Os dois trilhos de aço continuam retos e inteiros por cima do vão, de ponta a ponta, presos só nas pontas.
> - Pendurados embaixo deles, dois ou três dormentes de madeira quebrados, tortos.
>
> A leitura precisa ser "o chão cedeu, mas os trilhos ainda estão lá". A imagem é bem mais larga que alta (cerca de 3,3 : 1), com os trilhos numa faixa fina no topo.

**Liberdade:** cabos elétricos arrebentados caindo no vão, pedaços de concreto no ar, uma placa de aviso caída, um fio d'água pingando.

### `c6_entulho` — monte de entulho
**No jogo:** ~1,1 m de largura, mais alto à esquerda (~0,55 m) e caindo para a direita.
> Monte de entulho que despencou do teto do túnel, de lado: blocos de concreto quebrados de vários tamanhos, vergalhões enferrujados saindo dobrados, um pedaço de cano, pó cinza em volta. A silhueta é irregular e a base achatada.

**Liberdade:** um capacete de obra amassado, um pedaço de luminária, um sapato velho, poças.

### `c6_trilho` — trilho repetível
**No jogo:** a faixa de chão onde o Kai pisa, repetida o túnel inteiro. **A borda esquerda precisa emendar com a direita.**
> Trilho de metrô visto de lado, numa faixa horizontal comprida e baixa (cerca de 5 : 1): em cima o trilho de aço (topo gasto e mais claro pelo atrito), embaixo os dormentes de madeira escura vistos de lado (um a cada ~1/2 da largura), com placas e grampos enferrujados, e cascalho escuro entre eles. A emenda das bordas esquerda e direita tem que ser perfeita (repetível).

**Liberdade:** pouca. É um tile; manter regular.

### `c6_trem` — o trem que atropela
**No jogo:** atravessa a tela da esquerda para a direita, por cima do Kai.
> Um trem de metrô japonês antigo (anos 70–80), visto exatamente de lado, vindo para a direita (a frente fica no lado direito da imagem):
> - Cabine com para-brisa escuro e farol aceso.
> - O primeiro vagão inteiro e o começo do segundo cortado na borda esquerda.
> - Lataria de inox encardida, com uma faixa colorida desbotada, janelas escuras com reflexo frio, portas duplas, rodas e truques escuros, sujeira, ferrugem e pichação.
>
> A imagem é bem larga (cerca de 3 : 1).

**Liberdade:** amassados, uma janela rachada, uma silhueta escura e borrada dentro de uma janela (só uma sugestão, assustadora), números de vagão apagados.

---

## Prioridade 2 — Cenário 5, o escritório do chefe

O chefe está enforcado no meio da sala, com uma cadeira chutada embaixo e sangue no carpete. Anexe também `Assets/Art/Cenarios4a7/c5_painel_a.png`.

### `c5_corda` — a corda
**No jogo:** ~1,6 m, do cano do teto até a nuca do enforcado (o corpo entra por baixo).
> Uma corda grossa de cânhamo velha, encardida e escurecida, pendurada de um cano: em cima, duas voltas e um nó apertado no cano; ela desce com uma curva leve de peso (não reta) e uma leve torção. A trança aparece em blocos de pixel, com fiapos soltos. Embaixo termina nas voltas do nó de forca, **sem a laçada**. Cor de palha suja e escura, não amarela viva.

**Liberdade:** manchas escuras na corda, um fiapo comprido balançando.

### `cadeira_caida` — a cadeira chutada
> Uma cadeira de madeira antiga de escritório (encosto de ripas, assento de madeira, pés torneados), tombada de lado no chão, com um pé quebrado. Madeira escura, verniz descascado, poeira. Escura o bastante para combinar com o carpete do escritório.

### `sangue_chefe` — a poça
> Poça de sangue escuro e grosso num carpete, vista bem de lado (achatada). Forma irregular entrando nas fibras do carpete, centro mais molhado com um reflexo pequeno, bordas quase pretas e secas, gotas em volta e um rastro de pingos para a direita. Vermelho escuro, quase marrom; nunca vermelho vivo.

### `sangue_pegadas` — pegadas
> Pegadas de sapato de sangue num carpete, de lado e achatadas, indo da esquerda para a direita, cada vez mais fracas (5 ou 6, a última quase sumindo). Faixa comprida e baixa.

### `c5_chave` — a chave
> Chave antiga de latão escurecido, pequena e deitada, com cabeça redonda furada e dentes simples. Pouco brilho (só um ponto). Discreta.

### `gaveta_frente` e `gaveta_dentro` — gaveta do arquivo
> Duas imagens:
> 1. A frente de uma gaveta de arquivo de aço cinza-esverdeado, amassada, com puxador e porta-etiqueta vazio, vista de frente.
> 2. O interior da mesma gaveta aberta, visto um pouco de cima: pastas suspensas de papel pardo amassadas e folhas saindo, com um espaço vazio na frente das pastas.

---

## Prioridade 3 — Cenário 4, a sala de controle

Anexe também `Assets/Art/Cenarios4a7/c4_painel_b.png`.

### `c4_gaveta_frente` e `c4_gaveta_dentro`
> Duas imagens:
> 1. A frente da gaveta de cima da mesa de um supervisor: metal cinza escuro, puxador comprido e um cadeado de combinação de 4 números à direita.
> 2. O interior da mesma gaveta, visto um pouco de cima: papéis velhos, grampeador e canetas, com um espaço vazio no meio.

### `c4_alavanca` — a 4ª alavanca solta
> Uma alavanca industrial solta, deitada na horizontal: haste de metal com manopla de borracha vermelha gasta numa ponta e um encaixe quadrado na outra. Mesmo estilo das alavancas do painel de energia.

### Painel de luzes (tela do puzzle, vista de frente)
> Quatro imagens, vistas de frente:
> 1. `painel_luzes_fundo`: caixa de controle de metal verde-oliva escuro, aparafusada e enferrujada nas bordas, com uma fileira de 4 encaixes redondos de lâmpada em cima e 4 fendas verticais de alavanca embaixo. Proporção 5 : 3.
> 2. `painel_lampada_acesa`: lâmpada de sinalização âmbar acesa, com grade de proteção.
> 3. `painel_lampada_apagada`: a mesma lâmpada apagada, com vidro escuro e sujo.
> 4. `painel_alavanca`: uma manopla de alavanca vertical com haste curta.

---

## Comuns — sangue

### `sangue_tela_1` a `sangue_tela_4` — sangue estourando na tela
Quatro imagens 16 : 9 de **sangue espirrado na lente da câmera**, sobre fundo **preto chapado #000000** (eu tiro o preto).
> - Respingos grandes e grossos que vêm das bordas e dos cantos, com gotas voando, escorridos descendo e algumas gotas grandes e redondas paradas na lente.
> - Sangue escuro (vermelho-vinho, quase preto nas bordas), com um brilho molhado pequeno.
> - Em pixel art com blocos visíveis, não fotográfico.
> - Cada um com formato diferente: (1) canto inferior esquerdo enorme; (2) canto superior direito com escorrido; (3) gotas finas espalhadas, mais leve; (4) uma explosão de sangue cobrindo quase metade da tela.

**Liberdade:** total no formato. O objetivo é impacto.

### `jornal_manchas` — sangue seco no jornal
Imagem 600 × 520 sobre **fundo branco**, como se fosse a página (eu tiro o branco).
> Manchas de sangue **seco e escuro** absorvidas no papel de um jornal: marca parcial de uma mão num canto, gotas secas, um respingo atravessando a borda e uma marca de dedo arrastado. Marrom-avermelhado quase preto, com bordas irregulares e um pouco mais claras onde secou. Não cobrir o centro da página.

---

## Animações dos personagens (folhas)

Mesmo esquema de antes: imagem gerada, fundo verde, cortada pelo `fatia.py`. Anexe sempre a folha `parado` do personagem (`Ferramentas/PixelArt/folhas/<personagem>/`) como referência de roupa e estilo.

**Texto base de toda folha:**
> Folha de animação em pixel art do mesmo personagem da imagem anexa (mesma roupa, cabelo, traço, tamanho de pixel e paleta), visto de perfil, virado para a **direita**. **6 poses** lado a lado, da esquerda para a direita, bem separadas, todas na mesma escala e com os pés (ou o corpo deitado) na mesma linha de chão. Fundo verde chapado #00FF00, sem sombra no chão, sem texto. Movimento expressivo e com peso, como animação de jogo de terror 2D.

| Arquivo | Poses (da esquerda para a direita) |
|---|---|
| `kai/kai se joga.png` | 1. Parado na beirada, olhando para baixo, ombros caídos. 2. Fecha os olhos e respira fundo, o corpo inclinando para a frente. 3. Dobra os joelhos, braços soltos. 4. Se lança para a frente e para baixo, braços abertos. 5. No ar, tombando de cabeça para baixo, o corpo esticado. 6. Quase horizontal, caindo, cabelo e camisa esvoaçando. |
| ~~`kai/kai caido.png`~~ (não precisa mais: o corpo não aparece) | Deitado de lado sobre os trilhos, machucado (rosto sujo, um fio de sangue na testa), do lado esquerdo da imagem para o direito: 1. Desacordado, imóvel. 2. Um espasmo, a mão se mexendo. 3. Tenta se apoiar num cotovelo, a cabeça levantando com dor. 4. Olha para a direita, para a luz que vem (os olhos se arregalam). 5. Ergue o braço na frente do rosto contra a luz. 6. Desiste e se encolhe. |
| `kai/kai joga.png` | Kai agarra outra pessoa pela gola e pelo braço e a arremessa para a frente (só o Kai): 1. Avança e agarra, as mãos na altura do peito. 2. Puxa para si, dentes cerrados. 3. Gira o tronco, carregando o peso. 4. Balança com força para a frente. 5. Solta, os braços esticados para a frente. 6. Termina o giro desequilibrado, ofegante. |
| `ren/ren arremessado.png` | Ren é agarrado e arremessado para a frente: 1. Assustado, as mãos subindo. 2. Puxado, perde o pé. 3. Girado no ar, braços se debatendo. 4. Solto, voando na horizontal. 5. Caindo, girando, de cabeça para baixo. 6. De costas no ar, mergulhando para baixo. |
| `souta/souta baleado.png` | Souta deitado de lado no chão, já caído, levando mais tiros: 1. Deitado imóvel. 2. O corpo dá um tranco com o tiro (as costas arqueiam). 3. Encolhe. 4. Outro tranco, o braço solta. 5. Estende-se. 6. Imóvel, a mão aberta. |
