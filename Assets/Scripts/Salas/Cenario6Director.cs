using System.Collections;
using System.Collections.Generic;
using Platformer.Mechanics;
using TMPro;
using UltimaLinha.Cenario1;
using UltimaLinha.Cenario2;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using static UltimaLinha.Salas.DirUtil;

namespace UltimaLinha.Salas
{
    /// <summary>
    /// Cenário 6 — a alavanca. O Kai encaixa a alavanca no painel, o metrô liga com um estrondo e uma contagem regressiva
    /// começa. Ele corre pelo túnel, pulando caixotes, cavalete, entulho e buracos no piso, até o metrô parado no fim.
    /// O tempo só dá correndo (SHIFT); andando não chega, e os buracos só se pulam correndo.
    /// Caiu num buraco: volta ao último ponto de controle (o tempo continua). Tempo esgotado: um trem vem pelos trilhos
    /// e atropela o Kai; jornal com sangue e depois a opção de refazer a cena.
    /// </summary>
    public class Cenario6Director : MonoBehaviour
    {
        public PlayerController player;
        public CameraFollow2D cameraFollow;

        [Header("Cena")]
        public ObjectSpot socket;
        [Tooltip("A alavanca do chefe encaixada no painel (aparece quando o Kai a coloca).")]
        public GameObject leverInserted;
        public Transform leverHandle;
        [Tooltip("Maior que zero: o cabo desce por esse tanto (u) no trilho do painel, em vez de girar.")]
        public float leverDesce;
        public AudioClip leverClip;
        public ExitDoor door;
        public CarDoor[] gates = new CarDoor[0];
        public float[] checkpoints = new float[0];
        public float spawnY = 1.6f;
        public float countdownSeconds = 70f;
        public Vector2 gravity = new Vector2(0f, -20f);

        [Header("Quedas e atropelamento")]
        [Tooltip("Abaixo desse y (centro do Kai) ele caiu num buraco.")]
        public float fallY = -10f;
        [Tooltip("O trem que vem quando o tempo acaba (pivô na frente, embaixo). Fica desligado até lá.")]
        public Transform train;
        public SpriteRenderer trainLight;
        public float trainY = 0f;
        public float trainSpeed = 22f;
        public AudioSource trainSource;
        public AudioClip hornClip, approachClip, hitClip;
        [Tooltip("Luminárias da parede que piscam em vermelho com o alarme.")]
        public LuzAlarme alarmLights;

        [Header("Final do atropelamento (tempo esgotado)")]
        public NewsView news;
        public AudioSource siren;
        public AudioClip ambulanceClip;
        [Tooltip("sangue_tela_N; vazio = desenhado na hora.")]
        public Sprite[] bloodScreen = new Sprite[0];
        public string newsChannel = "QUINTA-FEIRA, 17 DE ABRIL";
        public string newsHeadline = "Funcionário é atropelado por trem dentro de túnel desativado";
        [TextArea] public string newsBody =
            "Um funcionário do setor de operações da companhia foi atropelado na madrugada de ontem dentro de um túnel de serviço " +
            "que estava fechado havia meses. O trem, que não constava em nenhuma escala, foi encontrado parado logo adiante, vazio.\n\n" +
            "A polícia investiga por que a energia do trecho foi religada por dentro da sala de controle. O funcionário, identificado " +
            "como Kai, era procurado para depor sobre a morte do diretor da empresa, achado enforcado no escritório na mesma noite.\n\n" +
            "Os relógios da estação pararam às 4h17.";
        public string newsTicker = "Testemunhas dizem ter ouvido alguém correndo no túnel antes do trem passar. Ninguém mais foi encontrado.";
        public Sprite newsPhoto;
        public string newsCaption = "A entrada do túnel de serviço, interditada pela polícia.";
        public string deathSubtitle = "O trem não esperou.";

        [Header("Interface")]
        public TMP_Text timerText;
        public CanvasGroup redTint;

        [Header("Cenas")]
        public string nextScene = "Cenario7";
        public string menuScene = "MainMenu";

