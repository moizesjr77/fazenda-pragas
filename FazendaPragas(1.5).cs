// ============================================================
//  FAZENDA vs PRAGAS  -  jogo 2D 8-bit estilo Brotato (Unity)
//
//  Sem configuracao: coloque este arquivo em Assets/ e aperte Play.
//
//  Controles
//    WASD / Setas ... mover (o tiro e automatico no inimigo mais proximo)
//    Loja ........... 1/2/3/4 = comprar | R = renovar | ESPACO = proxima onda
//    R .............. reiniciar (na tela de fim de jogo)
//    B .............. esconde/mostra o campo (teste)
//    M .............. liga/desliga o som
//
//  Seus proprios sprites:  Assets/Resources/Sprites/<nome>.png
//  Seus proprios sons:     Assets/Resources/Sons/<NomeDoSfx>.wav  (veja o enum Sfx)
//  Se o arquivo existir ele substitui o que o codigo gera; se nao, usa o gerado.
// ============================================================
using System.Collections.Generic;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace FazendaPragas
{
    public enum Estado { Jogando, Loja, FimDeJogo, Vitoria }

    // =========================================================
    //  ENTRADA (funciona com o Input Manager antigo e o novo)
    // =========================================================
    public static class Entrada
    {
        public static Vector2 Mover()
        {
#if ENABLE_INPUT_SYSTEM
            var k = Keyboard.current;
            if (k == null) return Vector2.zero;
            float x = (k.dKey.isPressed || k.rightArrowKey.isPressed ? 1 : 0) - (k.aKey.isPressed || k.leftArrowKey.isPressed ? 1 : 0);
            float y = (k.wKey.isPressed || k.upArrowKey.isPressed ? 1 : 0) - (k.sKey.isPressed || k.downArrowKey.isPressed ? 1 : 0);
#else
            float x = Input.GetAxisRaw("Horizontal");
            float y = Input.GetAxisRaw("Vertical");
#endif
            return new Vector2(x, y).normalized;
        }

        public static int Escolha()
        {
#if ENABLE_INPUT_SYSTEM
            var k = Keyboard.current;
            if (k == null) return 0;
            if (k.digit1Key.wasPressedThisFrame) return 1;
            if (k.digit2Key.wasPressedThisFrame) return 2;
            if (k.digit3Key.wasPressedThisFrame) return 3;
            if (k.digit4Key.wasPressedThisFrame) return 4;
#else
            if (Input.GetKeyDown(KeyCode.Alpha1)) return 1;
            if (Input.GetKeyDown(KeyCode.Alpha2)) return 2;
            if (Input.GetKeyDown(KeyCode.Alpha3)) return 3;
            if (Input.GetKeyDown(KeyCode.Alpha4)) return 4;
#endif
            return 0;
        }

        public static bool Confirmar()
        {
#if ENABLE_INPUT_SYSTEM
            var k = Keyboard.current;
            return k != null && (k.spaceKey.wasPressedThisFrame || k.enterKey.wasPressedThisFrame);
#else
            return Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return);
#endif
        }

        public static bool Reiniciar()
        {
#if ENABLE_INPUT_SYSTEM
            var k = Keyboard.current;
            return k != null && k.rKey.wasPressedThisFrame;
#else
            return Input.GetKeyDown(KeyCode.R);
#endif
        }

        public static bool AlternarCampo()
        {
#if ENABLE_INPUT_SYSTEM
            var k = Keyboard.current;
            return k != null && k.bKey.wasPressedThisFrame;
#else
            return Input.GetKeyDown(KeyCode.B);
#endif
        }

        public static bool Mudo()
        {
#if ENABLE_INPUT_SYSTEM
            var k = Keyboard.current;
            return k != null && k.mKey.wasPressedThisFrame;
#else
            return Input.GetKeyDown(KeyCode.M);
#endif
        }
    }

    // =========================================================
    //  PIXEL ART (sprites desenhados em texto)
    // =========================================================
    public static class PixelArt
    {
        static Color C(int r, int g, int b) { return new Color(r / 255f, g / 255f, b / 255f, 1f); }
        static Color CA(int r, int g, int b, float a) { return new Color(r / 255f, g / 255f, b / 255f, a); }

        static readonly Dictionary<char, Color> Paleta = new Dictionary<char, Color>
        {
            {'k', C(32, 20, 40)},    {'w', C(255, 255, 255)}, {'r', C(214, 60, 60)},
            {'y', C(240, 190, 50)},  {'Y', C(255, 240, 150)}, {'o', C(176, 110, 30)},
            {'b', C(110, 70, 40)},   {'B', C(160, 105, 60)},  {'s', C(240, 190, 150)},
            {'g', C(110, 190, 70)},  {'G', C(60, 130, 60)},   {'n', C(60, 100, 200)},
            {'p', C(150, 60, 170)},  {'d', C(70, 70, 85)},    {'a', C(140, 140, 155)},
            {'l', C(205, 205, 215)}, {'e', C(255, 150, 40)},  {'c', C(90, 220, 255)},
            {'C', C(30, 120, 200)}
        };

        public static Sprite Make(string[] rows, float ppu)
        {
            int h = rows.Length, w = rows[0].Length;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Point;
            tex.wrapMode = TextureWrapMode.Clamp;
            var px = new Color[w * h];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    Color c;
                    px[y * w + x] = Paleta.TryGetValue(rows[h - 1 - y][x], out c) ? c : Color.clear;
                }
            tex.SetPixels(px);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), ppu);
        }

        static Texture2D NovaTextura(int w, int h)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Point;
            tex.wrapMode = TextureWrapMode.Clamp;
            return tex;
        }

        // Explosao circular (bazuca / bombardeiro). Com escala = raio, cobre exatamente o raio.
        public static Sprite Explosao()
        {
            int n = 24;
            var tex = NovaTextura(n, n);
            var px = new Color[n * n];
            float c = (n - 1) / 2f;
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float d = Mathf.Sqrt((x - c) * (x - c) + (y - c) * (y - c));
                    Color col = Color.clear;
                    if (d < 4.5f) col = C(255, 250, 200);
                    else if (d < 7.5f) col = C(255, 220, 80);
                    else if (d < 10f) col = C(255, 140, 40);
                    else if (d < 11.7f) col = C(200, 60, 40);
                    px[y * n + x] = col;
                }
            tex.SetPixels(px);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), 12);
        }

        // Nuvem de veneno (arma biologica): circulo verde translucido com bolhas
        public static Sprite Nuvem()
        {
            int n = 24;
            var tex = NovaTextura(n, n);
            var rng = new System.Random(11);
            var px = new Color[n * n];
            float c = (n - 1) / 2f;
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float d = Mathf.Sqrt((x - c) * (x - c) + (y - c) * (y - c));
                    Color col = Color.clear;
                    if (d < 11.6f)
                    {
                        if (d < 7.5f) col = CA(150, 235, 100, 0.70f);
                        else if (d < 10f) col = CA(95, 195, 75, 0.58f);
                        else col = CA(60, 145, 60, 0.45f);
                        if (rng.Next(100) < 9) col = CA(210, 255, 170, 0.85f);
                    }
                    px[y * n + x] = col;
                }
            tex.SetPixels(px);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), 12);
        }

        // Anel do escudo (bolha ciano em volta do fazendeiro)
        public static Sprite Anel()
        {
            int n = 24;
            var tex = NovaTextura(n, n);
            var px = new Color[n * n];
            float c = (n - 1) / 2f;
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float d = Mathf.Sqrt((x - c) * (x - c) + (y - c) * (y - c));
                    Color col = Color.clear;
                    if (d < 11.6f)
                    {
                        if (d >= 9.8f) col = CA(120, 230, 255, 0.90f);
                        else col = CA(120, 230, 255, 0.16f);
                    }
                    px[y * n + x] = col;
                }
            tex.SetPixels(px);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), 12);
        }

        // Campo de plantacao com faixas, tufos e cerca de madeira
        public static Sprite Campo(int largura, int altura)
        {
            const int ppu = 8;
            int w = largura * ppu, h = altura * ppu;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Point;
            var rng = new System.Random(7);
            Color g1 = C(74, 140, 60), g2 = C(64, 125, 54), tufo = C(48, 100, 44), claro = C(110, 180, 80);
            Color cerca = C(120, 78, 44), cercaEscura = C(84, 52, 30);
            var px = new Color[w * h];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    Color c = ((y / 12) % 2 == 0) ? g1 : g2;
                    int r = rng.Next(100);
                    if (r < 2) c = tufo; else if (r < 3) c = claro;
                    int borda = Mathf.Min(Mathf.Min(x, w - 1 - x), Mathf.Min(y, h - 1 - y));
                    if (borda < 6) c = (borda < 2) ? cercaEscura : cerca;
                    px[y * w + x] = c;
                }
            tex.SetPixels(px);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), ppu);
        }
    }

    // =========================================================
    //  SPRITES
    // =========================================================
    public static class Sprites
    {
        public static Sprite Fazendeiro, Lagarta, Gafanhoto, Besouro, Montinho, Semente, Moeda, Campo;
        public static Sprite GPistola, GSub, GEscopeta, GFuzil, GBazuca, Bala, Pellet, Foguete, Explosao;
        public static Sprite Vespa, Rato, Lesma, Toupeira, Espinho, Bombardeiro;
        public static Sprite GBio, GChama, GRaio, Chama, Spray, Escudo, Pixel;
        public static Sprite PwArma, PwCura, PwEscudo, PwIma, PwBonus;

        public static void Init()
        {
            if (Fazendeiro != null) return;   // ja criados

            Fazendeiro = PixelArt.Make(new[] {
                "....kkkk....",
                "...kyyyyk...",
                "..kyyyyyyk..",
                ".kkkkkkkkkk.",
                "...ksssk....",
                "...ksksk....",
                "....ssss....",
                "..nnnnnnnn..",
                "..nnrnnrnn..",
                "..snnnnnns..",
                "...nn..nn...",
                "...kk..kk..." }, 12);

            Lagarta = PixelArt.Make(new[] {
                "............",
                "............",
                "............",
                "......gg.gg.",
                "..gg.gGGgGGg",
                ".gwkgggggggg",
                ".gggggggggg.",
                "..kk.kk.kk..",
                "............",
                "............",
                "............",
                "............" }, 12);

            Gafanhoto = PixelArt.Make(new[] {
                "............",
                "............",
                "..........g.",
                "....ggg..ggr",
                "..gggGGggggg",
                ".ggggggggg..",
                "gg.gg..gg...",
                "g..g....g...",
                "............",
                "............",
                "............",
                "............" }, 12);

            Besouro = PixelArt.Make(new[] {
                "............",
                "............",
                "....kkkk....",
                "...kppppk...",
                "..kppkkppk..",
                "..kppkkppk..",
                "..kppkkppk..",
                "..kppkkppk..",
                "...kppppk...",
                "..k.kkkk.k..",
                ".k.k....k.k.",
                "............" }, 12);

            Montinho = PixelArt.Make(new[] {
                "............",
                "............",
                "............",
                "............",
                "............",
                "............",
                "....bbbb....",
                "..bbBBBBbb..",
                ".bBBBkkBBBb.",
                "bBBBkkkkBBBb",
                ".bBBBBBBBBb.",
                "..bbbbbbbb.." }, 12);

            Semente = PixelArt.Make(new[] {
                "..yy..",
                ".yyyy.",
                "yyYYyy",
                "yyYYyy",
                ".yyyy.",
                "..yy.." }, 12);

            Moeda = PixelArt.Make(new[] {
                "..oooo..",
                ".oyyyyo.",
                "oyyYYyyo",
                "oyyYYyyo",
                "oyyYYyyo",
                "oyyyyyyo",
                ".oyyyyo.",
                "..oooo.." }, 16);

            GPistola = PixelArt.Make(new[] {
                "dddddddd",
                "daaaaaad",
                "ddddd...",
                "..bb....",
                "..bb...." }, 12);

            GSub = PixelArt.Make(new[] {
                "dddddddddd",
                "daaaaaaaad",
                "dddddddd..",
                "...dd.bb..",
                "...dd.bb..",
                "...dd....." }, 12);

            GEscopeta = PixelArt.Make(new[] {
                "ddddddddddd.",
                "bbbbbaaaaaaa",
                "bbbbbdddddd.",
                "..bbb......." }, 12);

            GFuzil = PixelArt.Make(new[] {
                "bbbbdddlddddd.",
                "bbbbdaaaaaaaad",
                "bbbbddddddd...",
                ".....dd.dd....",
                ".....dd......." }, 12);

            GBazuca = PixelArt.Make(new[] {
                "dGGGGGGGGGGGGd",
                "dggggggggggggd",
                "dGGGGGGGGGGGGd",
                "....dd........",
                "....bb........" }, 12);

            GBio = PixelArt.Make(new[] {
                "gGGg.ddddddd",
                "GgggGaaaaaad",
                "gGGg.ddddddd",
                "..bb........",
                "..bb........" }, 12);

            GChama = PixelArt.Make(new[] {
                "rrrr.ddddddd",
                "rkrrdaaaaaae",
                "rrrr.ddddddd",
                "..bb........",
                "..bb........" }, 12);

            GRaio = PixelArt.Make(new[] {
                "ddddddddc.c.",
                "dCCCCCCdddcc",
                "ddddddddc.c.",
                "..bb........",
                "..bb........" }, 12);

            Bala = PixelArt.Make(new[] {
                "oyYYYw",
                "oyYYYw" }, 12);

            Pellet = PixelArt.Make(new[] {
                ".y.",
                "yYy",
                ".y." }, 12);

            Foguete = PixelArt.Make(new[] {
                "..llllllrr",
                "eeaaaaaarr",
                "eeaaaaaarr",
                "..llllllrr" }, 12);

            Chama = PixelArt.Make(new[] {
                "...ee...",
                "..eeee..",
                ".eeYYee.",
                ".eYYYYe.",
                ".eYYYYe.",
                ".eeYYee.",
                "..eeee..",
                "...ee..." }, 12);

            Espinho = PixelArt.Make(new[] {
                "..k..",
                ".kpk.",
                "kpppk",
                ".kpk.",
                "..k.." }, 12);

            Pixel = PixelArt.Make(new[] {
                "ww",
                "ww" }, 2);

            Vespa = PixelArt.Make(new[] {
                "............",
                "..ww....ww..",
                ".wwww..wwww.",
                "..ww.kk.ww..",
                "....kyyk....",
                "...kyykyyk..",
                "..kkkkkkkk..",
                "..kyyyyyyk..",
                "...kkkkkk...",
                "....kyyk....",
                ".....kk.....",
                "......r....." }, 12);

            Rato = PixelArt.Make(new[] {
                "............",
                "............",
                "...bb.......",
                "..bBBb......",
                ".bBBBBbbbb..",
                "sBkBBBBBBBBb",
                "sBBBBBBBBBBb",
                ".BBBBBBBBBb.",
                "..kk..kk..ss",
                "..........s.",
                "............",
                "............" }, 12);

            Lesma = PixelArt.Make(new[] {
                "............",
                "............",
                "............",
                "............",
                "............",
                "..k....k....",
                "..k....k....",
                ".eeeeeeeeee.",
                "eeYeeeeeeeee",
                "eeeeeeeeeeee",
                ".bbbbbbbbbb.",
                "............" }, 12);

            Toupeira = PixelArt.Make(new[] {
                "....dddddd....",
                "..dddddddddd..",
                ".ddddddddddddd",
                "ssdkddddddddda",
                "ssddddddddddaa",
                ".dddddddddddaa",
                ".ddddddddddddd",
                "..dddddddddda.",
                ".ssdd....ddss.",
                "sss........sss",
                "..............",
                ".............." }, 12);

            Bombardeiro = PixelArt.Make(new[] {
                "............",
                "............",
                "...kkkkkk...",
                "..kddddddk..",
                ".kddddddddk.",
                "kwkddddddddk",
                "kkdddddddeek",
                ".kddddddeeek",
                "..kddddddk..",
                "...kkkkkk...",
                "..k.k..k.k..",
                "............" }, 12);

            PwArma = PixelArt.Make(new[] {
                ".....kk.....",
                "...kkeekk...",
                "..keeeeeek..",
                ".keeeeeeeek.",
                ".kewwwwwwek.",
                "keewwwwwweek",
                "keewwweeeeek",
                ".keewweeeek.",
                ".keeeeeeeek.",
                "..keeeeeek..",
                "...kkeekk...",
                ".....kk....." }, 12);

            PwCura = PixelArt.Make(new[] {
                ".....kk.....",
                "...kkrrkk...",
                "..krrrrrrk..",
                ".krrrwwrrrk.",
                ".krrrwwrrrk.",
                "krrwwwwwwrrk",
                "krrwwwwwwrrk",
                ".krrrwwrrrk.",
                ".krrrwwrrrk.",
                "..krrrrrrk..",
                "...kkrrkk...",
                ".....kk....." }, 12);

            PwEscudo = PixelArt.Make(new[] {
                ".....kk.....",
                "...kknnkk...",
                "..knnnnnnk..",
                ".knwwwwwwnk.",
                ".knwwwwwwnk.",
                "knnwwwwwwnnk",
                "knnnwwwwnnnk",
                ".knnnwwnnnk.",
                ".knnnnnnnnk.",
                "..knnnnnnk..",
                "...kknnkk...",
                ".....kk....." }, 12);

            PwIma = PixelArt.Make(new[] {
                ".....kk.....",
                "...kkddkk...",
                "..kddddddk..",
                ".kdwwddwwdk.",
                ".kdwwddwwdk.",
                "kddrrddrrddk",
                "kddrrddrrddk",
                ".kdrrrrrrdk.",
                ".kddrrrrddk.",
                "..kddddddk..",
                "...kkddkk...",
                ".....kk....." }, 12);

            PwBonus = PixelArt.Make(new[] {
                ".....kk.....",
                "...kkppkk...",
                "..kppppppk..",
                ".kpppyypppk.",
                ".kppyyyyppk.",
                "kppyyYYyyppk",
                "kppyyYYyyppk",
                ".kppyyyyppk.",
                ".kpppyypppk.",
                "..kppppppk..",
                "...kkppkk...",
                ".....kk....." }, 12);


            Explosao = PixelArt.Explosao();
            Spray = PixelArt.Nuvem();
            Escudo = PixelArt.Anel();
            Campo = PixelArt.Campo((int)(GameManager.MetadeW * 2), (int)(GameManager.MetadeH * 2));

            // ----- SEUS SPRITES: se existir Assets/Resources/Sprites/<nome>.png, ele substitui o gerado -----
            Fazendeiro = Ou("Fazendeiro", Fazendeiro);
            Lagarta = Ou("Lagarta", Lagarta);
            Gafanhoto = Ou("Gafanhoto", Gafanhoto);
            Besouro = Ou("Besouro", Besouro);
            Vespa = Ou("Vespa", Vespa);
            Rato = Ou("Rato", Rato);
            Lesma = Ou("Lesma", Lesma);
            Toupeira = Ou("Toupeira", Toupeira);
            Bombardeiro = Ou("Bombardeiro", Bombardeiro);
            Montinho = Ou("Montinho", Montinho);
            Semente = Ou("Semente", Semente);
            Moeda = Ou("Moeda", Moeda);
            Campo = Ou("Campo", Campo);
            GPistola = Ou("Pistola", GPistola);
            GSub = Ou("Submetralhadora", GSub);
            GEscopeta = Ou("Escopeta", GEscopeta);
            GFuzil = Ou("Fuzil", GFuzil);
            GBazuca = Ou("Bazuca", GBazuca);
            GBio = Ou("ArmaBio", GBio);
            GChama = Ou("ArmaChama", GChama);
            GRaio = Ou("ArmaEletrica", GRaio);
            Bala = Ou("Bala", Bala);
            Pellet = Ou("Pellet", Pellet);
            Foguete = Ou("Foguete", Foguete);
            Chama = Ou("Chama", Chama);
            Explosao = Ou("Explosao", Explosao);
            Espinho = Ou("Espinho", Espinho);
            Spray = Ou("Spray", Spray);
            Escudo = Ou("Escudo", Escudo);
            PwArma = Ou("PowerArma", PwArma);
            PwCura = Ou("PowerCura", PwCura);
            PwEscudo = Ou("PowerEscudo", PwEscudo);
            PwIma = Ou("PowerIma", PwIma);
            PwBonus = Ou("PowerBonus", PwBonus);
        }

        static Sprite Ou(string nome, Sprite padrao)
        {
            var carregado = Resources.Load<Sprite>("Sprites/" + nome);
            return carregado != null ? carregado : padrao;
        }
    }

    // =========================================================
    //  SONS 8-BIT (sintetizados por codigo, sem arquivos de audio)
    // =========================================================
    public enum Sfx
    {
        Pistola, Sub, Escopeta, Fuzil, Bazuca, Chama, Raio, Spray,
        Explosao, Moeda, Dano, Morte, Acerto,
        Powerup, Cura, Escudo, Ima, Bonus,
        Comprar, Negado, Onda, Chefe, GameOver,
        Pavio, Espinho, Alerta, Bloqueio
    }

    public static class Som
    {
        enum Forma { Quadrada, Pulso, Triangulo, Ruido }

        const int Taxa = 22050;
        static AudioClip[] clips;
        static float[] ultimo;
        static AudioSource[] fontes;
        static int proxima;

        public static bool Mudo;
        public static float Volume = 0.45f;

        public static void Init(GameObject dono)
        {
            if (clips != null && clips.Length > 0 && clips[0] != null && fontes != null && fontes[0] != null) return;

            int total = System.Enum.GetValues(typeof(Sfx)).Length;
            clips = new AudioClip[total];
            ultimo = new float[total];
            for (int i = 0; i < total; i++) ultimo[i] = -10f;

            Gerar();

            // sons seus (opcional): Assets/Resources/Sons/<NomeDoSfx>
            for (int i = 0; i < total; i++)
            {
                var externo = Resources.Load<AudioClip>("Sons/" + ((Sfx)i).ToString());
                if (externo != null) clips[i] = externo;
            }

            fontes = new AudioSource[16];
            for (int i = 0; i < fontes.Length; i++)
            {
                var g = new GameObject("Som" + i);
                g.transform.SetParent(dono.transform, false);
                var f = g.AddComponent<AudioSource>();
                f.playOnAwake = false;
                f.spatialBlend = 0f;
                fontes[i] = f;
            }
        }

        static float IntervaloMin(Sfx s)
        {
            switch (s)
            {
                case Sfx.Sub: return 0.045f;
                case Sfx.Chama: return 0.08f;
                case Sfx.Acerto: return 0.05f;
                case Sfx.Morte: return 0.04f;
                case Sfx.Moeda: return 0.04f;
                case Sfx.Explosao: return 0.08f;
                default: return 0.02f;
            }
        }

        public static void Tocar(Sfx s, float vol = 1f, float variacao = 0.08f)
        {
            if (Mudo || clips == null || fontes == null) return;
            int i = (int)s;
            if (i < 0 || i >= clips.Length || clips[i] == null) return;

            float agora = Time.unscaledTime;
            if (agora - ultimo[i] < IntervaloMin(s)) return;
            ultimo[i] = agora;

            var f = fontes[proxima];
            proxima = (proxima + 1) % fontes.Length;
            if (f == null) return;
            f.pitch = 1f + Random.Range(-variacao, variacao);
            f.volume = Mathf.Clamp01(Volume * vol);
            f.clip = clips[i];
            f.Play();
        }

        // ---------- sintetizador ----------
        static List<float> Camada(float dur, float f0, float f1, Forma forma, float vol, float curva = 1.5f, float duty = 0.5f)
        {
            int n = Mathf.Max(1, (int)(dur * Taxa));
            var dados = new List<float>(n);
            float fase = 0f, ruido = 0f;
            for (int i = 0; i < n; i++)
            {
                float p = (float)i / n;
                float f = Mathf.Lerp(f0, f1, p);
                fase += f / Taxa;
                if (fase >= 1f) { fase -= 1f; ruido = Random.value * 2f - 1f; }

                float w;
                switch (forma)
                {
                    case Forma.Quadrada: w = fase < 0.5f ? 1f : -1f; break;
                    case Forma.Pulso: w = fase < duty ? 1f : -1f; break;
                    case Forma.Triangulo: w = Mathf.Abs(fase * 4f - 2f) - 1f; break;
                    default: w = ruido; break;
                }
                float env = Mathf.Pow(1f - p, curva);
                float ataque = Mathf.Min(1f, i / 80f);      // evita estalo no inicio
                dados.Add(w * env * ataque * vol);
            }
            return dados;
        }

        static List<float> Misturar(params List<float>[] camadas)
        {
            int max = 0;
            foreach (var c in camadas) if (c.Count > max) max = c.Count;
            var r = new List<float>(max);
            for (int i = 0; i < max; i++)
            {
                float soma = 0f;
                foreach (var c in camadas) if (i < c.Count) soma += c[i];
                r.Add(Mathf.Clamp(soma, -1f, 1f));
            }
            return r;
        }

        static List<float> Sequencia(float[] notas, float dur, Forma forma, float vol, float curva = 0.8f)
        {
            var r = new List<float>();
            foreach (float n in notas) r.AddRange(Camada(dur, n, n, forma, vol, curva));
            return r;
        }

        static void Def(Sfx s, List<float> dados)
        {
            var clip = AudioClip.Create(s.ToString(), dados.Count, 1, Taxa, false);
            clip.SetData(dados.ToArray(), 0);
            clips[(int)s] = clip;
        }

        static void Gerar()
        {
            // armas
            Def(Sfx.Pistola, Camada(0.09f, 1100f, 250f, Forma.Pulso, 0.50f, 2f, 0.25f));
            Def(Sfx.Sub, Camada(0.05f, 1300f, 500f, Forma.Pulso, 0.40f, 2f, 0.125f));
            Def(Sfx.Escopeta, Misturar(Camada(0.20f, 2500f, 300f, Forma.Ruido, 0.80f, 1.5f),
                                       Camada(0.12f, 200f, 80f, Forma.Quadrada, 0.55f, 1.5f)));
            Def(Sfx.Fuzil, Misturar(Camada(0.10f, 1600f, 180f, Forma.Pulso, 0.55f, 2f, 0.125f),
                                    Camada(0.04f, 4000f, 2000f, Forma.Ruido, 0.30f, 1f)));
            Def(Sfx.Bazuca, Misturar(Camada(0.35f, 900f, 100f, Forma.Ruido, 0.80f, 1.3f),
                                     Camada(0.30f, 160f, 50f, Forma.Quadrada, 0.50f, 1.2f)));
            Def(Sfx.Chama, Camada(0.09f, 1500f, 700f, Forma.Ruido, 0.25f, 0.8f));
            Def(Sfx.Raio, Misturar(Camada(0.14f, 1800f, 200f, Forma.Pulso, 0.45f, 1.2f, 0.1f),
                                   Camada(0.10f, 3500f, 1500f, Forma.Ruido, 0.20f, 1f)));
            Def(Sfx.Spray, Misturar(Camada(0.28f, 5000f, 1500f, Forma.Ruido, 0.30f, 0.9f),
                                    Camada(0.25f, 300f, 700f, Forma.Triangulo, 0.25f, 1f)));

            // efeitos
            Def(Sfx.Explosao, Misturar(Camada(0.60f, 1200f, 40f, Forma.Ruido, 0.95f, 1.1f),
                                       Camada(0.50f, 110f, 30f, Forma.Quadrada, 0.70f, 1.3f)));
            Def(Sfx.Moeda, Sequencia(new[] { 988f, 1319f }, 0.05f, Forma.Pulso, 0.35f, 0.6f));
            Def(Sfx.Dano, Misturar(Camada(0.22f, 260f, 70f, Forma.Quadrada, 0.60f, 1.1f),
                                   Camada(0.08f, 1500f, 500f, Forma.Ruido, 0.30f, 1f)));
            Def(Sfx.Morte, Camada(0.12f, 900f, 200f, Forma.Ruido, 0.40f, 1.3f));
            Def(Sfx.Acerto, Camada(0.03f, 3000f, 1500f, Forma.Ruido, 0.20f, 1f));

            // powerups
            Def(Sfx.Powerup, Sequencia(new[] { 523f, 659f, 784f, 1047f }, 0.07f, Forma.Pulso, 0.40f));
            Def(Sfx.Cura, Sequencia(new[] { 523f, 784f, 1047f }, 0.08f, Forma.Triangulo, 0.60f));
            Def(Sfx.Escudo, Sequencia(new[] { 392f, 523f, 784f }, 0.08f, Forma.Quadrada, 0.35f));
            Def(Sfx.Ima, Sequencia(new[] { 300f, 400f, 500f, 600f, 700f }, 0.04f, Forma.Pulso, 0.40f));
            Def(Sfx.Bonus, Sequencia(new[] { 784f, 988f, 1175f, 1568f }, 0.06f, Forma.Pulso, 0.35f));

            // interface e jogo
            Def(Sfx.Comprar, Sequencia(new[] { 659f, 988f }, 0.06f, Forma.Pulso, 0.40f));
            Def(Sfx.Negado, Camada(0.18f, 150f, 110f, Forma.Quadrada, 0.45f, 0.8f));
            Def(Sfx.Onda, Sequencia(new[] { 392f, 494f, 587f }, 0.09f, Forma.Quadrada, 0.35f));
            Def(Sfx.Chefe, Misturar(Camada(0.90f, 100f, 55f, Forma.Quadrada, 0.60f, 0.5f),
                                    Camada(0.90f, 300f, 80f, Forma.Ruido, 0.30f, 0.8f)));
            Def(Sfx.GameOver, Sequencia(new[] { 392f, 370f, 349f, 311f, 220f }, 0.16f, Forma.Triangulo, 0.60f, 0.4f));

            // inimigos
            Def(Sfx.Pavio, Camada(1.20f, 2500f, 7000f, Forma.Ruido, 0.30f, 0.3f));
            Def(Sfx.Espinho, Camada(0.08f, 800f, 400f, Forma.Pulso, 0.35f, 1.5f, 0.25f));
            Def(Sfx.Alerta, Camada(0.09f, 400f, 700f, Forma.Quadrada, 0.35f, 1f));
            Def(Sfx.Bloqueio, Camada(0.10f, 1500f, 800f, Forma.Pulso, 0.40f, 1.5f, 0.125f));
        }
    }

    // =========================================================
    //  PARTICULAS (quadradinhos coloridos reaproveitados)
    // =========================================================
    public class Particula : MonoBehaviour
    {
        Vector2 vel;
        float vida, vidaTotal, tam, drag;
        Color cor;
        SpriteRenderer sr;

        void Awake() { sr = GetComponent<SpriteRenderer>(); }

        public void Iniciar(Vector2 pos, Vector2 velocidade, Color c, float duracao, float tamanho, float arrasto)
        {
            transform.position = pos;
            vel = velocidade;
            cor = c;
            vida = duracao;
            vidaTotal = Mathf.Max(0.01f, duracao);
            tam = tamanho;
            drag = arrasto;
            sr.color = c;
            transform.localScale = Vector3.one * tamanho;
            gameObject.SetActive(true);
        }

        void Update()
        {
            vida -= Time.deltaTime;
            if (vida <= 0f) { Particulas.Devolver(this); return; }
            float k = vida / vidaTotal;
            transform.position += (Vector3)(vel * Time.deltaTime);
            vel *= Mathf.Max(0f, 1f - drag * Time.deltaTime);
            transform.localScale = Vector3.one * tam * (0.4f + 0.6f * k);
            sr.color = new Color(cor.r, cor.g, cor.b, cor.a * k);
        }
    }

    public static class Particulas
    {
        const int Max = 350;
        static readonly Queue<Particula> livres = new Queue<Particula>();
        static int ativas;

        static Particula Nova()
        {
            var go = new GameObject("Particula");
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = Sprites.Pixel;
            sr.sortingOrder = 12;
            return go.AddComponent<Particula>();
        }

        public static void Emitir(Vector2 pos, Color cor, int n, float velocidade, float vida, float tam, float drag = 3f)
        {
            for (int i = 0; i < n; i++)
            {
                if (ativas >= Max) return;
                Particula p = null;
                while (livres.Count > 0 && p == null) p = livres.Dequeue();
                if (p == null) p = Nova();

                Vector2 dir = Random.insideUnitCircle;
                if (dir.sqrMagnitude < 0.01f) dir = Vector2.up;
                dir = dir.normalized * Random.Range(0.3f, 1f) * velocidade;
                p.Iniciar(pos, dir, cor, vida * Random.Range(0.7f, 1.2f), tam * Random.Range(0.6f, 1.2f), drag);
                ativas++;
            }
        }

        public static void Devolver(Particula p)
        {
            p.gameObject.SetActive(false);
            livres.Enqueue(p);
            ativas = Mathf.Max(0, ativas - 1);
        }

        public static void Resetar()
        {
            livres.Clear();
            ativas = 0;
        }
    }

    // =========================================================
    //  NUMEROS FLUTUANTES (dano, cura, avisos) - desenhados no OnGUI
    // =========================================================
    public static class Flutuantes
    {
        public class Item
        {
            public Vector2 pos;
            public string txt;
            public Color cor;
            public float t, dur, tam;
        }

        public static readonly List<Item> Lista = new List<Item>();

        public static void Criar(Vector2 pos, string txt, Color cor, float tam = 1f, float dur = 0.7f)
        {
            if (Lista.Count >= 60) Lista.RemoveAt(0);
            var it = new Item();
            it.pos = pos + new Vector2(Random.Range(-0.2f, 0.2f), 0f);
            it.txt = txt;
            it.cor = cor;
            it.tam = tam;
            it.dur = dur;
            Lista.Add(it);
        }

        public static void Atualizar(float dt)
        {
            for (int i = Lista.Count - 1; i >= 0; i--)
            {
                var it = Lista[i];
                it.t += dt;
                it.pos.y += dt * 1.6f;
                if (it.t >= it.dur) Lista.RemoveAt(i);
            }
        }

        public static void Limpar() { Lista.Clear(); }
    }

    // =========================================================
    //  TIPOS DE PRAGA
    // =========================================================
    public enum Comp { Perseguir, Salta, Atirador, Investida, Divide, Explosivo, Chefe }

    public class TipoPraga
    {
        public string nome;
        public float vida, vel, dano, escala;
        public int moedas;
        public bool olhaDireita;           // true = o sprite original olha para a DIREITA
        public Comp comp;
        public Sprite sprite;
        public Color cor = Color.white;    // cor das particulas (sangue/gosma)
        public float chancePowerup = 0.02f;// chance de soltar um powerup ao morrer
        // Resistencia ao veneno da arma biologica:
        //   0   = normal (uma rajada mata em 1,5 s)
        //   0.x = resistente (leva so (1-x) do dano do veneno e nao morre por ele)
        //   1   = imune
        public float resVeneno;
    }

    public static class Tipos
    {
        public const int LAGARTA = 0, GAFANHOTO = 1, BESOURO = 2, VESPA = 3, RATO = 4, LESMA = 5, LESMINHA = 6, TOUPEIRA = 7, BOMBARDEIRO = 8;
        public static TipoPraga[] Lista;

        public static void Init()
        {
            Lista = new[]
            {
                new TipoPraga { nome = "Lagarta",   vida = 20, vel = 1.6f, dano = 8,  escala = 1.1f, moedas = 1, olhaDireita = false, comp = Comp.Perseguir, sprite = Sprites.Lagarta,
                                cor = new Color(0.43f, 0.75f, 0.27f) },
                new TipoPraga { nome = "Gafanhoto", vida = 12, vel = 1.8f, dano = 6,  escala = 1.0f, moedas = 1, olhaDireita = true,  comp = Comp.Salta,     sprite = Sprites.Gafanhoto,
                                cor = new Color(0.24f, 0.51f, 0.24f) },
                new TipoPraga { nome = "Besouro",   vida = 60, vel = 1.0f, dano = 15, escala = 1.6f, moedas = 3, olhaDireita = true,  comp = Comp.Perseguir, sprite = Sprites.Besouro,
                                cor = new Color(0.59f, 0.24f, 0.67f), chancePowerup = 0.05f },
                // dano da Vespa = dano do espinho que ela cospe
                new TipoPraga { nome = "Vespa",     vida = 14, vel = 2.2f, dano = 10, escala = 1.0f, moedas = 2, olhaDireita = true,  comp = Comp.Atirador,   sprite = Sprites.Vespa,
                                cor = new Color(0.94f, 0.75f, 0.20f), chancePowerup = 0.03f },
                new TipoPraga { nome = "Rato",      vida = 25, vel = 2.0f, dano = 12, escala = 1.0f, moedas = 2, olhaDireita = false, comp = Comp.Investida,  sprite = Sprites.Rato,
                                cor = new Color(0.63f, 0.41f, 0.24f), chancePowerup = 0.03f },
                new TipoPraga { nome = "Lesma",     vida = 45, vel = 1.1f, dano = 7,  escala = 1.3f, moedas = 2, olhaDireita = false, comp = Comp.Divide,     sprite = Sprites.Lesma,
                                cor = new Color(1f, 0.59f, 0.16f), chancePowerup = 0.05f },
                new TipoPraga { nome = "Lesminha",  vida = 10, vel = 1.8f, dano = 5,  escala = 0.7f, moedas = 0, olhaDireita = false, comp = Comp.Perseguir, sprite = Sprites.Lesma,
                                cor = new Color(1f, 0.59f, 0.16f), chancePowerup = 0f },
                new TipoPraga { nome = "Toupeira Rainha", vida = 800, vel = 1.1f, dano = 25, escala = 3.0f, moedas = 30, olhaDireita = false, comp = Comp.Chefe, sprite = Sprites.Toupeira,
                                cor = new Color(0.45f, 0.45f, 0.5f), chancePowerup = 0f, resVeneno = 0.98f },
                // dano do Bombardeiro = base do dano da explosao (x3 no jogador)
                new TipoPraga { nome = "Bombardeiro", vida = 22, vel = 1.9f, dano = 10, escala = 1.1f, moedas = 2, olhaDireita = false, comp = Comp.Explosivo, sprite = Sprites.Bombardeiro,
                                cor = new Color(1f, 0.45f, 0.1f), chancePowerup = 0.05f },
            };
        }
    }

    // =========================================================
    //  ARMAS (progressao comprada na loja + armas especiais de powerup)
    // =========================================================
    public enum EfeitoArma { Nenhum, Veneno, Fogo }

    public class Arma
    {
        public string nome;
        public float dano, cadencia, alcance, velBala;
        public float leque;        // abertura total (graus) quando atira varios projeteis
        public float imprecisao;   // erro aleatorio de mira (+/- graus)
        public float raioExp;      // > 0 = explosivo
        public int projeteis = 1, perfuracao;
        public Sprite sprite, bala;
        public Sfx som = Sfx.Pistola;

        // ----- armas especiais -----
        public EfeitoArma efeito;                      // veneno / fogo aplicado nas pragas atingidas
        public bool raio;                              // arma eletrica: acerta na hora e salta entre pragas
        public int saltos;                             // quantas pragas extras o raio atinge
        public float raioSalto, atordoa;               // alcance de cada salto / tempo de atordoamento
        public float raioIni = 0.15f, raioFim = 0.15f; // raio de colisao do projetil (cresce ate o fim do alcance)
        public float escalaIni = 1f, escalaFim = 1f;   // tamanho visual do projetil
        public bool some;                              // projetil desaparece aos poucos (spray, chamas)
        public float duracao;                          // > 0 = arma temporaria de powerup (segundos)
    }

    public static class Armas
    {
        public static Arma[] Lista;       // progressao da loja
        public static Arma[] Especiais;   // armas de powerup

        // custo para melhorar da arma i para a arma i+1
        public static readonly int[] CustoUp = { 25, 55, 100, 170 };

        public static void Init()
        {
            Lista = new[]
            {
                new Arma { nome = "Pistola",         dano = 10, cadencia = 2.5f, alcance = 7f,   velBala = 15f, imprecisao = 2f,
                           sprite = Sprites.GPistola,   bala = Sprites.Bala,  som = Sfx.Pistola },
                new Arma { nome = "Submetralhadora", dano = 6,  cadencia = 8f,   alcance = 6.5f, velBala = 17f, imprecisao = 6f,
                           sprite = Sprites.GSub,       bala = Sprites.Bala,  som = Sfx.Sub },
                new Arma { nome = "Escopeta",        dano = 8,  cadencia = 1.4f, alcance = 5.5f, velBala = 14f, imprecisao = 3f,
                           projeteis = 6, leque = 36f,  sprite = Sprites.GEscopeta, bala = Sprites.Pellet, som = Sfx.Escopeta },
                new Arma { nome = "Fuzil",           dano = 18, cadencia = 5f,   alcance = 9.5f, velBala = 24f, imprecisao = 1f,
                           perfuracao = 1,              sprite = Sprites.GFuzil,    bala = Sprites.Bala,  som = Sfx.Fuzil },
                new Arma { nome = "Bazuca",          dano = 80, cadencia = 1.3f, alcance = 9f,   velBala = 11f,
                           raioExp = 2.4f,              sprite = Sprites.GBazuca,   bala = Sprites.Foguete, som = Sfx.Bazuca },
            };

            Especiais = new[]
            {
                // Arma biologica: sprays de veneno com grande alcance e area. Nao causa dano direto:
                // quem for atingido por UMA rajada morre em 1,5 s (a nao ser que seja resistente).
                new Arma { nome = "Arma Biologica", dano = 0, cadencia = 1.5f, alcance = 12f, velBala = 12f, imprecisao = 3f,
                           efeito = EfeitoArma.Veneno, perfuracao = 999,
                           raioIni = 0.5f, raioFim = 1.5f, escalaIni = 0.5f, escalaFim = 1.5f, some = true,
                           sprite = Sprites.GBio, bala = Sprites.Spray, som = Sfx.Spray, duracao = 12f },

                // Lanca-chamas: curto alcance, atravessa tudo e incendeia (dano ao longo do tempo)
                new Arma { nome = "Lanca-Chamas", dano = 4, cadencia = 14f, alcance = 4.2f, velBala = 9f, imprecisao = 12f,
                           efeito = EfeitoArma.Fogo, perfuracao = 999,
                           raioIni = 0.25f, raioFim = 0.7f, escalaIni = 0.7f, escalaFim = 2.2f, some = true,
                           sprite = Sprites.GChama, bala = Sprites.Chama, som = Sfx.Chama, duracao = 10f },

                // Arma eletrica: raio instantaneo que salta entre pragas proximas e atordoa
                new Arma { nome = "Arma Eletrica", dano = 14, cadencia = 3.5f, alcance = 7f, velBala = 1f,
                           raio = true, saltos = 4, raioSalto = 3.2f, atordoa = 0.25f,
                           sprite = Sprites.GRaio, som = Sfx.Raio, duracao = 12f },
            };
        }

        public static string Resumo(Arma a)
        {
            return "Dano " + a.dano + (a.projeteis > 1 ? " x" + a.projeteis : "")
                 + "  |  " + a.cadencia + " tiros/s"
                 + (a.raioExp > 0 ? "  |  Explosiva" : "")
                 + (a.perfuracao > 0 ? "  |  Perfura" : "");
        }
    }

    // =========================================================
    //  EXPLOSAO (bazuca do jogador e bombardeiro inimigo)
    // =========================================================
    public class Explosion : MonoBehaviour
    {
        float t, raio;
        SpriteRenderer sr;

        static void Visual(Vector2 pos, float raio)
        {
            var go = new GameObject("Explosao");
            go.transform.position = pos;
            go.transform.localScale = Vector3.one * raio * 0.4f;
            var e = go.AddComponent<Explosion>();
            e.raio = raio;
            e.sr = go.AddComponent<SpriteRenderer>();
            e.sr.sprite = Sprites.Explosao;
            e.sr.sortingOrder = 9;

            float f = Mathf.Max(0.6f, raio / 2.4f);
            Particulas.Emitir(pos, new Color(1f, 0.55f, 0.1f), 22, 7f * f, 0.55f, 0.22f);
            Particulas.Emitir(pos, new Color(1f, 0.9f, 0.4f), 12, 5f * f, 0.4f, 0.16f);
            Particulas.Emitir(pos, new Color(0.25f, 0.22f, 0.25f), 10, 3f * f, 0.8f, 0.26f, 1.5f);
            Som.Tocar(Sfx.Explosao);
            GameManager.I.Tremer(0.4f);
        }

        // explosao do jogador: fere as pragas
        public static void Criar(Vector2 pos, float raio, float dano)
        {
            Visual(pos, raio);
            foreach (var p in Pest.Todas)
            {
                if (!p.Ativa) continue;
                float r = raio + p.Raio;
                if (((Vector2)p.transform.position - pos).sqrMagnitude < r * r) p.Acertar(dano);
            }
        }

        // explosao de inimigo: fere o jogador e tambem as outras pragas por perto
        public static void CriarInimiga(Vector2 pos, float raio, float danoJogador, float danoPragas)
        {
            Visual(pos, raio);
            foreach (var p in Pest.Todas)
            {
                if (!p.Ativa) continue;
                float r = raio + p.Raio;
                if (((Vector2)p.transform.position - pos).sqrMagnitude < r * r) p.Acertar(danoPragas);
            }
            var j = GameManager.I.jogador;
            float rj = raio + 0.3f;
            if (j != null && ((Vector2)j.transform.position - pos).sqrMagnitude < rj * rj) j.Ferir(danoJogador);
        }

        void Update()
        {
            t += Time.deltaTime;
            float k = t / 0.3f;
            if (k >= 1f) { Destroy(gameObject); return; }
            transform.localScale = Vector3.one * raio * Mathf.Lerp(0.4f, 1f, k);
            sr.color = new Color(1f, 1f, 1f, 1f - k * k);
        }
    }

    // =========================================================
    //  RAIO (arma eletrica): acerta na hora e salta entre pragas
    // =========================================================
    public class EfeitoRaio : MonoBehaviour
    {
        float t;
        SpriteRenderer[] segs;

        public static void Criar(List<Vector2> pontos)
        {
            var go = new GameObject("Raio");
            var lista = new List<SpriteRenderer>();
            for (int i = 0; i < pontos.Count - 1; i++)
            {
                Vector2 a = pontos[i], b = pontos[i + 1];
                Vector2 d = b - a;
                float comp = d.magnitude;
                if (comp < 0.05f) continue;
                int partes = Mathf.Max(2, Mathf.CeilToInt(comp / 0.6f));
                Vector2 normal = new Vector2(-d.y, d.x) / comp;
                Vector2 ant = a;
                for (int k = 1; k <= partes; k++)
                {
                    Vector2 prox = Vector2.Lerp(a, b, (float)k / partes);
                    if (k < partes) prox += normal * Random.Range(-0.25f, 0.25f);   // zigue-zague
                    lista.Add(Segmento(go.transform, ant, prox));
                    ant = prox;
                }
            }
            var ef = go.AddComponent<EfeitoRaio>();
            ef.segs = lista.ToArray();
        }

        static SpriteRenderer Segmento(Transform pai, Vector2 a, Vector2 b)
        {
            var g = new GameObject("seg");
            g.transform.SetParent(pai, false);
            Vector2 d = b - a;
            g.transform.position = (a + b) / 2f;
            g.transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg);
            g.transform.localScale = new Vector3(d.magnitude + 0.05f, 0.09f, 1f);
            var sr = g.AddComponent<SpriteRenderer>();
            sr.sprite = Sprites.Pixel;
            sr.sortingOrder = 9;
            return sr;
        }

        void Update()
        {
            t += Time.deltaTime;
            if (t >= 0.14f) { Destroy(gameObject); return; }
            float a = 1f - t / 0.14f;
            bool alt = ((int)(Time.time * 40f) % 2) == 0;
            Color c = alt ? new Color(0.7f, 0.95f, 1f, a) : new Color(1f, 1f, 1f, a);
            for (int i = 0; i < segs.Length; i++) segs[i].color = c;
        }
    }

    public static class Raios
    {
        public static void Disparar(Vector2 boca, Pest primeiro, float dano, int saltos, float raioSalto, float atordoa)
        {
            var pontos = new List<Vector2>();
            pontos.Add(boca);
            var acertados = new HashSet<Pest>();
            Pest atual = primeiro;
            float d = dano;

            for (int i = 0; i <= saltos && atual != null; i++)
            {
                acertados.Add(atual);
                Vector2 posAtual = atual.transform.position;
                pontos.Add(posAtual);
                atual.Acertar(d);
                atual.Atordoar(atordoa);
                d *= 0.8f;   // cada salto causa 20% menos dano

                Pest prox = null;
                float melhor = raioSalto * raioSalto;
                foreach (var p in Pest.Todas)
                {
                    if (!p.Ativa || acertados.Contains(p)) continue;
                    float dd = ((Vector2)p.transform.position - posAtual).sqrMagnitude;
                    if (dd < melhor) { melhor = dd; prox = p; }
                }
                atual = prox;
            }
            EfeitoRaio.Criar(pontos);
        }
    }

    // =========================================================
    //  JOGADOR
    // =========================================================
    public class Player : MonoBehaviour
    {
        // dano / cadencia / alcance sao MULTIPLICADORES sobre a arma atual (1 = normal)
        // projeteis / perfuracao sao BONUS somados a arma atual
        public float vida = 100, vidaMax = 100, vel = 5f, dano = 1f, cadencia = 1f, alcance = 1f, ima = 2.5f;
        public int projeteis = 0, perfuracao = 0;
        public int nivelArma = 0;
        public float reducao, regen, parado;   // reducao de dano (0..0.6), vida/s, segundos parado

        // powerups
        public Arma especial;
        public float especialT, escudoT;

        public Arma ArmaAtual { get { return (especial != null && especialT > 0f) ? especial : Armas.Lista[nivelArma]; } }

        Vector2 ancora;
        float tiro, invul, anim, recuo;
        Vector2 mira = Vector2.right;
        SpriteRenderer sr, armaSr, escudoSr;

        void Awake()
        {
            sr = gameObject.AddComponent<SpriteRenderer>();
            sr.sprite = Sprites.Fazendeiro;
            sr.sortingOrder = 10;

            var g = new GameObject("Arma");
            g.transform.SetParent(transform, false);
            armaSr = g.AddComponent<SpriteRenderer>();
            armaSr.sortingOrder = 11;

            var e = new GameObject("Escudo");
            e.transform.SetParent(transform, false);
            escudoSr = e.AddComponent<SpriteRenderer>();
            escudoSr.sprite = Sprites.Escudo;
            escudoSr.sortingOrder = 12;
            e.transform.localScale = Vector3.one * 0.85f;
            escudoSr.enabled = false;
        }

        void Update()
        {
            var gm = GameManager.I;
            if (gm.estado != Estado.Jogando) return;
            float dt = Time.deltaTime;

            // ----- movimento -----
            Vector2 d = Entrada.Mover();
            Vector3 p = transform.position + (Vector3)(d * vel * dt);
            p.x = Mathf.Clamp(p.x, -GameManager.MetadeW + 1f, GameManager.MetadeW - 1f);
            p.y = Mathf.Clamp(p.y, -GameManager.MetadeH + 1f, GameManager.MetadeH - 1f);
            transform.position = p;

            // detecta jogador "acampando" (parado numa area de ~2 unidades)
            if (((Vector2)p - ancora).sqrMagnitude > 4f) { ancora = p; parado = 0f; }
            else parado += dt;

            if (regen > 0f) vida = Mathf.Min(vidaMax, vida + regen * dt);

            // ----- temporizadores dos powerups -----
            if (especialT > 0f)
            {
                especialT -= dt;
                if (especialT <= 0f)
                {
                    especial = null;
                    Flutuantes.Criar((Vector2)transform.position + new Vector2(0f, 0.9f), "ARMA NORMAL", Color.white, 1f, 1f);
                }
            }
            if (escudoT > 0f) escudoT -= dt;
            AtualizarEscudo();

            // ----- mira -----
            Pest alvo = AlvoMaisProximo();
            if (alvo != null) mira = ((Vector2)alvo.transform.position - (Vector2)transform.position).normalized;
            else if (d.x != 0) mira = new Vector2(Mathf.Sign(d.x), 0f);
            sr.flipX = mira.x < 0;

            bool andando = d.sqrMagnitude > 0;
            if (andando) anim += dt * 14f;
            transform.localScale = new Vector3(1f, andando ? 1f + Mathf.Sin(anim) * 0.06f : 1f, 1f);

            invul -= dt;
            bool piscando = invul > 0 && ((int)(Time.time * 20) % 2 == 0);
            sr.color = piscando ? new Color(1f, 0.4f, 0.4f) : Color.white;

            AtualizarArma();

            tiro -= dt;
            if (tiro <= 0f && alvo != null) Atirar(alvo);
        }

        void AtualizarEscudo()
        {
            bool ativo = escudoT > 0f;
            escudoSr.enabled = ativo && (escudoT > 2f || ((int)(Time.time * 10) % 2 == 0));
            if (ativo) escudoSr.transform.localScale = Vector3.one * (0.85f + Mathf.Sin(Time.time * 6f) * 0.04f);
        }

        Pest AlvoMaisProximo()
        {
            Pest alvo = null;
            float melhor = ArmaAtual.alcance * alcance;
            melhor *= melhor;
            foreach (var pr in Pest.Todas)
            {
                if (!pr.Ativa) continue;
                float dd = (pr.transform.position - transform.position).sqrMagnitude;
                if (dd < melhor) { melhor = dd; alvo = pr; }
            }
            return alvo;
        }

        void AtualizarArma()
        {
            recuo = Mathf.MoveTowards(recuo, 0f, Time.deltaTime * 1.2f);
            float ang = Mathf.Atan2(mira.y, mira.x) * Mathf.Rad2Deg;
            armaSr.sprite = ArmaAtual.sprite;
            armaSr.transform.localPosition = (Vector3)(mira * (0.4f - recuo)) + new Vector3(0f, -0.1f, 0f);
            armaSr.transform.localRotation = Quaternion.Euler(0f, 0f, ang);
            armaSr.flipY = mira.x < 0;
            armaSr.color = sr.color;
        }

        void Atirar(Pest alvo)
        {
            var a = ArmaAtual;
            tiro = 1f / (a.cadencia * cadencia);
            float ang = Mathf.Atan2(mira.y, mira.x) * Mathf.Rad2Deg;
            Vector2 boca = (Vector2)transform.position + mira * 0.7f + new Vector2(0f, -0.1f);
            recuo = a.raio ? 0.06f : 0.12f;
            Som.Tocar(a.som, a.som == Sfx.Chama ? 0.5f : 0.8f);

            if (a.raio)
            {
                // arma eletrica: o bonus de "projeteis" vira saltos extras
                Raios.Disparar(boca, alvo, a.dano * dano, a.saltos + projeteis, a.raioSalto, a.atordoa);
                return;
            }

            int n = a.projeteis + projeteis;
            float passo = n > 1 ? (a.leque > 0 ? a.leque / (n - 1) : 12f) : 0f;
            for (int i = 0; i < n; i++)
            {
                float rad = (ang + (i - (n - 1) / 2f) * passo + Random.Range(-a.imprecisao, a.imprecisao)) * Mathf.Deg2Rad;
                Bullet.Criar(boca, new Vector2(Mathf.Cos(rad), Mathf.Sin(rad)),
                             a.dano * dano, a.alcance * alcance, a.perfuracao + perfuracao, a);
            }
        }

        public void DarEspecial(Arma a)
        {
            especial = a;
            especialT = a.duracao;
            tiro = 0f;
        }

        public void Curar(float qtd)
        {
            float antes = vida;
            vida = Mathf.Min(vidaMax, vida + qtd);
            int ganho = Mathf.RoundToInt(vida - antes);
            if (ganho > 0)
                Flutuantes.Criar((Vector2)transform.position + new Vector2(0f, 0.8f), "+" + ganho, new Color(0.4f, 1f, 0.4f), 1.2f, 0.9f);
        }

        public void Ferir(float d)
        {
            if (invul > 0) return;
            Vector2 pos = transform.position;

            if (escudoT > 0f)
            {
                invul = 0.15f;
                Som.Tocar(Sfx.Bloqueio, 0.8f);
                Flutuantes.Criar(pos + new Vector2(0f, 0.8f), "BLOQUEOU", new Color(0.5f, 0.9f, 1f), 0.9f, 0.6f);
                Particulas.Emitir(pos, new Color(0.5f, 0.9f, 1f), 6, 4f, 0.3f, 0.12f);
                return;
            }

            float recebido = d * (1f - reducao);
            vida -= recebido;
            invul = 0.6f;
            Som.Tocar(Sfx.Dano);
            GameManager.I.Tremer(0.3f);
            Flutuantes.Criar(pos + new Vector2(0f, 0.8f), "-" + Mathf.CeilToInt(recebido), new Color(1f, 0.35f, 0.35f), 1.2f, 0.8f);
            Particulas.Emitir(pos, new Color(0.9f, 0.2f, 0.2f), 8, 5f, 0.4f, 0.14f);
        }
    }

    // =========================================================
    //  PROJETIL DO JOGADOR
    // =========================================================
    public class Bullet : MonoBehaviour
    {
        public static readonly List<Bullet> Todas = new List<Bullet>();
        Vector2 dir;
        float dano, vida, vidaTotal, vel, raioExp, partT;
        int perf;
        Arma arma;
        SpriteRenderer sr;
        readonly HashSet<Pest> acertados = new HashSet<Pest>();

        public static void Criar(Vector2 pos, Vector2 dir, float dano, float alcance, int perf, Arma a)
        {
            var go = new GameObject("Projetil");
            go.transform.position = pos;
            go.transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg);
            go.transform.localScale = Vector3.one * a.escalaIni;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = a.bala;
            sr.sortingOrder = 8;
            var b = go.AddComponent<Bullet>();
            b.sr = sr;
            b.arma = a;
            b.dir = dir;
            b.dano = dano;
            b.perf = perf;
            b.vel = a.velBala;
            b.raioExp = a.raioExp;
            b.vida = b.vidaTotal = alcance / a.velBala + 0.05f;
        }

        void Awake() { Todas.Add(this); }
        void OnDestroy() { Todas.Remove(this); }

        void Update()
        {
            if (GameManager.I.estado != Estado.Jogando) return;
            float dt = Time.deltaTime;

            transform.position += (Vector3)(dir * vel * dt);
            vida -= dt;
            float prog = Mathf.Clamp01(1f - vida / vidaTotal);

            if (vida <= 0f)
            {
                if (raioExp > 0f) Explosion.Criar(transform.position, raioExp, dano);
                Destroy(gameObject);
                return;
            }

            // projeteis que crescem (spray, chamas) e somem aos poucos
            float raioHit = Mathf.Lerp(arma.raioIni, arma.raioFim, prog);
            transform.localScale = Vector3.one * Mathf.Lerp(arma.escalaIni, arma.escalaFim, prog);
            if (arma.some) sr.color = new Color(1f, 1f, 1f, Mathf.Clamp01((1f - prog) * 2f));

            if (arma.efeito != EfeitoArma.Nenhum)
            {
                partT -= dt;
                if (partT <= 0f)
                {
                    partT = 0.04f;
                    Vector2 pp = (Vector2)transform.position + Random.insideUnitCircle * raioHit * 0.6f;
                    if (arma.efeito == EfeitoArma.Veneno) Particulas.Emitir(pp, new Color(0.55f, 1f, 0.4f), 1, 0.8f, 0.5f, 0.14f, 1f);
                    else Particulas.Emitir(pp, new Color(1f, 0.6f, 0.15f), 1, 1.2f, 0.35f, 0.12f, 1f);
                }
            }

            foreach (var p in Pest.Todas)
            {
                if (!p.Ativa || acertados.Contains(p)) continue;
                float r = p.Raio + raioHit;
                if (((Vector2)p.transform.position - (Vector2)transform.position).sqrMagnitude >= r * r) continue;

                if (raioExp > 0f)
                {
                    Explosion.Criar(transform.position, raioExp, dano);
                    Destroy(gameObject);
                    return;
                }

                switch (arma.efeito)
                {
                    case EfeitoArma.Veneno:
                        p.Envenenar(1.5f);
                        break;
                    case EfeitoArma.Fogo:
                        p.Acertar(dano);
                        p.Queimar(dano * 1.5f, 2.5f);
                        break;
                    default:
                        p.Acertar(dano);
                        break;
                }

                acertados.Add(p);
                if (perf <= 0) { Destroy(gameObject); return; }
                perf--;
            }
        }
    }

    // =========================================================
    //  ESPINHO (projetil das pragas)
    // =========================================================
    public class Espinho : MonoBehaviour
    {
        public static readonly List<Espinho> Todos = new List<Espinho>();
        Vector2 dir;
        float dano, vel, vida = 4f, escala = 1f;

        public static void Criar(Vector2 pos, Vector2 dir, float dano, float vel, float escala = 1f)
        {
            var go = new GameObject("Espinho");
            go.transform.position = pos;
            go.transform.localScale = Vector3.one * escala;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = Sprites.Espinho;
            sr.sortingOrder = 7;
            var e = go.AddComponent<Espinho>();
            e.dir = dir;
            e.dano = dano;
            e.vel = vel;
            e.escala = escala;
        }

        void Awake() { Todos.Add(this); }
        void OnDestroy() { Todos.Remove(this); }

        void Update()
        {
            var gm = GameManager.I;
            if (gm.estado != Estado.Jogando) return;
            transform.position += (Vector3)(dir * vel * Time.deltaTime);
            transform.Rotate(0f, 0f, 360f * Time.deltaTime);
            vida -= Time.deltaTime;
            if (vida <= 0f) { Destroy(gameObject); return; }

            float r = 0.4f * escala;
            if (((Vector2)gm.jogador.transform.position - (Vector2)transform.position).sqrMagnitude < r * r)
            {
                gm.jogador.Ferir(dano);
                Destroy(gameObject);
            }
        }
    }

    // =========================================================
    //  PRAGA
    // =========================================================
    public class Pest : MonoBehaviour
    {
        public static readonly List<Pest> Todas = new List<Pest>();
        public static Pest Chefe;
        public static bool ChefeVivo { get { return Chefe != null && Chefe.Ativa; } }

        public bool Ativa { get { return !morta; } }
        public bool EhChefe { get { return t.comp == Comp.Chefe; } }
        public float Raio { get { return 0.45f * t.escala; } }
        public float VidaPct { get { return Mathf.Clamp01(vida / vidaMax); } }
        public string Nome { get { return t.nome; } }

        TipoPraga t;
        float vida, vidaMax, mult, danoMult = 1f, velMult = 1f;
        float flash, tempo, nasc = 0.4f, cdTiro, cdInvocar, estadoT, lado = 1f;
        int estado;
        Vector2 dirInv;
        bool morta;
        SpriteRenderer sr;

        // status: veneno (arma biologica), fogo (lanca-chamas), atordoamento (arma eletrica)
        float venenoT, venenoDps, queimaT, queimaDps, stunT, visualT, proxImune;
        // numeros de dano
        float danoAcum, proxNumero;
        // bombardeiro: tempo restante do pavio (> 0 = aceso)
        float pavio;
        // barra de vida
        Transform barraFundo, barraFill;
        SpriteRenderer barraFundoSr, barraFillSr;

        public static Pest Criar(int tipo, Vector2 pos, float mult)
        {
            var tp = Tipos.Lista[tipo];
            var go = new GameObject(tp.nome);
            go.transform.position = pos;
            var p = go.AddComponent<Pest>();
            p.t = tp;
            p.mult = mult;
            p.vida = p.vidaMax = tp.vida * mult;
            p.danoMult = GameManager.I.DanoMult();
            p.velMult = GameManager.I.VelMult();
            p.sr.sprite = tp.sprite;
            p.cdTiro = Random.Range(1f, 2.5f);
            p.cdInvocar = 5f;
            p.estadoT = Random.Range(1f, 2f);
            p.lado = Random.value < 0.5f ? 1f : -1f;
            go.transform.localScale = Vector3.zero;
            if (tp.comp == Comp.Chefe) Chefe = p;
            return p;
        }

        void Awake()
        {
            sr = gameObject.AddComponent<SpriteRenderer>();
            sr.sortingOrder = 5;
            Todas.Add(this);
        }

        void OnDestroy()
        {
            Todas.Remove(this);
            if (Chefe == this) Chefe = null;
            if (barraFundo != null) Destroy(barraFundo.gameObject);
            if (barraFill != null) Destroy(barraFill.gameObject);
        }

        // ---------------------------------------------------------
        void Update()
        {
            var gm = GameManager.I;
            if (gm.estado != Estado.Jogando || morta) return;
            float dt = Time.deltaTime;
            tempo += dt;

            if (!ProcessarStatus(dt)) return;   // morreu de veneno ou fogo

            // animacao de sair da terra
            if (nasc > 0f)
            {
                nasc -= dt;
                transform.localScale = Vector3.one * t.escala * Mathf.Clamp01(1f - nasc / 0.4f);
                return;
            }

            Vector2 pos = transform.position;
            Vector2 para = (Vector2)gm.jogador.transform.position - pos;
            float dist = para.magnitude;
            Vector2 dir = dist > 0.001f ? para / dist : Vector2.zero;
            float v = t.vel * velMult;
            float dano = t.dano * danoMult;
            Vector2 mov = Vector2.zero;
            bool atordoada = stunT > 0f;

            if (!atordoada)
            {
                switch (t.comp)
                {
                    case Comp.Salta:
                        mov = dir * v * Mathf.Max(0f, Mathf.Sin(tempo * 6f)) * 2f;
                        break;

                    case Comp.Atirador:
                        // mantem distancia, circula e cospe espinhos
                        if (dist > 6.5f) mov = dir * v;
                        else if (dist < 4.5f) mov = -dir * v * 0.8f;
                        else mov = new Vector2(-dir.y, dir.x) * lado * v * 0.5f;
                        cdTiro -= dt;
                        if (cdTiro <= 0f && dist < 11f)
                        {
                            cdTiro = 2.2f;
                            Espinho.Criar(pos, dir, dano, 6f);
                            Som.Tocar(Sfx.Espinho, 0.5f);
                        }
                        break;

                    case Comp.Investida:
                        // 0 = persegue | 1 = treme e mira | 2 = investida | 3 = cansado
                        estadoT -= dt;
                        if (estado == 0)
                        {
                            mov = dir * v;
                            if (estadoT <= 0f && dist < 7f)
                            {
                                estado = 1;
                                estadoT = 0.7f;
                                Som.Tocar(Sfx.Alerta, 0.6f);
                            }
                        }
                        else if (estado == 1)
                        {
                            dirInv = dir;
                            if (estadoT <= 0f) { estado = 2; estadoT = 0.6f; }
                        }
                        else if (estado == 2)
                        {
                            mov = dirInv * 10f;
                            if (estadoT <= 0f) { estado = 3; estadoT = 0.9f; }
                        }
                        else if (estadoT <= 0f)
                        {
                            estado = 0;
                            estadoT = Random.Range(1.2f, 2.2f);
                        }
                        break;

                    case Comp.Explosivo:
                        // estilo Creeper: corre ate o jogador, acende o pavio quando chega muito perto e explode
                        if (pavio > 0f)
                        {
                            pavio -= dt;
                            if (dist > 3.6f) pavio = 0f;                 // jogador fugiu: o pavio apaga
                            else if (pavio <= 0f) { Explodir(); return; }
                        }
                        else
                        {
                            mov = dir * v;
                            if (dist < 1.7f)
                            {
                                pavio = 1.2f;
                                Som.Tocar(Sfx.Pavio, 0.7f);
                            }
                        }
                        break;

                    case Comp.Chefe:
                        mov = dir * v;
                        float pct = VidaPct;
                        cdTiro -= dt;
                        if (cdTiro <= 0f)
                        {
                            cdTiro = pct < 0.5f ? 2.2f : 3.2f;
                            int n = pct < 0.5f ? 18 : 12;
                            float off = Random.value * 360f;
                            for (int k = 0; k < n; k++)
                            {
                                float a = (off + k * 360f / n) * Mathf.Deg2Rad;
                                Espinho.Criar(pos, new Vector2(Mathf.Cos(a), Mathf.Sin(a)), dano * 0.6f, 5f, 1.4f);
                            }
                            Som.Tocar(Sfx.Espinho, 0.9f);
                            gm.Tremer(0.2f);
                        }
                        cdInvocar -= dt;
                        if (cdInvocar <= 0f)
                        {
                            cdInvocar = pct < 0.5f ? 6f : 9f;
                            gm.InvocarAoRedor(pct < 0.5f ? 8 : 5, 4.5f);
                            Som.Tocar(Sfx.Alerta, 0.9f);
                        }
                        break;

                    default:
                        mov = dir * v;
                        break;
                }
            }

            pos += mov * dt;

            // separacao entre pragas (o chefe nao e empurrado)
            if (!EhChefe)
            {
                foreach (var o in Todas)
                {
                    if (o == this || o.morta) continue;
                    Vector2 af = pos - (Vector2)o.transform.position;
                    float d2 = af.sqrMagnitude;
                    if (d2 < 0.35f && d2 > 0.0001f) pos += af.normalized * dt * 1.5f;
                }
            }

            pos.x = Mathf.Clamp(pos.x, -GameManager.MetadeW + 0.8f, GameManager.MetadeW - 0.8f);
            pos.y = Mathf.Clamp(pos.y, -GameManager.MetadeH + 0.8f, GameManager.MetadeH - 0.8f);
            transform.position = pos;

            // ----- visual -----
            sr.flipX = t.olhaDireita ? dir.x < 0 : dir.x > 0;
            Vector3 esc = new Vector3(t.escala, t.escala * (1f + Mathf.Sin(tempo * 10f) * 0.08f), 1f);
            if (t.comp == Comp.Investida && estado == 1) esc.x *= 1f + Mathf.Sin(tempo * 60f) * 0.1f;
            if (t.comp == Comp.Explosivo && pavio > 0f) esc *= 1f + 0.3f * (1f - pavio / 1.2f);
            transform.localScale = esc;

            Color cor = Color.white;
            if (venenoT > 0f) cor = Color.Lerp(cor, new Color(0.5f, 1f, 0.4f), 0.6f);
            if (queimaT > 0f) cor = Color.Lerp(cor, new Color(1f, 0.55f, 0.25f), 0.5f);
            if (stunT > 0f) cor = Color.Lerp(cor, new Color(0.6f, 0.95f, 1f), 0.7f);
            if (t.comp == Comp.Investida && estado == 1) cor = new Color(1f, 0.9f, 0.3f);
            if (t.comp == Comp.Explosivo && pavio > 0f)
                cor = ((int)(tempo * 14f) % 2 == 0) ? Color.white : new Color(1f, 0.25f, 0.2f);
            if (flash > 0f) { flash -= dt; cor = new Color(1f, 0.35f, 0.35f); }
            sr.color = cor;

            // ----- dano de contato -----
            if (!atordoada && pavio <= 0f && dist < Raio + 0.3f) gm.jogador.Ferir(dano);

            AtualizarBarra();
        }

        // ---------------------------------------------------------
        //  STATUS (veneno, fogo, atordoamento)
        // ---------------------------------------------------------
        bool ProcessarStatus(float dt)
        {
            if (stunT > 0f) stunT -= dt;

            if (venenoT > 0f)
            {
                venenoT -= dt;
                AplicarDano(venenoDps * dt, new Color(0.45f, 1f, 0.35f), false);
                if (morta) return false;
                // sem resistencia: a morte e garantida quando o veneno termina
                if (venenoT <= 0f && t.resVeneno <= 0f) { vida = 0f; Morrer(); return false; }
            }

            if (queimaT > 0f)
            {
                queimaT -= dt;
                AplicarDano(queimaDps * dt, new Color(1f, 0.6f, 0.2f), false);
                if (morta) return false;
                if (queimaT <= 0f) queimaDps = 0f;
            }

            if (venenoT > 0f || queimaT > 0f)
            {
                visualT -= dt;
                if (visualT <= 0f)
                {
                    visualT = 0.12f;
                    Vector2 pos = transform.position;
                    if (venenoT > 0f) Particulas.Emitir(pos, new Color(0.45f, 1f, 0.35f), 1, 1.2f, 0.5f, 0.12f, 1f);
                    if (queimaT > 0f) Particulas.Emitir(pos + Vector2.up * 0.2f, new Color(1f, 0.6f, 0.15f), 1, 1.5f, 0.4f, 0.12f, 1f);
                }
            }
            return true;
        }

        // Veneno: dps calculado para tirar toda a vida (descontada a resistencia) em "dur" segundos
        public void Envenenar(float dur)
        {
            if (morta) return;
            float res = Mathf.Clamp01(t.resVeneno);
            Vector2 pos = transform.position;

            if (res >= 1f)
            {
                if (Time.time >= proxImune)
                {
                    Flutuantes.Criar(pos + new Vector2(0f, 0.6f * t.escala), "IMUNE", new Color(0.7f, 0.7f, 0.7f), 0.9f, 0.7f);
                    proxImune = Time.time + 0.6f;
                }
                return;
            }

            if (venenoT <= 0f)
            {
                venenoDps = vida * (1f - res) / dur;
                Flutuantes.Criar(pos + new Vector2(0f, 0.6f * t.escala), res > 0f ? "RESISTENTE" : "VENENO", new Color(0.5f, 1f, 0.4f), 0.9f, 0.8f);
            }
            venenoT = dur;
        }

        public void Queimar(float dps, float dur)
        {
            if (morta) return;
            if (queimaT <= 0f || dps > queimaDps) queimaDps = dps;
            queimaT = Mathf.Max(queimaT, dur);
        }

        public void Atordoar(float s)
        {
            if (morta || EhChefe) return;
            stunT = Mathf.Max(stunT, s);
        }

        // ---------------------------------------------------------
        //  DANO E MORTE
        // ---------------------------------------------------------
        public void Acertar(float d) { AplicarDano(d, Color.white, true); }

        void AplicarDano(float d, Color corNumero, bool comFlash)
        {
            if (morta || d <= 0f) return;
            vida -= d;
            if (comFlash) flash = 0.08f;

            // numeros de dano acumulados (no maximo 5 por segundo por praga)
            danoAcum += d;
            if (Time.time >= proxNumero && danoAcum >= 1f)
            {
                Flutuantes.Criar((Vector2)transform.position + new Vector2(0f, 0.55f * t.escala),
                                 Mathf.RoundToInt(danoAcum).ToString(), corNumero, EhChefe ? 1.3f : 1f, 0.7f);
                danoAcum = 0f;
                proxNumero = Time.time + 0.2f;
            }

            if (comFlash)
            {
                Particulas.Emitir(transform.position, t.cor, 2, 3f, 0.25f, 0.1f);
                Som.Tocar(Sfx.Acerto, 0.5f);
            }
            if (vida <= 0f) Morrer();
        }

        void Morrer()
        {
            if (morta) return;
            morta = true;
            var gm = GameManager.I;
            gm.abates++;
            Vector2 pos = transform.position;

            if (danoAcum >= 1f)
                Flutuantes.Criar(pos + new Vector2(0f, 0.55f * t.escala), Mathf.RoundToInt(danoAcum).ToString(), Color.white, EhChefe ? 1.3f : 1f, 0.7f);

            // efeitos de morte
            Particulas.Emitir(pos, t.cor, EhChefe ? 45 : 12, EhChefe ? 8f : 5f, 0.5f, EhChefe ? 0.28f : 0.18f);
            Particulas.Emitir(pos, new Color(0.2f, 0.15f, 0.2f), EhChefe ? 14 : 4, 2.5f, 0.7f, 0.16f, 2f);
            Som.Tocar(Sfx.Morte, 0.8f);

            // quanto mais alta a onda, menor a chance de cada semente cair
            float chance = Mathf.Max(0.4f, 1f - 0.02f * gm.onda);
            for (int i = 0; i < t.moedas; i++)
                if (EhChefe || Random.value < chance)
                    Coin.Criar(pos + Random.insideUnitCircle * (EhChefe ? 2f : 0.4f));

            // lesma se divide em duas (criadas no proximo frame, para nao mexer na lista durante a iteracao)
            if (t.comp == Comp.Divide)
            {
                gm.AgendarPraga(Tipos.LESMINHA, pos + new Vector2(-0.5f, 0f), mult);
                gm.AgendarPraga(Tipos.LESMINHA, pos + new Vector2(0.5f, 0f), mult);
            }

            if (EhChefe)
            {
                gm.jogador.Curar(gm.jogador.vidaMax * 0.3f);
                gm.Tremer(0.8f);
                Som.Tocar(Sfx.Explosao);
                gm.TentarPowerup(pos, 0f, true);
                gm.TentarPowerup(pos + new Vector2(1.2f, 0f), 0f, true);
            }
            else gm.TentarPowerup(pos, t.chancePowerup, false);

            Destroy(gameObject);
        }

        // Bombardeiro: explosao em area que fere o jogador e as pragas por perto
        void Explodir()
        {
            morta = true;
            Vector2 pos = transform.position;
            Explosion.CriarInimiga(pos, 2.4f, t.dano * danoMult * 3f, 25f * GameManager.I.HpMult());
            Destroy(gameObject);
        }

        // ---------------------------------------------------------
        //  BARRA DE VIDA (aparece depois do primeiro dano)
        // ---------------------------------------------------------
        void CriarBarra()
        {
            var f = new GameObject("BarraFundo");
            barraFundo = f.transform;
            barraFundoSr = f.AddComponent<SpriteRenderer>();
            barraFundoSr.sprite = Sprites.Pixel;
            barraFundoSr.sortingOrder = 15;
            barraFundoSr.color = new Color(0.08f, 0.04f, 0.1f, 0.9f);

            var g = new GameObject("BarraVida");
            barraFill = g.transform;
            barraFillSr = g.AddComponent<SpriteRenderer>();
            barraFillSr.sprite = Sprites.Pixel;
            barraFillSr.sortingOrder = 16;
        }

        void AtualizarBarra()
        {
            if (EhChefe) return;   // o chefe tem a barra grande no topo da tela
            bool mostrar = !morta && nasc <= 0f && vida < vidaMax - 0.01f;

            if (!mostrar)
            {
                if (barraFundo != null && barraFundo.gameObject.activeSelf)
                {
                    barraFundo.gameObject.SetActive(false);
                    barraFill.gameObject.SetActive(false);
                }
                return;
            }

            if (barraFundo == null) CriarBarra();
            if (!barraFundo.gameObject.activeSelf)
            {
                barraFundo.gameObject.SetActive(true);
                barraFill.gameObject.SetActive(true);
            }

            float larg = 0.55f + 0.25f * t.escala;
            Vector3 centro = transform.position + new Vector3(0f, 0.5f * t.escala + 0.22f, 0f);
            float pct = VidaPct;

            barraFundo.position = centro;
            barraFundo.localScale = new Vector3(larg + 0.08f, 0.16f, 1f);
            barraFill.position = centro + new Vector3(-larg * (1f - pct) / 2f, 0f, 0f);
            barraFill.localScale = new Vector3(Mathf.Max(0.001f, larg * pct), 0.09f, 1f);
            barraFillSr.color = pct > 0.5f
                ? Color.Lerp(new Color(1f, 0.85f, 0.2f), new Color(0.3f, 0.9f, 0.3f), (pct - 0.5f) * 2f)
                : Color.Lerp(new Color(0.95f, 0.2f, 0.2f), new Color(1f, 0.85f, 0.2f), pct * 2f);
        }
    }

    // =========================================================
    //  MONTINHO DE TERRA (aviso antes da praga sair do chao)
    // =========================================================
    public class Mound : MonoBehaviour
    {
        public static readonly List<Mound> Todos = new List<Mound>();
        int tipo;
        float mult, tempo = 0.9f, poeira;
        Vector3 basePos;

        public static void Criar(Vector2 pos, int tipo, float mult)
        {
            var go = new GameObject("Montinho");
            go.transform.position = pos;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = Sprites.Montinho;
            sr.sortingOrder = -5;
            var m = go.AddComponent<Mound>();
            m.tipo = tipo;
            m.mult = mult;
            m.basePos = pos;
        }

        void Awake() { Todos.Add(this); }
        void OnDestroy() { Todos.Remove(this); }

        void Update()
        {
            if (GameManager.I.estado != Estado.Jogando) return;
            tempo -= Time.deltaTime;
            transform.position = basePos + new Vector3(Mathf.Sin(Time.time * 45f) * 0.04f, 0, 0);

            poeira -= Time.deltaTime;
            if (poeira <= 0f)
            {
                poeira = 0.12f;
                Particulas.Emitir(basePos, new Color(0.45f, 0.3f, 0.17f), 1, 1.5f, 0.35f, 0.1f);
            }

            if (tempo <= 0f)
            {
                Particulas.Emitir(basePos, new Color(0.45f, 0.3f, 0.17f), 10, 3.5f, 0.45f, 0.16f);
                Pest.Criar(tipo, basePos, mult);
                Destroy(gameObject);
            }
        }
    }

    // =========================================================
    //  MOEDA (semente dourada)
    // =========================================================
    public class Coin : MonoBehaviour
    {
        public static readonly List<Coin> Todas = new List<Coin>();
        public static bool AtrairTudo;

        public static void Criar(Vector2 pos)
        {
            var go = new GameObject("Moeda");
            go.transform.position = pos;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = Sprites.Moeda;
            sr.sortingOrder = 2;
            go.AddComponent<Coin>();
        }

        void Awake() { Todas.Add(this); }
        void OnDestroy() { Todas.Remove(this); }

        void Update()
        {
            var gm = GameManager.I;
            if (gm.estado == Estado.FimDeJogo) return;
            var j = gm.jogador;
            Vector2 para = (Vector2)j.transform.position - (Vector2)transform.position;
            float dist = para.magnitude;

            transform.localScale = Vector3.one * (1f + Mathf.Sin(Time.time * 8f + transform.position.x) * 0.1f);

            if (AtrairTudo || dist < j.ima)
                transform.position += (Vector3)(para.normalized * (AtrairTudo ? 22f : 9f) * Time.deltaTime);

            if (dist < 0.4f)
            {
                gm.moedas++;
                Som.Tocar(Sfx.Moeda, 0.6f, 0.15f);
                Particulas.Emitir(transform.position, new Color(1f, 0.85f, 0.25f), 3, 2.5f, 0.3f, 0.1f);
                Destroy(gameObject);
            }
        }
    }

    // =========================================================
    //  POWERUPS (raros): arma, cura, escudo, ima e bonus
    // =========================================================
    public enum TipoPowerup { Arma, Cura, Escudo, Ima, Bonus }

    public class Powerup : MonoBehaviour
    {
        public static readonly List<Powerup> Todos = new List<Powerup>();

        TipoPowerup tipo;
        float vida = 14f, tempo, brilho;
        Vector2 basePos;
        SpriteRenderer sr;

        static Sprite Icone(TipoPowerup t)
        {
            switch (t)
            {
                case TipoPowerup.Arma: return Sprites.PwArma;
                case TipoPowerup.Cura: return Sprites.PwCura;
                case TipoPowerup.Escudo: return Sprites.PwEscudo;
                case TipoPowerup.Ima: return Sprites.PwIma;
                default: return Sprites.PwBonus;
            }
        }

        static Color Cor(TipoPowerup t)
        {
            switch (t)
            {
                case TipoPowerup.Arma: return new Color(1f, 0.6f, 0.15f);
                case TipoPowerup.Cura: return new Color(1f, 0.35f, 0.35f);
                case TipoPowerup.Escudo: return new Color(0.4f, 0.75f, 1f);
                case TipoPowerup.Ima: return new Color(0.85f, 0.85f, 0.95f);
                default: return new Color(1f, 0.85f, 0.25f);
            }
        }

        public static void Criar(Vector2 pos, TipoPowerup tipo)
        {
            pos.x = Mathf.Clamp(pos.x, -GameManager.MetadeW + 1.2f, GameManager.MetadeW - 1.2f);
            pos.y = Mathf.Clamp(pos.y, -GameManager.MetadeH + 1.2f, GameManager.MetadeH - 1.2f);
            var go = new GameObject("Powerup_" + tipo);
            go.transform.position = pos;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = Icone(tipo);
            sr.sortingOrder = 4;
            var p = go.AddComponent<Powerup>();
            p.tipo = tipo;
            p.basePos = pos;
            p.sr = sr;
            Particulas.Emitir(pos, Cor(tipo), 10, 4f, 0.4f, 0.14f);
        }

        void Awake() { Todos.Add(this); }
        void OnDestroy() { Todos.Remove(this); }

        void Update()
        {
            var gm = GameManager.I;
            if (gm.estado == Estado.FimDeJogo) return;
            float dt = Time.deltaTime;
            tempo += dt;

            // some sozinho depois de um tempo (so conta durante a onda)
            if (gm.estado == Estado.Jogando) vida -= dt;
            if (vida <= 0f) { Destroy(gameObject); return; }

            // ao fim da onda (ou com o powerup de ima) eles voam ate o jogador, como as sementes
            Vector2 jp = gm.jogador.transform.position;
            if (Coin.AtrairTudo) basePos = Vector2.MoveTowards(basePos, jp, 14f * dt);

            transform.position = basePos + new Vector2(0f, Mathf.Sin(tempo * 4f) * 0.1f);
            float pulso = 1f + Mathf.Sin(tempo * 6f) * 0.06f;
            transform.localScale = Vector3.one * pulso;
            sr.enabled = vida > 4f || ((int)(Time.time * 8f) % 2 == 0);   // pisca perto de sumir

            brilho -= dt;
            if (brilho <= 0f)
            {
                brilho = 0.35f;
                Particulas.Emitir(basePos, Cor(tipo), 1, 1.5f, 0.5f, 0.1f, 1f);
            }

            if ((jp - basePos).sqrMagnitude < 0.8f * 0.8f) Coletar();
        }

        void Coletar()
        {
            var gm = GameManager.I;
            var j = gm.jogador;
            Vector2 pos = basePos;
            Color cor = Cor(tipo);
            string txt;

            switch (tipo)
            {
                case TipoPowerup.Arma:
                    Arma a = Armas.Especiais[Random.Range(0, Armas.Especiais.Length)];
                    j.DarEspecial(a);
                    txt = a.nome.ToUpper();
                    Som.Tocar(Sfx.Powerup);
                    break;
                case TipoPowerup.Cura:
                    j.Curar(j.vidaMax * 0.35f);
                    txt = "CURA!";
                    Som.Tocar(Sfx.Cura);
                    break;
                case TipoPowerup.Escudo:
                    j.escudoT = 8f;
                    txt = "ESCUDO!";
                    Som.Tocar(Sfx.Escudo);
                    break;
                case TipoPowerup.Ima:
                    gm.imaTempo = 6f;
                    txt = "IMA!";
                    Som.Tocar(Sfx.Ima);
                    break;
                default:
                    gm.ChuvaDeSementes();
                    txt = "BONUS!";
                    Som.Tocar(Sfx.Bonus);
                    break;
            }

            Flutuantes.Criar(pos + new Vector2(0f, 0.6f), txt, cor, 1.3f, 1.1f);
            Particulas.Emitir(pos, cor, 16, 5.5f, 0.55f, 0.16f);
            Destroy(gameObject);
        }
    }

    // =========================================================
    //  GERENCIADOR DO JOGO (ondas, loja, interface)
    // =========================================================
    public class Upgrade
    {
        public string nome, desc;
        public int custo;
        public System.Action aplicar;
        public bool comprado;
        public bool arma;
    }

    public class GameManager : MonoBehaviour
    {
        public static GameManager I;
        public const float MetadeW = 13f, MetadeH = 7f;

        public Estado estado;
        public Player jogador;
        public int onda, moedas, abates;
        public float imaTempo;

        float tempo, spawn, cerco, punir, avisoChefe, trauma;
        int lojasSemArma, comprasFeitas, rerolls, killsSemPowerup;
        readonly List<Upgrade> opcoes = new List<Upgrade>();
        GUIStyle estilo;
        GameObject campoObj;
        Camera cam;

        class PedidoPraga { public int tipo; public Vector2 pos; public float mult; }
        readonly List<PedidoPraga> fila = new List<PedidoPraga>();

        // quais pragas nascem normalmente, a partir de qual onda e com qual peso
        static readonly int[]   tiposSpawn = { Tipos.LAGARTA, Tipos.GAFANHOTO, Tipos.VESPA, Tipos.BESOURO, Tipos.RATO, Tipos.BOMBARDEIRO, Tipos.LESMA };
        static readonly int[]   ondaMin    = { 1, 2, 3, 4, 5, 5, 6 };
        static readonly float[] pesoSpawn  = { 5f, 3f, 2.5f, 1.5f, 2f, 1.8f, 1.5f };

        // ----- dificuldade crescente -----
        public float HpMult()   { return Mathf.Pow(1.13f, onda - 1); }
        public float DanoMult() { return 1f + 0.04f * (onda - 1); }
        public float VelMult()  { return Mathf.Min(1.6f, 1f + 0.015f * (onda - 1)); }

        int CustoReroll { get { return 2 + 2 * rerolls + onda / 2; } }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            new GameObject("FazendaPragas").AddComponent<GameManager>();
        }

        void Awake()
        {
            I = this;
            ResetarEstaticos();
            Sprites.Init();
            Tipos.Init();
            Armas.Init();
            Som.Init(gameObject);
            ConfigurarCamera();

            campoObj = new GameObject("Campo");
            var sr = campoObj.AddComponent<SpriteRenderer>();
            sr.sprite = Sprites.Campo;
            sr.sortingOrder = -100;

            NovaPartida();
        }

        // garante estado limpo mesmo com "Enter Play Mode Options" (sem recarregar o dominio)
        void ResetarEstaticos()
        {
            Pest.Todas.Clear();
            Pest.Chefe = null;
            Coin.Todas.Clear();
            Coin.AtrairTudo = false;
            Bullet.Todas.Clear();
            Mound.Todos.Clear();
            Espinho.Todos.Clear();
            Powerup.Todos.Clear();
            Particulas.Resetar();
            Flutuantes.Limpar();
        }

        void ConfigurarCamera()
        {
            cam = Camera.main;
            if (cam == null)
            {
                var g = new GameObject("Main Camera");
                g.tag = "MainCamera";
                cam = g.AddComponent<Camera>();
            }
            cam.orthographic = true;
            cam.orthographicSize = 8f;
            cam.transform.position = new Vector3(0, 0, -10);
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.08f, 0.05f, 0.1f);
            if (cam.GetComponent<AudioListener>() == null) cam.gameObject.AddComponent<AudioListener>();
        }

        // ----- efeitos -----
        public void Tremer(float forca) { trauma = Mathf.Min(1f, trauma + forca); }

        void LateUpdate()
        {
            if (cam == null) return;
            if (trauma > 0f)
            {
                trauma = Mathf.Max(0f, trauma - Time.deltaTime * 1.8f);
                float f = trauma * trauma * 0.6f;
                cam.transform.position = new Vector3(Random.Range(-1f, 1f) * f, Random.Range(-1f, 1f) * f, -10f);
            }
            else cam.transform.position = new Vector3(0f, 0f, -10f);
        }

        public void AgendarPraga(int tipo, Vector2 pos, float mult)
        {
            var pedido = new PedidoPraga();
            pedido.tipo = tipo;
            pedido.pos = pos;
            pedido.mult = mult;
            fila.Add(pedido);
        }

        // ----- powerups -----
        TipoPowerup SortearPowerup()
        {
            float wArma = 18f, wCura = 28f, wEscudo = 18f, wIma = 18f, wBonus = 18f;
            if (jogador.vida < jogador.vidaMax * 0.6f) wCura *= 2f;   // mais cura quando voce precisa
            float r = Random.value * (wArma + wCura + wEscudo + wIma + wBonus);
            if ((r -= wArma) < 0f) return TipoPowerup.Arma;
            if ((r -= wCura) < 0f) return TipoPowerup.Cura;
            if ((r -= wEscudo) < 0f) return TipoPowerup.Escudo;
            if ((r -= wIma) < 0f) return TipoPowerup.Ima;
            return TipoPowerup.Bonus;
        }

        // chance baixa; cresce devagar a cada abate sem powerup (ate 2x depois de ~150 abates)
        public void TentarPowerup(Vector2 pos, float chance, bool garantido)
        {
            killsSemPowerup++;
            if (!garantido && Powerup.Todos.Count >= 3) return;
            float c = chance * (1f + killsSemPowerup / 150f);
            if (garantido || Random.value < c)
            {
                Powerup.Criar(pos, SortearPowerup());
                killsSemPowerup = 0;
            }
        }

        public void ChuvaDeSementes()
        {
            int n = Mathf.Min(40, 10 + onda / 2);
            Vector2 c = jogador.transform.position;
            for (int i = 0; i < n; i++) Coin.Criar(c + Random.insideUnitCircle * 1.6f);
        }

        // ----- fluxo -----
        void NovaPartida()
        {
            Limpar();
            onda = 1; moedas = 0; abates = 0; lojasSemArma = 0; comprasFeitas = 0; rerolls = 0;
            var go = new GameObject("Fazendeiro");
            jogador = go.AddComponent<Player>();
            IniciarOnda();
        }

        void Limpar()
        {
            if (jogador != null) Destroy(jogador.gameObject);
            foreach (var p in new List<Pest>(Pest.Todas)) Destroy(p.gameObject);
            foreach (var c in new List<Coin>(Coin.Todas)) Destroy(c.gameObject);
            foreach (var b in new List<Bullet>(Bullet.Todas)) Destroy(b.gameObject);
            foreach (var m in new List<Mound>(Mound.Todos)) Destroy(m.gameObject);
            foreach (var e in new List<Espinho>(Espinho.Todos)) Destroy(e.gameObject);
            foreach (var w in new List<Powerup>(Powerup.Todos)) Destroy(w.gameObject);
            Flutuantes.Limpar();
            fila.Clear();
            imaTempo = 0f;
            killsSemPowerup = 0;
            trauma = 0f;
            Coin.AtrairTudo = false;
        }

        void IniciarOnda()
        {
            estado = Estado.Jogando;
            tempo = Mathf.Min(60f, 20f + 2f * onda);
            spawn = 0.5f;
            cerco = 12f;
            punir = 0f;
            avisoChefe = 0f;
            fila.Clear();
            jogador.parado = 0f;
            Coin.AtrairTudo = false;
            Som.Tocar(Sfx.Onda);

            // chefe a cada 10 ondas
            if (onda % 10 == 0)
            {
                Pest.Criar(Tipos.TOUPEIRA, new Vector2(0f, MetadeH - 2.5f), HpMult());
                avisoChefe = 3f;
                Som.Tocar(Sfx.Chefe);
                Tremer(0.5f);
            }
        }

        void FimDaOnda()
        {
            foreach (var p in new List<Pest>(Pest.Todas)) Destroy(p.gameObject);
            foreach (var m in new List<Mound>(Mound.Todos)) Destroy(m.gameObject);
            foreach (var b in new List<Bullet>(Bullet.Todas)) Destroy(b.gameObject);
            foreach (var e in new List<Espinho>(Espinho.Todos)) Destroy(e.gameObject);
            Coin.AtrairTudo = true;
            rerolls = 0;

            estado = Estado.Loja;
            GerarLoja();
        }

        void Update()
        {
            float dt = Time.deltaTime;
            if (Entrada.AlternarCampo()) campoObj.SetActive(!campoObj.activeSelf);
            if (Entrada.Mudo()) Som.Mudo = !Som.Mudo;
            Flutuantes.Atualizar(dt);

            switch (estado)
            {
                case Estado.Jogando:
                    if (jogador.vida <= 0f)
                    {
                        estado = Estado.FimDeJogo;
                        Som.Tocar(Sfx.GameOver);
                        Tremer(0.5f);
                        break;
                    }

                    // pragas criadas durante a iteracao (ex.: lesma que se divide)
                    if (fila.Count > 0)
                    {
                        foreach (var f in fila) Pest.Criar(f.tipo, f.pos, f.mult);
                        fila.Clear();
                    }

                    // powerup de ima: todas as sementes (e powerups) voam ate o jogador
                    Coin.AtrairTudo = imaTempo > 0f;
                    if (imaTempo > 0f) imaTempo -= dt;

                    bool chefeVivo = Pest.ChefeVivo;
                    tempo -= dt;
                    if (tempo <= 0f)
                    {
                        if (chefeVivo) tempo = 0f;            // a onda so acaba quando o chefe morre
                        else { FimDaOnda(); break; }
                    }
                    if (avisoChefe > 0f) avisoChefe -= dt;

                    // pragas normais
                    spawn -= dt;
                    if (spawn <= 0f)
                    {
                        spawn = Mathf.Max(0.2f, 1.2f - 0.08f * onda) * (chefeVivo ? 1.8f : 1f);
                        int qtd = 1 + onda / 3;
                        for (int i = 0; i < qtd; i++) SpawnPraga();
                    }

                    // cerco: anel de montinhos em volta do jogador
                    if (onda >= 3 && !chefeVivo)
                    {
                        cerco -= dt;
                        if (cerco <= 0f) { cerco = 18f; InvocarAoRedor(Mathf.Min(14, 6 + onda / 3), 5.5f); }
                    }

                    // castigo por ficar parado: pragas nascem cada vez mais perto
                    if (jogador.parado > 4f)
                    {
                        punir -= dt;
                        if (punir <= 0f)
                        {
                            punir = Mathf.Max(0.5f, 1.5f - 0.1f * (jogador.parado - 4f));
                            if (PodeSpawn()) Mound.Criar(PosAoRedor(1.8f, 3.5f), EscolherTipo(), HpMult());
                        }
                    }
                    break;

                case Estado.Loja:
                    int e = Entrada.Escolha();
                    if (e > 0) Comprar(e - 1);
                    if (Entrada.Reiniciar())
                    {
                        if (moedas >= CustoReroll)
                        {
                            moedas -= CustoReroll;
                            rerolls++;
                            GerarLoja();
                            Som.Tocar(Sfx.Comprar, 0.7f);
                        }
                        else Som.Tocar(Sfx.Negado);
                    }
                    if (Entrada.Confirmar())
                    {
                        onda++;
                        jogador.vida = Mathf.Min(jogador.vidaMax, jogador.vida + jogador.vidaMax * 0.1f);
                        IniciarOnda();
                    }
                    break;

                default:
                    if (Entrada.Reiniciar()) NovaPartida();
                    break;
            }
        }

        // ----- spawn -----
        bool PodeSpawn() { return Pest.Todas.Count + Mound.Todos.Count < 70; }

        Vector2 Limitar(Vector2 p)
        {
            return new Vector2(Mathf.Clamp(p.x, -MetadeW + 1.5f, MetadeW - 1.5f),
                               Mathf.Clamp(p.y, -MetadeH + 1.5f, MetadeH - 1.5f));
        }

        Vector2 PosAoRedor(float minR, float maxR)
        {
            float a = Random.value * Mathf.PI * 2f;
            float r = Random.Range(minR, maxR);
            Vector2 c = jogador.transform.position;
            return Limitar(c + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r);
        }

        Vector2 PosDistante()
        {
            Vector2 pos = Vector2.zero;
            for (int i = 0; i < 10; i++)
            {
                pos = new Vector2(Random.Range(-MetadeW + 1.5f, MetadeW - 1.5f), Random.Range(-MetadeH + 1.5f, MetadeH - 1.5f));
                if (((Vector2)jogador.transform.position - pos).sqrMagnitude > 16f) break;
            }
            return pos;
        }

        int EscolherTipo()
        {
            float total = 0f;
            for (int i = 0; i < tiposSpawn.Length; i++) if (onda >= ondaMin[i]) total += pesoSpawn[i];
            float r = Random.value * total;
            for (int i = 0; i < tiposSpawn.Length; i++)
            {
                if (onda < ondaMin[i]) continue;
                r -= pesoSpawn[i];
                if (r <= 0f) return tiposSpawn[i];
            }
            return Tipos.LAGARTA;
        }

        void SpawnPraga()
        {
            if (!PodeSpawn()) return;
            // com o tempo, cada vez mais pragas nascem em volta do jogador (e nao so longe)
            float chanceAoRedor = Mathf.Min(0.7f, 0.25f + 0.03f * onda);
            Vector2 pos = Random.value < chanceAoRedor ? PosAoRedor(3.5f, 6f) : PosDistante();
            Mound.Criar(pos, EscolherTipo(), HpMult());
        }

        public void InvocarAoRedor(int n, float raio)
        {
            float off = Random.value * Mathf.PI * 2f;
            Vector2 c = jogador.transform.position;
            for (int i = 0; i < n; i++)
            {
                if (!PodeSpawn()) return;
                float a = off + i * Mathf.PI * 2f / n;
                Mound.Criar(Limitar(c + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * raio), EscolherTipo(), HpMult());
            }
        }

        // ----- loja -----
        Upgrade U(string nome, string desc, int custo, System.Action a)
        {
            return new Upgrade
            {
                nome = nome,
                desc = desc,
                custo = Mathf.RoundToInt(custo * (1f + 0.25f * onda) * (1f + 0.08f * comprasFeitas)),
                aplicar = a
            };
        }

        void GerarLoja()
        {
            var p = jogador;
            var todos = new List<Upgrade>
            {
                U("Municao Reforcada",   "+25% de dano",            6,  () => p.dano *= 1.25f),
                U("Botas de Borracha",   "+12% de velocidade",      5,  () => p.vel *= 1.12f),
                U("Gatilho Leve",        "+20% de cadencia",        6,  () => p.cadencia *= 1.2f),
                U("Mira Longa",          "+20% de alcance",         4,  () => p.alcance *= 1.2f),
                U("Projetil Extra",      "+1 projetil por tiro",    12, () => p.projeteis++),
                U("Municao Perfurante",  "Atravessa +1 praga",      9,  () => p.perfuracao++),
                U("Chapeu de Palha",     "+25 vida maxima e cura",  6,  () => { p.vidaMax += 25; p.vida += 25; }),
                U("Suco de Cana",        "Cura 40 de vida",         4,  () => p.vida = Mathf.Min(p.vidaMax, p.vida + 40)),
                U("Ima de Sementes",     "+50% raio de coleta",     4,  () => p.ima *= 1.5f),
                U("Colete de Palha",     "-12% de dano recebido",   18, () => p.reducao = Mathf.Min(0.6f, p.reducao + 0.12f)),
                U("Cha de Boldo",        "Regenera +0.7 vida/s",    20, () => p.regen += 0.7f),
                U("Banquete",            "Cura toda a vida",        30, () => p.vida = p.vidaMax),
                U("Pomar Blindado",      "+50 vida maxima e cura",  25, () => { p.vidaMax += 50; p.vida += 50; }),
            };
            for (int i = todos.Count - 1; i > 0; i--)
            {
                int j = Random.Range(0, i + 1);
                var tmp = todos[i]; todos[i] = todos[j]; todos[j] = tmp;
            }
            opcoes.Clear();
            for (int i = 0; i < 4; i++) opcoes.Add(todos[i]);

            // chance de aparecer a melhoria de arma (cresce a cada loja em que nao apareceu)
            if (p.nivelArma < Armas.Lista.Length - 1)
            {
                float chance = Mathf.Min(1f, 0.4f + 0.2f * lojasSemArma);
                if (Random.value < chance)
                {
                    var atual = Armas.Lista[p.nivelArma];
                    var prox = Armas.Lista[p.nivelArma + 1];
                    opcoes[Random.Range(0, opcoes.Count)] = new Upgrade
                    {
                        nome = "MELHORAR ARMA",
                        desc = atual.nome + " > " + prox.nome + "\n" + Armas.Resumo(prox),
                        custo = Armas.CustoUp[p.nivelArma],
                        arma = true,
                        aplicar = () => p.nivelArma++
                    };
                    lojasSemArma = 0;
                }
                else lojasSemArma++;
            }
        }

        void Comprar(int i)
        {
            if (i < 0 || i >= opcoes.Count) return;
            var u = opcoes[i];
            if (u.comprado || moedas < u.custo) { Som.Tocar(Sfx.Negado); return; }
            moedas -= u.custo;
            u.aplicar();
            u.comprado = true;
            if (!u.arma) comprasFeitas++;
            Som.Tocar(Sfx.Comprar);
        }

        // ----- interface -----
        void Retangulo(Rect r, Color c)
        {
            var old = GUI.color;
            GUI.color = c;
            GUI.DrawTexture(r, Texture2D.whiteTexture);
            GUI.color = old;
        }

        void Txt(Rect r, string s, TextAnchor a, Color c, int tam)
        {
            estilo.alignment = a;
            estilo.fontSize = tam;
            estilo.wordWrap = true;
            estilo.normal.textColor = new Color(0f, 0f, 0f, c.a);
            GUI.Label(new Rect(r.x + 2, r.y + 2, r.width, r.height), s, estilo);
            estilo.normal.textColor = c;
            GUI.Label(r, s, estilo);
        }

        void OnGUI()
        {
            if (jogador == null) return;
            if (estilo == null)
            {
                estilo = new GUIStyle(GUI.skin.label);
                estilo.fontStyle = FontStyle.Bold;
            }
            float s = Screen.height / 540f;
            int f = Mathf.RoundToInt(18 * s);
            float W = Screen.width, H = Screen.height;

            // barra de vida
            var barra = new Rect(12 * s, 12 * s, 240 * s, 24 * s);
            Retangulo(barra, new Color(0.1f, 0.05f, 0.1f, 0.9f));
            Retangulo(new Rect(barra.x + 3, barra.y + 3, (barra.width - 6) * Mathf.Clamp01(jogador.vida / jogador.vidaMax), barra.height - 6), new Color(0.85f, 0.2f, 0.25f));
            Txt(barra, Mathf.Max(0, Mathf.CeilToInt(jogador.vida)) + " / " + Mathf.CeilToInt(jogador.vidaMax), TextAnchor.MiddleCenter, Color.white, Mathf.RoundToInt(14 * s));

            // arma atual e efeitos ativos
            string armaTxt = "Arma: " + jogador.ArmaAtual.nome;
            if (jogador.especialT > 0f) armaTxt += "  (" + Mathf.CeilToInt(jogador.especialT) + "s)";
            Txt(new Rect(12 * s, 40 * s, 360 * s, 26 * s), armaTxt, TextAnchor.UpperLeft,
                jogador.especialT > 0f ? new Color(1f, 0.75f, 0.3f) : Color.white, Mathf.RoundToInt(15 * s));
            float yy = 64 * s;
            if (jogador.escudoT > 0f)
            {
                Txt(new Rect(12 * s, yy, 320 * s, 24 * s), "ESCUDO " + Mathf.CeilToInt(jogador.escudoT) + "s", TextAnchor.UpperLeft, new Color(0.5f, 0.9f, 1f), Mathf.RoundToInt(14 * s));
                yy += 22 * s;
            }
            if (imaTempo > 0f)
            {
                Txt(new Rect(12 * s, yy, 320 * s, 24 * s), "IMA " + Mathf.CeilToInt(imaTempo) + "s", TextAnchor.UpperLeft, new Color(0.9f, 0.9f, 1f), Mathf.RoundToInt(14 * s));
            }

            // onda e tempo
            string topo = estado == Estado.Jogando
                ? (tempo <= 0f && Pest.ChefeVivo ? "ONDA " + onda + "   DERROTE O CHEFE!" : "ONDA " + onda + "   " + Mathf.CeilToInt(Mathf.Max(0, tempo)) + "s")
                : "ONDA " + onda + " COMPLETA!";
            Txt(new Rect(0, 8 * s, W, 30 * s), topo, TextAnchor.UpperCenter, Color.white, f);

            // sementes
            Txt(new Rect(W - 260 * s, 10 * s, 250 * s, 30 * s), "Sementes: " + moedas, TextAnchor.UpperRight, new Color(1f, 0.85f, 0.25f), f);

            // som
            Txt(new Rect(W - 220 * s, H - 28 * s, 210 * s, 24 * s), "[M] Som: " + (Som.Mudo ? "OFF" : "ON"), TextAnchor.UpperRight,
                new Color(1f, 1f, 1f, 0.6f), Mathf.RoundToInt(12 * s));

            // barra do chefe
            if (estado == Estado.Jogando && Pest.ChefeVivo)
            {
                float bw = 420 * s;
                var br = new Rect((W - bw) / 2f, 44 * s, bw, 20 * s);
                Retangulo(br, new Color(0.1f, 0.05f, 0.1f, 0.9f));
                Retangulo(new Rect(br.x + 3, br.y + 3, (br.width - 6) * Pest.Chefe.VidaPct, br.height - 6), new Color(0.6f, 0.25f, 0.75f));
                Txt(new Rect(br.x, br.y + 22 * s, br.width, 24 * s), Pest.Chefe.Nome.ToUpper(), TextAnchor.UpperCenter, new Color(1f, 0.7f, 1f), Mathf.RoundToInt(14 * s));
            }
            if (estado == Estado.Jogando && avisoChefe > 0f)
                Txt(new Rect(0, H * 0.25f, W, 60 * s), "CUIDADO! CHEFE CHEGANDO!", TextAnchor.MiddleCenter, new Color(1f, 0.4f, 0.4f), Mathf.RoundToInt(34 * s));
            if (estado == Estado.Jogando && jogador.parado > 3f && ((int)(Time.time * 4) % 2 == 0))
                Txt(new Rect(0, H * 0.18f, W, 40 * s), "NAO FIQUE PARADO!", TextAnchor.MiddleCenter, new Color(1f, 0.6f, 0.2f), Mathf.RoundToInt(24 * s));

            // numeros flutuantes (dano, cura, avisos)
            if (Event.current.type == EventType.Repaint && cam != null)
            {
                foreach (var it in Flutuantes.Lista)
                {
                    Vector3 sp = cam.WorldToScreenPoint(it.pos);
                    float k = Mathf.Clamp01(it.t / it.dur);
                    var cor = new Color(it.cor.r, it.cor.g, it.cor.b, 1f - k * k);
                    int tam = Mathf.RoundToInt(16 * s * it.tam * (1f + (1f - k) * 0.3f));
                    Txt(new Rect(sp.x - 100f, Screen.height - sp.y - 20 * s, 200f, 40 * s), it.txt, TextAnchor.MiddleCenter, cor, tam);
                }
            }

            if (estado == Estado.Loja) DesenharLoja(s, f, W, H);

            if (estado == Estado.FimDeJogo || estado == Estado.Vitoria)
            {
                Retangulo(new Rect(0, 0, W, H), new Color(0, 0, 0, 0.7f));
                bool vit = estado == Estado.Vitoria;
                Txt(new Rect(0, H * 0.3f, W, 60 * s), vit ? "A FAZENDA ESTA SALVA!" : "AS PRAGAS VENCERAM...",
                    TextAnchor.MiddleCenter, vit ? new Color(0.5f, 1f, 0.5f) : new Color(1f, 0.4f, 0.4f), Mathf.RoundToInt(36 * s));
                Txt(new Rect(0, H * 0.45f, W, 40 * s), "Onda " + onda + "  |  Pragas eliminadas: " + abates,
                    TextAnchor.MiddleCenter, Color.white, f);
                Txt(new Rect(0, H * 0.55f, W, 40 * s), "Aperte R para jogar de novo", TextAnchor.MiddleCenter, Color.yellow, f);
            }
        }

        void DesenharLoja(float s, int f, float W, float H)
        {
            Retangulo(new Rect(0, 0, W, H), new Color(0, 0, 0, 0.65f));
            Txt(new Rect(0, H * 0.12f, W, 50 * s), "CELEIRO - LOJA", TextAnchor.MiddleCenter, new Color(1f, 0.85f, 0.25f), Mathf.RoundToInt(32 * s));

            float ch = 190 * s, gap = 20 * s;
            int nc = opcoes.Count;
            float cw = Mathf.Min(250 * s, (W - 60 * s - (nc - 1) * gap) / nc);
            float total = nc * cw + (nc - 1) * gap;
            float x0 = (W - total) / 2f, y0 = H * 0.28f;

            for (int i = 0; i < nc; i++)
            {
                var u = opcoes[i];
                var r = new Rect(x0 + i * (cw + gap), y0, cw, ch);
                bool pode = !u.comprado && moedas >= u.custo;
                Retangulo(new Rect(r.x - 3, r.y - 3, r.width + 6, r.height + 6), u.arma ? new Color(1f, 0.8f, 0.2f) : new Color(0.47f, 0.3f, 0.17f));
                Retangulo(r, u.comprado ? new Color(0.2f, 0.2f, 0.2f) : new Color(0.16f, 0.1f, 0.07f));

                Txt(new Rect(r.x + 10, r.y + 8 * s, r.width - 20, 26 * s), "[" + (i + 1) + "] " + u.nome, TextAnchor.UpperLeft, Color.white, Mathf.RoundToInt(16 * s));
                Txt(new Rect(r.x + 10, r.y + 60 * s, r.width - 20, 70 * s), u.desc, TextAnchor.UpperLeft, new Color(0.8f, 0.9f, 0.7f), Mathf.RoundToInt(15 * s));
                Txt(new Rect(r.x + 10, r.y + ch - 40 * s, r.width - 20, 30 * s),
                    u.comprado ? "COMPRADO" : u.custo + " sementes", TextAnchor.UpperLeft,
                    u.comprado ? Color.gray : (pode ? new Color(0.5f, 1f, 0.5f) : new Color(1f, 0.45f, 0.45f)), f);
            }

            Txt(new Rect(0, y0 + ch + 30 * s, W, 30 * s), "R = renovar loja (" + CustoReroll + " sementes)", TextAnchor.MiddleCenter, Color.white, f);
            Txt(new Rect(0, y0 + ch + 65 * s, W, 30 * s), "ESPACO = comecar proxima onda", TextAnchor.MiddleCenter, Color.yellow, f);
        }
    }
}
