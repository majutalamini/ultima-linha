using System.Collections;
using System.Collections.Generic;
using Platformer.Mechanics;
using UltimaLinha.Cenario1;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using static UltimaLinha.Salas.DirUtil;

namespace UltimaLinha.Salas
{
    /// <summary>
    /// Cenário 7 — final. O Ren está na beira da plataforma; o Souta, atrás, ainda com a arma do chefe.
    /// O jogador escolhe o fim:
    ///  • Acabar com eles: o Kai empurra o Ren, que some no escuro da vala (só se ouve a batida lá embaixo). O Souta aponta
    ///    a arma; os dois brigam por ela (apertar E) até o Kai tomá-la. O tiro: o Souta se joga para trás e fica estendido,
    ///    com muito sangue. Sirene de polícia e o jornal: o Kai foi preso no trabalho por tentativa de massacre.
    ///  • Acabar comigo: o Kai anda até a beira, pula nos trilhos e o trem sai do túnel e passa por cima (som de esmagamento,
    ///    corte para o preto). Sirene de ambulância e o jornal: um trabalhador tirou a própria vida no trabalho; ele tinha
    ///    esquizofrenia e o Souta e o Ren nunca existiram.
    /// </summary>
    public class Cenario7Director : MonoBehaviour
    {
        public PlayerController player;
        public PersonagemPixel kaiRig;
        public CameraFollow2D cameraFollow;

        [Header("Personagens")]
        public NpcTalk souta;
        [Tooltip("O Ren, de costas, olhando os trilhos. Falar com ele começa o final.")]
        public ObjectSpot renSpot;
        public PersonagemPixel renRig;

        [Header("Arma")]
        public GameObject gunOnFloor;
        public SpriteRenderer muzzleFlash;

        [Header("Trem")]
        public SpriteRenderer headlight;
        [Tooltip("A frente do trem vista de frente (pivô embaixo), que sai do túnel e cresce até tomar a tela.")]
        public Transform trainFront;
        public float trainFrontY = 2.5f;
        public float trainFrontEndY = -2f;
        [Tooltip("Quadros do trem vindo do túnel (render do Blender, Assets/Art/Cenario7/Trem): pivô no ponto de fuga.")]
        public Sprite[] trainFrames = new Sprite[0];
        [Tooltip("Escala dos quadros: o último cabe na boca do túnel e na vala dos trilhos.")]
        public float trainFrameScale = 1.12f;

        [Header("Vala e sangue")]
        [Tooltip("O escuro do fundo da vala (quem cai some atrás dele).")]
        public SpriteRenderer trenchDark;
        public SpriteRenderer bloodPool;
        public SpriteRenderer bloodSpatter;

        [Header("Medidas (unidades)")]
        public float edgeX = 27f;
        public float floorY = 0.91f;
        [Tooltip("Altura do fundo da vala, onde o corpo do Ren bate.")]
        public float pitY = -4.69f;
        public Vector2 gravity = new Vector2(0f, -20f);
        [Tooltip("Limites da câmera durante a queda (mostra a vala inteira).")]
        public Rect fallBounds = new Rect(0f, -5.59f, 36f, 15f);

        [Header("Interface")]
        public CanvasGroup darkness;
        public CanvasGroup flash;
        public ChoiceUI choice;
        public NewsView news;
        [Tooltip("sangue_tela_N; vazio = desenhado na hora.")]
        public Sprite[] bloodScreen = new Sprite[0];

        public string menuScene = "MainMenu";

        [Header("Som")]
        public AudioSource ambience;
        public AudioSource sfx;
        public AudioSource trainRumble;
        public AudioSource siren;
        public AudioClip pushClip, fallClip, hornClip, shotClip, bodyClip, gunDropClip, cockClip;
        public AudioClip ambulanceClip, policeClip;
        [Tooltip("Freio de emergência do trem (no final em que o Kai fica nos trilhos).")]
        public AudioClip brakeClip;
        [Tooltip("O corpo batendo no fundo da vala (ouvido, não visto).")]
        public AudioClip pitImpactClip;
        [Tooltip("O trem passando por cima do Kai.")]
        public AudioClip crushClip;
        [Tooltip("A briga pela arma.")]
        public AudioClip struggleClip;

        [Header("Falas")]
        public List<DialogueLine> intro = new List<DialogueLine>();
        public List<DialogueLine> confront = new List<DialogueLine>();
        public List<DialogueLine> othersStart = new List<DialogueLine>();
        public List<DialogueLine> soutaPanic = new List<DialogueLine>();
        [Tooltip("Falas do Souta logo depois que o trem atropela o Ren e antes da briga começar.")]
        public List<DialogueLine> soutaAfterTrain = new List<DialogueLine>();
        public List<DialogueLine> fightLines = new List<DialogueLine>();
        public List<DialogueLine> fightWon = new List<DialogueLine>();
        [Tooltip("O Kai perdeu a briga: o Souta fica com a arma.")]
        public List<DialogueLine> fightLost = new List<DialogueLine>();
        [Tooltip("Últimas falas antes do Kai pular, depois de perder a briga.")]
        public List<DialogueLine> lostLast = new List<DialogueLine>();
        [Tooltip("Segundos da briga: se a barra não encher a tempo, o Kai perde.")]
        public float fightSeconds = 8.5f;
        public List<DialogueLine> pointGun = new List<DialogueLine>();
        public List<DialogueLine> afterShot = new List<DialogueLine>();
        public List<DialogueLine> selfStart = new List<DialogueLine>();
        public List<DialogueLine> selfLast = new List<DialogueLine>();

        [Header("Escolha")]
        public string choiceTitle = "O QUE O KAI FAZ?";
        public string[] choiceOptions = { "Acabar com eles", "Acabar comigo" };
        public string[] choiceNotes = { "Ninguém mais vai me acusar.", "Isso termina comigo." };

        [Header("Plantão — acabar com eles (polícia)")]
        public string policeChannel = "JORNAL DA NOITE  ·  PLANTÃO";
        public string policeHeadline = "";
        [TextArea(3, 12)] public string policeBody = "";
        public string policeTicker = "";
        public Sprite policePhoto;
        public string policeCaption = "";

        [Header("Plantão — acabar comigo (ambulância)")]
        public string ambulanceChannel = "JORNAL DA NOITE  ·  PLANTÃO";
        public string ambulanceHeadline = "";
        [TextArea(3, 12)] public string ambulanceBody = "";
        public string ambulanceTicker = "";
        public Sprite ambulancePhoto;
        public string ambulanceCaption = "";

        public string endTitle = "ÚLTIMA LINHA";
        public string endSubtitleOthers = "FIM";
        public string endSubtitleSelf = "FIM";

        Vector2 previousGravity;
        bool introDone, finale;

        void Awake()
        {
            previousGravity = Physics2D.gravity;
            Physics2D.gravity = gravity;
            Time.timeScale = 1f;
            Modal.Reset();
            if (flash) flash.alpha = 0f;
            if (headlight) headlight.color = new Color(1f, 0.96f, 0.85f, 0f);
            if (gunOnFloor) gunOnFloor.SetActive(false);
            if (souta && souta.rig) souta.rig.Tocar("arma", true); // ele chega com a arma do chefe
            if (muzzleFlash) muzzleFlash.color = new Color(1f, 0.9f, 0.6f, 0f);
            if (trainFront) trainFront.gameObject.SetActive(false);
            if (bloodPool) bloodPool.gameObject.SetActive(false);
            if (bloodSpatter) bloodSpatter.gameObject.SetActive(false);
        }