        [Header("Som")]
        public AudioSource ambience;
        public AudioSource alarm;
        public AudioSource sfx;
        public AudioClip activateClip, tickClip, crushClip, timeoutClip;

        public string objectiveSocket = "Ative a alavanca no painel.";
        public string objectiveRun = "Corra (SHIFT) até o metrô antes que o tempo acabe.";

        public List<DialogueLine> intro = new List<DialogueLine>();
        public List<DialogueLine> inserted = new List<DialogueLine>();
        public List<DialogueLine> firstCrush = new List<DialogueLine>();
        public List<DialogueLine> firstFall = new List<DialogueLine>();
        public List<DialogueLine> timeout = new List<DialogueLine>();
        public List<DialogueLine> doorBefore = new List<DialogueLine>();
        public List<DialogueLine> boarding = new List<DialogueLine>();

        public string endTitle = "FIM DO CENÁRIO 6";
        public string endSubtitle = "A plataforma final ainda está sendo construída.";

        Vector2 previousGravity;
        bool introDone, leaving, started, dying, finished;
        float remaining;
        int checkpoint, crushes, falls, lastTick = -1;

        void Awake()
        {
            previousGravity = Physics2D.gravity;
            Physics2D.gravity = gravity;
            Time.timeScale = 1f;
            Modal.Reset();
            foreach (var g in gates) if (g) g.enabled = false; // só se mexem depois que o metrô liga
            if (timerText) timerText.text = "";
            if (redTint) redTint.alpha = 0f;
            if (train) train.gameObject.SetActive(false);
            if (alarmLights) alarmLights.ligada = false;
        }

        void OnDestroy() { Physics2D.gravity = previousGravity; }

        IEnumerator Start()
        {
            bool continuing = GameSave.BeginScene(SceneManager.GetActiveScene().name);
            if (player) player.controlEnabled = false;
            if (cameraFollow) cameraFollow.Snap();
            if (socket) socket.Intercept = OnSocket;
            // a alavanca veio do bolso do chefe (Cenário 5): o Kai sempre chega aqui com ela
            if (!GameFlags.Get(GameFlags.MissingLever)) GameFlags.Set(GameFlags.MissingLever);
            if (leverInserted) leverInserted.SetActive(true);
            if (door)
            {
                door.onLockedInteract = () => { door.FlashLocked(); Say(doorBefore); };
                door.onEnter = () => StartCoroutine(Board());
            }
            if (ambience)
            {
                ambience.loop = true; ambience.volume = 0f; ambience.Play();
                StartCoroutine(FadeAudio(ambience, 0.5f, 3f));
            }
            if (Hud.Instance) yield return Hud.Instance.FadeScreen(0f, 2.0f);
            yield return new WaitForSeconds(0.5f);
            if (!continuing) yield return SayAndWait(intro);
            else if (Hud.Instance) Hud.Instance.Toast("Jogo carregado.");
            if (player) player.controlEnabled = true;
            if (Hud.Instance) Hud.Instance.SetObjective(objectiveSocket);
            GameSave.Save(SceneManager.GetActiveScene().name);
            introDone = true;
        }

        bool OnSocket(ObjectSpot spot)
        {
            if (started) return true;
            StartCoroutine(Activate());
            return true;
        }

