using System;
using System.Collections.Generic;
using System.Reflection;
using UltimaLinha.Cenario1;
using UltimaLinha.Salas;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;

namespace UltimaLinha.EditorTools
{
    /// <summary>
    /// Pilotos dos cenários 4, 6 e 7 (sem som, em Play, com janela). Não andam pelo cenário: chamam os lugares de E
    /// direto e usam o teclado simulado só onde a tela pede (cadeado, painel de luzes, escolha, briga, jornal).
    /// - 4a: gerador primeiro, depois a gaveta; 4b: gaveta primeiro (e o encaixe antes da hora). Os dois resolvem o painel.
    /// - 6: pula encostado num caixote (o pulo não pode ser cancelado), depois deixa o tempo acabar até o menu.
    /// - 7o / 7l / 7s: acabar com eles ganhando a briga, perdendo a briga, e acabar comigo; todos até o menu.
    /// Por linha de comando: -executeMethod UltimaLinha.EditorTools.PilotosSalas.Rodar (a Unity fecha no fim).
    /// </summary>
    [InitializeOnLoad]
    public static class PilotosSalas
    {
        const string Fila = "UltimaLinha.PilotoFila";
        const string Fase = "UltimaLinha.PilotoFase";
        const string Falhas = "UltimaLinha.PilotoFalhas";
        const string Backup = "UltimaLinha.PilotoBackup.";
        static readonly string[] ChavesSave = { "UltimaLinha.Save.Cena", "UltimaLinha.Save.Progresso", "UltimaLinha.Save.Posicao", "UltimaLinha.Save.Quando" };

        static double inicio = -1, marca;
        static int etapa;
        static readonly Queue<Key> Teclas = new Queue<Key>();
        static bool viuSangue, testouSocketCedo;
        static readonly HashSet<string> Fotos = new HashSet<string>();
        static double brigaDesde = -1, pocaDesde = -1, gavetaDesde = -1;
        static float renY0 = float.NaN;
        static bool viuTremAntesDaBriga, viuSangueNaBriga;
        static int fotoSeq;
        static double fotoSeqEm;
        static float kaiY0 = float.NaN;
        static float pesAntes, maiorSubida;

        static PilotosSalas()
        {
            Application.logMessageReceived += (msg, stack, tipo) =>
            {
                if (SessionState.GetString(Fila, "") == "") return;
                if (tipo == LogType.Exception || tipo == LogType.Error)
                    SessionState.SetInt(Falhas, SessionState.GetInt(Falhas, 0) + 1);
            };
            EditorApplication.update += Passo;
        }

        [MenuItem("Última Linha/Testes/Pilotos dos cenários 4, 6 e 7 (sem som)")]
        public static void Rodar()
        {
            Application.runInBackground = true;
            EditorUtility.audioMasterMute = true;
            SessionState.SetInt(Falhas, 0);
            SessionState.SetString(Fase, "abrir");
            foreach (var k in ChavesSave)
                SessionState.SetString(Backup + k, PlayerPrefs.HasKey(k) ? "1" + PlayerPrefs.GetString(k) : "0");
            // o primeiro Play recarrega os scripts e corta corrotinas: um aquecimento antes dos pilotos de verdade
            SessionState.SetString(Fila, "aquece,4a,4b,5,6,7o,7l,7s");
        }

        /// <summary>Só o 6 e o 7o (o sangue na tela). Por linha de comando, como Rodar.</summary>
        public static void RodarSangue()
        {
            Rodar();
            SessionState.SetString(Fila, "aquece,6,7o");
        }

        static string Cena(string id) => id == "aquece" ? "Cenario4" : id.StartsWith("4") ? "Cenario4" : id == "5" ? "Cenario5" : id == "6" ? "Cenario6" : "Cenario7";

        /// <summary>Reconstrói as cenas e roda só os finais do Cenário 7.</summary>
        public static void ReconstruirERodarC7()
        {
            PixelArtTeste.Reconstruir();
            Rodar();
            SessionState.SetString(Fila, "aquece,7o,7l,7s");
        }

