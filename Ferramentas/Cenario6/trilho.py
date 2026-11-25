# OBSOLETO: o trilho agora vem do Blender (Ferramentas/Briefs/entrega); não rode isto.
"""Trilho do Cenário 6 (provisório, até chegar a arte do Blender): c6_trilho.png (116x24, emenda na horizontal)
e c6_trilho_suspenso.png (116x8, só o aço, para cruzar os buracos). Pivô em cima: o topo do trilho é a linha dos pés."""
import numpy as np
from PIL import Image

OUT = "Assets/Art/Cenarios4a7/"
rng = np.random.default_rng(417)


def aco(img, w):
    img[0, :] = (92, 90, 82, 255)      # topo gasto pelas rodas
    img[1, :] = (70, 68, 62, 255)
    img[2:4, :] = (44, 43, 39, 255)    # cabeça
    img[4, :] = (30, 29, 26, 255)      # alma
    img[5, :] = (38, 36, 32, 255)      # patim
    ferrugem = rng.random(w) < 0.18
    img[3:6, ferrugem] = (58, 36, 22, 255)


w = 116
t = np.zeros((24, w, 4), np.uint8)
for y in range(12, 24):                 # cascalho
    for x in range(w):
        if rng.random() < 0.55:
            v = int(rng.integers(14, 34))
            t[y, x] = (v, v - 1, v - 3, 255)
for x0 in (8, 66):                      # dormentes, um a cada 58 px (1 u)
    for y in range(6, 18):
        for x in range(x0, x0 + 22):
            v = int(rng.integers(30, 42))
            t[y, x] = (v, int(v * 0.72), int(v * 0.5), 255)
    t[6, x0:x0 + 22] = (52, 38, 27, 255)
    t[7:9, x0 + 4:x0 + 8] = (40, 26, 18, 255)   # grampos
    t[7:9, x0 + 14:x0 + 18] = (40, 26, 18, 255)
aco(t, w)
Image.fromarray(t).save(OUT + "c6_trilho.png")

s = np.zeros((8, w, 4), np.uint8)
aco(s, w)
s[6:8, 30:34] = (38, 36, 32, 255)       # um parafuso de tala pendurado
Image.fromarray(s).save(OUT + "c6_trilho_suspenso.png")
print("ok")