        IEnumerator Activate()
        {
            started = true;
            if (player) player.controlEnabled = false;
            if (Hud.Instance) Hud.Instance.SetObjective("");
            // puxa a alavanca do painel para ativar o metrô
            if (leverInserted) leverInserted.SetActive(true);
            if (sfx && leverClip) sfx.PlayOneShot(leverClip);
            if (Hud.Instance) Hud.Instance.Toast("Alavanca ativada.");
            yield return new WaitForSeconds(0.5f);
            if (leverHandle)
            {
                float t = 0f;
                Vector3 p0 = leverHandle.localPosition;
                while (t < 0.45f)
                {
                    t += Time.deltaTime;
                    float k = Mathf.SmoothStep(0f, 1f, t / 0.45f);
                    if (leverDesce > 0f) leverHandle.localPosition = p0 + Vector3.down * (leverDesce * k);
                    else leverHandle.localRotation = Quaternion.Euler(0f, 0f, Mathf.Lerp(-38f, 38f, k));
                    yield return null;
                }
            }
            GameFlags.Set(GameFlags.MissingLever, false);
            yield return new WaitForSeconds(0.4f);
            if (sfx && activateClip) sfx.PlayOneShot(activateClip, 0.6f);
            if (cameraFollow) cameraFollow.Shake(0.09f, 3.2f);
            yield return new WaitForSeconds(1.2f);
            if (alarm) { alarm.loop = true; alarm.volume = 0.3f; alarm.Play(); }
            if (alarmLights) { alarmLights.som = alarm; alarmLights.ligada = true; } // as luminárias da parede começam a piscar em vermelho
            foreach (var g in gates) if (g) g.enabled = true;
            if (door) door.Unlock();
            yield return new WaitForSeconds(1.6f);
            yield return SayAndWait(inserted);
            remaining = countdownSeconds;
            if (player) player.controlEnabled = true;
            if (Hud.Instance) Hud.Instance.SetObjective(objectiveRun);
        }

        void Update()
        {
            if (!introDone || leaving) return;
            if (InputHelper.BackPressed() && !DialogueBox.IsBusy && !DiarioKai.IsOpen && !Modal.IsOpen) { StartCoroutine(Leave(menuScene)); return; }
            if (!started || finished || dying) return;
            if (remaining > 0f && !DialogueBox.IsBusy && !Modal.IsOpen)
            {
                remaining -= Time.deltaTime;
                UpdateTimer();
                if (remaining <= 0f) { StartCoroutine(TimeUp()); return; }
            }
            if (!player) return;
            var b = player.Bounds;
            foreach (var g in gates)
                if (g && g.IsCrushing(b)) { StartCoroutine(Die()); return; }
            if (player.transform.position.y < fallY) { StartCoroutine(Fall()); return; }
            float x = player.transform.position.x;
            for (int i = checkpoints.Length - 1; i > checkpoint; i--)
                if (x >= checkpoints[i]) { checkpoint = i; break; }
        }

        void UpdateTimer()
        {
            int sec = Mathf.CeilToInt(Mathf.Max(0f, remaining));
            if (timerText)
            {
                timerText.text = $"{sec / 60:00}:{sec % 60:00}";
                bool low = remaining < 5f;
                timerText.color = low && Mathf.Repeat(Time.time * 2f, 1f) < 0.5f ? new Color(1f, 0.75f, 0.7f) : new Color(0.85f, 0.27f, 0.23f);
            }
            // o vermelho do alarme fica na parede (LuzAlarme), não na tela toda
            if (redTint) redTint.alpha = 0f;
            if (sec != lastTick)
            {
                lastTick = sec;
                if (remaining < 6f && sfx && tickClip) sfx.PlayOneShot(tickClip, 0.5f);
            }
        }

        IEnumerator Die()
        {
            if (dying) yield break;
            dying = true;
            player.controlEnabled = false;
            crushes++;
            if (sfx && crushClip) sfx.PlayOneShot(crushClip);
            if (cameraFollow) cameraFollow.Shake(0.18f, 0.5f);
            if (Hud.Instance) Hud.Instance.Toast("A antepara bateu em cima do Kai.");
            yield return new WaitForSeconds(0.15f);
            if (Hud.Instance) yield return Hud.Instance.FadeScreen(1f, 0.25f);
            yield return Respawn(checkpoint);
            dying = false;
            if (crushes == 1) Say(firstCrush);
        }

        /// <summary>Caiu num buraco do piso: volta ao último ponto de controle. O tempo não volta.</summary>
        IEnumerator Fall()
        {
            if (dying) yield break;
            dying = true;
            player.controlEnabled = false;
            falls++;
            if (Hud.Instance) Hud.Instance.Toast("O Kai caiu no buraco.");
            if (Hud.Instance) yield return Hud.Instance.FadeScreen(1f, 0.25f);
            yield return Respawn(checkpoint);
            dying = false;
            if (falls == 1) Say(firstFall);
        }