        void OnDestroy() { Physics2D.gravity = previousGravity; }

        IEnumerator Start()
        {
            bool continuing = GameSave.BeginScene(SceneManager.GetActiveScene().name);
            if (player) player.controlEnabled = false;
            if (cameraFollow) cameraFollow.Snap();
            if (renSpot) renSpot.Intercept = s => { if (!finale && introDone) { s.available = false; StartCoroutine(Finale()); } return true; };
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
            if (Hud.Instance) Hud.Instance.SetObjective("O Ren está na beira da plataforma, olhando os trilhos.");
            GameSave.Save(SceneManager.GetActiveScene().name);
            introDone = true;
        }

        void Update()
        {
            if (!introDone || finale) return;
            if (InputHelper.BackPressed() && !DialogueBox.IsBusy && !DiarioKai.IsOpen && !Modal.IsOpen) StartCoroutine(Quit());
        }

        IEnumerator Quit()
        {
            finale = true;
            if (player) player.controlEnabled = false;
            if (Hud.Instance) yield return Hud.Instance.FadeScreen(1f, 1f);
            SceneManager.LoadScene(menuScene);
        }

        // ------------------------------------------------------------------ o final

        IEnumerator Finale()
        {
            finale = true;
            if (player) player.controlEnabled = false;
            if (Hud.Instance) Hud.Instance.SetObjective("");
            if (souta) { souta.enabled = false; if (souta.rig) souta.rig.facing = 1f; }
            if (renRig) renRig.facing = -1f;   // o Ren se vira para o Kai
            FaceKai(1f);
            yield return SayAndWait(confront);
            if (player) player.controlEnabled = false;

            // a escolha
            int picked = 0;
            bool chosen = false;
            if (choice)
            {
                choice.Show(choiceTitle, choiceOptions, choiceNotes, i => { picked = i; chosen = true; });
                while (!chosen) yield return null;
            }
            if (player) player.controlEnabled = false;

            if (picked == 0) yield return EndingOthers();
            else yield return EndingSelf();
        }

        // ------------------------------------------------------------------ acabar com eles

        IEnumerator EndingOthers()
        {
            yield return SayAndWait(othersStart);
            if (player) player.controlEnabled = false;
            yield return new WaitForSeconds(0.35f);

            // o Kai anda até atrás do Ren (com distância limpa para não entrar dentro dele) e o empurra pelas costas
            FaceKai(1f);
            if (player && renRig)
            {
                ScriptKai(true);
                yield return WalkKai(renRig.transform.position.x - 1.55f, 2.6f);
                FaceKai(1f);
                renRig.facing = 1f;
                yield return new WaitForSeconds(0.32f);
            }
            if (kaiRig) kaiRig.Tocar("empurrao", true);
            yield return new WaitForSeconds(0.31f); // impacto exato no quadro push_02 (mãos nas costas do Ren)
            if (sfx && pushClip) sfx.PlayOneShot(pushClip, 0.85f);
            if (cameraFollow) cameraFollow.Shake(0.06f, 0.25f);
            StartCoroutine(KaiRecovers());
            yield return FallIntoPit(renRig);
            // um tempo depois do empurrão: o silêncio da vala e o som distante do trem se aproximando
            yield return new WaitForSeconds(1.2f);

            // o Souta aponta a arma e entra em pânico antes do trem passar (garante folga limpa do Kai)
            FaceKai(-1f);
            if (souta && player && souta.transform.position.x > player.transform.position.x - 2.6f)
            {
                if (souta.rig) souta.rig.Soltar();
                yield return WalkTo(souta, Mathf.Max(2.2f, player.transform.position.x - 3.0f), 3.4f);
            }
            if (souta && souta.rig) { souta.rig.facing = 1f; souta.rig.Tocar("gun", true); }
            if (trainRumble)
            {
                trainRumble.loop = false;
                trainRumble.volume = 0f;
                trainRumble.Play();
                StartCoroutine(FadeAudio(trainRumble, 0.28f, 1.5f));
            }
            yield return new WaitForSeconds(0.45f);
            yield return SayAndWait(soutaPanic);
            if (player) player.controlEnabled = false;

            // ao finalizar o diálogo, o trem passa nos trilhos por cima do Ren e o sangue mancha a tela para sempre
            yield return new WaitForSeconds(0.45f);
            yield return TrainPassesOverRen();
            yield return new WaitForSeconds(1.35f);

            // reação chocada do Souta, e então começa a briga pela arma
            if (souta && souta.rig) { souta.rig.facing = 1f; souta.rig.Tocar("arma", true); }
            if (soutaAfterTrain != null && soutaAfterTrain.Count > 0)
            {
                yield return SayAndWait(soutaAfterTrain);
                if (player) player.controlEnabled = false;
                yield return new WaitForSeconds(0.4f);
            }

            // a briga pela arma; se o Kai perde, o fim é o dos trilhos
            yield return FightForGun();
            if (!fightWonByKai)
            {
                yield return LostFight();
                yield break;
            }
            yield return new WaitForSeconds(0.4f);
            yield return SayAndWait(fightWon);
            if (player) player.controlEnabled = false;

            // o Souta recua assustado e o Kai ergue a arma com calma
            float kaiX = player ? player.transform.position.x : edgeX - 2f;
            if (souta)
            {
                if (souta.rig) souta.rig.Soltar();
                yield return WalkTo(souta, kaiX - 2.6f, 2.2f);
                if (souta.rig) souta.rig.facing = 1f;
            }
            yield return new WaitForSeconds(0.55f);
            FaceKai(-1f);
            if (sfx && cockClip) sfx.PlayOneShot(cockClip);
            if (kaiRig) kaiRig.Tocar("mira", true);           // a arma sobe devagar
            yield return new WaitForSeconds(1.0f);
            yield return SayAndWait(pointGun);
            if (player) player.controlEnabled = false;
            yield return new WaitForSeconds(1.05f);

            // o primeiro tiro: cadenciado, pesado; o Souta cai e a poça cresce
            if (sfx && shotClip) sfx.PlayOneShot(shotClip);
            if (cameraFollow) cameraFollow.Shake(0.14f, 0.35f);
            StartCoroutine(MuzzleFlash());
            if (flash)
            {
                var img = flash.GetComponent<Image>();
                if (img) img.color = new Color(1f, 0.95f, 0.85f, 1f);
                flash.alpha = 0.55f;
                StartCoroutine(FadeGroup(flash, 0f, 0.4f));
            }
            SangueTela.Respinga(0.35f, bloodScreen, -1f); // mais sangue permanente na tela
            yield return SoutaDies();
            // baixa a mira para o corpo caído no chão antes dos tiros extras
            yield return new WaitForSeconds(0.45f);
            if (kaiRig && kaiRig.Tem("miraBaixo")) kaiRig.Tocar("miraBaixo", true);
            yield return new WaitForSeconds(0.55f);
            yield return ExtraShots(4);
            yield return new WaitForSeconds(2.0f);
            if (flash)
            {
                var img = flash.GetComponent<Image>();
                if (img) img.color = new Color(0.5f, 0.02f, 0.02f, 1f);
                StartCoroutine(FadeGroup(flash, 0.22f, 2.0f));
            }
            yield return SayAndWait(afterShot);
            if (player) player.controlEnabled = false;
            yield return Aim(0f, 1.2f);

            // preto, sirene de polícia e o jornal
            if (ambience) StartCoroutine(FadeAudio(ambience, 0.15f, 2.4f));
            if (Hud.Instance) yield return Hud.Instance.FadeScreen(1f, 2.6f);
            yield return Siren(policeClip);
            yield return ShowNews(policeChannel, policeHeadline, policeBody, policeTicker, policePhoto, policeCaption);
            yield return TheEnd(endSubtitleOthers);
        }

