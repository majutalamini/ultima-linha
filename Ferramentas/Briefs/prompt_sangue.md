# Prompt — sangue na tela (só o sangue)

## Texto base (colar antes de cada pedido)

> Imagem para um jogo 2D de terror psicológico em pixel art, escuro e sujo (estação de metrô abandonada, de madrugada). Preciso de **sangue espirrado na lente da câmera**, como se tivesse respingado na tela do jogador.
>
> **Formato obrigatório:** imagem **16:9** (por exemplo 1920×1080), com **fundo verde chapado #00FF00** em toda a imagem, sem nada além do sangue: sem cenário, sem pessoas, sem texto, sem moldura e sem sombra. O verde precisa ser puro e uniforme, porque vou recortá-lo.
>
> **Onde fica o sangue:** concentrado nas **bordas e nos cantos** da imagem, entrando na tela a partir de fora. **O centro fica livre (verde)**, porque o jogador ainda precisa ver o que acontece.
>
> **Como é o sangue:**
> - Sangue **grosso e escuro**: vermelho-vinho bem fechado, quase preto nas partes grossas, com um vermelho um pouco mais vivo só nas bordas finas e um brilho molhado pequeno e branco-avermelhado em algumas gotas. **Nada de vermelho vivo de desenho animado nem rosa.**
> - Respingos de verdade: manchas com borda irregular e pontas finas saindo (coroa de respingo), gotas grandes e pequenas voando para longe da mancha principal, gotas alongadas na direção em que foram jogadas, uma ou outra gota grande e redonda parada na lente e **escorridos verticais** descendo, com uma gota na ponta.
> - Estilo **pixel art** com pixels visíveis e bem definidos, borda dura (sem desfoque, sem brilho difuso, sem degradê suave para transparente). Não pode parecer foto, aquarela ou vetor.
>
> **Liberdade:** pode variar formas, quantidade de gotas e escorridos à vontade, desde que o centro fique livre e o sangue pareça pesado e real.

## Um pedido por imagem

1. **`sangue_tela_1`**: um respingo grande vindo do **canto inferior esquerdo**, subindo pela borda esquerda, com gotas voando em direção ao centro (sem chegar nele) e dois ou três escorridos.
2. **`sangue_tela_2`**: um respingo vindo do **canto superior direito**, com um escorrido comprido descendo pela borda direita e gotas espalhadas pela borda de cima.
3. **`sangue_tela_3`**: **leve**, para um tiro. Só gotas pequenas e finas espalhadas pelas quatro bordas, algumas alongadas e uma ou duas manchinhas, com pouco sangue no total.
4. **`sangue_tela_4`**: o **estouro** de quando o trem passa por cima. Muito sangue vindo de **toda a borda de baixo e das laterais**, manchas grandes nos dois cantos de baixo, respingos subindo pelas laterais e escorridos descendo da borda de cima. O centro continua mais livre que as bordas.

## Depois

Salve em `Ferramentas/Briefs/gemini/` com esses nomes e rode:

```
python Ferramentas/Briefs/importa.py sangue_tela_1 sangue_tela_2 sangue_tela_3 sangue_tela_4
```
