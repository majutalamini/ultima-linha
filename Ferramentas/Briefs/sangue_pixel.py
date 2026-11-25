"""Reduz os renders de sangue do Blender (Ferramentas/Briefs/blender_sangue/sangue_tela_N.png, 1920x1080, fundo
transparente) para a pixel art do jogo: 480x270, poucas cores, borda dura e o miolo levemente translúcido, como sangue
na lente. Grava em Assets/Art/Cenarios4a7/sangue_tela_N.png.

python Ferramentas/Briefs/sangue_pixel.py [--previa <png de fundo> <saida.png>]
"""
import os
import sys

import numpy as np
from PIL import Image

RAIZ = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
ENTRADA = os.path.join(RAIZ, "Ferramentas", "Briefs", "blender_sangue")
SAIDA = os.path.join(RAIZ, "Assets", "Art", "Cenarios4a7")


def reduz(caminho):
    im = Image.open(caminho).convert("RGBA").resize((480, 270), Image.BOX)
    a = np.array(im).astype(np.float32)
    alfa = a[..., 3]
    # pré-multiplicado na média: desfaz para a cor não escurecer nas bordas
    cor = np.where(alfa[..., None] > 0, a[..., :3] * 255.0 / np.maximum(alfa[..., None], 1), 0)
    cor = np.clip(cor, 0, 255).astype(np.uint8)
    q = np.array(Image.fromarray(cor, "RGB").quantize(20, method=Image.Quantize.MEDIANCUT).convert("RGB"))
    duro = np.where(alfa >= 110, 238, 0).astype(np.uint8)  # 238: um quase nada de transparência, como na lente
    return np.dstack([q, duro])


def main():
    feitos = []
    for n in range(1, 5):
        origem = os.path.join(ENTRADA, f"sangue_tela_{n}.png")
        if not os.path.exists(origem):
            continue
        px = reduz(origem)
        destino = os.path.join(SAIDA, f"sangue_tela_{n}.png")
        Image.fromarray(px, "RGBA").save(destino)
        feitos.append(destino)
        print(os.path.relpath(destino, RAIZ))
    if "--previa" in sys.argv:
        i = sys.argv.index("--previa")
        fundo = Image.open(sys.argv[i + 1]).convert("RGBA").resize((480, 270))
        folha = Image.new("RGB", (960, 540))
        for k, f in enumerate(feitos):
            t = fundo.copy()
            t.alpha_composite(Image.open(f))
            folha.paste(t.convert("RGB"), ((k % 2) * 480, (k // 2) * 270))
        folha.resize((1920, 1080), Image.NEAREST).save(sys.argv[i + 2])


if __name__ == "__main__":
    main()