        /// <summary>O tempo acabou: um trem vem pelo túnel, o farol enche a tela e ele passa por cima do Kai.</summary>
        IEnumerator TimeUp()
        {
            dying = true;
            player.controlEnabled = false;
            if (timerText) timerText.text = "00:00";
            var cam = Camera.main;
            float kx = player.transform.position.x;
            float camL = cam ? cam.transform.position.x - cam.orthographicSize * cam.aspect : kx - 9f;
            var rig = player.GetComponentInChildren<PersonagemPixel>();

            if (trainSource)
            {
                trainSource.Stop();
                if (approachClip) trainSource.PlayOneShot(approachClip, 0.6f);
                if (hornClip) trainSource.PlayOneShot(hornClip, 0.55f);
            }
            else if (sfx && hornClip) sfx.PlayOneShot(hornClip);

            if (train)
            {
                // o farol aparece primeiro, na beira esquerda da tela, e cresce
                train.gameObject.SetActive(true);
                train.position = new Vector3(camL - 0.7f, trainY, 0f); // só o farol aparece na beira da tela
                float t = 0f;
                while (t < 1.1f)
                {
                    t += Time.deltaTime;
                    if (trainLight) { var c = trainLight.color; c.a = Mathf.Clamp01(t / 1.1f); trainLight.color = c; }
                    if (cameraFollow && t > 0.6f) cameraFollow.Shake(0.03f, 0.1f);
                    yield return null;
                }
                // e então o trem entra correndo e passa inteiro por cima dele, nos trilhos
                bool bateu = false;
                float depois = 0f;
                while (depois < 1.3f)
                {
                    train.position += Vector3.right * trainSpeed * Time.deltaTime;
                    if (!bateu && train.position.x >= kx - 0.2f)
                    {
                        bateu = true;
                        if (sfx && hitClip) sfx.PlayOneShot(hitClip, 0.8f);
                        if (sfx && crushClip) sfx.PlayOneShot(crushClip, 0.7f);
                        if (cameraFollow) cameraFollow.Shake(0.35f, 1.2f);
                        if (rig && rig.view) rig.view.enabled = false;
                        SangueTela.Respinga(1f, bloodScreen, -1f);
                    }
                    if (bateu) depois += Time.deltaTime;
                    yield return null;
                }
            }
            else
            {
                if (sfx && timeoutClip) sfx.PlayOneShot(timeoutClip);
                SangueTela.Respinga(1f, bloodScreen, -1f);
            }

            // final de verdade: tela preta, sirene, jornal e fim de jogo
            if (alarm) StartCoroutine(FadeAudio(alarm, 0f, 0.5f));
            if (ambience) StartCoroutine(FadeAudio(ambience, 0f, 1.5f));
            if (alarmLights) alarmLights.ligada = false;
            if (timerText) timerText.text = "";
            if (redTint) redTint.alpha = 0f;
            if (Hud.Instance) yield return Hud.Instance.FadeScreen(1f, 0.25f);
            if (trainSource) StartCoroutine(FadeAudio(trainSource, 0f, 2f));
            yield return new WaitForSeconds(1.6f);
            if (siren && ambulanceClip)
            {
                siren.clip = ambulanceClip; siren.loop = false; siren.volume = 0.8f; siren.Play();
            }
            yield return new WaitForSeconds(2.2f);
            if (news)
            {
                bool closed = false;
                news.SetBlood(true);
                news.Show(newsChannel, newsHeadline, newsBody, newsTicker, newsPhoto, newsCaption, () => closed = true);
                while (!closed) yield return null;
            }
            if (siren && siren.isPlaying) StartCoroutine(FadeAudio(siren, 0f, 2f));
            yield return new WaitForSeconds(0.8f);
            // em vez de FIM, dá para refazer a cena (o jogo salvo do começo do cenário continua valendo)
            if (Hud.Instance) yield return Hud.Instance.ShowEnd(deathSubtitle, "");
            int escolha = -1;
            yield return RetryButtons(i => escolha = i);
            if (escolha == 0) SceneManager.LoadScene(SceneManager.GetActiveScene().name);
            else if (escolha == 1) yield return Leave(menuScene);
        }