        // ------------------------------------------------------------------ acabar comigo

        IEnumerator EndingSelf()
        {
            yield return SayAndWait(selfStart);
            if (player) player.controlEnabled = false;
            yield return KaiToTracks(selfLast);
        }

        /// <summary>O Kai perdeu a briga: o Souta o empurra para longe com a arma na mão, e o Kai vai para os trilhos.
        /// O fim é o mesmo de "Acabar comigo".</summary>
        IEnumerator LostFight()
        {
            if (souta && souta.rig) { souta.rig.facing = 1f; souta.rig.Tocar("arma", true); }
            if (kaiRig) kaiRig.Soltar();
            // o Souta se solta e o Kai cambaleia para trás, para perto da beira
            if (player)
            {
                ScriptKai(true);
                var tr = player.transform;
                float x0 = tr.position.x, t = 0f;
                if (sfx && bodyClip) sfx.PlayOneShot(bodyClip, 0.6f);
                if (cameraFollow) cameraFollow.Shake(0.12f, 0.3f);
                while (t < 0.35f)
                {
                    t += Time.deltaTime;
                    tr.position = new Vector3(x0 + 1.1f * Mathf.SmoothStep(0f, 1f, t / 0.35f), tr.position.y, 0f);
                    yield return null;
                }
                FaceKai(-1f);
            }
            if (souta) yield return WalkTo(souta, (player ? player.transform.position.x : edgeX) - 2.6f, 3f);
            if (souta && souta.rig) { souta.rig.facing = 1f; souta.rig.Tocar("arma", true); }
            yield return SayAndWait(fightLost);
            yield return KaiToTracks(lostLast);
        }

        /// <summary>O Kai anda até a beira, o trem vem do túnel, ele pula e o trem passa por cima. Depois: preto,
        /// ambulância e o jornal do fim "Acabar comigo".</summary>
        IEnumerator KaiToTracks(List<DialogueLine> lastLines)
        {
            if (player) player.controlEnabled = false;

            // o Kai anda até a beira (passa da parede: daqui em diante é cena)
            ScriptKai(true);
            if (kaiRig) kaiRig.Soltar();
            yield return WalkKai(edgeX - 0.3f, 1.6f);
            FaceKai(1f);

            // o trem vem do túnel; quem sobrou grita
            if (trainRumble) { trainRumble.loop = false; trainRumble.volume = 0.8f; trainRumble.Play(); }
            float brakeEnd = Time.time;
            StartCoroutine(TrainComes(4.5f));
            if (souta && souta.rig) souta.rig.facing = 1f;
            yield return SayAndWait(lastLines);
            if (player) player.controlEnabled = false;
            yield return new WaitForSeconds(0.4f);
            // a câmera fica parada olhando a beira e o túnel (não acompanha a queda)
            if (cameraFollow)
            {
                var olho = new GameObject("OlharDaCamera").transform;
                olho.position = new Vector3((player ? player.transform.position.x : edgeX) + 1.5f, player ? player.transform.position.y : floorY, 0f);
                cameraFollow.target = olho;
            }

            // o pulo: o Kai se joga nos trilhos e some no escuro da vala (o corpo não aparece)
            yield return KaiJumps();
            // o maquinista vê e puxa o freio, mas o trem sai do túnel e passa por cima
            if (sfx && brakeClip) { sfx.PlayOneShot(brakeClip, 0.8f); brakeEnd = Time.time + brakeClip.length; }
            yield return TrainRunsOver(trainFront, headlight, trainFrontY, trainFrontEndY, 1f);

            // preto: o som do trem passando por cima continua no escuro
            if (Hud.Instance && Hud.Instance.fader) Hud.Instance.fader.alpha = 1f;
            if (darkness) darkness.alpha = 1f;
            if (headlight) headlight.color = new Color(1f, 0.96f, 0.85f, 0f);
            if (ambience) ambience.volume = 0f;
            yield return new WaitForSeconds(1.6f);
            if (trainRumble) StartCoroutine(FadeAudio(trainRumble, 0f, 1.5f));
            yield return new WaitForSeconds(Mathf.Max(2.6f, brakeEnd - Time.time + 0.6f));

            yield return Siren(ambulanceClip);
            yield return ShowNews(ambulanceChannel, ambulanceHeadline, ambulanceBody, ambulanceTicker, ambulancePhoto, ambulanceCaption);
            yield return TheEnd(endSubtitleSelf);
        }

        // ------------------------------------------------------------------ a briga pela arma

        bool fightWonByKai;