        /// <summary>Reconstrói as cenas e roda todos os pilotos.</summary>
        public static void ReconstruirERodar()
        {
            PixelArtTeste.Reconstruir();
            Rodar();
        }

        /// <summary>Reconstrói e roda só o final dos trilhos, com fotos em sequência do pulo e do trem.</summary>
        public static void FotosFinalTrilhos()
        {
            PixelArtTeste.Reconstruir();
            Rodar();
            SessionState.SetString(Fila, "aquece,7s");
        }

        /// <summary>Roda só "acabar com eles", com fotos em sequência da briga (sem reconstruir).</summary>
        public static void FotosBriga()
        {
            Rodar();
            SessionState.SetString(Fila, "aquece,7o");
        }

        /// <summary>Só os finais do Cenário 7, sem reconstruir.</summary>
        public static void RodarC7()
        {
            Rodar();
            SessionState.SetString(Fila, "aquece,7o,7l,7s");
        }

        /// <summary>Só as fotos do Cenário 5 (o enforcado e a gaveta com a chave).</summary>
        public static void RodarC5()
        {
            Rodar();
            SessionState.SetString(Fila, "aquece,5");
        }

        static void Passo()
        {
            var fila = SessionState.GetString(Fila, "");
            if (fila == "") return;
            var partes = fila.Split(',');
            string id = partes[0];
            var fase = SessionState.GetString(Fase, "abrir");

            if (fase == "abrir" && !EditorApplication.isPlayingOrWillChangePlaymode)
            {
                // começa do zero: sem jogo salvo nem itens de outros cenários
                foreach (var k in ChavesSave) PlayerPrefs.DeleteKey(k);
                GameFlags.ClearAll();
                EditorSceneManager.OpenScene($"Assets/Scenes/{Cena(id)}.unity", OpenSceneMode.Single);
                inicio = -1;
                etapa = 0;
                Teclas.Clear();
                viuSangue = testouSocketCedo = false;
                Fotos.Clear();
                brigaDesde = pocaDesde = gavetaDesde = -1;
                renY0 = float.NaN;
                viuTremAntesDaBriga = viuSangueNaBriga = false;
                fotoSeq = 0; fotoSeqEm = 0; kaiY0 = float.NaN;
                maiorSubida = 0f;
                InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
                InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
                SessionState.SetString(Fase, "jogando");
                EditorApplication.isPlaying = true;
            }
            else if (fase == "jogando" && EditorApplication.isPlaying)
            {
                if (inicio < 0) inicio = EditorApplication.timeSinceStartup;
                double t = EditorApplication.timeSinceStartup - inicio;
                double limite = id == "aquece" ? 3.0 : id.StartsWith("7") ? 240.0 : 150.0;
                if (id.StartsWith("4")) C4(t, id == "4a");
                else if (id == "5") C5(t);
                else if (id == "6") C6(t);
                else if (id.StartsWith("7")) C7(t, id[1]);
                if (etapa < 99 && t < limite) return;
                if (etapa < 99 && id != "aquece") Debug.LogError($"[Piloto {id}] não terminou em {limite:0}s (parou na etapa {etapa})");
                SessionState.SetString(Fase, "saindo");
                EditorApplication.isPlaying = false;
            }
            else if (fase == "saindo" && !EditorApplication.isPlayingOrWillChangePlaymode)
            {
                if (partes.Length > 1)
                {
                    SessionState.SetString(Fila, string.Join(",", partes, 1, partes.Length - 1));
                    SessionState.SetString(Fase, "abrir");
                    return;
                }
                SessionState.SetString(Fila, "");
                foreach (var k in ChavesSave)
                {
                    var v = SessionState.GetString(Backup + k, "0");
                    if (v.StartsWith("1")) PlayerPrefs.SetString(k, v.Substring(1));
                    else PlayerPrefs.DeleteKey(k);
                }
                PlayerPrefs.Save();
                EditorUtility.audioMasterMute = false;
                int falhas = SessionState.GetInt(Falhas, 0);
                Debug.Log($"[Piloto] PILOTOS CONCLUIDOS, falhas: {falhas}");
                if (Array.IndexOf(Environment.GetCommandLineArgs(), "-executeMethod") >= 0) EditorApplication.Exit(falhas == 0 ? 0 : 1);
            }
        }