        /// <summary>Dois botões embaixo do título do fim: TENTAR DE NOVO e MENU. Mouse, setas/WASD + E/Enter/Espaço, ou controle.</summary>
        IEnumerator RetryButtons(System.Action<int> chosen)
        {
            var hud = Hud.Instance;
            var parent = hud && hud.endSubtitle ? hud.endSubtitle.rectTransform.parent : null;
            if (!parent) { chosen(0); yield break; }
            var canvas = hud.endSubtitle.canvas;
            var uiCam = canvas && canvas.renderMode != RenderMode.ScreenSpaceOverlay ? canvas.worldCamera : null;
            Color cream = hud.endTitle ? hud.endTitle.color : new Color(0.92f, 0.86f, 0.84f, 1f);
            Color fillIdle = new Color(0.045f, 0.014f, 0.014f, 1f), fillOn = new Color(0.16f, 0.026f, 0.024f, 1f);
            Color borderIdle = new Color(cream.r, cream.g, cream.b, 0.18f), borderOn = new Color(0.76f, 0.18f, 0.15f, 0.85f);
            Color accent = new Color(0.84f, 0.22f, 0.19f, 1f);
            Color textIdle = new Color(cream.r, cream.g, cream.b, 0.56f), textOn = Color.white;
            string[] textos = { "TENTAR DE NOVO", "MENU" };
            const float w = 370f, h = 72f, gap = 44f;

            var raiz = new GameObject("BotoesFim", typeof(RectTransform), typeof(CanvasGroup));
            raiz.transform.SetParent(parent, false);
            raiz.layer = parent.gameObject.layer;
            var raizRt = (RectTransform)raiz.transform; // ocupa o painel todo; sem isso nasce 100x100 no centro e os botões caem fora da tela
            raizRt.anchorMin = Vector2.zero; raizRt.anchorMax = Vector2.one;
            raizRt.offsetMin = raizRt.offsetMax = Vector2.zero;
            var grupo = raiz.GetComponent<CanvasGroup>();
            grupo.alpha = 0f;

            // fio fino separando o título ("O trem não esperou.") dos botões
            var div = new GameObject("Divisor", typeof(RectTransform), typeof(UnityEngine.UI.Image));
            var divRt = div.GetComponent<RectTransform>();
            divRt.SetParent(raiz.transform, false);
            div.layer = raiz.layer;
            divRt.anchorMin = divRt.anchorMax = divRt.pivot = new Vector2(0.5f, 1f);
            divRt.sizeDelta = new Vector2(420f, 2f);
            divRt.anchoredPosition = new Vector2(0f, -618f);
            var divImg = div.GetComponent<UnityEngine.UI.Image>();
            divImg.color = new Color(cream.r, cream.g, cream.b, 0.16f);
            divImg.raycastTarget = false;

            var borders = new UnityEngine.UI.Image[2];
            var fills = new UnityEngine.UI.Image[2];
            var lines = new RectTransform[2];
            var labels = new TMP_Text[2];
            var rects = new RectTransform[2];
            var blend = new float[2];
            for (int i = 0; i < 2; i++)
            {
                // moldura de 2px (nunca some no CanvasScaler) + miolo escuro + fio carmesim na base
                var b = new GameObject(textos[i], typeof(RectTransform), typeof(UnityEngine.UI.Image));
                var rt = b.GetComponent<RectTransform>();
                rt.SetParent(raiz.transform, false);
                b.layer = raiz.layer;
                rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 1f);
                rt.sizeDelta = new Vector2(w, h);
                rt.anchoredPosition = new Vector2((i == 0 ? -1f : 1f) * (w + gap) * 0.5f, -668f);
                borders[i] = b.GetComponent<UnityEngine.UI.Image>();
                borders[i].color = borderIdle;
                borders[i].raycastTarget = false;

                var f = new GameObject("Miolo", typeof(RectTransform), typeof(UnityEngine.UI.Image));
                var fRt = f.GetComponent<RectTransform>();
                fRt.SetParent(rt, false);
                f.layer = raiz.layer;
                fRt.anchorMin = Vector2.zero; fRt.anchorMax = Vector2.one;
                fRt.offsetMin = new Vector2(2f, 2f); fRt.offsetMax = new Vector2(-2f, -2f);
                fills[i] = f.GetComponent<UnityEngine.UI.Image>();
                fills[i].color = fillIdle;
                fills[i].raycastTarget = false;

                var traco = new GameObject("Traco", typeof(RectTransform), typeof(UnityEngine.UI.Image));
                var trRt = traco.GetComponent<RectTransform>();
                trRt.SetParent(rt, false);
                traco.layer = raiz.layer;
                trRt.anchorMin = new Vector2(0f, 0f); trRt.anchorMax = new Vector2(1f, 0f);
                trRt.pivot = new Vector2(0.5f, 0f);
                trRt.offsetMin = new Vector2(2f, 0f); trRt.offsetMax = new Vector2(-2f, 3f);
                trRt.localScale = new Vector3(0f, 1f, 1f);
                var trImg = traco.GetComponent<UnityEngine.UI.Image>();
                trImg.color = accent;
                trImg.raycastTarget = false;

                var l = new GameObject("Texto", typeof(RectTransform)).AddComponent<TextMeshProUGUI>();
                l.rectTransform.SetParent(rt, false);
                l.gameObject.layer = raiz.layer;
                l.rectTransform.anchorMin = Vector2.zero; l.rectTransform.anchorMax = Vector2.one;
                l.rectTransform.offsetMin = l.rectTransform.offsetMax = Vector2.zero;
                l.font = hud.endSubtitle.font;
                l.fontSize = 27f;
                l.characterSpacing = 10f;
                l.alignment = TextAlignmentOptions.Center;
                l.raycastTarget = false;
                l.text = textos[i];
                l.color = textIdle;
                rects[i] = rt; lines[i] = trRt; labels[i] = l;
            }

