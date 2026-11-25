"""Importa as artes geradas no Gemini (Ferramentas/Briefs/gemini/<nome>.png) para o jogo.

python Ferramentas/Briefs/importa.py            # importa tudo o que estiver na pasta
python Ferramentas/Briefs/importa.py c6_caixa   # só esses

Para cada arquivo: tira o fundo (verde #00FF00, preto ou branco, conforme a tabela), recorta no objeto, reduz para o
tamanho do jogo (58 px = 1 unidade) mantendo a proporção, endurece a transparência (pixel art não tem meio-termo) e
reduz as cores. O resultado vai para a pasta do jogo com o nome que os montadores das cenas já usam.
"""
import os
import sys

import numpy as np
from PIL import Image

RAIZ = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
ENTRADA = os.path.join(RAIZ, "Ferramentas", "Briefs", "gemini")
ART = os.path.join(RAIZ, "Assets", "Art", "Cenarios4a7")
ART7 = os.path.join(RAIZ, "Assets", "Art", "Cenario7")

# nome: (pasta, largura, altura, fundo, encaixe)
# encaixe "cabe" = cabe na caixa mantendo a proporção; "estica" = exatamente esse tamanho (tiles);
# "tela" = a imagem inteira em 16:9, sem recortar (o sangue fica onde está na tela)
TABELA = {
    "c6_caixa": (ART, 64, 64, "verde", "estica"),
    "c6_cavalete": (ART, 112, 72, "verde", "cabe"),
    "c6_buraco": (ART, 238, 72, "verde", "estica"),
    "c6_entulho": (ART, 132, 70, "verde", "cabe"),
    "c6_trilho": (ART, 116, 24, "verde", "estica"),
    "c6_trem": (ART, 973, 325, "verde", "cabe"),
    "c5_corda": (ART, 24, 190, "verde", "cabe"),
    "cadeira_caida": (ART, 110, 60, "verde", "cabe"),
    "sangue_chefe": (ART, 140, 26, "verde", "cabe"),
    "sangue_pegadas": (ART, 160, 14, "verde", "cabe"),
    "c5_chave": (ART, 30, 12, "verde", "cabe"),
    "gaveta_frente": (ART, 88, 55, "verde", "estica"),
    "gaveta_dentro": (ART, 88, 34, "verde", "estica"),
    "c4_gaveta_frente": (ART, 72, 22, "verde", "estica"),
    "c4_gaveta_dentro": (ART, 72, 28, "verde", "estica"),
    "c4_alavanca": (ART, 46, 12, "verde", "cabe"),
    "painel_luzes_fundo": (ART, 300, 180, "verde", "estica"),
    "painel_lampada_acesa": (ART, 32, 32, "verde", "estica"),
    "painel_lampada_apagada": (ART, 32, 32, "verde", "estica"),
    "painel_alavanca": (ART, 20, 56, "verde", "cabe"),
    "sangue_tela_1": (ART, 480, 270, "verde", "tela"),
    "sangue_tela_2": (ART, 480, 270, "verde", "tela"),
    "sangue_tela_3": (ART, 480, 270, "verde", "tela"),
    "sangue_tela_4": (ART, 480, 270, "verde", "tela"),
    "jornal_manchas": (ART7, 600, 520, "branco", "estica"),
}
CORES = 40


def alfa(rgb, fundo):
    r, g, b = (rgb[..., i].astype(int) for i in range(3))
    if fundo == "verde":
        a = ~((g > 120) & (g - np.maximum(r, b) > 50))
        # tira o verde que vaza nas bordas
        vaza = a & (g > np.maximum(r, b) + 12)
        rgb[..., 1] = np.where(vaza, np.maximum(r, b), g).astype(np.uint8)
        return a.astype(np.uint8) * 255
    if fundo == "preto":
        return np.clip((np.maximum(np.maximum(r, g), b) - 14) * 6, 0, 255).astype(np.uint8)
    if fundo == "branco":
        return np.clip((236 - np.minimum(np.minimum(r, g), b)) * 4, 0, 255).astype(np.uint8)
    return np.full(r.shape, 255, np.uint8)


def importa(nome):
    pasta, w, h, fundo, encaixe = TABELA[nome]
    im = Image.open(os.path.join(ENTRADA, nome + ".png")).convert("RGB")
    rgb = np.array(im)
    a = alfa(rgb, fundo)
    img = Image.fromarray(np.dstack([rgb, a]), "RGBA")
    if fundo == "verde" and encaixe != "tela":
        img = img.crop(img.getbbox())
    if encaixe == "cabe":
        k = min(w / img.width, h / img.height)
        tam = (max(1, round(img.width * k)), max(1, round(img.height * k)))
    else:
        tam = (w, h)
    # média por área (sem serrilhar) e depois borda dura
    pequena = img.resize(tam, Image.BOX)
    arr = np.array(pequena)
    if fundo in ("verde", "nenhum"):
        arr[..., 3] = np.where(arr[..., 3] >= 128, 238 if encaixe == "tela" else 255, 0)
    cor = Image.fromarray(arr[..., :3], "RGB").quantize(CORES, method=Image.Quantize.MEDIANCUT).convert("RGB")
    out = np.dstack([np.array(cor), arr[..., 3]])
    destino = os.path.join(pasta, nome + ".png")
    Image.fromarray(out.astype(np.uint8), "RGBA").save(destino)
    print(f"{nome}: {im.size} -> {tam}  ({os.path.relpath(destino, RAIZ)})")


def main():
    nomes = sys.argv[1:] or [n for n in TABELA if os.path.exists(os.path.join(ENTRADA, n + ".png"))]
    if not nomes:
        print(f"Nada em {ENTRADA}")
    for n in nomes:
        if n not in TABELA:
            print(f"{n}: não está na tabela")
            continue
        importa(n)
    # o trilho suspenso dos buracos sai das linhas de cima do trilho
    if "c6_trilho" in nomes:
        Image.open(os.path.join(ART, "c6_trilho.png")).crop((0, 0, 116, 8)).save(os.path.join(ART, "c6_trilho_suspenso.png"))


if __name__ == "__main__":
    main()
