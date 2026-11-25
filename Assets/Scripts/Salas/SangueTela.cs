using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace UltimaLinha.Salas
{
    /// <summary>
    /// Sangue espirrado na tela (atropelamento, tiro). Cria um canvas por cima de tudo, mostra os respingos de uma vez,
    /// escorre um pouco e some (ou fica, se fadeAfter &lt; 0, até a cena trocar).
    /// Só usa as artes sangue_tela_N (Ferramentas/Briefs/prompts_gemini.md). Sem elas, não há manchas: o Estoura vira só
    /// um clarão vermelho (as manchas desenhadas na hora e as do Blender ficaram feias e saíram).
    /// </summary>
    public class SangueTela : MonoBehaviour
    {
        const int W = 320, H = 180; // pixel grande: 6x em 1920x1080

        /// <param name="forca">0..1: 0,3 = respingo de tiro, 1 = atropelamento.</param>
        /// <param name="sprites">sangue_tela_N, se houver; um é sorteado por mancha.</param>
        /// <param name="fadeAfter">segundos até começar a sumir; negativo = fica.</param>
        public static SangueTela Respinga(float forca, Sprite[] sprites = null, float fadeAfter = 1.6f) => Cria(forca, sprites, fadeAfter, forca >= 0.7f ? 2 : 1, 0f);

        /// <summary>O sangue estoura: todas as manchas de uma vez, mais as desenhadas na hora, e um véu vermelho. Fica até a cena trocar.</summary>
        public static SangueTela Estoura(Sprite[] sprites = null) => Cria(1f, sprites, -1f, sprites?.Length ?? 0, sprites != null && sprites.Length > 0 ? 0f : 0.55f);

        static SangueTela Cria(float forca, Sprite[] sprites, float fadeAfter, int n, float veu)
        {
            var go = new GameObject("SangueNaTela", typeof(RectTransform), typeof(Canvas), typeof(CanvasGroup));
            var canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = -1; // acima do mundo, abaixo da interface da cena (ordem 0): o preto do Hud e o jornal cobrem o sangue
            var s = go.AddComponent<SangueTela>();
            s.group = go.GetComponent<CanvasGroup>();
            s.group.blocksRaycasts = false;
            s.group.interactable = false;

            if (veu > 0f)
            {
                var v = new GameObject("Veu", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
                v.rectTransform.SetParent(go.transform, false);
                v.rectTransform.anchorMin = Vector2.zero;
                v.rectTransform.anchorMax = Vector2.one;
                v.rectTransform.offsetMin = v.rectTransform.offsetMax = Vector2.zero;
                v.color = new Color(0.35f, 0.02f, 0.02f, veu);
                v.raycastTarget = false;
            }
            // cada mancha usa um sprite diferente (sem repetir); sem arte, não há manchas
            var ordem = new System.Collections.Generic.List<Sprite>();
            if (sprites != null) foreach (var sp in sprites) if (sp) ordem.Add(sp);
            for (int i = ordem.Count - 1; i > 0; i--) { int j = Random.Range(0, i + 1); (ordem[i], ordem[j]) = (ordem[j], ordem[i]); }
            var lista = new System.Collections.Generic.List<RectTransform>();
            n = Mathf.Min(n, ordem.Count);
            if (n == 0 && veu <= 0f) { Destroy(go); return null; }
            for (int i = 0; i < n; i++)
            {
                var img = new GameObject("Respingo" + i, typeof(RectTransform), typeof(RawImage)).GetComponent<RawImage>();
                var rt = img.rectTransform;
                rt.SetParent(go.transform, false);
                rt.anchorMin = Vector2.zero;
                rt.anchorMax = Vector2.one;
                rt.offsetMin = rt.offsetMax = Vector2.zero;
                img.raycastTarget = false;
                {
                    var sp = ordem[i];
                    img.texture = sp.texture;
                    img.uvRect = new Rect(sp.textureRect.x / sp.texture.width, sp.textureRect.y / sp.texture.height,
                        sp.textureRect.width / sp.texture.width, sp.textureRect.height / sp.texture.height);
                }
                lista.Add(rt);
            }
            s.layers = lista.ToArray();
            s.StartCoroutine(s.Vida(fadeAfter));
            return s;
        }

        CanvasGroup group;
        RectTransform[] layers;

        IEnumerator Vida(float fadeAfter)
        {
            group.alpha = 1f;
            // escorre: desce devagar alguns pixels grandes
            float t = 0f, total = fadeAfter < 0f ? 3f : fadeAfter + 1.4f;
            while (t < total)
            {
                t += Time.unscaledDeltaTime;
                float desce = Mathf.Min(t, 2.5f) * 6f;
                foreach (var l in layers) l.anchoredPosition = new Vector2(0f, -Mathf.Floor(desce / 6f) * 6f);
                if (fadeAfter >= 0f && t > fadeAfter) group.alpha = 1f - (t - fadeAfter) / 1.4f;
                yield return null;
            }
            if (fadeAfter >= 0f) Destroy(gameObject);
        }

    }
}