        /// <summary>O Kai avança no Souta e os dois brigam pela arma com poses acopladas (mãos na arma, pés no chão).
        /// Apertar E / Espaço / clique puxa a arma com reação imediata; o Souta resiste forte e puxa de volta.
        /// No meio da briga a arma dispara para o alto. Se a barra não encher em fightSeconds (ou esvaziar), o Kai perde.</summary>
        IEnumerator FightForGun()
        {
            fightWonByKai = false;
            if (!souta || !player) yield break;
            var srig = souta.rig;
            float sx = souta.transform.position.x;
            float kaiY = player.transform.position.y, soutaY = souta.transform.position.y;

            // o Kai avança firme até o ponto exato de agarre na arma
            ScriptKai(true);
            FaceKai(-1f);
            if (kaiRig) kaiRig.Tocar("empurra", true);
            float gapClash = FightGaps[2]; // encaixe inicial S0+K2 (mãos do Kai direto no cano, sem sobrepor pernas)
            float kaiAlvo = Mathf.Min(sx + gapClash, edgeX - 0.75f);
            float soutaAlvo = kaiAlvo - gapClash;
            if (soutaAlvo < sx - 0.05f) StartCoroutine(WalkTo(souta, soutaAlvo, 2.8f));
            yield return WalkKai(kaiAlvo, 3.6f, keepPose: true);
            yield return new WaitUntil(() => Mathf.Abs(souta.transform.position.x - soutaAlvo) < 0.06f || soutaAlvo >= sx - 0.05f);
            if (srig) srig.facing = 1f;
            if (kaiRig) kaiRig.facing = -1f;
            if (sfx && bodyClip) sfx.PlayOneShot(bodyClip, 0.6f);
            if (cameraFollow) cameraFollow.Shake(0.09f, 0.28f);

            // trava no primeiro impacto antes da barra aparecer
            float centerBase = (souta.transform.position.x + player.transform.position.x) * 0.5f;
            float centerX = centerBase;
            float currentGap = gapClash;
            AplicaPoseBriga(2, centerX, 0f, currentGap, kaiY, soutaY, srig);
            Say(fightLines);
            yield return new WaitForSeconds(0.35f);

            var ui = MashBar("APERTE  E  PARA TOMAR A ARMA");
            float progress = 0.28f, t = 0f;
            bool fired = false, lost = false;
            float nextStruggle = 0f, shotAt = -9f;
            float kaiPushTimer = 0f, soutaCycleTimer = 0.30f;
            bool soutaPullPhase = false;
            float tugImpulse = 0f, barPop = 0f;
            int poseAtual = 0;

            while (progress < 1f)
            {
                bool busy = DialogueBox.IsBusy;
                if (!busy)
                {
                    t += Time.deltaTime;
                    if (InputHelper.AdvancePressed())
                    {
                        progress += 0.055f;               // exige ritmo firme e constante no E / clique
                        kaiPushTimer = 0.18f;
                        tugImpulse = -0.10f;              // tranco imediato em cima do Souta
                        barPop = 1f;
                        if (cameraFollow) cameraFollow.Shake(0.032f, 0.11f);
                    }
                    float drain = progress > 0.68f ? 0.25f : 0.21f; // o Souta resiste mais quando está quase perdendo
                    progress -= drain * Time.deltaTime;
                }
                progress = Mathf.Clamp01(progress);
                if (progress <= 0f) { lost = true; break; }
                if (t >= fightSeconds)
                {
                    if (ui.label) ui.label.text = "O SOUTA FICOU COM A ARMA";
                    while (progress > 0f)
                    {
                        progress = Mathf.MoveTowards(progress, 0f, 0.85f * Time.deltaTime);
                        if (ui.fill) ui.fill.fillAmount = progress;
                        currentGap = Mathf.MoveTowards(currentGap, FightGaps[2], 2.5f * Time.deltaTime);
                        AplicaPoseBriga(2, centerX, 0f, currentGap, kaiY, soutaY, srig);
                        yield return null;
                    }
                    yield return new WaitForSeconds(0.6f);
                    lost = true;
                    break;
                }

                // centro da disputa desliza pela plataforma: quem está perdendo é empurrado para trás (Kai perto da beira!)
                float targetCenter = centerBase + Mathf.Lerp(0.55f, -0.65f, progress);
                tugImpulse = Mathf.MoveTowards(tugImpulse, 0f, 1.0f * Time.deltaTime);
                centerX = Mathf.MoveTowards(centerX, targetCenter, 2.0f * Time.deltaTime);

                // mantém as 3 poses limpas e firmes com as mãos travadas na arma do começo ao fim (sem salto estranho no fim!)
                bool disparo = fired && t - shotAt < 0.65f;
                if (disparo)
                {
                    poseAtual = 3; // ambos com os braços para o alto segurando a arma que disparou
                }
                else if (kaiPushTimer > 0f)
                {
                    kaiPushTimer -= Time.deltaTime;
                    poseAtual = 1; // puxão firme e limpo do Kai na arma do Souta
                }
                else
                {
                    soutaCycleTimer -= Time.deltaTime;
                    if (soutaCycleTimer <= 0f)
                    {
                        soutaPullPhase = !soutaPullPhase;
                        soutaCycleTimer = Random.Range(0.26f, 0.40f);
                        if (soutaPullPhase) tugImpulse = 0.07f;
                    }
                    poseAtual = soutaPullPhase ? 2 : 0; // alterna entre trava frente-a-frente e Souta puxando de volta
                }

                // interpola a distância suavemente entre as poses (nunca dá teleporte/tranco brusco)
                currentGap = Mathf.MoveTowards(currentGap, FightGaps[poseAtual], 3.4f * Time.deltaTime);
                float treme = Mathf.Sin(Time.time * 44f) * (disparo ? 0.016f : 0.010f);
                AplicaPoseBriga(poseAtual, centerX, tugImpulse + treme, currentGap, kaiY, soutaY, srig);

                if (Time.time >= nextStruggle && sfx && struggleClip)
                {
                    sfx.PlayOneShot(struggleClip, 0.9f);
                    nextStruggle = Time.time + struggleClip.length * 0.95f;
                }
                if (!fired && (progress > 0.56f || t > fightSeconds * 0.48f))
                {
                    // disparo acidental para o teto no meio da briga
                    fired = true;
                    shotAt = t;
                    poseAtual = 3;
                    AplicaPoseBriga(3, centerX, 0f, currentGap, kaiY, soutaY, srig);
                    if (sfx && shotClip) sfx.PlayOneShot(shotClip, 0.9f);
                    if (cameraFollow) cameraFollow.Shake(0.18f, 0.45f);
                    StartCoroutine(MuzzleFlashAt(new Vector3(souta.transform.position.x + 0.95f, floorY + 4.05f, 0f)));
                    if (flash)
                    {
                        var img = flash.GetComponent<Image>();
                        if (img) img.color = new Color(1f, 0.95f, 0.85f, 1f);
                        flash.alpha = 0.45f;
                        StartCoroutine(FadeGroup(flash, 0f, 0.35f));
                    }
                }
                if (ui.fill)
                {
                    ui.fill.fillAmount = progress;
                    barPop = Mathf.MoveTowards(barPop, 0f, 7f * Time.deltaTime);
                    if (ui.fill.transform.parent)
                        ui.fill.transform.parent.localScale = Vector3.one * (1f + 0.035f * barPop);
                }
                yield return null;
            }

            EndireitaBriga();
            if (!lost)
            {
                // último puxão firme antes de arrancar a arma
                AplicaPoseBriga(1, centerX, -0.08f, currentGap, kaiY, soutaY, srig);
                yield return new WaitForSeconds(0.28f);
            }
            if (lost && ui.fill)
            {
                if (ui.label) ui.label.text = "O SOUTA FICOU COM A ARMA";
                ui.fill.fillAmount = 0f;
                if (kaiRig) kaiRig.Tocar("briga3", true); // Kai desequilibra para trás
                if (srig) srig.Tocar("briga0", true);
                yield return new WaitForSeconds(0.75f);
            }
            if (ui.root) Destroy(ui.root);
            if (lost) yield break; // LostFight continua a cena

            fightWonByKai = true;
            // o Kai arranca a arma e o Souta cambaleia para trás com passos de verdade
            if (sfx && gunDropClip) sfx.PlayOneShot(gunDropClip);
            if (sfx && bodyClip) sfx.PlayOneShot(bodyClip, 0.65f);
            if (cameraFollow) cameraFollow.Shake(0.12f, 0.35f);
            if (srig) srig.Soltar();
            if (kaiRig) kaiRig.Tocar("mira", true);
            float recuoX = Mathf.Max(2.2f, souta.transform.position.x - 1.15f);
            yield return WalkTo(souta, recuoX, 2.4f);
            if (srig) srig.facing = 1f;
        }

        // 4 poses acopladas (Souta + Kai), medidas pixel a pixel para as mãos ficarem travadas na arma e sem sobrepor pernas:
        // 0 = Trava tensa (S3+K0), 1 = Kai puxa forte (S1+K0), 2 = Souta força a arma pra frente (S0+K2), 3 = Arma pro alto/disparo (S4+K4)
        static readonly int[] FightSoutaPose = { 3, 1, 0, 4 };
        static readonly int[] FightKaiPose   = { 0, 0, 2, 4 };
        static readonly float[] FightGaps    = { 176f / 58f, 174f / 58f, 160f / 58f, 144f / 58f };