        // ------------------------------------------------------------------ utilidades

        static T Campo<T>(object o, string nome) => (T)o.GetType().GetField(nome, BindingFlags.NonPublic | BindingFlags.Instance).GetValue(o);
        static void Poe(object o, string nome, object v) => o.GetType().GetField(nome, BindingFlags.NonPublic | BindingFlags.Instance).SetValue(o, v);

        static void Aperta(params Key[] teclas)
        {
            var kb = Keyboard.current;
            if (kb == null) return;
            var estado = new KeyboardState();
            foreach (var k in teclas) if (k != Key.None) estado.Press(k);
            InputSystem.QueueStateEvent(kb, estado);
        }

        /// <summary>Uma tecla da fila a cada 6 quadros (soltando entre elas, para contar como apertada).</summary>
        static void SoltaFila() => Aperta(Teclas.Count > 0 && Time.frameCount % 6 == 0 ? Teclas.Dequeue() : Key.None);

        /// <summary>Fala na tela: passa com Enter. Devolve true se tinha fala.</summary>
        static bool PassaFala()
        {
            if (!DialogueBox.IsBusy) return false;
            Aperta(Time.frameCount % 15 == 0 ? Key.Enter : Key.None);
            return true;
        }

        static void Tenta(Action a)
        {
            try { a(); } catch (Exception e) { Debug.LogWarning("[Piloto] não salvou a imagem: " + e.Message); }
        }

        static void Avanca(string id, double t, string msg)
        {
            Debug.Log($"[Piloto {id}] {msg} (aos {t:0.0}s)");
            etapa++;
            marca = t;
        }

