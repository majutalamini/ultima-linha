"""Reduz os quadros do trem vindo do túnel (render do Blender, Ferramentas/Briefs/blender_trem/trem_NN.png, 720x405,
fundo transparente) para pixel art: metade do tamanho (no jogo, 29 px por unidade = pixel 2x), poucas cores e borda dura.
Grava em Assets/Art/Cenario7/Trem/trem_NN.png. O ponto de fuga (onde o trem nasce no túnel) fica em (0,5; 0,57) do quadro.
"""
import glob
import os

import numpy as np
from PIL import Image

RAIZ = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
ENTRADA = os.path.join(RAIZ, "Ferramentas", "Briefs", "blender_trem")
SAIDA = os.path.join(RAIZ, "Assets", "Art", "Cenario7", "Trem")

os.makedirs(SAIDA, exist_ok=True)
fs = sorted(glob.glob(os.path.join(ENTRADA, "trem_*.png")))
for f in fs:
    im = Image.open(f).convert("RGBA").resize((360, 203), Image.BOX)
    a = np.array(im).astype(np.float32)
    alfa = a[..., 3]
    cor = np.where(alfa[..., None] > 0, a[..., :3] * 255.0 / np.maximum(alfa[..., None], 1), 0).clip(0, 255).astype(np.uint8)
    q = np.array(Image.fromarray(cor, "RGB").quantize(32, method=Image.Quantize.MEDIANCUT).convert("RGB"))
    out = np.dstack([q, np.where(alfa >= 100, 255, 0).astype(np.uint8)])
    Image.fromarray(out, "RGBA").save(os.path.join(SAIDA, os.path.basename(f)))
print(len(fs), "quadros em", os.path.relpath(SAIDA, RAIZ))