            // ajuda discreta embaixo dos botões (mesmo padrão da escolha final)
            var ajuda = new GameObject("Ajuda", typeof(RectTransform)).AddComponent<TextMeshProUGUI>();
            ajuda.rectTransform.SetParent(raiz.transform, false);
            ajuda.gameObject.layer = raiz.layer;
            ajuda.rectTransform.anchorMin = ajuda.rectTransform.anchorMax = ajuda.rectTransform.pivot = new Vector2(0.5f, 1f);
            ajuda.rectTransform.sizeDelta = new Vector2(760f, 32f);
            ajuda.rectTransform.anchoredPosition = new Vector2(0f, -780f);
            ajuda.font = hud.endSubtitle.font;
            ajuda.fontSize = 18f;
            ajuda.characterSpacing = 8f;
            ajuda.alignment = TextAlignmentOptions.Center;
            ajuda.color = new Color(cream.r, cream.g, cream.b, 0.38f);
            ajuda.raycastTarget = false;
            ajuda.text = "A / D  ESCOLHER    ·    E  CONFIRMAR";

            int sel = 0, result = -1;
            blend[0] = 1f;
            Vector2 lastMouse = Mouse.current != null ? Mouse.current.position.ReadValue() : Vector2.zero;
            float t = 0f;
            while (result < 0 && !leaving)
            {
                float dt = Time.unscaledDeltaTime;
                t += dt;
                grupo.alpha = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / 0.55f));
                var k = Keyboard.current; var m = Mouse.current; var g = Gamepad.current;
                int prevSel = sel;
                if (t > 0.35f)
                {
                    if (k != null && (k.leftArrowKey.wasPressedThisFrame || k.aKey.wasPressedThisFrame || k.upArrowKey.wasPressedThisFrame || k.wKey.wasPressedThisFrame)) sel = 0;
                    if (k != null && (k.rightArrowKey.wasPressedThisFrame || k.dKey.wasPressedThisFrame || k.downArrowKey.wasPressedThisFrame || k.sKey.wasPressedThisFrame)) sel = 1;
                    if (g != null && (g.dpad.left.wasPressedThisFrame || g.dpad.up.wasPressedThisFrame)) sel = 0;
                    if (g != null && (g.dpad.right.wasPressedThisFrame || g.dpad.down.wasPressedThisFrame)) sel = 1;
                    if (m != null)
                    {
                        var mp = m.position.ReadValue();
                        bool moveu = (mp - lastMouse).sqrMagnitude > 1f; // o mouse só manda na seleção quando se mexe, para não brigar com as setas
                        lastMouse = mp;
                        for (int i = 0; i < 2; i++)
                            if (RectTransformUtility.RectangleContainsScreenPoint(rects[i], mp, uiCam))
                            {
                                if (moveu) sel = i;
                                if (m.leftButton.wasPressedThisFrame) { sel = i; result = i; }
                            }
                    }
                    if ((k != null && (k.eKey.wasPressedThisFrame || k.enterKey.wasPressedThisFrame || k.numpadEnterKey.wasPressedThisFrame || k.spaceKey.wasPressedThisFrame))
                        || (g != null && g.buttonSouth.wasPressedThisFrame)) result = sel;
                }
                if (sel != prevSel && sfx && tickClip) sfx.PlayOneShot(tickClip, 0.25f);
                float ease = 1f - Mathf.Exp(-14f * dt);
                for (int i = 0; i < 2; i++)
                {
                    blend[i] = Mathf.Lerp(blend[i], i == sel ? 1f : 0f, ease);
                    float p = blend[i];
                    fills[i].color = Color.Lerp(fillIdle, fillOn, p);
                    borders[i].color = Color.Lerp(borderIdle, borderOn, p);
                    lines[i].localScale = new Vector3(p, 1f, 1f);
                    labels[i].color = Color.Lerp(textIdle, textOn, p);
                    labels[i].rectTransform.anchoredPosition = new Vector2(0f, p * 1.5f);
                }
                yield return null;
            }
            if (sfx && activateClip && result >= 0) sfx.PlayOneShot(activateClip, 0.25f);
            float outT = 0f;
            while (outT < 0.18f)
            {
                outT += Time.unscaledDeltaTime;
                grupo.alpha = Mathf.Lerp(1f, 0f, outT / 0.18f);
                yield return null;
            }
            Destroy(raiz);
            if (result >= 0) chosen(result);
        }

        IEnumerator Respawn(int index)
        {
            float cx = checkpoints.Length > 0 ? checkpoints[Mathf.Clamp(index, 0, checkpoints.Length - 1)] : player.transform.position.x;
            player.Teleport(new Vector3(cx, spawnY, 0f));
            yield return new WaitForFixedUpdate();
            yield return null;
            if (cameraFollow) cameraFollow.Snap();
            yield return new WaitForSeconds(0.35f);
            if (Hud.Instance) yield return Hud.Instance.FadeScreen(0f, 0.6f);
            player.controlEnabled = true;
        }

        IEnumerator Board()
        {
            if (finished) yield break;
            finished = true;
            if (timerText) timerText.text = "";
            if (redTint) redTint.alpha = 0f;
            if (alarmLights) alarmLights.ligada = false;
            if (alarm) StartCoroutine(FadeAudio(alarm, 0f, 1f));
            if (player) player.controlEnabled = false;
            yield return new WaitForSeconds(0.5f);
            yield return SayAndWait(boarding);
            yield return Leave(nextScene);
        }

        IEnumerator Leave(string scene)
        {
            if (leaving) yield break;
            leaving = true;
            if (player) player.controlEnabled = false;
            if (ambience) StartCoroutine(FadeAudio(ambience, 0f, 1.2f));
            if (alarm) StartCoroutine(FadeAudio(alarm, 0f, 1.0f));
            if (Hud.Instance) yield return Hud.Instance.FadeScreen(1f, 1.4f);
            if (!Application.CanStreamedLevelBeLoaded(scene))
            {
                if (Hud.Instance) yield return Hud.Instance.ShowEnd(endTitle, endSubtitle);
                yield return new WaitForSeconds(3.5f);
                scene = menuScene;
            }
            if (Application.CanStreamedLevelBeLoaded(scene)) SceneManager.LoadScene(scene);
            else Debug.LogWarning($"[Cenário 6] A cena \"{scene}\" não está na lista de cenas do build.");
        }
    }
}