        /// <summary>A foto da câmera não pega a interface: grava o desenho do sangue na tela sobre um fundo cinza.</summary>
        static void SalvaSangue(string arquivo)
        {
            var img = GameObject.Find("SangueNaTela").GetComponentInChildren<UnityEngine.UI.RawImage>();
            if (!(img && img.texture)) return;
            // a arte importada não é legível por código: copia pela placa de vídeo (só o pedaço do uvRect, o sprite sorteado)
            var src = img.texture;
            var rt = RenderTexture.GetTemporary(src.width, src.height, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            Graphics.Blit(src, rt);
            var r = img.uvRect;
            int x0 = (int)(r.x * src.width), y0 = (int)(r.y * src.height), w = (int)(r.width * src.width), h = (int)(r.height * src.height);
            var prev = RenderTexture.active;
            RenderTexture.active = rt;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            tex.ReadPixels(new Rect(x0, y0, w, h), 0, 0);
            tex.Apply();
            RenderTexture.active = prev;
            RenderTexture.ReleaseTemporary(rt);
            var px = tex.GetPixels32();
            var fundo = new Color32(70, 72, 70, 255);
            for (int i = 0; i < px.Length; i++)
            {
                float a = px[i].a / 255f;
                px[i] = new Color32((byte)(px[i].r * a + fundo.r * (1 - a)), (byte)(px[i].g * a + fundo.g * (1 - a)), (byte)(px[i].b * a + fundo.b * (1 - a)), 255);
            }
            var o = new Texture2D(tex.width, tex.height);
            o.SetPixels32(px);
            System.IO.File.WriteAllBytes(System.IO.Path.GetFullPath("Ferramentas/PixelArt/previa/" + arquivo), o.EncodeToPNG());
        }

        /// <summary>Foto do mundo (sem a interface) em Ferramentas/PixelArt/previa, uma vez por nome.</summary>
        static void Foto(string nome)
        {
            var cam = Camera.main;
            if (!cam || !Fotos.Add(nome)) return;
            var rt = new RenderTexture(1920, 1080, 24);
            cam.targetTexture = rt;
            cam.Render();
            RenderTexture.active = rt;
            var t = new Texture2D(1920, 1080, TextureFormat.RGB24, false);
            t.ReadPixels(new Rect(0, 0, 1920, 1080), 0, 0);
            t.Apply();
            RenderTexture.active = null;
            cam.targetTexture = null;
            UnityEngine.Object.DestroyImmediate(rt);
            System.IO.File.WriteAllBytes(System.IO.Path.GetFullPath($"Ferramentas/PixelArt/previa/piloto_{nome}.png"), t.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(t);
        }

        static void Falha(string id, string msg)
        {
            Debug.LogError($"[Piloto {id}] FALHOU: {msg}");
            etapa = 99;
        }

        // ------------------------------------------------------------------ Cenário 4

        static void C4(double t, bool geradorPrimeiro)
        {
            string id = geradorPrimeiro ? "4a" : "4b";
            var d = UnityEngine.Object.FindFirstObjectByType<Cenario4Director>();
            if (!d) return;
            if (d.lockUI && d.lockUI.IsOpen || d.lightsPanel && d.lightsPanel.IsOpen) { SoltaFila(); if (etapa != 2 && etapa != 4 && etapa != 5) return; }
            else if (PassaFala()) return;
            var p = d.player;
            if (d.leverInDrawer && d.leverInDrawer.activeInHierarchy)
            {
                if (gavetaDesde < 0) gavetaDesde = t;
                if (t - gavetaDesde > 0.55) Foto("c4_gaveta"); // espera a gaveta terminar de deslizar para fora
            }
            if (d.leverInSocket && d.leverInSocket.activeInHierarchy && !Fotos.Contains("c4_encaixe"))
            {
                // leva a câmera até o painel de energia para a foto mostrar a 4ª alavanca encaixada
                if (d.emptySocket && d.cameraFollow)
                {
                    p.Teleport(new Vector3(d.emptySocket.transform.position.x - 1.5f, p.transform.position.y, 0f));
                    d.cameraFollow.Snap();
                }
                Foto("c4_encaixe");
            }
            bool livre = p.controlEnabled && !Modal.IsOpen;
            bool powered = Campo<bool>(d, "powered"), temAlavanca = Campo<bool>(d, "hasLever");

            switch (etapa)
            {
                case 0:
                    if (Campo<bool>(d, "introDone") && livre)
                    {
                        if (!geradorPrimeiro && !testouSocketCedo)
                        {
                            // o encaixe antes da hora: só fala, não abre o painel
                            testouSocketCedo = true;
                            d.emptySocket.Interact();
                            if (Campo<bool>(d, "placed") || d.lightsPanel.IsOpen) { Falha(id, "o encaixe abriu o painel sem a alavanca"); return; }
                            Debug.Log($"[Piloto {id}] Encaixe sem alavanca: não abriu o painel (certo)");
                            return;
                        }
                        Avanca(id, t, "entrada terminou");
                        if (!geradorPrimeiro) etapa = 2; // pula o gerador: gaveta primeiro
                    }
                    break;
                case 1: // o gerador: levanta as três alavancas
                    if (powered && livre) { Avanca(id, t, "energia ligada"); if (!geradorPrimeiro) etapa = 4; break; }
                    if (!livre || t - marca < 0.4) break;
                    foreach (var l in d.levers)
                        if (l && !l.IsUp && l.CanInteract) { l.Interact(); marca = t; break; }
                    break;
                case 2: // a gaveta: abre o cadeado e digita 0417 no teclado (o bug era não conseguir digitar)
                    if (temAlavanca && livre) { Avanca(id, t, "alavanca pega na gaveta"); if (!geradorPrimeiro) etapa = 1; else etapa = 4; break; }
                    if (d.lockUI.IsOpen)
                    {
                        if (Teclas.Count == 0 && t - marca > 0.6 && d.lockUI.Code != "0417")
                        {
                            foreach (var k in new[] { Key.Digit0, Key.Digit4, Key.Digit1, Key.Digit7 }) Teclas.Enqueue(k);
                            marca = t;
                        }
                        else if (Teclas.Count == 0 && d.lockUI.Code == "0417" && t - marca > 0.4) { Teclas.Enqueue(Key.Enter); marca = t + 5; }
                        break;
                    }
                    if (livre && t - marca > 0.5) { d.drawer.Interact(); marca = t; if (!d.lockUI.IsOpen) Falha(id, "a gaveta não abriu o cadeado"); }
                    break;
                case 4: // o encaixe com energia e alavanca: coloca e abre o painel
                    if (d.lightsPanel.IsOpen) { Avanca(id, t, "painel de luzes aberto"); break; }
                    if (livre && t - marca > 0.5) { d.emptySocket.Interact(); marca = t; }
                    break;
                case 5: // 1, 2 e 4 acendem as quatro (começa com 1110)
                    if (Campo<bool>(d, "solved")) { Avanca(id, t, "painel resolvido"); break; }
                    if (Teclas.Count == 0 && t - marca > 0.5 && t - marca < 1)
                        foreach (var k in new[] { Key.Digit1, Key.Digit2, Key.Digit4 }) Teclas.Enqueue(k);
                    if (t - marca > 10) Falha(id, "o painel não resolveu com 1, 2 e 4");
                    break;
                case 6:
                    if (d.door.IsOpen && livre)
                    {
                        Debug.Log($"[Piloto {id}] OK: porta aberta aos {t:0.0}s; objetivo=\"{(Hud.Instance && Hud.Instance.objectiveText ? Hud.Instance.objectiveText.text : "")}\"");
                        etapa = 99;
                    }
                    else if (t - marca > 15) Falha(id, $"a porta não abriu depois do painel (aberta={d.door.IsOpen}, controle={p.controlEnabled})");
                    break;
            }
        }

        // ------------------------------------------------------------------ Cenário 5 (fotos)

        static void C5(double t)
        {
            const string id = "5";
            var d = UnityEngine.Object.FindFirstObjectByType<Cenario5Director>();
            if (!d) return;
            if (PassaFala()) return;
            var p = d.player;
            bool livre = p.controlEnabled && !Modal.IsOpen;
            switch (etapa)
            {
                case 0:
                    if (Campo<bool>(d, "introDone") && livre)
                    {
                        p.Teleport(new Vector3(d.body.transform.position.x - 2.2f, p.transform.position.y + 0.05f, 0f));
                        if (d.cameraFollow) d.cameraFollow.Snap();
                        Avanca(id, t, "Kai perto do corpo");
                    }
                    break;
                case 1:
                    if (t - marca < 0.8) break;
                    Foto("c5_corpo");
                    Avanca(id, t, "foto do enforcado");
                    break;
                case 2: // abre os arquivos (o de demissões por último: ele espera os outros)
                    if (!livre || t - marca < 0.8) break;
                    var proximo = Array.Find(d.cabinets, c => c && c.Uses == 0 && c != d.cabinets[2]) ?? (d.cabinets[2].Uses == 0 ? d.cabinets[2] : null);
                    if (proximo)
                    {
                        p.Teleport(new Vector3(proximo.transform.position.x - 0.8f, p.transform.position.y + 0.05f, 0f));
                        if (d.cameraFollow) d.cameraFollow.Snap();
                        proximo.Interact();
                        marca = t;
                        break;
                    }
                    if (d.keyPickup && d.keyPickup.gameObject.activeInHierarchy && t - marca > 1.5) { Foto("c5_gaveta"); Debug.Log($"[Piloto 5] OK: chave visível na gaveta aos {t:0.0}s"); etapa = 99; }
                    else if (t - marca > 12) Falha(id, "a chave não apareceu depois de abrir os quatro arquivos");
                    break;
            }
        }

        // ------------------------------------------------------------------ Cenário 6

        static void C6(double t)
        {
            const string id = "6";
            if (!UnityEngine.Object.FindFirstObjectByType<Cenario6Director>())
            {
                if (etapa == 6 && SceneManager.GetActiveScene().name == "MainMenu")
                {
                    bool salvo = PlayerPrefs.HasKey("UltimaLinha.Save.Cena") && PlayerPrefs.GetString("UltimaLinha.Save.Cena") != "";
                    if (salvo) Falha(id, "voltou ao menu mas o jogo salvo não foi apagado");
                    else { Debug.Log($"[Piloto 6] OK: voltou ao menu aos {t:0.0}s, jogo salvo apagado"); etapa = 99; }
                }
                return;
            }
            var d = UnityEngine.Object.FindFirstObjectByType<Cenario6Director>();
            if (etapa == 3 && Fotos.Contains("_espera") && t - marca > 0.6) Foto("c6_buraco");
            if (!viuSangue && GameObject.Find("SangueNaTela")) { viuSangue = true; Tenta(() => SalvaSangue("sangue_tela_c6.png")); Foto("c6_trem"); }
            if (GameObject.Find("SangueNaTela")) viuSangue = true;
            if (etapa < 5 && PassaFala()) return;
            var p = d.player;
            bool livre = p.controlEnabled && !Modal.IsOpen;
            float pes = p.GetComponent<Collider2D>().bounds.min.y;

            switch (etapa)
            {
                case 0:
                    if (Campo<bool>(d, "introDone") && livre) { Avanca(id, t, "entrada terminou"); d.socket.Interact(); }
                    break;
                case 1: // a corrida começou; para o teste do pulo, segura o relógio
                    if (Campo<bool>(d, "started") && livre)
                    {
                        Poe(d, "remaining", 999f);
                        var caixa = GameObject.Find("Caixotes1").GetComponent<Collider2D>().bounds;
                        p.Teleport(new Vector3(caixa.min.x - 0.9f, d.spawnY, 0f));
                        Avanca(id, t, $"corrida começou; Kai encostando no caixote (topo y={caixa.max.y:0.00})");
                    }
                    break;
                case 2: // empurra o caixote meio segundo, depois pula sem soltar a frente
                    if (t - marca < 0.8) { Aperta(Key.D); pesAntes = pes; break; }
                    Aperta(Key.D, Key.Space);
                    maiorSubida = Mathf.Max(maiorSubida, pes - pesAntes);
                    if (t - marca > 2.0)
                    {
                        Aperta();
                        var caixa = GameObject.Find("Caixotes1").GetComponent<Collider2D>().bounds;
                        bool emCima = pes > caixa.max.y - 0.1f;
                        if (maiorSubida < 0.9f) Falha(id, $"pulo encostado no caixote subiu só {maiorSubida:0.00} u (o pulo foi cancelado)");
                        else Avanca(id, t, $"pulo encostado no caixote: subiu {maiorSubida:0.00} u, em cima do caixote={emCima}");
                    }
                    break;
                case 3: // foto do primeiro buraco (trilhos suspensos) e então deixa o tempo acabar
                    if (!Fotos.Contains("_espera"))
                    {
                        p.Teleport(new Vector3(d.checkpoints.Length > 1 ? d.checkpoints[1] : p.transform.position.x, d.spawnY, 0f));
                        if (d.cameraFollow) d.cameraFollow.Snap();
                        marca = t;
                        Fotos.Add("_espera");
                    }
                    if (!Fotos.Contains("c6_buraco")) break;
                    Poe(d, "remaining", 0.2f);
                    Avanca(id, t, "tempo zerado");
                    break;
                case 4:
                    if (d.news && d.news.IsOpen)
                    {
                        bool manchas = d.news.bloodStains && d.news.bloodStains.enabled;
                        if (!viuSangue) Falha(id, "o trem passou sem sangue na tela");
                        else if (!manchas) Falha(id, "o jornal abriu sem as manchas de sangue");
                        else Avanca(id, t, "jornal aberto com sangue; sangue na tela visto");
                    }
                    else if (t - marca > 30) Falha(id, "o jornal não abriu depois do atropelamento");
                    break;
                case 5:
                    if (t - marca > 4.5) { Aperta(Time.frameCount % 10 == 0 ? Key.Enter : Key.None); if (!d.news.IsOpen) Avanca(id, t, "jornal fechado; esperando o FIM e o menu"); }
                    break;
                case 6:
                    if (t - marca > 25) Falha(id, "não voltou ao menu depois do FIM");
                    break;
            }
        }

        // ------------------------------------------------------------------ Cenário 7

        static void C7(double t, char modo)
        {
            string id = "7" + modo;
            var d = UnityEngine.Object.FindFirstObjectByType<Cenario7Director>();
            if (!d)
            {
                if (etapa == 3 && SceneManager.GetActiveScene().name == "MainMenu") { Debug.Log($"[Piloto {id}] OK: voltou ao menu aos {t:0.0}s"); etapa = 99; }
                return;
            }
            if (!viuSangue && GameObject.Find("SangueNaTela")) { viuSangue = true; Tenta(() => SalvaSangue($"sangue_tela_{id}.png")); }
            // final dos trilhos: fotos em sequência enquanto o Kai tomba/cai e enquanto o trem vem
            if (modo == 's' && d.player)
            {
                var kt = d.player.transform;
                if (float.IsNaN(kaiY0) && Campo<bool>(d, "introDone")) kaiY0 = kt.position.y;
                bool caindo = !float.IsNaN(kaiY0) && (Mathf.Abs(Mathf.DeltaAngle(0f, kt.eulerAngles.z)) > 1f || kaiY0 - kt.position.y > 0.1f) && kaiY0 - kt.position.y < 6f;
                bool hesitando = d.kaiRig && d.kaiRig.view && d.kaiRig.view.sprite && d.kaiRig.view.sprite.name.StartsWith("dive");
                bool trem = d.trainFront && d.trainFront.gameObject.activeInHierarchy;
                if ((caindo || hesitando || trem) && t - fotoSeqEm > 0.12 && fotoSeq < 60)
                {
                    fotoSeqEm = t;
                    Foto($"seq_{fotoSeq++:00}_{(trem ? "trem" : "kai")}_{(d.kaiRig && d.kaiRig.view && d.kaiRig.view.sprite ? d.kaiRig.view.sprite.name : "-")}_f{d.kaiRig?.facing:0}_r{Mathf.DeltaAngle(0f, kt.eulerAngles.z):0}");
                }
            }
            // a briga: fotos em sequência enquanto algum dos dois está num quadro de briga (e logo depois)
            if (modo == 'o' && d.kaiRig && d.kaiRig.view && d.kaiRig.view.sprite)
            {
                string kq = d.kaiRig.view.sprite.name, sq = d.souta && d.souta.rig && d.souta.rig.view && d.souta.rig.view.sprite ? d.souta.rig.view.sprite.name : "-";
                if ((kq.StartsWith("fight") || sq.StartsWith("fight") || kq.StartsWith("final")) && t - fotoSeqEm > 0.15 && fotoSeq < 50)
                {
                    fotoSeqEm = t;
                    Foto($"seq_{fotoSeq++:00}_briga_{kq}_{sq}");
                }
            }
            if (modo == 'o' && d.trainFront && d.trainFront.gameObject.activeInHierarchy && !(d.news && d.news.IsOpen))
            {
                if (!GameObject.Find("BarraDaBriga"))
                {
                    viuTremAntesDaBriga = true;
                    var sr = d.trainFront.GetComponent<SpriteRenderer>();
                    if (sr && sr.sprite && (sr.sprite.name.EndsWith("23") || sr.sprite.name.EndsWith("24") || sr.sprite.name.EndsWith("25")))
                        Foto("c7_trem_antes_briga");
                }
            }
            if (modo == 'o')
            {
                bool brigando = GameObject.Find("BarraDaBriga");
                if (brigando)
                {
                    if (brigaDesde < 0) brigaDesde = t;
                    if (GameObject.Find("SangueNaTela")) viuSangueNaBriga = true;
                }
                if (brigando && t - brigaDesde > 1.2) Foto("c7_briga");
                if (d.renRig)
                {
                    if (float.IsNaN(renY0)) renY0 = d.renRig.transform.position.y;
                    if (d.renRig.gameObject.activeInHierarchy && renY0 - d.renRig.transform.position.y > 0.6f) Foto("c7_ren_cai");
                    if (d.renRig.gameObject.activeInHierarchy && Mathf.Abs(d.renRig.transform.eulerAngles.z) > 1f && renY0 - d.renRig.transform.position.y < 0.05f) Foto("c7_ren_beira");
                }
                if (d.bloodPool && d.bloodPool.gameObject.activeInHierarchy && pocaDesde < 0) pocaDesde = t;
                if (pocaDesde >= 0 && t - pocaDesde > 2.5) Foto("c7_souta_morto");
            }
            if (GameObject.Find("SangueNaTela")) viuSangue = true;
            var p = d.player;

            switch (etapa)
            {
                case 0:
                    PassaFala();
                    if (Campo<bool>(d, "introDone") && p.controlEnabled) { Avanca(id, t, "entrada terminou"); d.renSpot.Interact(); }
                    break;
                case 1: // até o jornal: fala, escolha e (no 7o) a briga apertando E
                {
                    if (d.choice && d.choice.IsOpen) { Aperta(Time.frameCount % 10 == 0 ? (modo == 's' ? Key.Digit2 : Key.Digit1) : Key.None); break; }
                    if (d.news && d.news.IsOpen)
                    {
                        bool manchas = d.news.bloodStains && d.news.bloodStains.enabled;
                        bool ganhou = Campo<bool>(d, "fightWonByKai");
                        string esperado = modo == 'o' ? "ganhou" : modo == 'l' ? "perdeu" : "-";
                        if (modo == 'o' && !ganhou) { Falha(id, "apertando E o Kai não ganhou a briga"); break; }
                        if (modo == 'l' && ganhou) { Falha(id, "sem apertar E o Kai ganhou a briga"); break; }
                        if (!viuSangue && modo != 'o') { Falha(id, "o trem passou sem o sangue/clarão na tela"); break; }
                        if (!manchas && d.news.bloodStains && d.news.bloodStains.texture) { Falha(id, "o jornal abriu sem as manchas de sangue"); break; }
                        if (modo == 'o' && !viuTremAntesDaBriga) { Falha(id, "o trem não passou antes da briga pela arma"); break; }
                        if (modo == 'o' && !viuSangueNaBriga) { Falha(id, "o sangue do Ren sumiu antes/durante a briga"); break; }
                        if (d.news.bloodBackground && d.news.bloodBackground.texture && !d.news.bloodBackground.enabled) { Falha(id, "o jornal abriu sem o sangue em volta"); break; }
                        Avanca(id, t, $"jornal aberto ({esperado}); trem antes da briga e sangue permanente vistos; manchas no jornal");
                        break;
                    }
                    bool briga = GameObject.Find("BarraDaBriga");
                    if (briga && !DialogueBox.IsBusy) { Aperta(modo == 'o' && Time.frameCount % 3 == 0 ? Key.E : Key.None); break; }
                    PassaFala();
                    break;
                }
                case 2:
                    if (t - marca > 4.5) { Aperta(Time.frameCount % 10 == 0 ? Key.Enter : Key.None); if (!d.news.IsOpen) Avanca(id, t, "jornal fechado; esperando o FIM e o menu"); }
                    break;
                case 3:
                    if (t - marca > 25) Falha(id, "não voltou ao menu depois do FIM");
                    break;
            }
        }
    }
}