        void AplicaPoseBriga(int estado, float centerX, float dx, float gap, float kaiY, float soutaY, PersonagemPixel srig)
        {
            float cx = centerX + dx;
            // garante que o Kai nunca passe da beirada da plataforma durante a briga
            float maxCx = edgeX - 0.68f - gap * 0.5f;
            float minCx = 2.6f + gap * 0.5f;
            cx = Mathf.Clamp(cx, minCx, maxCx);
            player.transform.position = new Vector3(cx + gap * 0.5f, kaiY, 0f);
            souta.transform.position = new Vector3(cx - gap * 0.5f, soutaY, 0f);
            player.transform.rotation = Quaternion.identity;
            souta.transform.rotation = Quaternion.identity;
            if (srig) srig.facing = 1f;
            if (kaiRig) kaiRig.facing = -1f;
            PoseBriga(FightKaiPose[estado], FightSoutaPose[estado]);
        }

        void EndireitaBriga()
        {
            if (player) player.transform.rotation = Quaternion.identity;
            if (souta) souta.transform.rotation = Quaternion.identity;
        }

        void PoseBriga(int kai, int souta_)
        {
            if (kaiRig) kaiRig.Tocar("briga" + kai, true);
            if (souta && souta.rig) souta.rig.Tocar("briga" + souta_, true);
        }

        struct Barra { public GameObject root; public Image fill; public TMPro.TMP_Text label; }

        /// <summary>Barra "aperte E" da briga, criada na hora por cima de tudo.</summary>
        Barra MashBar(string texto)
        {
            var go = new GameObject("BarraDaBriga", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
            var canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 500;
            var scaler = go.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            var fundo = Caixa("Fundo", go.transform, new Vector2(0f, -250f), new Vector2(620f, 22f), new Color(0.05f, 0.05f, 0.06f, 0.85f));
            var cheio = Caixa("Cheio", fundo, Vector2.zero, new Vector2(612f, 14f), new Color(0.75f, 0.12f, 0.1f, 1f));
            cheio.anchorMin = cheio.anchorMax = new Vector2(0.5f, 0.5f);
            cheio.pivot = new Vector2(0.5f, 0.5f);
            var img = cheio.GetComponent<Image>();
            img.sprite = Sprite.Create(Texture2D.whiteTexture, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f));
            img.type = Image.Type.Filled;
            img.fillMethod = Image.FillMethod.Horizontal;
            img.fillAmount = 0f;

            var txtGo = new GameObject("Texto", typeof(RectTransform));
            var tr = txtGo.GetComponent<RectTransform>();
            tr.SetParent(go.transform, false);
            tr.anchorMin = tr.anchorMax = new Vector2(0.5f, 1f);
            tr.pivot = new Vector2(0.5f, 1f);
            tr.anchoredPosition = new Vector2(0f, -190f);
            tr.sizeDelta = new Vector2(900f, 50f);
            var label = txtGo.AddComponent<TMPro.TextMeshProUGUI>();
            var modelo = FindAnyObjectByType<TMPro.TMP_Text>();
            if (modelo) label.font = modelo.font;
            label.text = texto;
            label.fontSize = 30;
            label.characterSpacing = 10;
            label.alignment = TMPro.TextAlignmentOptions.Center;
            label.color = new Color(0.95f, 0.92f, 0.86f, 1f);
            return new Barra { root = go, fill = img, label = label };
        }

        static RectTransform Caixa(string n, Transform pai, Vector2 pos, Vector2 tam, Color cor)
        {
            var r = new GameObject(n, typeof(RectTransform), typeof(Image)).GetComponent<RectTransform>();
            r.SetParent(pai, false);
            r.anchorMin = r.anchorMax = new Vector2(0.5f, 1f);   // no alto da tela, longe da caixa de diálogo
            r.pivot = new Vector2(0.5f, 1f);
            r.anchoredPosition = pos;
            r.sizeDelta = tam;
            r.GetComponent<Image>().color = cor;
            return r;
        }

        // ------------------------------------------------------------------ morte do Souta

