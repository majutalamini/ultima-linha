using System;
using System.Collections;
using TMPro;
using UltimaLinha.Cenario1;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace UltimaLinha.Salas
{
    /// <summary>
    /// Painel de luzes do Cenário 4 (depois que a 4ª alavanca entra no encaixe). Quatro alavancas, quatro luzes:
    /// cada alavanca inverte a própria luz e as vizinhas. Com as quatro acesas, a porta libera.
    /// Começa com três acesas e a quarta escura (solução: 1, 2 e 4). Com 4 luzes em linha toda combinação tem solução.
    /// A tela é criada na hora, por cima de tudo (como a barra da briga do C7). Os sprites são opcionais.
    /// </summary>
    public class LuzesPainelUI : MonoBehaviour
    {
        public Sprite fundo, lampadaAcesa, lampadaApagada, alavanca;
        public AudioSource sfx;
        public AudioClip alavancaClip, resolvidoClip;

        public static readonly bool[] Inicio = { true, true, true, false };
        static readonly float[] LampX = { -294f, -98f, 98f, 294f };
        public bool Resolvido { get; private set; }
        public bool IsOpen { get; private set; }

        readonly bool[] luz = new bool[4];
        readonly bool[] cima = new bool[4];
        Image[] lampadas, cabos;
        Outline[] molduras;
        TMP_Text status;
        GameObject root;
        int sel;
        float abertoEm;
        Action aoResolver;

        public static bool[] Aplica(bool[] estado, int i)
        {
            var r = (bool[])estado.Clone();
            for (int j = i - 1; j <= i + 1; j++)
                if (j >= 0 && j < r.Length) r[j] = !r[j];
            return r;
        }

        public void Open(Action onSolved)
        {
            if (IsOpen || Resolvido) return;
            aoResolver = onSolved;
            if (!root) Monta();
            Reinicia();
            root.SetActive(true);
            IsOpen = true;
            abertoEm = Time.unscaledTime;
            Modal.Push();
            Modal.SetControl(false);
        }

        public void Close()
        {
            if (!IsOpen) return;
            IsOpen = false;
            if (root) root.SetActive(false);
            Modal.Pop();
            if (!Modal.IsOpen && !DialogueBox.IsBusy) Modal.SetControl(true);
        }

        void OnDestroy()
        {
            if (IsOpen) Modal.Pop();
        }

        void Reinicia()
        {
            Array.Copy(Inicio, luz, 4);
            for (int i = 0; i < 4; i++) cima[i] = false;
            sel = 0;
            if (status) status.text = "Deixe as quatro luzes acesas.";
            Atualiza();
        }

        void Puxa(int i)
        {
            if (!IsOpen || Resolvido) return;
            sel = i;
            var novo = Aplica(luz, i);
            Array.Copy(novo, luz, 4);
            cima[i] = !cima[i];
            if (sfx && alavancaClip) sfx.PlayOneShot(alavancaClip, 0.7f);
            Atualiza();
            if (Array.TrueForAll(luz, l => l)) StartCoroutine(Fim());
        }

        IEnumerator Fim()
        {
            Resolvido = true;
            if (status) status.text = "LIGADO";
            if (sfx && resolvidoClip) sfx.PlayOneShot(resolvidoClip);
            for (int k = 0; k < 3; k++) // as quatro piscam juntas
            {
                foreach (var l in lampadas) l.color = new Color(0.25f, 0.2f, 0.12f, 1f);
                yield return new WaitForSecondsRealtime(0.12f);
                Atualiza();
                yield return new WaitForSecondsRealtime(0.18f);
            }
            yield return new WaitForSecondsRealtime(0.5f);
            Close();
            aoResolver?.Invoke();
        }

        void Update()
        {
            if (!IsOpen || Resolvido || Time.unscaledTime - abertoEm < 0.2f) return;
            var k = Keyboard.current;
            var g = Gamepad.current;
            if (k != null)
            {
                if (k.escapeKey.wasPressedThisFrame) { Close(); return; }
                if (k.leftArrowKey.wasPressedThisFrame || k.aKey.wasPressedThisFrame) { sel = Mathf.Max(0, sel - 1); Atualiza(); }
                if (k.rightArrowKey.wasPressedThisFrame || k.dKey.wasPressedThisFrame) { sel = Mathf.Min(3, sel + 1); Atualiza(); }
                if (k.eKey.wasPressedThisFrame || k.spaceKey.wasPressedThisFrame || k.enterKey.wasPressedThisFrame) Puxa(sel);
                if (k.rKey.wasPressedThisFrame) Reinicia();
                for (int d = 0; d < 4; d++)
                    if (k[(Key)((int)Key.Digit1 + d)].wasPressedThisFrame || k[(Key)((int)Key.Numpad1 + d)].wasPressedThisFrame) Puxa(d);
            }
            if (g != null)
            {
                if (g.buttonEast.wasPressedThisFrame) { Close(); return; }
                if (g.dpad.left.wasPressedThisFrame) { sel = Mathf.Max(0, sel - 1); Atualiza(); }
                if (g.dpad.right.wasPressedThisFrame) { sel = Mathf.Min(3, sel + 1); Atualiza(); }
                if (g.buttonSouth.wasPressedThisFrame) Puxa(sel);
                if (g.buttonNorth.wasPressedThisFrame) Reinicia();
            }
        }

        void Atualiza()
        {
            if (lampadas == null) return;
            for (int i = 0; i < 4; i++)
            {
                var l = lampadas[i];
                if (lampadaAcesa && lampadaApagada) { l.sprite = luz[i] ? lampadaAcesa : lampadaApagada; l.color = Color.white; }
                else l.color = luz[i] ? new Color(1f, 0.72f, 0.28f, 1f) : new Color(0.12f, 0.1f, 0.08f, 1f);
                var c = cabos[i].rectTransform;
                c.anchoredPosition = new Vector2(0f, cima[i] ? 30f : -30f);
                c.localScale = new Vector3(1f, cima[i] ? 1f : -1f, 1f);
                molduras[i].effectColor = i == sel ? new Color(1f, 0.62f, 0.25f, 0.9f) : new Color(0f, 0f, 0f, 0f);
            }
        }

        // ------------------------------------------------------------------ montagem da tela

        void Monta()
        {
            root = new GameObject("PainelDeLuzes", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            root.transform.SetParent(transform, false);
            var canvas = root.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 450;
            var scaler = root.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            var veu = Caixa("Veu", root.transform, Vector2.zero, new Vector2(4000f, 3000f), new Color(0f, 0f, 0f, 0.6f));
            var painel = Caixa("Painel", root.transform, new Vector2(0f, 20f), new Vector2(900f, 540f), new Color(0.15f, 0.17f, 0.12f, 1f));
            if (fundo) { var img = painel.GetComponent<Image>(); img.sprite = fundo; img.color = Color.white; }
            veu.GetComponent<Image>().raycastTarget = false;

            var fonte = FindAnyObjectByType<TMP_Text>();
            Texto(painel, "Titulo", new Vector2(0f, 310f), "PAINEL DE ENERGIA", 34, fonte);
            status = Texto(painel, "Status", new Vector2(0f, -305f), "", 26, fonte);
            Texto(root.transform, "Ajuda", new Vector2(0f, -360f), "1-4 OU  A/D + E  PUXA   ·   R RECOMEÇA   ·   ESC SAI", 22, fonte)
                .color = new Color(0.75f, 0.72f, 0.66f, 1f);

            lampadas = new Image[4];
            cabos = new Image[4];
            molduras = new Outline[4];
            for (int i = 0; i < 4; i++)
            {
                // posições medidas em painel_luzes_fundo.png (Gemini, 300x180, aqui 3x): furos das lâmpadas e fendas das alavancas
                float x = LampX[i];
                var lamp = Caixa("Luz" + (i + 1), painel, new Vector2(x, 141f), new Vector2(84f, 84f), Color.black);
                lampadas[i] = lamp.GetComponent<Image>();
                var fenda = Caixa("Fenda" + (i + 1), painel, new Vector2(x, -60f), new Vector2(66f, 200f), new Color(0.05f, 0.05f, 0.04f, fundo ? 0f : 1f));
                var cabo = Caixa("Alavanca", fenda, Vector2.zero, new Vector2(42f, 168f), new Color(0.55f, 0.1f, 0.08f, 1f));
                // a escolhida ganha contorno laranja (na alavanca: a fenda é transparente quando há arte de fundo)
                molduras[i] = cabo.gameObject.AddComponent<Outline>();
                molduras[i].effectDistance = new Vector2(4f, -4f);
                if (alavanca) { var ci = cabo.GetComponent<Image>(); ci.sprite = alavanca; ci.color = Color.white; }
                cabos[i] = cabo.GetComponent<Image>();
                int idx = i;
                var botao = fenda.gameObject.AddComponent<Button>();
                botao.targetGraphic = cabos[i];
                botao.navigation = new Navigation { mode = Navigation.Mode.None };
                botao.onClick.AddListener(() => Puxa(idx));
            }
            root.SetActive(false);
        }

        static RectTransform Caixa(string n, Transform pai, Vector2 pos, Vector2 tam, Color cor)
        {
            var r = new GameObject(n, typeof(RectTransform), typeof(Image)).GetComponent<RectTransform>();
            r.SetParent(pai, false);
            r.anchoredPosition = pos;
            r.sizeDelta = tam;
            r.GetComponent<Image>().color = cor;
            return r;
        }

        static TMP_Text Texto(Transform pai, string n, Vector2 pos, string s, float tam, TMP_Text modelo)
        {
            var r = new GameObject(n, typeof(RectTransform)).GetComponent<RectTransform>();
            r.SetParent(pai, false);
            r.anchoredPosition = pos;
            r.sizeDelta = new Vector2(1200f, 50f);
            var t = r.gameObject.AddComponent<TextMeshProUGUI>();
            if (modelo) t.font = modelo.font;
            t.text = s;
            t.fontSize = tam;
            t.characterSpacing = 10;
            t.alignment = TextAlignmentOptions.Center;
            t.color = new Color(0.93f, 0.9f, 0.84f, 1f);
            t.raycastTarget = false;
            return t;
        }
    }
}
