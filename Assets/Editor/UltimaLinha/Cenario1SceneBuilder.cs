using System.Collections.Generic;
using System.IO;
using System.Linq;
using Platformer.Mechanics;
using TMPro;
using UltimaLinha.Cenario1;
using UltimaLinha.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace UltimaLinha.EditorTools
{
    /// <summary>
    /// Monta a cena Assets/Scenes/Cenario1.unity: o vagão do metrô (fundo feito a partir da imagem do Notion),
    /// Souta e Ren, o puzzle das três alavancas e a porta do fundo.
    ///
    /// - Roda sozinho quando o projeto recompila, se a cena não existir ou estiver numa versão antiga.
    /// - Para refazer do zero: menu  Última Linha > Recriar Cenário 1.
    ///
    /// Medidas: o fundo tem 100 px por unidade. As posições abaixo estão em pixels da imagem do vagão
    /// (x a partir da esquerda do fundo; y a partir do topo da imagem original, sem a faixa de teto extra).
    /// </summary>
    [InitializeOnLoad]
    public static class Cenario1SceneBuilder
    {
        const int BuildVersion = 22; // aumente para forçar a cena a ser recriada automaticamente

        const string ScenePath = "Assets/Scenes/Cenario1.unity";
        internal const string Art = "Assets/Art/Cenario1";
        // Personagens em pixel art: 58 PPU com câmera 4,655 dá escala 2 exata em 1080p sem passar da altura dos fundos.
        internal const float CameraSize = 540f / 2f / PixelArtImporter.Ppu;
        internal const float PixelArtHeightKai = 222f / PixelArtImporter.Ppu, PixelArtHeightSouta = 232f / PixelArtImporter.Ppu,
            PixelArtHeightRen = 215f / PixelArtImporter.Ppu;
        const string PixelArt = "Assets/Art/Personagens/PixelArt";
        internal const float ColliderHeight = 3.2f;
        const string CharArt = Art + "/Personagens";
        const string FinalCharArt = "Assets/Art/Personagens"; // arte definitiva (local antigo, ainda aceito)
        // onde procurar a arte definitiva dos personagens (o primeiro que existir vence)
        static readonly string[] BodyFolders = { "Assets/Character/Personagens", FinalCharArt };
        static readonly string[] PortraitFolders = { "Assets/UI/Dialogo", FinalCharArt };
        // altura visível (em px) do personagem dentro de cada imagem, medida na importação
        static readonly Dictionary<string, float> visiblePx = new Dictionary<string, float>();
        const string AudioFolder = "Assets/Audio/Cenario1";
        const string FontFolder = "Assets/UI/MainMenu/Fonts";
        const string PlayerPrefab = "Assets/Prefabs/Player.prefab";
        internal const int UILayer = 5;

        // ---------- Escala e medidas do fundo ----------
        const float PPU = 100f;
        const float ImageHeight = 941f;               // imagem original
        internal const float LevelWidth = 4230f, LevelHeight = 1101f; // fundo final (com teto extra)
        // O vagão pintado era grande demais para os personagens (porta 1,4x a altura do Kai). A raiz do cenário é reduzida
        // por este fator, que deixa o vagão exatamente da altura da tela; personagens, câmera e spawn ficam fora dela.
        internal static readonly float EscalaVagao = 2f * CameraSize * PPU / LevelHeight;
        // fundo do vagão decrépito já reduzido e na grade dos personagens (Ferramentas/Cenario0/abertura_arte.py)
        internal const string FundoPixel = "Assets/Art/Cenario0/vagao_antigo.png";
        static float X(float px) => px / PPU;
        static float Y(float py) => (ImageHeight - py) / PPU;

        internal const float FloorPy = 870f;     // onde os pés pisam no chão
        internal const float CushionPy = 648f;   // assento dos bancos
        internal const float BackrestPy = 515f;  // topo do encosto
        internal const float RackPy = 262f;      // bagageiro (só decoração: em pé nele o Kai passaria do teto)
        internal const float CeilingPy = 100f;   // teto: pulando do assento o Kai ainda sobe no encosto, e não passa disso
        internal const float LeftWallPx = 225f, RightWallPx = 4128f;

        // bancos: (início, fim) do assento e do encosto, em px
        internal static readonly (float x0, float x1, float b0, float b1)[] Benches =
        {
            (215, 1020, 205, 1045),
            (1500, 2345, 1460, 2370),
            (2825, 3670, 2785, 3695),
        };
        static readonly float[] RackCenters = { 600, 3370 };
        const float RackWidthPx = 340f;

        // alavancas, da esquerda para a direita: (x px, y py da plataforma, emperrada?)
        static readonly (float x, float py, bool stuck)[] Levers =
        {
            (600, BackrestPy, true),   // encosto do 1º banco: emperrada, solta com o mostrador (DestravaUI)
            (2160, BackrestPy, false), // encosto do 2º banco
            (3370, CushionPy, false),  // assento do 3º banco
        };
        static readonly int[] LeverOrder = { 1, 0, 2 }; // meio, esquerda, direita

        // letreiros em cima das portas (centro x px), y do letreiro
        static readonly float[] PanelCenters = { 1256, 2581, 3906 };
        const float PanelPy = 171f, PanelHalfWidthPx = 77f;

        // puzzle 2: palavra secreta e onde cada letra está.
        // x em unidades; standPy = plataforma onde o Kai fica (px da imagem); markY = altura da letra pintada (unidades)
        const string SecretWord = "MORTE";
        static readonly (char letter, float x, float standPy, float markY)[] LetterSpots =
        {
            ('R', 7.5f, FloorPy, 2.05f),    // chão, na frente do 1º banco
            ('E', 0.41f, FloorPy, 4.6f),    // na parede da ponta, ao lado da porta por onde o Kai entrou (trancou atrás dele)
            ('T', 18.0f, BackrestPy, 5.45f), // no vidro da janela, subindo no encosto do 2º banco
            ('M', 25.8f, FloorPy, 3.1f),    // na 2ª porta lateral
            ('O', 29.5f, CushionPy, 5.3f),  // no vidro, em pé no assento do 3º banco
        };

        // porta de saída (3º trecho)
        internal const float DoorX0 = 3730, DoorSplit = 3904, DoorX1 = 4080, DoorTop = 212, DoorBottom = 746;

        // luminárias do teto: (centro px, largura px, falhando?)
        internal static readonly (float cx, float w, bool broken)[] Tubes =
        {
            (558, 225, false), (1177, 197, false), (1623, 50, false), (1883, 225, false),
            (2502, 197, false), (2948, 50, true), (3208, 225, true), (3824, 190, true),
        };
        internal const float TubePy = 111f;

        internal static readonly Color Cream = Hex("E8E1D4");
        internal static readonly Color Muted = Hex("969A8A");
        internal static readonly Color Tagline = Hex("78736A");
        internal static readonly Color Rule = Hex("796F5D");
        static readonly Color CharTint = new Color(0.84f, 0.82f, 0.8f, 1f);
        static readonly Color FinalTint = new Color(0.9f, 0.88f, 0.86f, 1f); // arte pintada: escurece só um pouco para combinar com o vagão

        static string VersionKey => "UltimaLinha.Cenario1.Version:" + Application.dataPath;
        static double firstTry = -1;

        static Cenario1SceneBuilder()
        {
            EditorApplication.delayCall += TryAutoBuild;
            // recompilou durante o Play: a reconstrução fica para quando sair dele
            EditorApplication.playModeStateChanged += estado => { if (estado == PlayModeStateChange.EnteredEditMode) TryAutoBuild(); };
        }

        static void TryAutoBuild()
        {
            if (EditorPrefs.GetInt(VersionKey, 0) >= BuildVersion) return;
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            if (EditorApplication.isCompiling || EditorApplication.isUpdating)
            {
                // espera a Unity terminar de importar/compilar (até ~2 minutos), sem desistir em silêncio
                if (firstTry < 0) firstTry = EditorApplication.timeSinceStartup;
                if (EditorApplication.timeSinceStartup - firstTry < 120) EditorApplication.delayCall += TryAutoBuild;
                else Debug.Log("[Última Linha] Não consegui criar o Cenário 1 sozinho. Use o menu  Última Linha > Abrir Cenário 1.");
                return;
            }
            if (Build(interactive: false))
            {
                EditorPrefs.SetInt(VersionKey, BuildVersion);
                Debug.Log("[Última Linha] Cenário 1 criado em " + ScenePath + ". Abra pelo menu Última Linha > Abrir Cenário 1.");
            }
        }

        [MenuItem("Última Linha/Recriar Cenário 1")]
        static void BuildFromMenu()
        {
            if (File.Exists(ScenePath) &&
                !EditorUtility.DisplayDialog("Recriar Cenário 1",
                    "A cena Cenario1 já existe. Recriar vai substituir qualquer mudança feita nela. Continuar?",
                    "Recriar", "Cancelar"))
                return;
            if (Build(interactive: true))
                EditorPrefs.SetInt(VersionKey, BuildVersion);
        }

        [MenuItem("Última Linha/Abrir Cenário 1")]
        static void OpenScene()
        {
            if (!File.Exists(ScenePath)) { BuildFromMenu(); return; }
            if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                EditorSceneManager.OpenScene(ScenePath);
        }

        // ------------------------------------------------------------------

        static bool Build(bool interactive)
        {
            var loaded = Enumerable.Range(0, SceneManager.sceneCount).Select(SceneManager.GetSceneAt).ToList();
            bool hasUntitled = loaded.Any(s => string.IsNullOrEmpty(s.path));
            bool targetOpen = loaded.Any(s => s.path == ScenePath);
            bool anyDirty = loaded.Any(s => s.isDirty);
            bool additive = !hasUntitled && !targetOpen;

            if (!additive && !interactive && anyDirty)
            {
                Debug.Log("[Última Linha] Salve suas cenas e use o menu  Última Linha > Recriar Cenário 1.");
                return false;
            }

            ImportArt();
            var playerPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PlayerPrefab);
            if (!playerPrefab)
            {
                Debug.LogError("[Última Linha] Não achei " + PlayerPrefab + " (jogador do template).");
                return false;
            }

            Scene previous = SceneManager.GetActiveScene();
            string reopenPath = (!targetOpen && !string.IsNullOrEmpty(previous.path)) ? previous.path : null;
            Scene scene;
            if (additive)
            {
                scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
                SceneManager.SetActiveScene(scene);
            }
            else
            {
                if (interactive && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return false;
                scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            }

            Populate(playerPrefab);

            bool saved = EditorSceneManager.SaveScene(scene, ScenePath);
            if (additive)
            {
                if (previous.IsValid()) SceneManager.SetActiveScene(previous);
                EditorSceneManager.CloseScene(scene, true);
            }
            else if (!interactive && reopenPath != null)
            {
                EditorSceneManager.OpenScene(reopenPath);
            }

            if (!saved)
            {
                Debug.LogError("[Última Linha] Não consegui salvar " + ScenePath);
                return false;
            }

            AddToBuildSettings();

            if (interactive && additive &&
                EditorUtility.DisplayDialog("Cenário 1 pronto", "Cena salva em " + ScenePath + ". Abrir agora?", "Abrir", "Depois"))
                OpenScene();
            return true;
        }

        static void AddToBuildSettings()
        {
            var scenes = EditorBuildSettings.scenes.Where(s => s.path != ScenePath).ToList();
            int menu = scenes.FindIndex(s => s.path.EndsWith("/MainMenu.unity"));
            scenes.Insert(menu >= 0 ? menu + 1 : 0, new EditorBuildSettingsScene(ScenePath, true));
            EditorBuildSettings.scenes = scenes.ToArray();
        }

        // ------------------------------------------------------------------

        static void Populate(GameObject playerPrefab)
        {
            var fonts = (
                sans: LoadFont("Oswald-Regular"),
                serif: LoadFont("CormorantGaramond-Medium"),
                italic: LoadFont("CormorantGaramond-MediumItalic"));

            // ---------- Som ----------
            var audioRoot = new GameObject("Som");
            var ambience = Source(audioRoot, "Ambiente", Clip("ambiente_vagao"), loop: true);
            var sfx = Source(audioRoot, "Efeitos", null);
            var beep = Source(audioRoot, "BipeDaPista", null);
            beep.volume = 0.7f;
            var voice = Source(audioRoot, "VozDialogo", null);
            voice.volume = 0.5f;
            var lightsSfx = Source(audioRoot, "EstaloLuzes", null);
            var introSfx = Source(audioRoot, "CutsceneEfeitos", null);
            var penLoop = Source(audioRoot, "CutsceneCaneta", Clip("caneta_escrevendo"), loop: true);

            // ---------- Cenário ----------
            var world = new GameObject("Cenario");
            var bg = SpriteObj("Fundo", world.transform, AssetDatabase.LoadAssetAtPath<Sprite>(FundoPixel), Vector3.zero, -100);
            bg.transform.localScale = Vector3.one / EscalaVagao; // a imagem já vem reduzida; pivô no canto inferior esquerdo

            var lights = new GameObject("Luminarias").transform;
            lights.SetParent(world.transform, false);
            foreach (var t in Tubes)
            {
                var go = new GameObject("Luminaria");
                go.transform.SetParent(lights, false);
                go.transform.position = new Vector3(X(t.cx), Y(TubePy), 0);
                var cover = SpriteObj("Apagada", go.transform, Spr("pixel"), go.transform.position, -90);
                cover.color = new Color(0.03f, 0.03f, 0.035f, 0f);
                cover.transform.localScale = new Vector3(t.w / 8f, 16f / 8f, 1f);
                var glow = SpriteObj("Halo", go.transform, Spr("brilho_tubo"), go.transform.position, 20);
                glow.color = new Color(0.86f, 0.93f, 0.9f, 0.16f);
                glow.transform.localScale = new Vector3(Mathf.Max(0.6f, t.w * 1.7f / 256f), 1.8f, 1f);
                var fl = go.AddComponent<FluorescentLight>();
                fl.glow = glow;
                fl.cover = cover;
                fl.broken = t.broken;
                fl.glowAlpha = t.broken ? 0.12f : 0.16f;
                fl.sfx = lightsSfx;
                fl.crackle = null; // sem estalo/chiado quando a luz falha
            }

            // ---------- Colisores ----------
            var solids = new GameObject("Colisores").transform;
            solids.SetParent(world.transform, false);
            Box("Chao", solids, X(LevelWidth / 2), Y(FloorPy) - 0.5f, X(LevelWidth), 1f, oneWay: false);
            // a parede esquerda é a porta da ponta (BuildVao), por onde o Kai entra
            Box("ParedeDireita", solids, X(RightWallPx) + 0.5f, 6f, 1f, 14f, oneWay: false);
            Box("Teto", solids, X(LevelWidth / 2), Y(CeilingPy) + 0.5f, X(LevelWidth), 1f, oneWay: false);
            for (int i = 0; i < Benches.Length; i++)
            {
                var b = Benches[i];
                Platform($"Banco{i + 1}_Assento", solids, b.x0, b.x1, CushionPy);
                Platform($"Banco{i + 1}_Encosto", solids, b.b0, b.b1, BackrestPy);
            }
            var racks = new GameObject("Bagageiros").transform;
            racks.SetParent(world.transform, false);
            foreach (var cx in RackCenters)
                SpriteObj("Bagageiro", racks, Spr("bagageiro"), new Vector3(X(cx), Y(RackPy), 0), -20);

            // ---------- Porta de saída ----------
            var door = BuildDoor(world.transform, sfx);

            // ---------- Puzzle ----------
            var puzzleGo = new GameObject("PuzzleAlavancas");
            var puzzle = puzzleGo.AddComponent<LeverPuzzle>();
            var levers = new TrainLever[Levers.Length];
            for (int i = 0; i < Levers.Length; i++)
                levers[i] = BuildLever(world.transform, i, Levers[i].x, Levers[i].py, Levers[i].stuck, puzzle, sfx);
            var panels = PanelCenters.Select((cx, i) => BuildPanel(world.transform, i, cx)).ToArray();
            puzzle.levers = levers;
            puzzle.order = LeverOrder;
            puzzle.panels = panels;
            puzzle.door = door;
            puzzle.sfx = sfx;
            puzzle.beepSource = beep;
            puzzle.beepClip = Clip("beep_sequencia");
            puzzle.stepClip = Clip("acerto");
            puzzle.wrongClip = Clip("erro_porta_trava");
            puzzle.solvedClip = Clip("acerto");

            // ---------- Jogador (Kai) ----------
            var spawn = new GameObject("SpawnPoint");
            spawn.transform.position = new Vector3(6.0f * EscalaVagao, Y(FloorPy) * EscalaVagao + ColliderHeight / 2f + 0.02f, 0); // chega pela porta de trás, já no quadro da conversa
            var playerGo = (GameObject)PrefabUtility.InstantiatePrefab(playerPrefab);
            playerGo.name = "Kai (Player)";
            playerGo.transform.position = spawn.transform.position;
            var player = playerGo.GetComponent<PlayerController>();
            player.maxSpeed = 2.8f; // passo de quem está exausto
            player.runMultiplier = 2.06f; // corrida a ~5,8 u/s
            player.jumpTakeOffSpeed = 7.2f;
            player.gravityModifier = 1.25f;
            player.jumpAudio = null; // o pulo "cartoon" do template não combina com o clima
            PrefabUtility.RecordPrefabInstancePropertyModifications(player);
            var box = playerGo.GetComponent<BoxCollider2D>();
            if (box)
            {
                box.size = new Vector2(0.9f, ColliderHeight);
                box.offset = Vector2.zero;
                PrefabUtility.RecordPrefabInstancePropertyModifications(box);
            }
            var mainSr = playerGo.GetComponent<SpriteRenderer>();
            if (mainSr)
            {
                mainSr.enabled = false; // o boneco do template fica escondido; o Kai é desenhado por cima
                PrefabUtility.RecordPrefabInstancePropertyModifications(mainSr);
            }
            // Kai em pixel art; pés na base do colisor
            var kaiRig = BuildPersonagem("kai", playerGo.transform, new Vector3(0f, -ColliderHeight / 2f, 0f), 10);
            kaiRig.mover = player;
            kaiRig.flipSource = mainSr;
            kaiRig.jumpSpeed = player.jumpTakeOffSpeed * 1.5f; // jumpModifier do GameController
            NoVagao(kaiRig);

            var prompt = PromptE();
            var interactor = playerGo.AddComponent<PlayerInteractor>();
            interactor.player = player;
            interactor.prompt = prompt;

            // ---------- Game controller do template ----------
            var gcGo = new GameObject("GameController");
            var gc = gcGo.AddComponent<GameController>();
            gc.model.player = player;
            gc.model.spawnPoint = spawn.transform;
            gc.model.virtualCamera = null;
            gc.model.jumpModifier = 1.5f;
            gc.model.jumpDeceleration = 0.5f;

            // ---------- Puzzle 2: letras espalhadas (palavra secreta) ----------
            var letterGo = new GameObject("PuzzleLetras");
            var letterPuzzle = letterGo.AddComponent<LetterPuzzle>();
            letterPuzzle.secretWord = SecretWord;
            letterPuzzle.door = door;
            letterPuzzle.sfx = sfx;
            letterPuzzle.blackoutClip = Clip("apagao");
            letterPuzzle.pickupClip = Clip("letra_encontrada");
            letterPuzzle.letters = LetterSpots.Select((l, i) => BuildLetter(world.transform, l.letter, l.x, l.standPy, l.markY, letterPuzzle)).ToArray();
            world.transform.localScale = Vector3.one * EscalaVagao; // tudo do cenário já foi montado em px do fundo

            // ---------- Entrada: o vão e o vagão de trás (a Abertura), exatamente como a Abertura monta ----------
            var vao = BuildVao(XFimVagao - Deslocamento, sfx);
            vao.tras.AbertaJa(); // a porta do vagão de trás ficou aberta: o Kai acabou de sair por ela
            vao.tras.enabled = false;
            SpriteObj("VagaoDeTras", vao.tras.transform.root, AssetDatabase.LoadAssetAtPath<Sprite>(FundoPixel), new Vector3(-Deslocamento, 0f, 0f), -100);
            levers[0].freedLines = Lines(
                ("kai", "<i>Soltou. Agora ela desce como as outras.</i>"));

            // ---------- Souta e Ren ----------
            var souta = BuildNpc("Souta", "souta", 12.35f, PixelArtHeightSouta, playerGo.transform, puzzle);
            souta.firstTalk = Lines(
                ("souta", "Kai. Você estava no vagão de trás?"),
                ("kai", "Acordei lá. Sozinho. O vagão estava cheio quando eu dormi."),
                ("souta", "Cheio? Estamos só nós três aqui desde a estação. O trem parou faz uns vinte minutos e não andou mais."),
                ("souta", "As portas laterais não abrem. A do fundo do vagão tem uma trava ligada a três alavancas."),
                ("souta", "Repara no letreiro em cima das portas. Ele acende numa ordem e depois apaga. Não é defeito."),
                ("kai", "<i>Claro que ele já descobriu tudo. Como sempre.</i>"));
            souta.repeatTalk = Lines(
                ("souta", "Três luzes no letreiro: esquerda, meio, direita. Cada uma é uma alavanca."),
                ("souta", "Puxe na mesma ordem em que elas acendem. Não é difícil, Kai."));
            souta.afterSolved = Lines(
                ("souta", "As luzes apagaram por um segundo. Quando voltaram, isso estava escrito por todo lado."),
                ("souta", "A porta ainda tem uma segunda trava. Cinco espaços. Junte as letras das paredes."),
                ("kai", "<i>Ele fala como se fosse só mais uma tarefa do escritório.</i>"));
            souta.afterDoor = Lines(
                ("souta", "Viu? Quando você presta atenção, você consegue."),
                ("kai", "<i>...Por que isso soa igual a uma bronca do chefe?</i>"));

            var ren = BuildNpc("Ren", "ren", 16.85f, PixelArtHeightRen, playerGo.transform, puzzle);
            souta.door = door;
            ren.door = door;
            ren.firstTalk = Lines(
                ("ren", "Ah! D-desculpa. Achei que fosse... outra coisa."),
                ("kai", "Quem é você?"),
                ("ren", "Ren. Eu trabalho com vocês dois... no mesmo andar. Você não lembra de mim?"),
                ("kai", "...Não."),
                ("ren", "Tudo bem. Ninguém lembra."),
                ("ren", "Tem três alavancas: em cima dos encostos e no assento do último banco. A da ponta está emperrada. Eu não tive coragem de forçar."));
            ren.repeatTalk = Lines(
                ("ren", "Se errar a ordem, a porta trava de novo. Eu ouvi esse barulho... duas vezes. Antes de você acordar."),
                ("ren", "Dá pra subir nos bancos. Do assento você alcança o encosto."));
            ren.afterSolved = Lines(
                ("ren", "E-essas letras... estavam aí antes? Eu juro que não estavam."),
                ("ren", "Tem uma na porta por onde você entrou. Outra no vidro da janela. Eu não vou chegar perto delas."));
            souta.hintLevers = Lines(
                ("souta", "Kai. Para de puxar no chute."),
                ("souta", "O letreiro acende primeiro o MEIO, depois a ESQUERDA, depois a DIREITA. É essa a ordem."),
                ("souta", "E a da esquerda está emperrada. Solta ela antes de começar."));
            ren.hintLevers = Lines(
                ("ren", "A-aquela emperrada... tem um mostrador do lado. Eu vi o ponteiro balançando."),
                ("ren", "Talvez se você der o tranco quando o ponteiro passar no verde...?"));
            souta.hintLetters = Lines(
                ("souta", "Procura onde você ainda não olhou. Chão, janelas, portas."),
                ("souta", "Uma está na porta por onde você entrou. Outra no vidro, alto: sobe no encosto."));
            ren.hintLetters = Lines(
                ("ren", "Eu vi uma no chão, na frente do primeiro banco... e outra na porta do meio."),
                ("ren", "Junta as letras e pensa numa palavra. Uma palavra... ruim."));
            foreach (var npc in new[] { souta, ren }) npc.balao = BalaoDica(npc.transform, npc.promptOffset.y + 0.1f);
            ren.afterDoor = Lines(
                ("ren", "Abriu...? Você vai na frente, né?"));

            // ---------- Câmera ----------
            var camGo = new GameObject("Main Camera") { tag = "MainCamera" };
            var cam = camGo.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = CameraSize;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Color.black;
            camGo.transform.position = new Vector3(spawn.transform.position.x + 5f * EscalaVagao, CameraSize, -10f);
            camGo.AddComponent<AudioListener>();
            var follow = camGo.AddComponent<CameraFollow2D>();
            follow.target = playerGo.transform;
            follow.bounds = new Rect(0f, 0f, (X(LevelWidth) - 0.6f) * EscalaVagao, LevelHeight / PPU * EscalaVagao);
            float altura = LevelHeight / PPU * EscalaVagao;

            // ---------- Interface ----------
            var ui = BuildUI(fonts.sans, fonts.serif, fonts.italic, voice);
            letterPuzzle.lockUI = ui.letterLock;
            letterPuzzle.hudGroup = ui.lettersHud;
            letterPuzzle.hudText = ui.lettersHudText;
            ui.letterLock.sfx = sfx;
            ui.letterLock.typeClip = Clip("tecla_painel");
            ui.letterLock.wrongClip = Clip("erro_porta_trava");
            ui.letterLock.okClip = Clip("acerto");
            var destrava = BuildDestrava(ui.dialogue.GetComponentInParent<Canvas>().transform, fonts.sans);
            destrava.sfx = sfx;
            destrava.acertoClip = Clip("alavanca");
            destrava.erroClip = Clip("erro_porta_trava");
            destrava.soltaClip = Clip("acerto");
            var es = new GameObject("EventSystem");
            es.AddComponent<EventSystem>();
            es.AddComponent<InputSystemUIInputModule>().AssignDefaultActions();

            // ---------- Diretor ----------
            var dirGo = new GameObject("Diretor_Cenario1");
            var dir = dirGo.AddComponent<Cenario1Director>();
            dir.player = player;
            dir.puzzle = puzzle;
            dir.door = door;
            dir.cameraFollow = follow;
            dir.souta = souta;
            dir.ren = ren;
            dir.letterPuzzle = letterPuzzle;
            dir.emperrada = levers[0];
            dir.portaEntrada = vao.frente;
            dir.entradaInicio = new Vector3(vao.bordaFrente + DescansoNoEngate, ChaoMundo + ColliderHeight / 2f + 0.02f, 0f);
            dir.entradaDentro = XIniVagao + 1.6f;
            dir.conversaX = souta.transform.position.x - 2.2f;
            dir.boundsEntrada = Rect.MinMaxRect(vao.bordaTras - 20f, 0f, XIniVagao + FolgaCameraEngate, altura);
            dir.boundsVagao = Rect.MinMaxRect(XIniVagao - U(AntW), 0f, follow.bounds.xMax, altura);
            dir.entradaTrancada = Lines(
                ("kai", "<i>Trancou atrás de mim.</i>"),
                ("kai", "<i>Não tem volta.</i>"));
            dir.ambience = ambience;
            dir.introCutscene = ui.cutscene;
            dir.playIntroCutscene = false; // o diário agora abre a Abertura (Cenário 0)
            // no diário só se ouve a caneta: sem drone, sem página, sem trem
            ui.cutscene.drone = null;
            ui.cutscene.sfx = introSfx;
            ui.cutscene.trainClip = null;
            ui.cutscene.pageClip = null;
            ui.cutscene.trainSeconds = 1.6f;
            ui.cutscene.penLoop = penLoop;
            // o Kai chega do vagão de trás e encontra os dois conversando
            dir.intro = Lines(
                ("ren", "E se a gente nunca mais sair daqui?"),
                ("souta", "A gente sai. Tudo tem um mecanismo. É só entender a lógica."),
                ("ren", "Você fala isso até no escritório."),
                ("souta", "E sempre funciona."),
                ("ren", "...Ouviu isso? A porta lá de trás bateu."),
                ("souta", "Kai?"),
                ("kai", "<i>Souta. E... quem é o outro?</i>"));
            dir.doorLocked = Lines(
                ("kai", "<i>Trancada. A luz vermelha em cima dela não apaga.</i>"));
            dir.firstFail = Lines(
                ("kai", "<i>Ordem errada. As alavancas voltaram sozinhas.</i>"),
                ("kai", "<i>Preciso olhar o letreiro de novo.</i>"));
            dir.lettersAppear = Lines(
                ("kai", "<i>As luzes...</i>"),
                ("kai", "<i>Tem alguma coisa escrita pelo vagão. Em vermelho.</i>"),
                ("kai", "<i>Isso não estava aqui antes.</i>"));
            dir.doorNeedsWord = Lines(
                ("kai", "<i>A luz ficou laranja. Uma trava abriu... mas tem outra.</i>"),
                ("kai", "<i>Um painel pedindo letras. Cinco espaços.</i>"));
            dir.allLetters = Lines(
                ("kai", "<i>Achei todas. Cinco letras, cinco espaços na trava.</i>"),
                ("kai", "<i>...Eu já sei que palavra elas formam.</i>"));
            dir.wordSolved = Lines(
                ("kai", "<i>M... O... R... T... E.</i>"),
                ("kai", "<i>Morte.</i>"),
                ("kai", "<i>Quem escreveu isso?</i>"));
            dir.solved = Lines(
                ("kai", "<i>Abriu.</i>"),
                ("kai", "<i>O próximo vagão está escuro...</i>"));

            ui.dialogue.speakers = Falantes();
        }

        // ---------- Peças do cenário ----------

        /// <summary>O diário escrito à mão que abre o jogo (agora na Abertura, antes do trem).</summary>
        internal static List<CutscenePage> PaginasAbertura() => new List<CutscenePage>
        {
            Page("Dia 20 de outubro.", title: true),
            Page("Mais um dia exaustivo no trabalho."),
            Page("Eu já nem lembro da última vez que cheguei em casa sem sentir o corpo pesado."),
            Page("Meu nome é Kai."),
            Page("Faço o suficiente para não ser demitido.\nE pouco o bastante para ninguém me notar."),
            Page("O Souta entrou na empresa no mesmo dia que eu.\nMesma sala de espera. Mesmo nervosismo. Mesmo sonho."),
            Page("Hoje ele tem sala própria, reconhecimento, um futuro.\nEu tenho a mesma mesa de sempre."),
            Page("Ele nunca me tratou diferente por isso.\nTalvez seja essa a parte que mais pesa."),
            Page("Hoje, antes de sair, ele me esperou na porta.\n“Vamos juntos, Kai. Ainda dá tempo de pegar o último trem.”"),
            Page("Eu disse que sim.\nNão tinha forças para dizer não."),
            Page("O último trem da noite.\nEu só queria fechar os olhos por um minuto..."),
        };

        internal static List<Speaker> Falantes() => new List<Speaker>
        {
            new Speaker { id = "kai", displayName = "Kai", portrait = Portrait("kai"), nameColor = Hex("C9BFAE") },
            new Speaker { id = "souta", displayName = "Souta", portrait = Portrait("souta"), nameColor = Hex("A9B8C9") },
            new Speaker { id = "ren", displayName = "Ren", portrait = Portrait("ren"), nameColor = Hex("CBB98E") },
        };

        internal static ExitDoor BuildDoor(Transform parent, AudioSource sfx)
        {
            float cx = X((DoorX0 + DoorX1) / 2f), cy = Y((DoorTop + DoorBottom) / 2f);
            float w = X(DoorX1 - DoorX0), h = (DoorBottom - DoorTop) / PPU;

            var root = new GameObject("PortaDoFundo");
            root.transform.SetParent(parent, false);
            root.transform.position = new Vector3(cx, Y(FloorPy), 0);
            var door = root.AddComponent<ExitDoor>();
            door.reachX = 1.5f;
            door.promptOffset = new Vector2(0f, 4.0f);

            SpriteObj("Escuro", root.transform, Spr("porta_interior"), new Vector3(cx, cy, 0), -60);

            var maskGo = new GameObject("Mascara");
            maskGo.transform.SetParent(root.transform, false);
            maskGo.transform.position = new Vector3(cx, cy, 0);
            maskGo.transform.localScale = new Vector3(w / 0.08f, h / 0.08f, 1f); // sprite "pixel" = 8 px = 0.08 u
            maskGo.AddComponent<SpriteMask>().sprite = Spr("pixel");

            var left = SpriteObj("FolhaEsquerda", root.transform, Spr("porta_folha_esq"),
                new Vector3(X((DoorX0 + DoorSplit) / 2f), cy, 0), -59);
            var right = SpriteObj("FolhaDireita", root.transform, Spr("porta_folha_dir"),
                new Vector3(X((DoorSplit + DoorX1) / 2f), cy, 0), -59);
            left.maskInteraction = SpriteMaskInteraction.VisibleInsideMask;
            right.maskInteraction = SpriteMaskInteraction.VisibleInsideMask;
            door.leftLeaf = left.transform;
            door.rightLeaf = right.transform;
            door.slideDistance = X(DoorSplit - DoorX0) + 0.05f;

            var signalPos = new Vector3(X(DoorSplit), Y(DoorTop - 10), 0);
            SpriteObj("SinalTrava", root.transform, Spr("sinal_porta"), signalPos, -45);
            var lamp = SpriteObj("SinalTrava_Luz", root.transform, Spr("ponto"), signalPos, -44);
            lamp.transform.localScale = new Vector3(2.6f, 1.2f, 1f);
            var glow = SpriteObj("SinalTrava_Halo", root.transform, Spr("brilho"), signalPos, -43);
            glow.transform.localScale = Vector3.one * 0.35f;
            door.signalLamp = lamp;
            door.signalGlow = glow;
            door.sfx = sfx;
            door.unlockClip = Clip("porta_destrava");
            return door;
        }

        static TrainLever BuildLever(Transform parent, int index, float xPx, float surfacePy, bool stuck, LeverPuzzle puzzle, AudioSource sfx)
        {
            var root = new GameObject($"Alavanca{index + 1}");
            root.transform.SetParent(parent, false);
            root.transform.position = new Vector3(X(xPx), Y(surfacePy), 0);
            var lever = root.AddComponent<TrainLever>();
            lever.reachX = 1.0f;
            // no encosto: dá para puxar em pé no encosto ou no assento logo abaixo (do chão do vagão, não)
            lever.minFeetDy = surfacePy == BackrestPy ? -((CushionPy - BackrestPy) / PPU * EscalaVagao + 0.3f) : -0.35f;
            lever.maxFeetDy = 0.5f;
            lever.promptOffset = new Vector2(0f, 2.15f);
            lever.puzzle = puzzle;
            lever.sfx = sfx;
            lever.pullClip = Clip("alavanca");

            var p = root.transform.position;
            var normal = new GameObject("Normal").transform;
            normal.SetParent(root.transform, false);
            ObjVagao("Base", normal, "alavanca_base", p, -10);
            var handle = ObjVagao("Cabo", normal, "alavanca_cabo", p + new Vector3(0f, PxV(27f), 0f), -11);
            lever.handle = handle.transform;
            if (stuck)
            {
                lever.stuck = true;
                lever.normalVisual = normal.gameObject;
                lever.stuckVisual = ObjVagao("Emperrada", root.transform, "alavanca_emperrada", p, -10).gameObject;
                normal.gameObject.SetActive(false);
            }

            var lampPos = p + new Vector3(0f, PxV(62f), 0f);
            ObjVagao("Suporte", root.transform, "lampada_suporte", lampPos + new Vector3(0f, PxV(9f), 0f), -12);
            var lamp = ObjVagao("Lampada", root.transform, "lampada", lampPos, -10);
            var glow = SpriteObj("Lampada_Halo", root.transform, Spr("brilho"), lampPos, -9);
            glow.transform.localScale = Vector3.one * 0.55f;
            glow.color = new Color(1f, 1f, 1f, 0f);
            lever.lamp = lamp;
            lever.lampGlow = glow;
            return lever;
        }

        // ---------- Pontas do vagão e o vão entre eles (Cenários 0 e 1) ----------
        // O trem é visto em corte até o fim: cada ponta é parede, o pilar e, do lado de fora, a plataforma do engate, no
        // mesmo chão. A porta fica na linha do pilar e abre para fora, ficando de frente atrás da plataforma. Entre dois
        // vagões, o túnel. As pontas são montadas com os pixels do próprio vagão, nas mesmas linhas dele
        // (Ferramentas/Cenario1/pontas_arte.py); medidas em px da arte, a partir do lado que encosta no vagão
        // (Objetos/medidas_pontas.json). A esquerda tem o mesmo desenho espelhado.
        internal const float AntW = 193f, AntH = 540f, AntChao = 505f, AntPilar = 74f; // AntPilar: fim do pilar (lado do engate)
        internal const float AntPilarIni = 50f; // começo do pilar (lado do vagão): a dobradiça da porta
        internal const int PortaQuadros = 11;  // porta_ponta_0..10 (Ferramentas/Cenario1/pontas_arte.py)
        internal const float AntPortaTopo = 182f, AntPortaBase = 443f; // y a partir do topo
        const float PontaDirPx = 2006f, PontaEsqPx = 45f; // onde cada ponta encosta no vagao_antigo (px dele)
        internal const float VaoLargura = 4.4f; // andando não dá, correndo dá (corrida ~5,8 u/s)
        internal static float U(float px) => px / PixelArtImporter.Ppu;
        /// <summary>Onde as pontas encostam no fim e no começo do vagão, e o chão, em unidades do mundo.</summary>
        internal static float XFimVagao => U(PontaDirPx);
        internal static float XIniVagao => U(PontaEsqPx);
        internal static float ChaoMundo => Y(FloorPy) * EscalaVagao;
        /// <summary>Do vagão de trás (Cenário 0) para o da frente (Cenário 1): mesma arte, mesma origem dentro de cada cena.</summary>
        internal static float Deslocamento => XFimVagao + 2f * U(AntW) + VaoLargura - XIniVagao;

        // a Abertura acaba com o Kai parado aqui (depois da beirada da plataforma da frente) e a câmera presa até
        // FolgaCameraEngate depois da parede do vagão da frente: o Cenário 1 começa no mesmo quadro, sem corte
        internal const float DescansoNoEngate = 1.0f, FolgaCameraEngate = 1.3f;

        internal class VaoRefs
        {
            public PortaPonta tras, frente;
            public float bordaTras, bordaFrente; // beiradas das plataformas, de cada lado do vão
            public float pilarTras;              // fim do pilar da ponta de trás: daí para a direita é a plataforma
            public Vector3 painel;               // painel de emergência na ponta de trás (o chão embaixo dele)
            public float quedaY;
        }

        /// <summary>A partir de xTras (fim do vagão de trás): a porta dele, as duas plataformas, o túnel e a porta do vagão da
        /// frente, que começa em xTras + Deslocamento - (XFimVagao - XIniVagao). Fora da raiz reduzida: unidades do mundo.</summary>
        internal static VaoRefs BuildVao(float xTras, AudioSource sfx, float largura = VaoLargura, bool painel = true)
        {
            var root = new GameObject("Vao").transform;
            float chao = ChaoMundo;
            var r = new VaoRefs();
            r.bordaTras = xTras + U(AntW);
            r.pilarTras = xTras + U(AntPilar);
            r.bordaFrente = r.bordaTras + largura;
            r.quedaY = chao - 2.5f;
            SpriteObj("Tunel", root, Obj("tunel"), new Vector3((r.bordaTras + r.bordaFrente) / 2f, -150f / PixelArtImporter.Ppu, 0f), -130);
            // sem chão: do piso para baixo é o escuro (os trilhos do túnel ficavam na altura do piso e pareciam chão),
            // e as duas beiradas ganham a faixa de perigo
            var abismo = SpriteObj("Abismo", root, Obj("vao_abismo"), new Vector3((r.bordaTras + r.bordaFrente) / 2f, chao, 0f), -120);
            abismo.transform.localScale = new Vector3(largura / (8f / PixelArtImporter.Ppu), 1f, 1f);
            SpriteObj("BeiradaTras", root, Obj("vao_beirada"), new Vector3(r.bordaTras, chao, 0f), -93);
            SpriteObj("BeiradaFrente", root, Obj("vao_beirada"), new Vector3(r.bordaFrente, chao, 0f), -93).flipX = true;
            r.tras = BuildPortaPonta(root, xTras, false, sfx);
            // o painel que abre a porta de trás (na Abertura ele funciona; no Cenário 1 é só o que ficou para trás)
            r.painel = new Vector3(xTras + U(24f), chao, 0f);
            if (painel) SpriteObj("PainelEmergencia", root, Obj("painel_emergencia"), r.painel + new Vector3(0f, 1.9f, 0f), -94); // na parede: a porta aberta passa na frente
            r.frente = BuildPortaPonta(root, r.bordaFrente + U(AntW), true, sfx);
            Box("PisoTras", root, (xTras - 1f + r.bordaTras) / 2f, chao - 0.5f, r.bordaTras - xTras + 1f, 1f, oneWay: false);
            Box("PisoFrente", root, r.bordaFrente + (U(AntW) + 1f) / 2f, chao - 0.5f, U(AntW) + 1f, 1f, oneWay: false);
            return r;
        }

        /// <summary>Tecla E sobre o objeto interativo: pixel art de Ferramentas/Interface/tecla_e.py, na grade de 58 px,
        /// em escala 1,5 (3 px de tela por pixel em 1080p, sem borrar).</summary>
        internal static SpriteRenderer PromptE()
        {
            var prompt = SpriteObj("TeclaE", null, Obj("tecla_e_pixel"), Vector3.zero, 50);
            prompt.transform.localScale = Vector3.one * 1.5f;
            prompt.enabled = false;
            return prompt;
        }

        /// <summary>Antepara de uma ponta do vagão, com a porta de dobradiça. xParede: onde o interior do vagão termina
        /// (espelhada = ponta esquerda do vagão: a plataforma fica à esquerda).</summary>
        internal static PortaPonta BuildPortaPonta(Transform parent, float xParede, bool espelhada, AudioSource sfx)
        {
            var root = new GameObject(espelhada ? "PontaEsquerda" : "PontaDireita").transform;
            root.SetParent(parent, false);
            root.position = new Vector3(xParede, 0f, 0f);
            root.localScale = new Vector3(espelhada ? -1f : 1f, 1f, 1f);
            float chao = ChaoMundo, baseY = chao - U(AntH - AntChao);
            SpriteRenderer Peca(string nome, Sprite spr, float x, float y, int order)
            {
                var sr = SpriteObj(nome, root, spr, Vector3.zero, order);
                sr.transform.localPosition = new Vector3(x, y, 0f);
                return sr;
            }
            // a raiz da ponta esquerda é espelhada (colisores e medidas); ponta_esq.png já vem espelhada, então aparece certa
            Peca("Ponta", Obj(espelhada ? "ponta_esq" : "ponta_dir"), 0f, baseY, -95);
            float dobra = U(AntPilar), py0 = baseY + U(AntH - AntPortaBase), py1 = baseY + U(AntH - AntPortaTopo);
            // a porta abre para dentro do vagão: dobradiça no começo do pilar, folha virada (flipX) indo para o lado do
            // vagão e na frente da parede da ponta; começa fechada, de perfil. Na raiz espelhada vale o mesmo, do outro lado
            // na frente dos personagens (ordem 12): aberta, ela fica do lado de cá e o Kai passa por trás dela
            var folha = Peca("Folha", null, U(AntPilarIni), py0, 12);
            folha.flipX = true;

            var porta = new GameObject("Porta");
            porta.transform.SetParent(root, false);
            porta.transform.localPosition = new Vector3(dobra, chao, 0f);
            var pp = porta.AddComponent<PortaPonta>();
            pp.reachX = 1.3f;
            pp.promptOffset = new Vector2(0f, py1 - chao + 0.5f);
            pp.folha = folha;
            pp.quadros = Enumerable.Range(0, PortaQuadros).Select(i => Obj("porta_ponta_" + i)).ToArray();
            pp.Quadro(0f);
            float sx = dobra - U(12f), sy = py1 + U(8f); // a luz da trava fica no pilar, em cima da porta
            Peca("SinalTrava", Obj("sinal_porta"), sx, sy, -45);
            pp.luz = Peca("SinalTrava_Luz", Spr("ponto"), sx, sy, -44);
            pp.luz.transform.localScale = new Vector3(0.6f, 0.45f, 1f);
            pp.halo = Peca("SinalTrava_Halo", Spr("brilho"), sx, sy, -43);
            pp.halo.transform.localScale = Vector3.one * 0.3f;
            pp.luz.color = pp.travada;
            pp.halo.color = new Color(pp.travada.r, pp.travada.g, pp.travada.b, 0.4f);
            pp.sfx = sfx;
            pp.abreClip = Clip("porta_destrava");
            pp.fechaClip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/Salas/porta_batida.wav");

            // fechada, segura o Kai no pilar da ponta
            var bloqueio = new GameObject("Bloqueio");
            bloqueio.transform.SetParent(root, false);
            bloqueio.transform.localPosition = new Vector3(U(AntPilar) - 0.3f, chao + 3f, 0f);
            var c = bloqueio.AddComponent<BoxCollider2D>();
            c.size = new Vector2(0.6f, 6f);
            pp.bloqueio = c;
            return pp;
        }

        /// <summary>Três pontinhos em cima da cabeça do Souta/Ren quando eles têm uma dica (NpcTalk.balao).</summary>
        internal static SpriteRenderer[] BalaoDica(Transform npc, float altura)
        {
            var r = new SpriteRenderer[3];
            for (int i = 0; i < 3; i++)
            {
                r[i] = SpriteObj("Dica" + (i + 1), npc, Spr("ponto"), npc.position + new Vector3((i - 1) * 0.22f, altura, 0f), 40);
                r[i].color = new Color(Cream.r, Cream.g, Cream.b, 0f);
                r[i].transform.localScale = Vector3.one * 1.3f;
            }
            return r;
        }

        /// <summary>Mostrador da alavanca emperrada (DestravaUI), por cima de tudo.</summary>
        static DestravaUI BuildDestrava(Transform canvas, TMP_FontAsset sans)
        {
            var rt = Stretch("Destrava", canvas);
            var group = rt.gameObject.AddComponent<CanvasGroup>();
            var ui = rt.gameObject.AddComponent<DestravaUI>();
            ui.group = group;
            Img(Stretch("Veu", rt), new Color(0f, 0f, 0f, 0.72f));

            RectTransform Centro(string nome, Transform pai, Vector2 pos, Vector2 tam)
            {
                var r = new GameObject(nome, typeof(RectTransform)) { layer = UILayer }.GetComponent<RectTransform>();
                r.SetParent(pai, false);
                r.anchorMin = r.anchorMax = r.pivot = new Vector2(0.5f, 0.5f);
                r.anchoredPosition = pos;
                r.sizeDelta = tam;
                return r;
            }
            var painel = Centro("Painel", rt, new Vector2(0f, 20f), new Vector2(620f, 760f));
            ui.painel = painel;
            var titulo = Label("Titulo", painel, "ALAVANCA EMPERRADA", sans, 26, Cream, 0, 0, 620, 40);
            titulo.alignment = TextAlignmentOptions.Top;
            titulo.characterSpacing = 12;

            // mostrador a 3x; o eixo do ponteiro fica no miolo do disco (44,5% da altura, de baixo)
            var disco = Centro("Mostrador", painel, new Vector2(0f, 10f), new Vector2(459f, 480f));
            var img = disco.gameObject.AddComponent<Image>();
            img.sprite = Obj("mostrador");
            img.raycastTarget = false;
            var ponteiro = Centro("Ponteiro", disco, new Vector2(0f, (0.445f - 0.5f) * 480f), new Vector2(168f, 210f));
            ponteiro.pivot = new Vector2(0.19f, 0.164f);
            var pi = ponteiro.gameObject.AddComponent<Image>();
            pi.sprite = Obj("ponteiro");
            pi.raycastTarget = false;
            ui.ponteiro = ponteiro;

            ui.passos = new Image[3];
            for (int i = 0; i < 3; i++)
                ui.passos[i] = Img(Centro("Passo" + (i + 1), painel, new Vector2((i - 1) * 46f, -270f), new Vector2(28f, 12f)), Color.gray);
            ui.status = Label("Status", painel, "", sans, 20, Muted, 0, 690, 620, 30);
            ui.status.alignment = TextAlignmentOptions.Top;
            return ui;
        }

        static SequencePanel BuildPanel(Transform parent, int index, float cxPx)
        {
            var root = new GameObject($"Letreiro{index + 1}");
            root.transform.SetParent(parent, false);
            root.transform.position = new Vector3(X(cxPx), Y(PanelPy), 0);
            var panel = root.AddComponent<SequencePanel>();
            panel.dots = new SpriteRenderer[3];
            panel.glows = new SpriteRenderer[3];
            for (int i = 0; i < 3; i++)
            {
                var pos = root.transform.position + new Vector3((i - 1) * X(PanelHalfWidthPx), 0f, 0f);
                var dot = SpriteObj($"Luz{i + 1}", root.transform, Spr("ponto"), pos, -40);
                dot.transform.localScale = Vector3.one * 1.3f;
                var glow = SpriteObj($"Luz{i + 1}_Halo", root.transform, Spr("brilho"), pos, -39);
                glow.transform.localScale = Vector3.one * 0.22f;
                glow.color = new Color(1f, 1f, 1f, 0f);
                panel.dots[i] = dot;
                panel.glows[i] = glow;
            }
            return panel;
        }

        static NpcTalk BuildNpc(string name, string id, float x, float height, Transform player, LeverPuzzle puzzle)
        {
            var root = new GameObject(name);
            root.transform.position = new Vector3(x, Y(FloorPy), 0) * EscalaVagao; // fora da raiz reduzida do cenário
            var npc = root.AddComponent<NpcTalk>();
            npc.reachX = 1.7f;
            npc.promptOffset = new Vector2(0f, height + 0.45f);
            npc.lookAt = player;
            npc.puzzle = puzzle;
            npc.rig = BuildPersonagem(id, root.transform, Vector3.zero, 6);
            NoVagao(npc.rig);
            return npc;
        }

        /// <summary>
        /// Monta um personagem em pixel art: um SpriteRenderer que troca de quadro (PersonagemPixel) e a sombra.
        /// Os quadros vêm de Assets/Art/Personagens/PixelArt/{Id}/{clipe}_{nn}.png (gerados em Ferramentas/PixelArt/fatia.py).
        /// </summary>
        // chão encerado/molhado dos vagões: sombra mais escura nos pés e reflexo, para ninguém parecer colado por cima
        internal const float AlfaSombraVagao = 0.9f, AlfaReflexo = 0.22f;
        // sombra_pes no vagão: menor e com o centro um pouco abaixo da sola, para aparecer por baixo dos sapatos
        internal const float EscalaSombraVagao = 0.6f, DesceSombraVagao = 0.05f;
        const string SombraContato = PixelArt + "/sombra_contato.png"; // gerada em Ferramentas/Cenario0/abertura_arte.py

        /// <summary>Sombras dos pés no vagão: a sombra macia (sombra_pes) e a de contato, de borda dura, sob as solas.
        /// alturaPes = quanto os pés ficam acima do pivô (sentado).</summary>
        internal static (SpriteRenderer sombra, SpriteRenderer contato) SombrasVagao(Transform pes, int order, float alturaPes = 0f)
        {
            var sombra = SpriteObj("Sombra", pes, Spr("sombra_pes"), pes.position, order - 1);
            sombra.transform.localPosition = new Vector3(0.05f, alturaPes - DesceSombraVagao, 0f);
            sombra.transform.localScale = new Vector3(EscalaSombraVagao, EscalaSombraVagao, 1f);
            sombra.color = new Color(0f, 0f, 0f, AlfaSombraVagao);
            var contato = SpriteObj("Contato", pes, AssetDatabase.LoadAssetAtPath<Sprite>(SombraContato), pes.position, order);
            contato.transform.localPosition = new Vector3(0f, alturaPes - 4f / PixelArtImporter.Ppu, 0f);
            return (sombra, contato);
        }

        /// <summary>Reflexo no chão: o mesmo quadro de cabeça para baixo, espelhado no pivô (pés). alturaPes sobe o eixo
        /// de quem tem os pés acima da base do quadro (sentado).</summary>
        internal static SpriteRenderer Reflexo(Transform pes, Sprite sprite, int order, float alturaPes = 0f)
        {
            var r = SpriteObj("Reflexo", pes, sprite, pes.position, order);
            r.transform.localPosition = new Vector3(0f, 2f * alturaPes, 0f);
            r.transform.localScale = new Vector3(1f, -1f, 1f);
            r.color = new Color(1f, 1f, 1f, AlfaReflexo);
            return r;
        }

        /// <summary>Personagem andando no vagão: sombra mais escura e reflexo que acompanha a animação.</summary>
        internal static void NoVagao(PersonagemPixel ch)
        {
            UnityEngine.Object.DestroyImmediate(ch.shadow.gameObject); // troca pela sombra do vagão
            var s = SombrasVagao(ch.transform, ch.view.sortingOrder - 11);
            ch.shadow = s.sombra;
            ch.contato = s.contato;
            ch.alfaSombra = AlfaSombraVagao;
            ch.alfaReflexo = AlfaReflexo;
            ch.reflexo = Reflexo(ch.transform, ch.view.sprite, ch.view.sortingOrder - 13);
            ch.chaoReflexo = Y(FloorPy) * EscalaVagao;
        }

        internal static PersonagemPixel BuildPersonagem(string id, Transform parent, Vector3 localPos, int order)
        {
            var root = new GameObject(id + "_Corpo").transform;
            root.SetParent(parent, false);
            root.localPosition = localPos;
            var ch = root.gameObject.AddComponent<PersonagemPixel>();
            ch.speakerId = id;
            ch.strideLength = id == "souta" ? 3.4f : id == "ren" ? 2.6f : 2.9f; // passo mais longo = pernas mais calmas

            var shadow = SpriteObj("Sombra", root, Spr("sombra_pes"), root.position, order - 12);
            shadow.transform.localPosition = new Vector3(0.05f, 0.02f, 0f);
            shadow.transform.localScale = new Vector3(0.55f, 0.5f, 1f);
            shadow.color = new Color(0f, 0f, 0f, 0.55f);
            ch.shadow = shadow;

            string pasta = $"{PixelArt}/{char.ToUpperInvariant(id[0])}{id.Substring(1)}";
            Sprite[] Clip(string clip, int de = 0, int ate = 99, bool opcional = false)
            {
                var list = new List<Sprite>();
                for (int i = de; i <= ate; i++)
                {
                    var sp = AssetDatabase.LoadAssetAtPath<Sprite>($"{pasta}/{clip}_{i:00}.png");
                    if (!sp) break;
                    list.Add(sp);
                }
                if (list.Count == 0 && !opcional) Debug.LogWarning($"[Última Linha] Sem quadros de {id}/{clip}");
                return list.ToArray();
            }
            ClipePixel Extra(string nome, Sprite[] quadros, float fps = 5f) => new ClipePixel { nome = nome, quadros = quadros, fps = fps };
            // folhas que ainda podem não ter chegado (pedidas em Ferramentas/Briefs/prompts_gemini.md): só entram se cortadas
            ClipePixel Talvez(string nome, string clip, int de, int ate, float fps) => Extra(nome, Clip(clip, de, ate, true), fps);
            ClipePixel[] SoComQuadros(params ClipePixel[] cs) => System.Array.FindAll(cs, c => c.quadros.Length > 0);

            ch.idle = Clip("idle");
            ch.walk = Clip("walk");
            ch.talk = Clip("talk");
            ch.act = Clip("act");
            if (id == "kai")
            {
                ch.run = Clip("run");
                ch.jump = Clip("jump", 1, 3);
                ch.fall = Clip("jump", 4, 5);
                ch.extras = new[]
                {
                    Extra("lever", Clip("lever")), Extra("search", Clip("search")), Extra("dorme", Clip("acorda", 0, 0), 1f), Extra("dormeLimpo", Clip("dormelimpo", 0, 0), 1f), Extra("acorda", Clip("acorda", 1, 9), 2.2f),
                    Extra("empurra", Clip("final", 0, 2), 7f), Extra("aponta", Clip("final", 3, 5), 4f),
                    // final do Cenário 7: o pulo da beira da plataforma (impulso e queda)
                    Extra("salta", Clip("jump", 0, 3), 9f), Extra("despenca", Clip("jump", 4, 5), 6f),
                    // já com a arma na mão (tomada na briga): levanta e aponta devagar, sem abaixar para pegar do chão
                    Extra("mira", Clip("final", 4, 5), 3.2f),
                    // mira para baixo: nos tiros extras contra o corpo do Souta caído no chão
                    Extra("miraBaixo", Clip("aim_down", 0, 0, true), 1f),
                    // o empurrão no Ren (prepara, avança, impacto, desequilibra) e a volta ao normal
                    Extra("empurrao", Clip("push", 0, 3), 6.5f), Extra("recupera", Clip("push", 4, 5), 3.5f),
                    // a briga pela arma: um quadro por clipe, o diretor escolhe conforme a barra
                    Extra("briga0", Clip("fight", 0, 0), 1f), Extra("briga1", Clip("fight", 1, 1), 1f), Extra("briga2", Clip("fight", 2, 2), 1f),
                    Extra("briga3", Clip("fight", 3, 3), 1f), Extra("briga4", Clip("fight", 4, 4), 1f), Extra("briga5", Clip("fight", 5, 5), 1f),
                };
                // final dos trilhos: se joga da beira (hesita, se lança) e fica caído nos trilhos (desacordado, mexe, olha a luz, encolhe)
                // e o arremesso do Ren no final "acabar com eles"
                ch.extras = ch.extras.Concat(SoComQuadros(
                    Talvez("hesita", "dive", 0, 1, 1.0f), Talvez("inclina", "dive", 1, 1, 1f), Talvez("mergulha", "dive", 4, 5, 3.5f),
                    Talvez("caido", "down", 0, 0, 1f), Talvez("caidoMexe", "down", 1, 2, 2.2f), Talvez("caidoOlha", "down", 3, 4, 2.6f), Talvez("caidoEncolhe", "down", 5, 5, 1f),
                    Talvez("joga", "throw", 0, 5, 6.2f))).ToArray();
            }
            else if (id == "souta")
                ch.extras = new[]
                {
                    Extra("gun", Clip("gun"), 3.5f), Extra("arma", Clip("gun", 3, 3), 1f), Extra("fallen", Clip("fallen"), 5f),
                    // morte no Cenário 7: cambaleia, se joga para trás e fica estendido de costas (deitado_00)
                    Extra("cai", Clip("fallen", 0, 3), 7f), Extra("deitado", Clip("deitado"), 1f),
                    // segunda leva: baleado no peito (impacto, cambaleia, joelhos, tomba, imóvel — mais lento e pesado)
                    Extra("morre", Clip("die", 1, 5), 3.0f),
                    Extra("briga0", Clip("fight", 0, 0), 1f), Extra("briga1", Clip("fight", 1, 1), 1f), Extra("briga2", Clip("fight", 2, 2), 1f),
                    Extra("briga3", Clip("fight", 3, 3), 1f), Extra("briga4", Clip("fight", 4, 4), 1f), Extra("briga5", Clip("fight", 5, 5), 1f),
                }.Concat(SoComQuadros(
                    // os tiros a mais, já no chão: o corpo dá trancos
                    Talvez("tranco1", "shot", 1, 2, 5f), Talvez("tranco2", "shot", 3, 4, 5f), Talvez("imovel", "shot", 5, 5, 1f))).ToArray();
            else
                ch.extras = new[]
                {
                    Extra("panic", Clip("panic"), 4.5f),
                    // empurrado na beira: tranco, perde o equilíbrio, tomba; depois no ar
                    Extra("tropeca", Clip("fall", 1, 3), 5f), Extra("voa", Clip("fall", 4, 5), 4.5f),
                }.Concat(SoComQuadros(
                    // arremessado pelo Kai: agarrado e girado, depois solto no ar
                    Talvez("agarrado", "thrown", 0, 2, 6.2f), Talvez("arremessado", "thrown", 3, 5, 5f))).ToArray();

            var view = new GameObject("Desenho").AddComponent<SpriteRenderer>();
            view.transform.SetParent(root, false);
            view.sprite = ch.idle.Length > 0 ? ch.idle[0] : null;
            view.sortingOrder = order;
            view.color = new Color(0.78f, 0.75f, 0.78f, 1f); // assenta o personagem nos cenários escuros
            ch.view = view;
            return ch;
        }

        static LetterPickup BuildLetter(Transform parent, char letter, float x, float standPy, float markY, LetterPuzzle puzzle)
        {
            var root = new GameObject("Letra_" + letter);
            root.transform.SetParent(parent, false);
            root.transform.position = new Vector3(x, Y(standPy), 0f);
            var pick = root.AddComponent<LetterPickup>();
            pick.letter = letter;
            pick.puzzle = puzzle;
            pick.reachX = 1.1f;
            pick.minFeetDy = -0.4f;
            pick.maxFeetDy = 0.5f;
            pick.promptOffset = new Vector2(0f, Mathf.Max(markY - Y(standPy) + 0.95f, 3.9f));
            var markPos = new Vector3(x, markY, 0f);
            var glow = SpriteObj("Brilho", root.transform, Spr("brilho"), markPos, -38);
            glow.transform.localScale = Vector3.one * 0.7f;
            glow.color = new Color(0.85f, 0.12f, 0.08f, 0f);
            var mark = SpriteObj("Marca", root.transform, Spr("letra_" + letter), markPos, -37);
            mark.transform.localScale = Vector3.one * 0.5f;
            mark.transform.localRotation = Quaternion.Euler(0f, 0f, Random.Range(-9f, 9f));
            mark.color = new Color(1f, 1f, 1f, 0f);
            pick.mark = mark;
            pick.glow = glow;
            return pick;
        }

        /// <summary>Painel da trava de letras: espaços da palavra, letras encontradas e instruções.</summary>
        static LetterLockUI BuildLetterLock(Transform root, TMP_FontAsset sans, TMP_FontAsset serif, TMP_FontAsset italic)
        {
            var rt = Stretch("TravaDeLetras", root);
            var group = rt.gameObject.AddComponent<CanvasGroup>();
            group.alpha = 0f;
            group.blocksRaycasts = false;
            group.interactable = false;
            var ui = rt.gameObject.AddComponent<LetterLockUI>();
            Img(Stretch("Escurecer", rt), new Color(0f, 0f, 0f, 0.62f));

            var panel = new GameObject("Painel", typeof(RectTransform)) { layer = UILayer }.GetComponent<RectTransform>();
            panel.SetParent(rt, false);
            panel.anchorMin = panel.anchorMax = panel.pivot = new Vector2(0.5f, 0.5f);
            panel.sizeDelta = new Vector2(940f, 520f);
            Img(panel, new Color(0.035f, 0.033f, 0.035f, 0.95f));
            var line = TopLeft("Linha", panel, 0, 0, 940, 2);
            Img(line, Rule);

            var title = Label("Titulo", panel, "TRAVA DA PORTA", sans, 20, Tagline, 0, 34, 940, 30);
            title.alignment = TextAlignmentOptions.Top;
            title.characterSpacing = 26;
            var status = Label("Status", panel, "", italic, 28, Hex("C8B9A0"), 0, 74, 940, 40);
            status.alignment = TextAlignmentOptions.Top;

            const int n = 5;
            var slots = new TMP_Text[n];
            var lines = new Image[n];
            var tiles = new Button[n];
            var tileLabels = new TMP_Text[n];
            float slotW = 120f, gap = 34f, x0 = (940f - (n * slotW + (n - 1) * gap)) / 2f;
            for (int i = 0; i < n; i++)
            {
                float x = x0 + i * (slotW + gap);
                var sl = Label("Espaco" + (i + 1), panel, "", serif, 104, Cream, x, 128, slotW, 130);
                sl.alignment = TextAlignmentOptions.Bottom;
                slots[i] = sl;
                lines[i] = Img(TopLeft("Traco" + (i + 1), panel, x + 10, 264, slotW - 20, 3), Cream);

                float tx = x + (slotW - 84f) / 2f;
                var tileRt = TopLeft("Letra" + (i + 1), panel, tx, 318, 84, 84);
                var tileImg = Img(tileRt, new Color(0.11f, 0.105f, 0.11f, 1f));
                tileImg.raycastTarget = true;
                var btn = tileRt.gameObject.AddComponent<Button>();
                btn.targetGraphic = tileImg;
                var cb = btn.colors;
                cb.highlightedColor = new Color(0.25f, 0.2f, 0.18f, 1f);
                cb.pressedColor = new Color(0.4f, 0.12f, 0.1f, 1f);
                cb.disabledColor = new Color(0.07f, 0.07f, 0.07f, 1f);
                btn.colors = cb;
                btn.navigation = new Navigation { mode = Navigation.Mode.None };
                var tl = Label("Texto", tileRt, "?", serif, 54, Cream, 0, 0, 84, 84);
                tl.alignment = TextAlignmentOptions.Center;
                tiles[i] = btn;
                tileLabels[i] = tl;
            }
            var help = Label("Ajuda", panel, "DIGITE A PALAVRA  ·  OU CLIQUE NAS LETRAS  ·  BACKSPACE APAGA  ·  ESC FECHA",
                sans, 15, Muted, 0, 456, 940, 24);
            help.alignment = TextAlignmentOptions.Top;
            help.characterSpacing = 10;

            ui.group = group;
            ui.panel = panel;
            ui.slots = slots;
            ui.slotLines = lines;
            ui.tiles = tiles;
            ui.tileLabels = tileLabels;
            ui.status = status;
            return ui;
        }

        internal static void Platform(string name, Transform parent, float x0Px, float x1Px, float py)
        {
            Box(name, parent, X((x0Px + x1Px) / 2f), Y(py) - 0.1f, X(x1Px - x0Px), 0.2f, oneWay: true);
        }

        internal static void Box(string name, Transform parent, float cx, float cy, float w, float h, bool oneWay)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = new Vector3(cx, cy, 0);
            var c = go.AddComponent<BoxCollider2D>();
            c.size = new Vector2(w, h);
            if (oneWay) go.AddComponent<OneWayPlatform>();
        }

        // ---------- Interface ----------

        internal class UIRefs
        {
            public DialogueBox dialogue;
            public IntroCutscene cutscene;
            public LetterLockUI letterLock;
            public CanvasGroup lettersHud;
            public TMP_Text lettersHudText;
        }

        internal static UIRefs BuildUI(TMP_FontAsset sans, TMP_FontAsset serif, TMP_FontAsset italic, AudioSource voice)
        {
            var canvasGo = new GameObject("Interface") { layer = UILayer };
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;
            canvasGo.AddComponent<GraphicRaycaster>(); // cliques nas letras do painel
            var root = canvasGo.transform;

            // atmosfera: só a vinheta. (Sem granulado animado durante o jogo: parecia chiado de TV.)
            var vig = Img(Stretch("Vinheta", root), new Color(1f, 1f, 1f, 0.92f));
            vig.sprite = Spr("vinheta");

            // objetivo
            var hudRt = Stretch("HUD", root);
            var hud = hudRt.gameObject.AddComponent<Hud>();
            var objRt = Stretch("Objetivo", hudRt);
            var objGroup = objRt.gameObject.AddComponent<CanvasGroup>();
            objGroup.alpha = 0f;
            var objLabel = Label("Rotulo", objRt, "OBJETIVO", sans, 16, Tagline, 64, 52, 600, 30);
            objLabel.characterSpacing = 22;
            Img(TopLeft("Linha", objRt, 64, 86, 60, 2), Rule);
            var objText = Label("Texto", objRt, "", italic, 40, Cream, 64, 96, 1200, 70);

            // dicas de controle
            Img(TopLeft("FaixaControles", hudRt, 0, 1080 - 64, 1920, 64), new Color(0f, 0f, 0f, 0.55f));
            var controls = Label("Controles", hudRt, "<color=#E8DCC8>A/D</color> andar     <color=#E8DCC8>SHIFT</color> correr     <color=#E8DCC8>ESPAÇO</color> pular     <color=#E8DCC8>S</color> descer     <color=#E8DCC8>E</color> interagir     <color=#E8DCC8>TAB</color> diário     <color=#E8DCC8>ESC</color> menu",
                sans, 15, new Color(Muted.r, Muted.g, Muted.b, 0.9f), 64, 1080 - 50, 1800, 32);
            controls.characterSpacing = 4;
            controls.richText = true;

            // aviso curto
            var toastRt = Stretch("Aviso", hudRt);
            var toastGroup = toastRt.gameObject.AddComponent<CanvasGroup>();
            toastGroup.alpha = 0f;
            var toast = Label("Texto", toastRt, "", sans, 26, Hex("C8B9A0"), 0, 690, 1920, 40);
            toast.alignment = TextAlignmentOptions.Center;
            toast.characterSpacing = 10;

            // letras encontradas (canto superior direito)
            var lettersRt = Stretch("Letras", hudRt);
            var lettersHud = lettersRt.gameObject.AddComponent<CanvasGroup>();
            lettersHud.alpha = 0f;
            var lettersLabel = Label("Rotulo", lettersRt, "LETRAS", sans, 16, Tagline, 1920 - 464, 58, 400, 24);
            lettersLabel.alignment = TextAlignmentOptions.TopRight;
            lettersLabel.characterSpacing = 22;
            var lettersText = Label("Texto", lettersRt, "", serif, 44, Hex("B8322A"), 1920 - 464, 80, 400, 60);
            lettersText.alignment = TextAlignmentOptions.TopRight;

            // diálogo
            var dlg = BuildDialogue(root, sans, serif, voice);
            var letterLock = BuildLetterLock(root, sans, serif, italic);
            BuildDiario(root, sans);

            // fim do cenário
            var endRt = Stretch("Fim", hudRt);
            var endGroup = endRt.gameObject.AddComponent<CanvasGroup>();
            endGroup.alpha = 0f;
            var endTitle = Label("Titulo", endRt, "", serif, 92, Cream, 0, 470, 1920, 120);
            endTitle.alignment = TextAlignmentOptions.Center;
            var endSub = Label("Subtitulo", endRt, "", sans, 20, Tagline, 0, 590, 1920, 40);
            endSub.alignment = TextAlignmentOptions.Center;
            endSub.characterSpacing = 14;

            // fade (fica por cima de tudo, exceto a cartela de fim)
            var faderRt = Stretch("Fade", root);
            Img(faderRt, Color.black);
            var fader = faderRt.gameObject.AddComponent<CanvasGroup>();
            fader.alpha = 0f; // invisível no Editor; o Hud começa preto ao dar Play
            fader.blocksRaycasts = false;
            var cutscene = BuildCutscene(root, sans);
            endRt.SetParent(root, false); // a cartela aparece por cima do preto
            endRt.SetAsLastSibling();

            hud.fader = fader;
            hud.objectiveGroup = objGroup;
            hud.objectiveText = objText;
            hud.toastGroup = toastGroup;
            hud.toastText = toast;
            hud.endGroup = endGroup;
            hud.endTitle = endTitle;
            hud.endSubtitle = endSub;

            return new UIRefs { dialogue = dlg, cutscene = cutscene, letterLock = letterLock, lettersHud = lettersHud, lettersHudText = lettersText };
        }

        internal static CutscenePage Page(string text, bool title = false) => new CutscenePage { text = text, isTitle = title };

        /// <summary>
        /// Cutscene em forma de diário: o caderno aberto sobre o preto, com a letra do Kai escrita à mão
        /// nas duas páginas (esquerda e depois direita). Fica por cima de tudo, menos da cartela de fim.
        /// </summary>
        static IntroCutscene BuildCutscene(Transform root, TMP_FontAsset sans)
        {
            var hand = EnsureHandwritingFont();

            var rt = Stretch("CutsceneAbertura", root);
            Img(rt, Color.black).raycastTarget = true;
            var group = rt.gameObject.AddComponent<CanvasGroup>();
            group.alpha = 0f; // invisível no Editor; aparece no Play
            group.blocksRaycasts = false;
            var cut = rt.gameObject.AddComponent<IntroCutscene>();

            // o diário aberto, levemente torto, como se estivesse em cima de uma mesa
            const float dw = 1760f, dh = 990f;
            var book = new GameObject("Diario", typeof(RectTransform)) { layer = UILayer }.GetComponent<RectTransform>();
            book.SetParent(rt, false);
            book.anchorMin = book.anchorMax = new Vector2(0.5f, 0.5f);
            book.pivot = new Vector2(0.5f, 0.5f);
            book.sizeDelta = new Vector2(dw, dh);
            book.anchoredPosition = new Vector2(0f, -8f);
            book.localRotation = Quaternion.Euler(0f, 0f, 0.8f);
            var paper = Img(book, new Color(0.9f, 0.88f, 0.85f, 1f));
            paper.sprite = Spr("diario_aberto");
            var diaryGroup = book.gameObject.AddComponent<CanvasGroup>();
            diaryGroup.alpha = 0f;

            var ink = new Color(0.125f, 0.133f, 0.196f, 1f); // tinta azul-escura quase preta
            TextMeshProUGUI Side(string name, float x)
            {
                var t = Label(name, book, "", hand, 44, ink, x, 95, 620, 800);
                t.alignment = TextAlignmentOptions.TopLeft;
                t.textWrappingMode = TextWrappingModes.Normal;
                t.overflowMode = TextOverflowModes.Overflow;
                return t;
            }
            var left = Side("PaginaEsquerda", 185f);
            var right = Side("PaginaDireita", dw / 2f + 95f);

            // risco da caneta escorregando (aparece no fim, a partir da última letra)
            var slipRt = new GameObject("RiscoCaneta", typeof(RectTransform)) { layer = UILayer }.GetComponent<RectTransform>();
            slipRt.SetParent(book, false);
            slipRt.pivot = new Vector2(0f, 0.88f);
            slipRt.sizeDelta = new Vector2(360f, 150f);
            var slip = Img(slipRt, ink);
            slip.sprite = Spr("risco_caneta");
            slip.type = Image.Type.Filled;
            slip.fillMethod = Image.FillMethod.Horizontal;
            slip.fillOrigin = 0;
            slip.fillAmount = 0f;

            var hint = Label("Continuar", rt, "ESPAÇO  ›", sans, 20, Muted, 0, 0, 200, 30);
            var hrt = hint.rectTransform;
            hrt.anchorMin = hrt.anchorMax = new Vector2(1, 0);
            hrt.pivot = new Vector2(1, 0);
            hrt.anchoredPosition = new Vector2(-48, 26);
            hint.alignment = TextAlignmentOptions.BottomRight;

            // "segure ESC para pular" com uma barrinha que enche
            var skipRt = TopLeft("Pular", rt, 48, 1080 - 58, 400, 40);
            var skipGroup = skipRt.gameObject.AddComponent<CanvasGroup>();
            skipGroup.alpha = 0f;
            var skipText = Label("Texto", skipRt, "SEGURE ESC PARA PULAR", sans, 15, Muted, 0, 0, 400, 22);
            skipText.characterSpacing = 18;
            var barBg = TopLeft("Barra", skipRt, 0, 28, 220, 2);
            Img(barBg, new Color(1f, 1f, 1f, 0.12f));
            var fill = Img(Stretch("Preenchimento", barBg), Cream);
            fill.sprite = Spr("pixel");
            fill.type = Image.Type.Filled;
            fill.fillMethod = Image.FillMethod.Horizontal;
            fill.fillAmount = 0f;

            cut.group = group;
            cut.diary = diaryGroup;
            cut.sides = new TMP_Text[] { left, right };
            cut.penSlip = slip;
            cut.continueHint = hint;
            cut.skipGroup = skipGroup;
            cut.skipFill = fill;
            return cut;
        }

        /// <summary>Fonte manuscrita (Caveat, licença OFL) para o diário. Cria o TMP Font Asset na primeira vez.</summary>
        internal static TMP_FontAsset EnsureHandwritingFont()
        {
            const string folder = "Assets/UI/Cutscene/Fonts";
            const string file = "Caveat-Medium";
            string assetPath = $"{folder}/{file} SDF.asset";
            var asset = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(assetPath);
            if (asset) return asset;
            var font = AssetDatabase.LoadAssetAtPath<Font>($"{folder}/{file}.ttf");
            if (!font)
            {
                Debug.LogWarning("[Última Linha] Fonte manuscrita não encontrada em " + folder + "; usando a padrão.");
                return TMP_Settings.defaultFontAsset;
            }
            asset = TMP_FontAsset.CreateFontAsset(font, 90, 9, UnityEngine.TextCore.LowLevel.GlyphRenderMode.SDFAA, 1024, 1024,
                AtlasPopulationMode.Dynamic);
            if (!asset) return TMP_Settings.defaultFontAsset;
            asset.name = file + " SDF";
            AssetDatabase.CreateAsset(asset, assetPath);
            asset.atlasTextures[0].name = asset.name + " Atlas";
            AssetDatabase.AddObjectToAsset(asset.atlasTextures[0], asset);
            asset.material.name = asset.name + " Material";
            AssetDatabase.AddObjectToAsset(asset.material, asset);
            EditorUtility.SetDirty(asset);
            AssetDatabase.SaveAssets();
            return asset;
        }

        /// <summary>Páginas do diário do Kai (Tab). As de Souta e Ren têm detalhes que não fecham: pistas de que eles não existem.</summary>
        internal static readonly (string titulo, string texto)[] PaginasDiario =
        {
            ("Lembretes",
             "Relatório trimestral: sexta-feira. De novo.\nReunião com o chefe na sala 704, às 9h.\n\nO prédio tem sete andares. Eu contei.\n\nRemédio: 8h e 20h.\n(Parei há três semanas. Estou bem.)"),
            ("Trabalho",
             "O chefe me chamou depois do expediente.\nDisse que meus números não fecham.\nDisse que vai falar com o RH.\n\nAnotei a hora para não esquecer: 04:17.\n\nNão lembro de ter voltado para casa."),
            ("Kai",
             "Kai. 27 anos.\nAnalista há seis anos. Mesa 12, perto da janela que não abre.\n\nDurmo pouco. Esqueço coisas.\n\nO Dr. Mori diz que eu não posso parar o remédio.\nO Dr. Mori não sabe de tudo."),
            ("Souta",
             "Souta. 27 anos.\nEntramos na empresa no mesmo dia, 12 de março.\nHoje é gerente, com sala própria no 9º andar.\n\nFaz aniversário em 20 de outubro. Igual a mim.\n\nDiz que odeia trem.\nMesmo assim, está sempre no vagão comigo."),
            ("Ren",
             "Ren. Trabalha no meu andar, eu acho.\nPerguntei dele na recepção. Ninguém conhece.\n\nO crachá dele tem o meu número: 0417.\n\nUsa óculos redondos, iguais aos que eu usava na escola.\nPede desculpas antes de eu dizer qualquer coisa."),
            ("20 de outubro",
             "Peguei o último trem com o Souta.\n\n...\n\nOu peguei sozinho?\nNão lembro dele entrando."),
        };

        /// <summary>Diário do Kai sobre a tela (Tab): o mesmo caderno da abertura, com a letra dele.</summary>
        internal static DiarioKai BuildDiario(Transform root, TMP_FontAsset sans)
        {
            var hand = EnsureHandwritingFont();
            var rt = Stretch("Diario", root);
            Img(rt, new Color(0f, 0f, 0f, 0.82f)).raycastTarget = true;
            var group = rt.gameObject.AddComponent<CanvasGroup>();
            group.alpha = 0f;
            group.blocksRaycasts = false;
            var diario = rt.gameObject.AddComponent<DiarioKai>();

            const float dw = 1560f, dh = 878f;
            var book = new GameObject("Caderno", typeof(RectTransform)) { layer = UILayer }.GetComponent<RectTransform>();
            book.SetParent(rt, false);
            book.anchorMin = book.anchorMax = new Vector2(0.5f, 0.5f);
            book.pivot = new Vector2(0.5f, 0.5f);
            book.sizeDelta = new Vector2(dw, dh);
            book.anchoredPosition = new Vector2(0f, 10f);
            book.localRotation = Quaternion.Euler(0f, 0f, -0.6f);
            Img(book, new Color(0.9f, 0.88f, 0.85f, 1f)).sprite = Spr("diario_aberto");

            var ink = new Color(0.125f, 0.133f, 0.196f, 1f);
            var titulo = Label("Titulo", book, "", hand, 58, ink, 165, 90, 560, 80);
            var texto = Label("Texto", book, "", hand, 36, ink, dw / 2f + 85f, 90, 560, 720);
            texto.textWrappingMode = TextWrappingModes.Normal;
            texto.lineSpacing = -6f;
            var numero = Label("Numero", book, "", hand, 30, new Color(ink.r, ink.g, ink.b, 0.6f), 165, dh - 150, 300, 50);
            var dica = Label("Dica", rt, "A / D  virar a página      ·      TAB  fechar", sans, 18, Muted, 0, 1080 - 70, 1920, 30);
            dica.alignment = TextAlignmentOptions.Center;
            dica.characterSpacing = 8;

            diario.group = group;
            diario.titulo = titulo;
            diario.texto = texto;
            diario.numero = numero;
            diario.paginas = PaginasDiario.Select(p => new PaginaDiario { titulo = p.titulo, texto = p.texto }).ToList();
            return diario;
        }

        internal static DialogueBox BuildDialogue(Transform root, TMP_FontAsset sans, TMP_FontAsset serif, AudioSource voice)
        {
            var rt = Stretch("Dialogo", root);
            var group = rt.gameObject.AddComponent<CanvasGroup>();
            group.alpha = 0f;
            var box = rt.gameObject.AddComponent<DialogueBox>();

            // painel na parte de baixo
            var panel = new GameObject("Painel", typeof(RectTransform)) { layer = UILayer }.GetComponent<RectTransform>();
            panel.SetParent(rt, false);
            panel.anchorMin = new Vector2(0, 0);
            panel.anchorMax = new Vector2(1, 0);
            panel.pivot = new Vector2(0.5f, 0);
            panel.offsetMin = new Vector2(150, 48);
            panel.offsetMax = new Vector2(-150, 48 + 280);
            Img(panel, new Color(0.02f, 0.02f, 0.022f, 0.88f));
            var line = new GameObject("Linha", typeof(RectTransform)) { layer = UILayer }.GetComponent<RectTransform>();
            line.SetParent(panel, false);
            line.anchorMin = new Vector2(0, 1);
            line.anchorMax = new Vector2(1, 1);
            line.pivot = new Vector2(0.5f, 1);
            line.offsetMin = new Vector2(0, -2);
            line.offsetMax = Vector2.zero;
            Img(line, Rule);

            // retrato (sobe um pouco acima do painel, estilo visual novel)
            var frame = new GameObject("Retrato", typeof(RectTransform)) { layer = UILayer }.GetComponent<RectTransform>();
            frame.SetParent(panel, false);
            frame.anchorMin = frame.anchorMax = new Vector2(0, 0);
            frame.pivot = new Vector2(0, 0);
            frame.anchoredPosition = new Vector2(10, 0);
            frame.sizeDelta = new Vector2(310, 512);
            var portrait = Img(frame, Color.white);
            portrait.preserveAspect = true;

            var name = Label("Nome", panel, "", sans, 32, Cream, 350, 24, 900, 42);
            name.characterSpacing = 16;
            var body = Label("Fala", panel, "", serif, 44, Cream, 350, 76, 1250, 180);
            body.textWrappingMode = TextWrappingModes.Normal;
            body.overflowMode = TextOverflowModes.Overflow;
            body.alignment = TextAlignmentOptions.TopLeft;
            var hint = Label("Continuar", panel, "ESPAÇO  ›", sans, 20, Muted, 0, 0, 200, 30);
            var hrt = hint.rectTransform;
            hrt.anchorMin = hrt.anchorMax = new Vector2(1, 0);
            hrt.pivot = new Vector2(1, 0);
            hrt.anchoredPosition = new Vector2(-30, 22);
            hint.alignment = TextAlignmentOptions.BottomRight;

            box.group = group;
            box.portrait = portrait;
            box.portraitFrame = frame.gameObject;
            box.nameText = name;
            box.bodyText = body;
            box.continueHint = hint;
            box.voice = voice;
            box.blip = Clip("dialogo_blip");
            return box;
        }

        // ---------- Utilitários de UI ----------

        /// <summary>Texto com o canto superior esquerdo em (x, y) de uma tela 1920×1080 (y para baixo).</summary>
        internal static TextMeshProUGUI Label(string name, Transform parent, string text, TMP_FontAsset font, float size, Color color,
            float x, float y, float w, float h)
        {
            var rt = TopLeft(name, parent, x, y, w, h);
            var t = rt.gameObject.AddComponent<TextMeshProUGUI>();
            if (font) t.font = font;
            t.text = text;
            t.fontSize = size < 26f ? Mathf.Round(size * 1.4f) : size; // piso de leitura: rótulos e dicas de 15-20 px sumiam na tela
            t.color = color;
            t.alignment = TextAlignmentOptions.TopLeft;
            t.textWrappingMode = TextWrappingModes.NoWrap;
            t.raycastTarget = false;
            return t;
        }

        internal static RectTransform TopLeft(string name, Transform parent, float x, float y, float w, float h)
        {
            var rt = new GameObject(name, typeof(RectTransform)) { layer = UILayer }.GetComponent<RectTransform>();
            rt.SetParent(parent, false);
            rt.anchorMin = rt.anchorMax = new Vector2(0, 1);
            rt.pivot = new Vector2(0, 1);
            rt.anchoredPosition = new Vector2(x, -y);
            rt.sizeDelta = new Vector2(w, h);
            return rt;
        }

        internal static RectTransform Stretch(string name, Transform parent)
        {
            var rt = new GameObject(name, typeof(RectTransform)) { layer = UILayer }.GetComponent<RectTransform>();
            rt.SetParent(parent, false);
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
            return rt;
        }

        internal static Image Img(RectTransform rt, Color color)
        {
            var img = rt.gameObject.AddComponent<Image>();
            img.color = color;
            img.raycastTarget = false;
            return img;
        }

        // ---------- Utilitários de cena ----------

        internal static SpriteRenderer SpriteObj(string name, Transform parent, Sprite sprite, Vector3 worldPos, int order)
        {
            var go = new GameObject(name);
            if (parent) go.transform.SetParent(parent, false);
            go.transform.position = worldPos;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.sortingOrder = order;
            return sr;
        }

        internal static AudioSource Source(GameObject parent, string name, AudioClip clip, bool loop = false)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent.transform, false);
            var s = go.AddComponent<AudioSource>();
            s.clip = clip;
            s.loop = loop;
            s.playOnAwake = false;
            s.spatialBlend = 0f;
            return s;
        }

        internal static List<DialogueLine> Lines(params (string speaker, string text)[] lines)
        {
            return lines.Select(l => new DialogueLine(l.speaker, l.text)).ToList();
        }

        // ---------- Assets ----------

        /// <summary>Configura a importação de todas as imagens do cenário (sprite, 100 px/unidade, sem compressão).</summary>
        internal static void ImportArt()
        {
            var pivots = new Dictionary<string, Vector2>
            {
                { "cenario1_fundo", new Vector2(0f, 0f) },
                { "bagageiro", new Vector2(0.5f, (58f - 6f) / 58f) },
                { "alavanca_base", new Vector2(0.5f, 0f) },
                { "alavanca_cabo", new Vector2(0.5f, 0f) },
                { "kai_cena", new Vector2(0.5f, 0f) },
                { "souta_cena", new Vector2(0.5f, 0f) },
                { "ren_cena", new Vector2(0.5f, 0f) },
            };
            var paths = AssetDatabase.FindAssets("t:Texture2D", new[] { Art }).Select(AssetDatabase.GUIDToAssetPath).ToList();
            foreach (var path in paths.Where(p => p.StartsWith(Objetos)))
                ConfigureSprite(path, PivosObjetos.TryGetValue(Path.GetFileNameWithoutExtension(path), out var po) ? po : new Vector2(0.5f, 0.5f),
                    PixelArtImporter.Ppu, 4096, FilterMode.Point);
            foreach (var path in paths.Where(p => !p.StartsWith(Objetos)))
            {
                string file = Path.GetFileNameWithoutExtension(path);
                var pivot = pivots.TryGetValue(file, out var p) ? p : new Vector2(0.5f, 0.5f);
                ConfigureSprite(path, pivot, PPU, file == "cenario1_fundo" ? 8192 : 2048);
            }
            ConfigureSprite(FundoPixel, Vector2.zero, PixelArtImporter.Ppu, 8192, FilterMode.Point);
            // arte definitiva dos personagens: pivô exatamente nos pés (ignora a margem transparente)
            visiblePx.Clear();
            foreach (var id in new[] { "kai", "souta", "ren" })
            {
                var body = BodyPath(id);
                if (body != null)
                {
                    var (pivot, height) = MeasureFeet(body);
                    visiblePx[body] = height;
                    ConfigureSprite(body, pivot, PPU, 2048);
                }
                var portrait = PortraitPath(id);
                if (portrait != null) ConfigureSprite(portrait, new Vector2(0.5f, 0.5f), PPU, 2048);
            }
        }

        static string BodyPath(string id)
        {
            foreach (var folder in BodyFolders)
                foreach (var name in new[] { $"{id}_cena.png", $"{id}_frente_transparente.png" })
                    if (File.Exists($"{folder}/{name}")) return $"{folder}/{name}";
            return null;
        }

        static string PortraitPath(string id)
        {
            // retratos no clima do jogo (silhueta com luz vermelha), gerados por Ferramentas/Cenario1/retratos.py
            if (File.Exists($"{Art}/Retratos/{id}_retrato.png")) return $"{Art}/Retratos/{id}_retrato.png";
            foreach (var folder in PortraitFolders)
                if (File.Exists($"{folder}/{id}_retrato_dialogo.png")) return $"{folder}/{id}_retrato_dialogo.png";
            return null;
        }

        /// <summary>Lê o PNG e acha onde o desenho realmente começa (pés) e a altura visível, em px.</summary>
        static (Vector2 pivot, float height) MeasureFeet(string path)
        {
            var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            try
            {
                if (!tex.LoadImage(File.ReadAllBytes(path))) return (new Vector2(0.5f, 0f), 0f);
                var px = tex.GetPixels32();
                int w = tex.width, h = tex.height;
                int minY = h, maxY = -1, minX = w, maxX = -1;
                for (int y = 0; y < h; y++)
                    for (int x = 0; x < w; x++)
                        if (px[y * w + x].a > 24)
                        {
                            if (y < minY) minY = y;
                            if (y > maxY) maxY = y;
                            if (x < minX) minX = x;
                            if (x > maxX) maxX = x;
                        }
                if (maxY < 0) return (new Vector2(0.5f, 0f), 0f);
                // linha y=0 do Texture2D é a de baixo da imagem
                return (new Vector2((minX + maxX + 1) * 0.5f / w, (float)minY / h), maxY - minY + 1);
            }
            finally
            {
                Object.DestroyImmediate(tex);
            }
        }

        internal static void ConfigureSprite(string path, Vector2 pivot, float ppu, int maxSize, FilterMode filtro = FilterMode.Bilinear)
        {
            var imp = AssetImporter.GetAtPath(path) as TextureImporter;
            if (imp == null) return;
            var s = new TextureImporterSettings();
            imp.ReadTextureSettings(s);
            bool changed = imp.textureType != TextureImporterType.Sprite
                           || imp.spriteImportMode != SpriteImportMode.Single
                           || !Mathf.Approximately(imp.spritePixelsPerUnit, ppu)
                           || s.spriteAlignment != (int)SpriteAlignment.Custom
                           || s.spritePivot != pivot
                           || imp.maxTextureSize != maxSize
                           || imp.textureCompression != TextureImporterCompression.Uncompressed
                           || imp.mipmapEnabled
                           || imp.filterMode != filtro;
            if (!changed) return;

            imp.textureType = TextureImporterType.Sprite;
            imp.spriteImportMode = SpriteImportMode.Single;
            imp.ReadTextureSettings(s);
            s.spriteAlignment = (int)SpriteAlignment.Custom;
            s.spritePivot = pivot;
            s.spritePixelsPerUnit = ppu;
            s.spriteMeshType = SpriteMeshType.FullRect;
            imp.SetTextureSettings(s);
            imp.alphaIsTransparency = true;
            imp.mipmapEnabled = false;
            imp.wrapMode = TextureWrapMode.Clamp;
            imp.filterMode = filtro;
            imp.maxTextureSize = maxSize;
            imp.textureCompression = TextureImporterCompression.Uncompressed;
            imp.SaveAndReimport();
        }

        // botões, alavancas, portas de ponta e túnel: Ferramentas/Cenario1/objetos_arte.py, na grade dos personagens (58 px/u)
        internal const string Objetos = Art + "/Objetos/";
        static readonly Dictionary<string, Vector2> PivosObjetos = new Dictionary<string, Vector2>
        {
            { "alavanca_base", new Vector2(0.5f, 0f) },
            { "alavanca_cabo", new Vector2(0.5f, 0.09f) }, // eixo: o anel de baixo
            { "alavanca_emperrada", new Vector2(0.5f, 0f) },
            { "lampada_suporte", new Vector2(0.5f, 0f) },
            { "painel_emergencia", new Vector2(0.5f, 0f) },
            { "ponta_dir", Vector2.zero },
            { "ponta_esq", Vector2.zero },
            { "porta_ponta_0", Vector2.zero },            // quadros da porta da ponta: dobradiça no canto de baixo à esquerda
            { "porta_ponta_1", Vector2.zero },
            { "porta_ponta_2", Vector2.zero },
            { "porta_ponta_3", Vector2.zero },
            { "porta_ponta_4", Vector2.zero },
            { "porta_ponta_5", Vector2.zero },
            { "porta_ponta_6", Vector2.zero },
            { "porta_ponta_7", Vector2.zero },
            { "porta_ponta_8", Vector2.zero },
            { "porta_ponta_9", Vector2.zero },
            { "porta_ponta_10", Vector2.zero },
            { "tunel", new Vector2(0.5f, 0f) },
            { "vao_abismo", new Vector2(0.5f, 100f / 116f) }, // pivô na linha do piso (Ferramentas/Cenario1/vao_arte.py)
            { "vao_beirada", new Vector2(1f, 1f) },             // canto de cima à direita: a quina da plataforma
            { "ponteiro", new Vector2(0.19f, 0.164f) },     // eixo do ponteiro: o anel
        };

        internal static Sprite Obj(string name)
        {
            var s = AssetDatabase.LoadAssetAtPath<Sprite>(Objetos + name + ".png");
            if (!s) Debug.LogWarning("[Última Linha] Objeto não encontrado: " + name + " (rode Ferramentas/Cenario1/objetos_arte.py)");
            return s;
        }

        /// <summary>Px da arte dos objetos (58 por unidade) em unidades de dentro da raiz reduzida do vagão.</summary>
        internal static float PxV(float px) => px / (PixelArtImporter.Ppu * EscalaVagao);

        /// <summary>Objeto em pixel art dentro da raiz reduzida do vagão: desfaz a redução para ficar na grade dos personagens.</summary>
        internal static SpriteRenderer ObjVagao(string name, Transform parent, string sprite, Vector3 pos, int order)
        {
            var sr = SpriteObj(name, parent, Obj(sprite), pos, order);
            sr.transform.localScale = Vector3.one / EscalaVagao;
            return sr;
        }

        internal static Sprite Spr(string name)
        {
            var s = AssetDatabase.LoadAssetAtPath<Sprite>($"{Art}/{name}.png");
            if (!s) Debug.LogWarning("[Última Linha] Sprite não encontrado: " + name);
            return s;
        }

        /// <summary>Desenho do personagem no cenário: usa a arte definitiva se existir, senão a provisória.</summary>
        static Sprite CharacterSprite(string id)
        {
            var path = BodyPath(id);
            var s = path != null ? LoadSingleSprite(path) : null;
            if (!s) s = AssetDatabase.LoadAssetAtPath<Sprite>($"{CharArt}/{id}_cena.png");
            if (!s) Debug.LogWarning("[Última Linha] Sem desenho para " + id);
            return s;
        }

        internal static Sprite Portrait(string id)
        {
            var path = PortraitPath(id);
            var s = path != null ? LoadSingleSprite(path) : null;
            if (!s) s = AssetDatabase.LoadAssetAtPath<Sprite>($"{CharArt}/{id}_retrato_provisorio.png");
            return s;
        }

        static bool HasFinalArt(string id) => BodyPath(id) != null;

        static Sprite LoadSingleSprite(string path)
        {
            return AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().FirstOrDefault();
        }

        /// <summary>
        /// Altura do personagem na cena. Com a arte definitiva, o Kai tem 3.4 unidades e os outros
        /// ficam proporcionais ao desenho deles (assim a diferença de altura entre eles é a da arte).
        /// </summary>
        static float CharHeight(string id, float fallback)
        {
            var mine = BodyPath(id);
            var kai = BodyPath("kai");
            if (mine == null || kai == null || !visiblePx.TryGetValue(mine, out var h) || !visiblePx.TryGetValue(kai, out var hk) || hk <= 0)
                return fallback;
            return 3.4f * h / hk;
        }

        /// <summary>Escala para o personagem ficar com a altura desejada (em unidades), qualquer que seja a arte.</summary>
        static float CharScale(Sprite s, float height)
        {
            if (!s) return 1f;
            var path = AssetDatabase.GetAssetPath(s);
            float spriteHeight = visiblePx.TryGetValue(path, out var px) && px > 0 ? px / s.pixelsPerUnit : s.bounds.size.y;
            if (spriteHeight <= 0.01f) return 1f;
            float scale = height / spriteHeight;
            return Mathf.Abs(scale - 1f) < 0.02f ? 1f : scale;
        }

        static AudioClip Clip(string name)
        {
            var c = AssetDatabase.LoadAssetAtPath<AudioClip>($"{AudioFolder}/{name}.wav");
            if (!c) Debug.LogWarning("[Última Linha] Som não encontrado: " + name);
            return c;
        }

        internal static TMP_FontAsset LoadFont(string file)
        {
            var f = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>($"{FontFolder}/{file} SDF.asset");
            return f ? f : TMP_Settings.defaultFontAsset;
        }

        internal static Color Hex(string hex) => ColorUtility.TryParseHtmlString("#" + hex, out var c) ? c : Color.magenta;
    }
}