        /// <summary>Baleado, o Souta é jogado para trás, se estatela no chão e fica estendido de costas.
        /// O sangue espirra no chão atrás dele e a poça cresce, grande.</summary>
        IEnumerator SoutaDies()
        {
            var rig = souta ? souta.rig : null;
            if (!rig) yield break;
            var tr = souta.transform;
            float x0 = tr.position.x;
            rig.olhaNaConversa = false;   // morto, não vira mais para quem fala
            if (bloodSpatter)
            {
                bloodSpatter.transform.position = new Vector3(x0 - 1.0f, floorY + 0.06f, 0f);
                bloodSpatter.gameObject.SetActive(true);
            }
            // baleado no peito: o tronco vai para trás, cambaleia, cai de joelhos e tomba de lado (olhando para o Kai)
            rig.facing = 1f;
            float dur = rig.Tocar("morre", true);
            bool folha = dur > 0f;
            if (!folha) { rig.facing = -1f; dur = rig.Tocar("cai", true); }
            float t = 0f, recua = folha ? 0.35f : 0.7f;
            while (t < dur)
            {
                t += Time.deltaTime;
                // o tranco do tiro empurra para trás logo no começo; depois ele desaba no lugar
                tr.position = new Vector3(x0 - recua * Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / (folha ? 0.45f : dur))), tr.position.y, 0f);
                yield return null;
            }
            if (!folha) { rig.facing = 1f; rig.Tocar("deitado", true); }
            float bodyX = tr.position.x;
            if (sfx && bodyClip) sfx.PlayOneShot(bodyClip);
            if (cameraFollow) cameraFollow.Shake(0.12f, 0.3f);
            // um quiquezinho do corpo batendo no chão
            float y0 = tr.position.y;
            t = 0f;
            while (t < 0.22f)
            {
                t += Time.deltaTime;
                tr.position = new Vector3(bodyX, y0 + Mathf.Sin(t / 0.22f * Mathf.PI) * 0.12f, 0f);
                yield return null;
            }
            tr.position = new Vector3(bodyX, y0, 0f);
            // a poça cresce embaixo do tronco
            if (bloodPool)
            {
                bloodPool.transform.position = new Vector3(bodyX + (folha ? 0.4f : -0.5f), floorY + 0.04f, 0f); // embaixo do peito
                bloodPool.gameObject.SetActive(true);
                StartCoroutine(GrowPool(bloodPool.transform, 3.2f, 1.3f));
            }
        }

        IEnumerator GrowPool(Transform pool, float duration, float finalScale)
        {
            float t = 0f;
            while (t < duration)
            {
                t += Time.deltaTime;
                float k = 1f - Mathf.Pow(1f - Mathf.Clamp01(t / duration), 2f);
                pool.localScale = new Vector3(Mathf.Lerp(0.15f, finalScale, k), Mathf.Lerp(0.3f, 1.25f, k), 1f);
                yield return null;
            }
        }

        // ------------------------------------------------------------------ o Kai nos trilhos

        /// <summary>Liga/desliga o Kai "de cena": sem física nem controle, o desenho obedece ao diretor.</summary>
        void ScriptKai(bool on)
        {
            if (!player) return;
            player.controlEnabled = false;
            player.enabled = !on;
            // o corpo físico (com interpolação) reescreveria a posição a cada quadro: desligado, o diretor move o Kai
            var rb = player.GetComponent<Rigidbody2D>();
            if (rb)
            {
                if (!on) rb.position = player.transform.position;
                rb.simulated = !on;
            }
            if (kaiRig)
            {
                kaiRig.mover = on ? null : player;
                kaiRig.flipSource = on ? null : player.GetComponent<SpriteRenderer>();
                kaiRig.externalSpeed = 0f;
            }
        }

        IEnumerator WalkKai(float x, float speed, bool keepPose = false)
        {
            if (!player) yield break;
            var tr = player.transform;
            while (Mathf.Abs(tr.position.x - x) > 0.03f)
            {
                float dir = Mathf.Sign(x - tr.position.x);
                if (kaiRig) { kaiRig.facing = dir; kaiRig.externalSpeed = keepPose ? 0f : speed; }
                tr.position = new Vector3(Mathf.MoveTowards(tr.position.x, x, speed * Time.deltaTime), tr.position.y, 0f);
                yield return null;
            }
            if (kaiRig) kaiRig.externalSpeed = 0f;
        }

        /// <summary>O Kai pula da beira e cai no escuro da vala.</summary>
        IEnumerator KaiJumps()
        {
            if (!player) yield break;
            var tr = player.transform;
            float x0 = tr.position.x, y0 = tr.position.y;
            bool folha = kaiRig && kaiRig.Tem("mergulha");
            // de frente para a vala: o desenho virava para quem falou por último (o Souta, atrás) e ele caía de costas
            if (kaiRig) { kaiRig.olhaNaConversa = false; kaiRig.facing = 1f; }
            FaceKai(1f);
            if (folha)
            {
                // não é um pulo: parado de frente para a vala, um instante, e tomba para a frente pela beira, duro
                kaiRig.Soltar();
                yield return new WaitForSeconds(0.5f);
                float r = 0f;
                while (r < 0.55f)
                {
                    r += Time.deltaTime;
                    float k = r / 0.55f;
                    tr.rotation = Quaternion.Euler(0f, 0f, -55f * k * k);     // gira em volta dos pés, acelerando
                    tr.position = new Vector3(x0 + 0.55f * k, y0, 0f);
                    yield return null;
                }
                // já sem chão: o corpo vira de cabeça para baixo e cai
                tr.rotation = Quaternion.identity;
                kaiRig.Tocar("mergulha", true);
                x0 = tr.position.x;
            }
            else
            {
                if (kaiRig) kaiRig.Tocar("salta", true);
                yield return new WaitForSeconds(0.22f);           // o impulso
            }
            float t = 0f, vx = folha ? 2.8f : 4.4f, vy = folha ? -0.5f : 5.5f, x = x0, y = y0;   // longe o bastante para cair dentro da vala
            bool caindo = false;
            while (y > y0 - 9f)
            {
                t += Time.deltaTime;
                vy += gravity.y * Time.deltaTime;
                x += vx * Time.deltaTime;
                y += vy * Time.deltaTime;
                tr.position = new Vector3(x, y, 0f);
                if (!caindo && vy < 0f && kaiRig) { caindo = true; if (!folha) kaiRig.Tocar("despenca", true); }
                yield return null;
            }
            if (kaiRig && kaiRig.view) kaiRig.view.enabled = false;
            yield return new WaitForSeconds(0.35f);          // é fundo: a batida no fundo da vala
            if (sfx && pitImpactClip) sfx.PlayOneShot(pitImpactClip, 1f);
            else if (sfx && fallClip) sfx.PlayOneShot(fallClip);
            if (cameraFollow) cameraFollow.Shake(0.07f, 0.4f);
            yield return new WaitForSeconds(0.25f);
        }

        /// <summary>O Kai agarra o Ren e o arremessa: o Ren gira, é solto no ar e cai de cabeça na vala.</summary>
        IEnumerator ThrowRen()
        {
            var rtr = renRig.transform;
            if (player)
            {
                ScriptKai(true);
                yield return WalkKai(rtr.position.x - 0.75f, 2.6f);
                FaceKai(1f);
                yield return new WaitForSeconds(0.3f);
            }
            renRig.facing = -1f;                              // ele se vira, assustado
            float dur = kaiRig.Tocar("joga", true);
            renRig.Tocar("agarrado", true);
            if (sfx && pushClip) sfx.PlayOneShot(pushClip, 0.5f);
            // o giro: o Ren é puxado e carregado para a frente junto com o Kai
            float t = 0f, solta = dur * 0.66f;
            float x0 = rtr.position.x, y0 = rtr.position.y;
            while (t < solta)
            {
                t += Time.deltaTime;
                float k = t / solta;
                rtr.position = new Vector3(x0 + Mathf.Sin(k * Mathf.PI) * -0.25f + k * 0.35f, y0 + Mathf.Sin(k * Mathf.PI) * 0.15f, 0f);
                yield return null;
            }
            // solto: voa de cabeça para a vala
            if (sfx && pushClip) sfx.PlayOneShot(pushClip, 0.9f);
            if (cameraFollow) cameraFollow.Shake(0.08f, 0.3f);
            renRig.facing = 1f;
            renRig.Tocar("arremessado", true);
            StartCoroutine(KaiRecovers());
            float x = rtr.position.x, y = rtr.position.y, vx = 5.2f, vy = 3.4f;
            while (y > y0 - 9f)
            {
                vy += gravity.y * Time.deltaTime;
                x += vx * Time.deltaTime;
                y += vy * Time.deltaTime;
                rtr.position = new Vector3(x, y, 0f);
                yield return null;
            }
            renRig.gameObject.SetActive(false);
            yield return new WaitForSeconds(0.35f);          // é fundo: a batida demora a vir
            if (sfx && pitImpactClip) sfx.PlayOneShot(pitImpactClip, 1f);
            if (cameraFollow) cameraFollow.Shake(0.06f, 0.4f);
            // continua "de cena" (ver o empurrão): devolver a física aqui o deixava preso na parede da beira, flutuando
        }

        /// <summary>Logo depois do diálogo pós-empurrão (antes da briga), o trem sai do túnel pela vala e atropela o Ren:
        /// o sangue espirra na tela e não sai mais.</summary>
        IEnumerator TrainPassesOverRen()
        {
            if (!trainFront) yield break;
            if (trainRumble)
            {
                if (!trainRumble.isPlaying) { trainRumble.loop = false; trainRumble.Play(); }
                StartCoroutine(FadeAudio(trainRumble, 0.85f, 0.8f));
            }
            if (sfx && hornClip) sfx.PlayOneShot(hornClip, 0.85f);
            yield return TrainComes(1.5f);
            yield return TrainRunsOver(trainFront, headlight, trainFrontY, trainFrontEndY, 0.85f);
            if (trainRumble) StartCoroutine(FadeAudio(trainRumble, 0f, 2.6f));
        }

        /// <summary>Mais tiros no Souta caído, cadenciados e frios: cada um dá um tranco no corpo, espirra sangue permanente
        /// na tela e aumenta a poça.</summary>
        IEnumerator ExtraShots(int vezes)
        {
            var rig = souta ? souta.rig : null;
            float[] pausas = { 1.15f, 1.0f, 1.2f, 1.35f };
            bool miraBaixo = kaiRig && kaiRig.Tem("miraBaixo");
            for (int i = 0; i < vezes; i++)
            {
                yield return new WaitForSeconds(i < pausas.Length ? pausas[i] : 1.15f);
                if (sfx && shotClip) sfx.PlayOneShot(shotClip);
                if (miraBaixo && player)
                    StartCoroutine(MuzzleFlashAt(new Vector3(player.transform.position.x - 1.19f, floorY + 2.28f, 0f)));
                else
                    StartCoroutine(MuzzleFlash());
                if (cameraFollow) cameraFollow.Shake(0.16f, 0.35f);
                if (flash)
                {
                    var img = flash.GetComponent<Image>();
                    if (img) img.color = new Color(1f, 0.95f, 0.85f, 1f);
                    flash.alpha = 0.35f;
                    StartCoroutine(FadeGroup(flash, 0f, 0.3f));
                }
                bool ultimo = i == vezes - 1;
                // sangue permanente em momentos-chave para acumular na tela sem nunca desaparecer
                if (i == 1 || ultimo) SangueTela.Respinga(ultimo ? 0.9f : 0.45f, bloodScreen, -1f);
                if (rig && rig.Tem("tranco1")) rig.Tocar(i % 2 == 0 ? "tranco1" : "tranco2", true);
                else if (souta) StartCoroutine(Tranco(souta.transform));
                if (bloodPool && bloodPool.gameObject.activeInHierarchy)
                    bloodPool.transform.localScale = Vector3.Scale(bloodPool.transform.localScale, new Vector3(1.12f, 1.06f, 1f));
            }
            if (rig && rig.Tem("imovel")) { yield return new WaitForSeconds(0.65f); rig.Tocar("imovel", true); }
        }

        /// <summary>O corpo dá um tranco com o tiro (sem os quadros: sobe um pouco e cai).</summary>
        IEnumerator Tranco(Transform tr)
        {
            Vector3 p0 = tr.position;
            float t = 0f;
            while (t < 0.16f)
            {
                t += Time.deltaTime;
                tr.position = p0 + new Vector3(Random.Range(-0.03f, 0.03f), Mathf.Sin(t / 0.16f * Mathf.PI) * 0.1f, 0f);
                yield return null;
            }
            tr.position = p0;
        }

        /// <summary>O trem sai da boca do túnel e cresce até tomar a tela: passa por cima do lugar onde o Kai caiu.</summary>
        IEnumerator TrainRunsOver(Transform trainFront, SpriteRenderer headlight, float trainFrontY, float trainFrontEndY, float forca)
        {
            if (!trainFront) yield break;
            trainFront.gameObject.SetActive(true);
            // com os quadros do Blender: o trem de verdade, em perspectiva, vindo do túnel em velocidade constante
            var quadro = trainFront.GetComponent<SpriteRenderer>();
            bool comQuadros = trainFrames != null && trainFrames.Length > 1 && quadro;
            Sprite sprite0 = quadro ? quadro.sprite : null;
            if (comQuadros) foreach (Transform filho in trainFront) filho.gameObject.SetActive(false); // os faróis da arte antiga
            float dur = comQuadros ? 2.05f : 1.55f, t = 0f;
            float batida = comQuadros ? 0.90f : 0.78f;
            bool crushed = false;
            Vector3 p0 = trainFront.position;
            Vector3 escala0 = trainFront.localScale;
            Color cor0 = quadro ? quadro.color : Color.white;
            while (t < dur)
            {
                t += Time.deltaTime;
                float k = Mathf.Clamp01(t / dur);
                float e = k * k * k;                          // vem de longe e acelera nos trilhos
                if (comQuadros)
                {
                    quadro.sprite = trainFrames[Mathf.Min(trainFrames.Length - 1, Mathf.FloorToInt(k * trainFrames.Length))];
                    trainFront.localScale = Vector3.one * trainFrameScale;
                    trainFront.position = p0;   // preso nos trilhos, dentro da máscara do túnel/vala
                }
                else
                {
                    trainFront.localScale = Vector3.one * Mathf.Lerp(0.3f, 3.6f, e);
                    trainFront.position = new Vector3(p0.x, Mathf.Lerp(trainFrontY, trainFrontEndY, e), 0f);
                }
                // o brilho do farol de longe dá lugar ao trem e apaga suavemente (sem corte seco nem piscada)
                if (headlight) headlight.color = new Color(1f, 0.96f, 0.85f, Mathf.Lerp(0.85f, 0f, Mathf.Clamp01(k / 0.75f)));
                if (cameraFollow && Time.frameCount % 6 == 0) cameraFollow.Shake(0.03f + 0.25f * e, 0.25f);
                if (!crushed && k > batida)
                {
                    crushed = true;
                    if (sfx && crushClip) sfx.PlayOneShot(crushClip, forca >= 1f ? 1f : 0.8f);
                    if (cameraFollow) cameraFollow.Shake(0.5f * forca, 0.85f);
                    if (forca >= 1f)
                    {
                        if (!comQuadros && flash)             // sem a arte nova, o clarão vermelho de antes
                        {
                            var img = flash.GetComponent<Image>();
                            if (img) img.color = new Color(0.55f, 0.02f, 0.02f, 1f);
                            flash.alpha = 0.6f;
                        }
                        SangueTela.Estoura(bloodScreen);         // o sangue estoura e cobre a tela
                    }
                    else SangueTela.Respinga(0.9f, bloodScreen, -1f); // permanente: o sangue do Ren nunca sai da tela!
                }
                yield return null;
            }
            if (forca < 1f)
            {
                // o trem segue limpo passando para fora da parte de baixo da tela, sem piscar nem cortar seco
                if (headlight) headlight.color = new Color(1f, 0.96f, 0.85f, 0f);
                float pass = 0f;
                while (pass < 0.55f)
                {
                    pass += Time.deltaTime;
                    float vel = 13f + 20f * pass;
                    trainFront.position += Vector3.down * (vel * Time.deltaTime);
                    trainFront.localScale += Vector3.one * (0.45f * Time.deltaTime);
                    if (cameraFollow && Time.frameCount % 6 == 0) cameraFollow.Shake(0.12f * (1f - pass / 0.55f), 0.14f);
                    yield return null;
                }
                if (quadro) { quadro.color = cor0; quadro.sprite = sprite0; }
                trainFront.gameObject.SetActive(false);
                trainFront.position = p0;
                trainFront.localScale = escala0;
                yield break;
            }
            if (comQuadros)
            {
                // passou: o trem sai da tela e fica o sangue; quem chama corta para o preto
                trainFront.gameObject.SetActive(false);
                if (headlight) headlight.color = new Color(1f, 0.96f, 0.85f, 0f);
                yield return new WaitForSeconds(0.45f);
                yield break;
            }
            // (sem a arte nova) passa por cima: a frente cobre a tela e os vagões correm em cima da câmera, janelas piscando
            var fimg = flash ? flash.GetComponent<Image>() : null;
            float p = 0f;
            int janela = 0;
            while (p < 1.3f)
            {
                p += Time.deltaTime;
                if (fimg && Time.frameCount % 3 == 0)
                {
                    janela++;
                    bool claro = janela % 4 == 0; // uma janela acesa a cada tanto, o resto é lataria escura
                    fimg.color = claro ? new Color(0.75f, 0.72f, 0.62f, 1f) : new Color(0.06f, 0.05f, 0.05f, 1f);
                    flash.alpha = claro ? 0.55f : 0.92f;
                }
                if (cameraFollow && Time.frameCount % 4 == 0) cameraFollow.Shake(0.25f, 0.2f);
                yield return null;
            }
        }

        // ------------------------------------------------------------------ peças

        void FaceKai(float dir)
        {
            var sr = player ? player.GetComponent<SpriteRenderer>() : null;
            if (sr) sr.flipX = dir < 0f;
            if (kaiRig) kaiRig.facing = dir;
        }

        /// <summary>Braços do Kai: 0 solta, menos que 1 empurra, 1 pega a arma do chão e aponta.</summary>
        IEnumerator Aim(float to, float duration)
        {
            if (!kaiRig) yield break;
            if (to <= 0f) kaiRig.Soltar();
            else kaiRig.Tocar(to >= 1f ? "aponta" : "empurra", true);
            yield return new WaitForSeconds(duration);
        }

        IEnumerator MuzzleFlash()
        {
            if (!muzzleFlash) yield break;
            muzzleFlash.color = new Color(1f, 0.9f, 0.6f, 1f);
            muzzleFlash.transform.localScale = Vector3.one * 0.5f;
            yield return new WaitForSeconds(0.06f);
            float t = 0f;
            while (t < 0.15f)
            {
                t += Time.deltaTime;
                muzzleFlash.color = new Color(1f, 0.9f, 0.6f, 1f - t / 0.15f);
                yield return null;
            }
            muzzleFlash.color = new Color(1f, 0.9f, 0.6f, 0f);
        }

        /// <summary>Clarão de disparo numa posição do mundo (ex.: arma apontada para o alto durante a briga).</summary>
        IEnumerator MuzzleFlashAt(Vector3 worldPos)
        {
            if (!muzzleFlash) yield break;
            var parent0 = muzzleFlash.transform.parent;
            var local0 = muzzleFlash.transform.localPosition;
            muzzleFlash.transform.SetParent(null, true);
            muzzleFlash.transform.position = worldPos;
            muzzleFlash.color = new Color(1f, 0.92f, 0.65f, 1f);
            muzzleFlash.transform.localScale = Vector3.one * 0.65f;
            yield return new WaitForSeconds(0.08f);
            float t = 0f;
            while (t < 0.18f)
            {
                t += Time.deltaTime;
                muzzleFlash.color = new Color(1f, 0.92f, 0.65f, 1f - t / 0.18f);
                yield return null;
            }
            muzzleFlash.color = new Color(1f, 0.9f, 0.6f, 0f);
            muzzleFlash.transform.SetParent(parent0, false);
            muzzleFlash.transform.localPosition = local0;
        }

        /// <summary>O Ren escorrega da beira e cai de costas na vala, que é funda: ele some no escuro lá embaixo e,
        /// um instante depois, só se ouve o corpo batendo no fundo.</summary>
        /// <summary>Depois do empurrão o Kai fica desequilibrado um instante, se endireita e olha para baixo.</summary>
        IEnumerator KaiRecovers()
        {
            yield return new WaitForSeconds(0.45f);
            if (kaiRig) kaiRig.Tocar("recupera", true);
            yield return new WaitForSeconds(1.2f);
            if (kaiRig) kaiRig.Soltar();
        }

        IEnumerator FallIntoPit(PersonagemPixel rig)
        {
            if (!rig) yield break;
            // empurrado pelas costas: vira para a vala e tropeça para a frente (sem a folha nova, o pânico de antes)
            rig.facing = 1f;
            bool folha = rig.Tocar("tropeca", true) > 0f;
            if (!folha) rig.Tocar("panic", true);
            float girosMax = folha ? 0.35f : 1f; // com os quadros desenhados, o corpo já inclina sozinho
            var tr = rig.transform;
            float x0 = tr.position.x, y0 = tr.position.y;
            float t = 0f;
            // o tranco joga o Ren até a beira, tropeçando
            while (t < 0.32f)
            {
                t += Time.deltaTime;
                float k = Mathf.SmoothStep(0f, 1f, t / 0.32f);
                tr.position = new Vector3(Mathf.Lerp(x0, edgeX - 0.05f, k), y0, 0f);
                tr.rotation = Quaternion.Euler(0f, 0f, Mathf.Lerp(0f, -14f, k) * girosMax);
                yield return null;
            }
            // na beira ele tenta se segurar: balança para trás e para frente, e perde
            t = 0f;
            while (t < 0.55f)
            {
                t += Time.deltaTime;
                float k = t / 0.55f;
                float bal = Mathf.Sin(k * Mathf.PI * 2.5f) * 12f * (1f - k);
                tr.rotation = Quaternion.Euler(0f, 0f, (-14f + bal - 16f * k * k) * girosMax);
                tr.position = new Vector3(Mathf.Lerp(edgeX - 0.05f, edgeX + 0.2f, k * k), y0, 0f);
                yield return null;
            }
            // a queda, para dentro do escuro
            if (folha) rig.Tocar("voa", true);
            float x = edgeX + 0.2f, y = y0, vy = folha ? 1.2f : 0f, rot = -30f * girosMax;
            while (y > y0 - 9f)
            {
                vy += gravity.y * 0.9f * Time.deltaTime;
                y += vy * Time.deltaTime;
                x = Mathf.MoveTowards(x, edgeX + 2.2f, 3.2f * Time.deltaTime);
                rot = Mathf.MoveTowards(rot, -100f * girosMax, 150f * Time.deltaTime);
                tr.position = new Vector3(x, y, 0f);
                tr.rotation = Quaternion.Euler(0f, 0f, rot);
                yield return null;
            }
            rig.gameObject.SetActive(false);
            yield return new WaitForSeconds(0.35f);          // é fundo: a batida demora a vir
            if (sfx && pitImpactClip) sfx.PlayOneShot(pitImpactClip, 1f);
            else if (sfx && fallClip) sfx.PlayOneShot(fallClip);
            if (cameraFollow) cameraFollow.Shake(0.06f, 0.4f);
        }

        IEnumerator TrainComes(float dur)
        {
            float t = 0f;
            bool horned = false;
            while (t < dur)
            {
                t += Time.deltaTime;
                float k = t / dur;
                if (headlight)
                {
                    headlight.color = new Color(1f, 0.96f, 0.85f, Mathf.Clamp01(k * 1.4f) * 0.55f);
                    headlight.transform.localScale = Vector3.one * Mathf.Lerp(0.25f, 1.1f, k * k);
                }
                if (cameraFollow && Time.frameCount % 20 == 0) cameraFollow.Shake(0.015f + 0.05f * k, 0.3f);
                if (!horned && k > 0.5f)
                {
                    horned = true;
                    if (sfx && hornClip) sfx.PlayOneShot(hornClip);
                }
                yield return null;
            }
        }

        /// <summary>A sirene toca só no começo, no escuro, e some quando o jornal aparece.</summary>
        IEnumerator Siren(AudioClip clip)
        {
            if (!siren || !clip) yield break;
            siren.clip = clip;
            siren.loop = false;
            siren.volume = 0.8f;
            siren.Play();
            yield return new WaitForSeconds(Mathf.Min(4.5f, clip.length * 0.5f));
            StartCoroutine(FadeAudio(siren, 0f, 1.2f));
        }

        IEnumerator ShowNews(string channel, string headline, string body, string ticker, Sprite photo, string caption)
        {
            if (!news) yield break;
            bool closed = false;
            news.SetBlood(true); // os dois finais são violentos: manchas de sangue seco na página
            news.Show(channel, headline, body, ticker, photo, caption, () => closed = true);
            while (!closed) yield return null;
            if (siren && siren.isPlaying) StartCoroutine(FadeAudio(siren, 0f, 2f));
        }

        IEnumerator TheEnd(string subtitle)
        {
            yield return new WaitForSeconds(0.8f);
            if (Hud.Instance) yield return Hud.Instance.ShowEnd(endTitle, subtitle);
            yield return new WaitForSeconds(5f);
            GameSave.Clear();
            GameFlags.ClearAll();
            if (Application.CanStreamedLevelBeLoaded(menuScene)) SceneManager.LoadScene(menuScene);
        }
    }
}
