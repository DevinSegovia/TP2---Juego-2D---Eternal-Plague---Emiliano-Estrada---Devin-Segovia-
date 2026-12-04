using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using Microsoft.Xna.Framework.Audio;
using Microsoft.Xna.Framework.Media;
using MonoGameLibrary.Graphics;
using MonoGameLibrary.Input;
using MonoGameLibrary;
using System.Collections.Generic;
using MonoGameLibrary.Scenes;
using System.Security.Cryptography.X509Certificates;
using Gum;
using Gum.Forms;
using Gum.Forms.Controls;
using MonoGameGum;
using Gum.DataTypes;
using MonoGameGum.GueDeriving;
using Gum.Graphics.Animation;
using Gum.Wireframe;
using Gum.Managers;
using EternalPlague.UI;

namespace EternalPlague.Scenes;

public class GameScene : Scene
{
    private sealed class Projectile
    {
        public Vector2 Position { get; set; }
        public Vector2 Direction { get; }

        public Projectile(Vector2 position, Vector2 direction)
        {
            Position = position;
            Direction = direction;
        }
    }

    private Panel _pausePanel;
    private SpriteRuntime _notepad;
    private float _pauseTimer;
    private const int NotepadFrames = 9;
    private const float NotepadFrameTime = 0.05f;
    private int _frameW; //ancho
    private int _frameH; //alto

    private Texture2D _pixelBlanco;

    private Panel _pauseButtonsPanel;
    private MenuButton _resumeButton;

    // tamaños de del contenidomenu (x, y, ancho, alto para modificar)
    private static readonly Rectangle SliceTitulo = new(0, 0, 43, 11);
    private static readonly Rectangle SliceContinuar = new(0, 11, 43, 12);
    private static readonly Rectangle SliceReiniciar = new(0, 26, 43, 13);
    private static readonly Rectangle SliceSalir = new(0, 40, 43, 12);
    private const float NotepadOffsetY = -10f;
    private const float MenuOffsetY = 10f; // para subir o bajar el menú sobre la hoja
    private const float MenuOffsetX = -5f;
    private const float PausaEscala = 2f;

    private bool _estaPausado = false;

    public class Enemigo
    {
        public Vector2 Position { get; set; }
        public Vector2 Destino { get; set; }
        public int Vida { get; set; }
        public float Velocidad { get; set; }
        public bool Perseguido { get; set; }
        public int Sector { get; set; }
        public int SectorRuta { get; set; } = -1;
        public int SectorFumRuta { get; set; } = -1;
        public bool RutaFinalizada { get; set; }
        public float TiempoEspera { get; set; }
        public float Cooldown { get; set; }
        public float TiempoDash { get; set; }
        public Vector2 DireccionDash { get; set; }

        public Enemigo(Vector2 position, int vida, float velocidad, bool perseguido, Vector2 destino, int sector, float tiempoEspera = 0f, float cooldown = 0f, float tiempoDash = 0f, Vector2 direccionDash = default)
        {
            Position = position;
            Vida = vida;
            Velocidad = velocidad;
            Perseguido = perseguido;
            Destino = destino;
            Sector = sector;
            TiempoEspera = tiempoEspera;
            Cooldown = cooldown;
            TiempoDash = tiempoDash;
            DireccionDash = direccionDash;
        }
    }

    private const int s_tamanoProyectil = 8;
    private int s_cantidadenemigos = 2, cantOleadas = 0, _fumAncho = 24, _fumAlto = 24, _fumsector = 7, _rataAncho = 29, _rataAlto = 49, _alacranAncho = 28, _alacranAlto = 30, contador = 0, primera = 0;
    private int[,] _posicionesspawnx, _posicionesspawny;
    private static readonly Vector2 s_posicionInicial = new(50, 80);
    private Vector2 _fum_posicion, _fum_origen;
    private AnimatedSprite _fumigadorSprite, _fumigadorSpritemovimientolateral, _fumigadorSpritemovimiento, alacranspritemovimento, rataSpritemovimiento;
    private Texture2D _texturaProyectil;
    private float rotar, velocidad = 1.0f;
    private bool isws = false, isad = false;
    private TextureAtlas atlasalcran, atlas, atlasrata;

    private readonly List<Enemigo> _alacranes = new(), _ratas = new();
    private readonly List<Projectile> _proyectiles = new();

    private List<Rectangle> _colisiones = new List<Rectangle>();

    private Tilemap _piso, _paredes;

    private SpriteFont font;

    public override void Initialize()
    {
        _posicionesspawnx = new int[7, 2];
        _posicionesspawny = new int[5, 2];
        _posicionesspawnx[0, 0] = 160;
        _posicionesspawnx[0, 1] = 320;
        _posicionesspawnx[1, 0] = 352;
        _posicionesspawnx[1, 1] = 608;
        _posicionesspawnx[2, 0] = 640;
        _posicionesspawnx[2, 1] = 1088;
        _posicionesspawnx[3, 0] = 1120;
        _posicionesspawnx[3, 1] = 1248;
        _posicionesspawnx[4, 0] = 160;
        _posicionesspawnx[4, 1] = 608;
        _posicionesspawnx[5, 0] = 160;
        _posicionesspawnx[5, 1] = 608;
        _posicionesspawnx[6, 0] = 640;
        _posicionesspawnx[6, 1] = 1088;
        _posicionesspawny[0, 0] = 128;
        _posicionesspawny[0, 1] = 288;
        _posicionesspawny[1, 0] = 128;
        _posicionesspawny[1, 1] = 800;
        _posicionesspawny[2, 0] = 320;
        _posicionesspawny[2, 1] = 544;
        _posicionesspawny[3, 0] = 576;
        _posicionesspawny[3, 1] = 800;
        _posicionesspawny[4, 0] = 320;
        _posicionesspawny[4, 1] = 800;
        base.Initialize();
        Core.ExitOnEscape = false;
        InitializeUI();
    }

    public override void LoadContent()
    {
        atlas = TextureAtlas.FromFile(Content, "images/Atlasfumigador-definition.xml");
        atlasalcran = TextureAtlas.FromFile(Content, "images/Atlasalacran-definition.xml");
        atlasrata = TextureAtlas.FromFile(Content, "images/Atlarata-definition.xml");
        alacranspritemovimento = atlasalcran.CreateAnimatedSprite("alacran-movimiento");
        rataSpritemovimiento = atlasrata.CreateAnimatedSprite("rata-movimiento");
        font = Content.Load<SpriteFont>("Font/FontPrincipal");
        _fumigadorSprite = atlas.CreateAnimatedSprite("fumigador-quieto");
        _fumigadorSpritemovimientolateral = atlas.CreateAnimatedSprite("fumigador-movimientocostado");
        _fumigadorSpritemovimiento = atlas.CreateAnimatedSprite("fumigador-movimiento");
        _texturaProyectil = new Texture2D(Core.GraphicsDevice, 1, 1);
        _texturaProyectil.SetData(new[] { Color.Green });
        _fum_posicion = s_posicionInicial;
        _piso = Tilemap.FromFile(Content, "images/tilemap-piso.xml");
        _paredes = Tilemap.FromFile(Content, "images/tilemap-paredes.xml");

        // COLISIONES PAREDES
        TextureRegion vacio = _paredes.GetTile(0, 0);

        for (int f = 0; f < _paredes.Rows; f++)
        {
            for (int c = 0; c < _paredes.Columns; c++)
            {
                if (_paredes.GetTile(c, f) != vacio)
                {
                    _colisiones.Add(new Rectangle(
                        c * (int)_paredes.TileWidth,
                        f * (int)_paredes.TileHeight,
                        (int)_paredes.TileWidth,
                        (int)_paredes.TileHeight));
                }
            }
        }
    }

    public override void Update(GameTime gameTime)
    {
        GumService.Default.Update(gameTime);

        CheckKeyboardInput();

        if (_estaPausado)
        {
            _pauseTimer += (float)gameTime.ElapsedGameTime.TotalSeconds;
            SetNotepadFrame(Math.Min((int)(_pauseTimer / NotepadFrameTime), NotepadFrames - 1));
            if (!_pauseButtonsPanel.IsVisible && _pauseTimer >= NotepadFrameTime * (NotepadFrames - 1))
            {
                _pauseButtonsPanel.IsVisible = true;
                _resumeButton.IsFocused = true;
            }
            base.Update(gameTime);
            return;
        }

        _fumigadorSprite.Update(gameTime);
        _fumigadorSpritemovimientolateral.Update(gameTime);
        _fumigadorSpritemovimiento.Update(gameTime);
        ActualizarProyectiles(gameTime);

        foreach (Enemigo raton in _ratas)
        {
            for (int i = 0; i < 7; i++)
            {
                if (i < 2)
                {
                    if ((_posicionesspawnx[i, 0] < _fum_posicion.X && _posicionesspawnx[i, 1] > _fum_posicion.X && _posicionesspawny[0, 0] < _fum_posicion.Y && _posicionesspawny[0, 1] > _fum_posicion.Y) && (_posicionesspawnx[i, 0] < raton.Position.X && _posicionesspawnx[i, 1] > raton.Position.X && _posicionesspawny[0, 0] < raton.Position.Y && _posicionesspawny[0, 1] > raton.Position.Y))
                    {
                        raton.Perseguido = true;
                        break;
                    }
                }
                else
                {
                    if ((_posicionesspawnx[i, 0] < _fum_posicion.X && _posicionesspawnx[i, 1] > _fum_posicion.X && _posicionesspawny[i - 2, 0] < _fum_posicion.Y && _posicionesspawny[i - 2, 1] > _fum_posicion.Y) && (_posicionesspawnx[i, 0] < raton.Position.X && _posicionesspawnx[i, 1] > raton.Position.X && _posicionesspawny[i - 2, 0] < raton.Position.Y && _posicionesspawny[i - 2, 1] > raton.Position.Y))
                    {
                        raton.Perseguido = true;
                        break;
                    }
                }
            }
        }

        for (int i = 0; i < _alacranes.Count; i++)
        {
            if (_alacranes[i].Sector != _fumsector)
            {
                BuscarFum(_alacranes[i], gameTime);
            }
            else
            {
                MoverEnemigoHacia(_alacranes[i], _fum_posicion, _alacranAncho, _alacranAlto, gameTime);

                if (ChocaConenemigo(_fum_posicion, _alacranes[i].Position))
                {
                    _fum_posicion = s_posicionInicial;
                    Core.ChangeScene(new GameOverScene());
                }
            }
            CambiarSector(_alacranes[i].Position, "alacran", i);
        }

        for (int i = 0; i < _ratas.Count; i++)
        {
            if (_ratas[i].Perseguido == true)
            {


                if (_ratas[i].Sector != _fumsector)
                {
                    BuscarFum(_ratas[i], gameTime);
                }
                else
                {
                    float dt = Math.Min((float)gameTime.ElapsedGameTime.TotalSeconds, 0.05f);
                    if (_ratas[i].Cooldown > 0f)
                    {
                        _ratas[i].Cooldown = Math.Max(0f, _ratas[i].Cooldown - dt);
                    }
                    if (_ratas[i].TiempoDash > 0f)
                    {
                        float velocidadDash = 3f * _ratas[i].Velocidad * 60f;
                        Vector2 paso = _ratas[i].DireccionDash * velocidadDash * dt;
                        _ratas[i].Position = _ratas[i].Position + paso;
                        _ratas[i].TiempoDash = Math.Max(0f, _ratas[i].TiempoDash - dt);
                    }
                    else
                    {
                        MoverEnemigoHacia(_ratas[i], _fum_posicion, _rataAncho, _rataAlto, gameTime);
                        if (_ratas[i].Cooldown <= 0f &&
                        Vector2.DistanceSquared(_ratas[i].Position, _fum_posicion) <= 108f * 108f)
                        {
                            Vector2 haciaJugador = _fum_posicion - _ratas[i].Position;
                            if (haciaJugador.LengthSquared() > 0.0001f)
                            {
                                _ratas[i].DireccionDash = Vector2.Normalize(haciaJugador);
                                _ratas[i].TiempoDash = 0.20f;
                                _ratas[i].Cooldown = 3f;
                            }
                        }
                    }
                }
                if (ChocaConenemigo(_fum_posicion, _ratas[i].Position))
                {
                    _fum_posicion = s_posicionInicial;
                    Core.ChangeScene(new GameOverScene());
                }
            }
            else
            {
                if (_ratas[i].Destino == Vector2.Zero ||
                Vector2.DistanceSquared(_ratas[i].Position, _ratas[i].Destino) <= 1f)
                {
                    _ratas[i].TiempoEspera += (float)gameTime.ElapsedGameTime.TotalSeconds;
                    if (_ratas[i].Destino == Vector2.Zero || _ratas[i].TiempoEspera >= 1f)
                    {
                        Vector2 caminar;
                        if (_ratas[i].Sector == 0)
                        {
                            caminar = new Vector2(Random.Shared.Next(_posicionesspawnx[0, 0] + 15, _posicionesspawnx[0, 1] - 14 + 1), Random.Shared.Next(_posicionesspawny[0, 0] + 15, _posicionesspawny[0, 1] - 20));
                            _ratas[i].Destino = caminar;
                            if (i > 7)
                            {
                                contador++;
                            }
                        }
                        else if (_ratas[i].Sector == 1)
                        {
                            caminar = new Vector2(Random.Shared.Next(_posicionesspawnx[1, 0] + 15, _posicionesspawnx[1, 1] - 14 + 1), Random.Shared.Next(_posicionesspawny[0, 0] + 15, _posicionesspawny[0, 1] - 20));
                            _ratas[i].Destino = caminar;
                        }
                        else if (_ratas[i].Sector == 2)
                        {
                            caminar = new Vector2(Random.Shared.Next(_posicionesspawnx[2, 0] + 15, _posicionesspawnx[2, 1] - 14 + 1), Random.Shared.Next(_posicionesspawny[0, 0] + 15, _posicionesspawny[0, 1] - 20));
                            _ratas[i].Destino = caminar;
                        }
                        else if (_ratas[i].Sector == 3)
                        {
                            caminar = new Vector2(Random.Shared.Next(_posicionesspawnx[3, 0] + 15, _posicionesspawnx[3, 1] - 14 + 1), Random.Shared.Next(_posicionesspawny[1, 0] + 15, _posicionesspawny[1, 1] - 20));
                            _ratas[i].Destino = caminar;
                        }
                        else if (_ratas[i].Sector == 4)
                        {
                            caminar = new Vector2(Random.Shared.Next(_posicionesspawnx[4, 0] + 15, _posicionesspawnx[4, 1] - 14 + 1), Random.Shared.Next(_posicionesspawny[2, 0] + 15, _posicionesspawny[2, 1] - 20));
                            _ratas[i].Destino = caminar;
                        }
                        else if (_ratas[i].Sector == 5)
                        {
                            caminar = new Vector2(Random.Shared.Next(_posicionesspawnx[5, 0] + 15, _posicionesspawnx[5, 1] - 14 + 1), Random.Shared.Next(_posicionesspawny[3, 0] + 15, _posicionesspawny[3, 1] - 20));
                            _ratas[i].Destino = caminar;
                        }
                        else if (_ratas[i].Sector == 6)
                        {
                            caminar = new Vector2(Random.Shared.Next(_posicionesspawnx[6, 0] + 15, _posicionesspawnx[6, 1] - 14 + 1), Random.Shared.Next(_posicionesspawny[4, 0] + 15, _posicionesspawny[4, 1] - 20));
                            _ratas[i].Destino = caminar;
                        }
                        _ratas[i].TiempoEspera = 0f;
                    }
                }
                MoverEnemigoHacia(_ratas[i], _ratas[i].Destino, _rataAncho, _rataAlto, gameTime);
            }
            CambiarSector(_ratas[i].Position, "rata", i);
        }
        primera++;
        if (_alacranes.Count == 0 && _ratas.Count == 0)
        {
            cantOleadas++;
            int cantidadAlacranes;
            int cantidadRatas;
            if (cantOleadas >= 5)
            {
                cantidadAlacranes = Random.Shared.Next(0, s_cantidadenemigos + 1);
                cantidadRatas = s_cantidadenemigos - cantidadAlacranes;
            }
            else
            {
                cantidadAlacranes = s_cantidadenemigos;
                cantidadRatas = 0;
                velocidad += 0.2f;
            }
            _alacranes.AddRange(GenerarPosiciones("alacran", cantidadAlacranes));
            _ratas.AddRange(GenerarPosiciones("rata", cantidadRatas));
            primera = 0;
            s_cantidadenemigos += cantOleadas;
        }
        rataSpritemovimiento.Update(gameTime);
        alacranspritemovimento.Update(gameTime);
        base.Update(gameTime);
    }
    private void BuscarFum(Enemigo bicho, GameTime gameTime)
    {
        if (bicho.SectorRuta != bicho.Sector || bicho.SectorFumRuta != _fumsector || bicho.Destino == Vector2.Zero)
        {
            bool hayRuta = true;
            if (bicho.Sector == 0)
            {
                bicho.Destino = new Vector2(370, Random.Shared.Next(160, 192 - _alacranAlto + 1));
            }
            else if (bicho.Sector == 1)
            {
                bicho.Destino = _fumsector == 0
                ? new Vector2(300, Random.Shared.Next(160, 192 - _alacranAlto + 1))
                : new Vector2(Random.Shared.Next(368, 416 - _alacranAlto + 1), 352);
            }
            else if (bicho.Sector == 2)
            {
                bicho.Destino = new Vector2(1160, Random.Shared.Next(128, 160 - _alacranAlto + 1));
            }
            else if (bicho.Sector == 3)
            {
                bicho.Destino = _fumsector == 2
                ? new Vector2(1068, Random.Shared.Next(128, 160 - _alacranAlto + 1))
                : new Vector2(1160, Random.Shared.Next(768, 800 - _alacranAlto + 1));
            }
            else if (bicho.Sector == 4)
            {
                if (_fumsector == 1)
                {
                    bicho.Destino = new Vector2(Random.Shared.Next(368, 416 - _alacranAlto + 1), 352);
                }
                else if (_fumsector == 5)
                {
                    bicho.Destino = new Vector2(Random.Shared.Next(208, 304 - _alacranAlto + 1), 768);
                }
                else if (_fumsector == 6)
                {
                    bicho.Destino = new Vector2(672, Random.Shared.Next(448, 544 - _alacranAlto + 1));
                }
                else
                {
                    hayRuta = false;
                }
            }
            else if (bicho.Sector == 5)
            {
                if (_fumsector == 4)
                {
                    bicho.Destino = new Vector2(Random.Shared.Next(208, 304 - _alacranAlto + 1), 512);
                }
                else if (_fumsector == 6)
                {
                    bicho.Destino = new Vector2(672, Random.Shared.Next(736, 768 - _alacranAlto + 1));
                }
                else
                {
                    hayRuta = false;
                }
            }
            else if (bicho.Sector == 6)
            {
                if (_fumsector == 4)
                {
                    bicho.Destino = new Vector2(576, Random.Shared.Next(480, 544 - _alacranAlto + 1));
                }
                else if (_fumsector == 5)
                {
                    bicho.Destino = new Vector2(576, Random.Shared.Next(736, 768 - _alacranAlto + 1));
                }
                else if (_fumsector == 3)
                {
                    bicho.Destino = new Vector2(1068, Random.Shared.Next(768, 800 - _alacranAlto + 1));
                }
                else
                {
                    hayRuta = false;
                }
            }
            else
            {
                hayRuta = false;
            }
            if (hayRuta)
            {
                bicho.SectorRuta = bicho.Sector;
                bicho.SectorFumRuta = _fumsector;
                bicho.RutaFinalizada = false;
            }
            else
            {
                bicho.SectorRuta = bicho.Sector;
                bicho.SectorFumRuta = _fumsector;
                bicho.RutaFinalizada = true;
            }
        }
        if (!bicho.RutaFinalizada && Vector2.DistanceSquared(bicho.Position, bicho.Destino) <= 25f)
        {
            bicho.RutaFinalizada = true;
        }
        Vector2 objetivo = bicho.RutaFinalizada ? _fum_posicion : bicho.Destino;
        MoverEnemigoHacia(bicho, objetivo, _alacranAncho, _alacranAlto, gameTime);
    }
    private void MoverEnemigoHacia(Enemigo enemigo, Vector2 destino, int ancho, int alto, GameTime gameTime)
    {
        Vector2 diferencia = destino - enemigo.Position;
        float distancia = diferencia.Length();
        if (distancia <= 0f)
        {
            return;
        }
        float distanciaMovimiento = enemigo.Velocidad * (float)gameTime.ElapsedGameTime.TotalSeconds * 60f;
        if (distanciaMovimiento <= 0f)
        {
            return;
        }
        Vector2 movimiento = diferencia * (Math.Min(distancia, distanciaMovimiento) / distancia);
        Vector2 posicion = enemigo.Position;
        Vector2 nuevaPosicion = new(posicion.X + movimiento.X, posicion.Y);
        if (!ChocaConParedEnemigo(nuevaPosicion, ancho, alto))
        {
            posicion = nuevaPosicion;
        }
        nuevaPosicion = new(posicion.X, posicion.Y + movimiento.Y);
        if (!ChocaConParedEnemigo(nuevaPosicion, ancho, alto))
        {
            posicion = nuevaPosicion;
        }
        enemigo.Position = posicion;
    }
    private void CambiarSector(Vector2 posicion, string tipo, int numero)
    {
        for (int i = 0; i < 7; i++)
        {
            if (i < 2)
            {
                if (posicion.X >= _posicionesspawnx[i, 0] && posicion.X <= _posicionesspawnx[i, 1] && posicion.Y >= _posicionesspawny[0, 0] && posicion.Y <= _posicionesspawny[0, 1])
                {
                    if (tipo == "fumigador")
                    {
                        _fumsector = i;
                    }
                    else if (tipo == "rata")
                    {
                        _ratas[numero].Sector = i;
                    }
                    else if (tipo == "alacran")
                    {
                        _alacranes[numero].Sector = i;
                    }
                }
            }
            else
            {
                if (posicion.X >= _posicionesspawnx[i, 0] && posicion.X <= _posicionesspawnx[i, 1] && posicion.Y >= _posicionesspawny[i - 2, 0] && posicion.Y <= _posicionesspawny[i - 2, 1])
                {
                    if (tipo == "fumigador")
                    {
                        _fumsector = i;
                    }
                    else if (tipo == "rata")
                    {
                        _ratas[numero].Sector = i;
                    }
                    else if (tipo == "alacran")
                    {
                        _alacranes[numero].Sector = i;
                    }
                }
            }
        }
    }
    private void Disparar(Vector2 direccion)
    {
        Vector2 posicion = _fum_posicion + direccion * (_fumAncho / 2f + s_tamanoProyectil / 2f);
        _proyectiles.Add(new Projectile(posicion, direccion));
    }
    private Rectangle ObtenerHitboxProyectil(Vector2 posicion)
    {
        int mitad = s_tamanoProyectil / 2;
        return new Rectangle(
        (int)posicion.X - mitad,
        (int)posicion.Y - mitad,
        s_tamanoProyectil,
        s_tamanoProyectil
        );
    }
    private Rectangle ObtenerHitboxAlacran(Vector2 posicion)
    {
        return new Rectangle(
        (int)posicion.X - _alacranAncho / 2,
        (int)posicion.Y - _alacranAlto / 2,
        _alacranAncho,
        _alacranAlto
        );
    }
    private Rectangle ObtenerHitboxRata(Vector2 posicion)
    {
        return new Rectangle(
        (int)posicion.X - _rataAncho / 2,
        (int)posicion.Y - _rataAlto / 2,
        _rataAncho,
        _rataAlto
        );
    }
    private void ActualizarProyectiles(GameTime gameTime)
    {
        float distancia = 300f * (float)gameTime.ElapsedGameTime.TotalSeconds;
        for (int i = _proyectiles.Count - 1; i >= 0; i--)
        {
            Projectile proyectil = _proyectiles[i];
            proyectil.Position += proyectil.Direction * distancia;
            Rectangle hitboxProyectil = ObtenerHitboxProyectil(proyectil.Position);
            if (_colisiones.Exists(pared => pared.Intersects(hitboxProyectil)))
            {
                _proyectiles.RemoveAt(i);
                continue;
            }
            bool impacto = false;
            for (int j = _ratas.Count - 1; j >= 0; j--)
            {
                if (hitboxProyectil.Intersects(ObtenerHitboxRata(_ratas[j].Position)))
                {
                    _ratas[j].Vida--;
                    if (_ratas[j].Perseguido == false)
                    {
                        _ratas[j].Perseguido = true;
                    }
                    if (_ratas[j].Vida <= 0)
                    {
                        _ratas.RemoveAt(j);
                        impacto = true;
                        break;
                    }
                    impacto = true;
                    break;
                }
            }
            for (int j = _alacranes.Count - 1; j >= 0; j--)
            {
                if (hitboxProyectil.Intersects(ObtenerHitboxAlacran(_alacranes[j].Position)))
                {
                    _alacranes.RemoveAt(j);
                    impacto = true;
                    break;
                }
            }
            if (impacto)
            {
                _proyectiles.RemoveAt(i);
            }
        }
    }
    private List<Enemigo> GenerarPosiciones(string tipoEnemigo, int cantidad)

    {
        if (cantidad < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(cantidad));
        }
        int ancho = 0, alto = 0, vida = 0;
        bool perseguido = false;
        if (tipoEnemigo == "alacran")
        {
            ancho = _alacranAncho;
            alto = _alacranAlto;
            vida = 1;
            perseguido = true;
        }
        if (tipoEnemigo == "rata")
        {
            ancho = _rataAncho;
            alto = _rataAlto;
            vida = 3;
            perseguido = false;
        }
        List<Enemigo> enemigos = new(cantidad);
        for (int i = 0; i < cantidad; i++)
        {
            bool encontrado = false;
            for (int intento = 0; intento < 10 && !encontrado; intento++)
            {
                int sector = Random.Shared.Next(0, 7);
                int fila = sector < 3 ? 0 : sector - 2;
                int minX = _posicionesspawnx[sector, 0] + ancho / 2;
                int maxX = _posicionesspawnx[sector, 1] - ancho / 2;
                int minY = _posicionesspawny[fila, 0] + alto / 2;
                int maxY = _posicionesspawny[fila, 1] - alto / 2;
                Vector2 posicion = new(
                Random.Shared.Next(minX, maxX + 1),
                Random.Shared.Next(minY, maxY + 1));
                if (Vector2.Distance(posicion, _fum_posicion) < 96 ||
                ChocaConParedEnemigo(posicion, ancho, alto))
                {
                    continue;
                }
                enemigos.Add(new Enemigo(
                posicion,
                vida,
                velocidad,
                perseguido,
                Vector2.Zero,
                sector));
                encontrado = true;
            }
            if (!encontrado)
            {
                throw new InvalidOperationException(
                $"No valid spawn position found for enemy {i + 1} of {cantidad}.");
            }
        }
        return enemigos;
    }
    private bool ChocaConParedEnemigo(Vector2 posicion, int ancho, int alto)
    {
        Rectangle enemigoRect = new Rectangle(
        (int)posicion.X - ancho / 2,
        (int)posicion.Y - alto / 2,
        ancho,
        alto
        );
        foreach (Rectangle pared in _colisiones)
        {
            if (enemigoRect.Intersects(pared))
                return true;
        }
        return false;
    }
    private bool ChocaConenemigo(Vector2 posicionJugador, Vector2 posicionEnemigo)
    {
        Rectangle jugador = new Rectangle(
        (int)posicionJugador.X - _fumAncho / 2,
        (int)posicionJugador.Y - _fumAlto / 2,
        _fumAncho,
        _fumAlto
        );
        Rectangle enemigo = new Rectangle(
        (int)posicionEnemigo.X - _fumAncho / 2,
        (int)posicionEnemigo.Y - _fumAlto / 2,
        _fumAncho,
        _fumAlto
        );
        return jugador.Intersects(enemigo);
    }
    private void InitializeUI()
    {
        GumService.Default.Root.Children.Clear();
        PausaContenedor();
    }
    private void PausaContenedor()
    {
        _pausePanel = new Panel();
        _pausePanel.Dock(Dock.Fill);
        _pausePanel.IsVisible = false;
        _pausePanel.AddToRoot();
        _pixelBlanco = new Texture2D(Core.GraphicsDevice, 1, 1);
        _pixelBlanco.SetData(new[] { Color.White });
        SpriteRuntime oscurecer = new SpriteRuntime();
        oscurecer.Texture = _pixelBlanco;
        oscurecer.Dock(Dock.Fill);
        oscurecer.Red = 0;
        oscurecer.Green = 0;
        oscurecer.Blue = 0;
        oscurecer.Alpha = 128;
        _pausePanel.AddChild(oscurecer);
        Texture2D texture = Content.Load<Texture2D>("images/PausaInterfaz");
        _frameW = texture.Width / 3;
        _frameH = texture.Height / 3;
        _notepad = new SpriteRuntime();
        _notepad.Texture = texture;
        _notepad.TextureAddress = TextureAddress.Custom;
        _notepad.WidthUnits = DimensionUnitType.Absolute;
        _notepad.HeightUnits = DimensionUnitType.Absolute;
        _notepad.Width = _frameW * PausaEscala;
        _notepad.Height = _frameH * PausaEscala;
        _notepad.Anchor(Anchor.Center);
        _notepad.Y = NotepadOffsetY;
        SetNotepadFrame(0);
        _pausePanel.AddChild(_notepad);
        Texture2D menuTexture = Content.Load<Texture2D>("images/ContenidoMenu");
        _pauseButtonsPanel = new Panel();
        _pauseButtonsPanel.WidthUnits = DimensionUnitType.Absolute;
        _pauseButtonsPanel.HeightUnits = DimensionUnitType.Absolute;
        _pauseButtonsPanel.Width = 43 * PausaEscala;
        _pauseButtonsPanel.Height = 52 * PausaEscala;
        _pauseButtonsPanel.Anchor(Anchor.Center);
        _pauseButtonsPanel.Y = NotepadOffsetY + MenuOffsetY * PausaEscala;
        _pauseButtonsPanel.X = MenuOffsetX;
        _pauseButtonsPanel.IsVisible = false;
        _pausePanel.AddChild(_pauseButtonsPanel);
        // Título PAUSA: solo imagen
        SpriteRuntime titulo = new SpriteRuntime();
        titulo.Texture = menuTexture;
        titulo.TextureAddress = TextureAddress.Custom;
        titulo.TextureLeft = SliceTitulo.Left;
        titulo.TextureTop = SliceTitulo.Top;
        titulo.TextureWidth = SliceTitulo.Width;
        titulo.TextureHeight = SliceTitulo.Height;
        titulo.WidthUnits = DimensionUnitType.Absolute;
        titulo.HeightUnits = DimensionUnitType.Absolute;
        titulo.Width = SliceTitulo.Width * PausaEscala;
        titulo.Height = SliceTitulo.Height * PausaEscala;
        titulo.Y = SliceTitulo.Top * PausaEscala;
        _pauseButtonsPanel.AddChild(titulo);
        _resumeButton = CrearBotonMenu(menuTexture, SliceContinuar, HandleResumeButtonClicked);
        CrearBotonMenu(menuTexture, SliceReiniciar, HandleRestartButtonClicked);
        CrearBotonMenu(menuTexture, SliceSalir, HandleQuitButtonClicked);
    }
    private void SetNotepadFrame(int frame)
    {
        _notepad.TextureLeft = (frame % 3) * _frameW;
        _notepad.TextureTop = (frame / 3) * _frameH;
        _notepad.TextureWidth = _frameW;
        _notepad.TextureHeight = _frameH;
    }
    private void Pausa()
    {
        _estaPausado = true;
        _pausePanel.IsVisible = true;
        _pauseTimer = 0f;
        SetNotepadFrame(0);
        _pauseButtonsPanel.IsVisible = false;
    }
    private void ReanudarJuego()
    {
        _estaPausado = false;
        _pausePanel.IsVisible = false;
    }
    private MenuButton CrearBotonMenu(Texture2D texture, Rectangle slice, EventHandler onClick)
    {
        MenuButton boton = new MenuButton(texture, slice, PausaEscala);
        boton.Y = slice.Top * PausaEscala;
        boton.Click += onClick;
        _pauseButtonsPanel.AddChild(boton);
        return boton;
    }
    private const float CamaraZoom = 2f;
    private Matrix ObtenerMatrizCamara()
    {
        float vistaAncho = Core.GraphicsDevice.Viewport.Width;
        float vistaAlto = Core.GraphicsDevice.Viewport.Height;
        float mapaAncho = _paredes.Columns * _paredes.TileWidth;
        float mapaAlto = _paredes.Rows * _paredes.TileHeight;
        float mitadX = vistaAncho / (2f * CamaraZoom);
        float mitadY = vistaAlto / (2f * CamaraZoom);
        float camX = mapaAncho <= mitadX * 2f
        ? mapaAncho / 2f
        : MathHelper.Clamp(_fum_posicion.X, mitadX, mapaAncho - mitadX);
        float camY = mapaAlto <= mitadY * 2f
        ? mapaAlto / 2f
        : MathHelper.Clamp(_fum_posicion.Y, mitadY, mapaAlto - mitadY);
        return Matrix.CreateTranslation(-camX, -camY, 0f)
        * Matrix.CreateScale(CamaraZoom, CamaraZoom, 1f)
        * Matrix.CreateTranslation(vistaAncho / 2f, vistaAlto / 2f, 0f);
    }
    private void HandleResumeButtonClicked(object sender, EventArgs e)
    {
        ReanudarJuego();
    }
    private void HandleRestartButtonClicked(object sender, EventArgs e)
    {
        Core.ChangeScene(new GameScene());
    }
    private void HandleQuitButtonClicked(object sender, EventArgs e)
    {
        Core.ChangeScene(new TitleScene());
    }
    private void CheckKeyboardInput()
    {
        Vector2 posAnterior = _fum_posicion;
        KeyboardInfo keyboard = Core.Input.Keyboard;
        isws = false;
        isad = false;
        if (Core.Input.Keyboard.WasKeyJustPressed(Keys.Escape))
        {
            if (_estaPausado) ReanudarJuego();
            else Pausa();
        }
        if (_estaPausado)
        {
            return;
        }
        if (keyboard.IsKeyDown(Keys.W))
        {
            _fum_posicion.Y = _fum_posicion.Y - 3;
            isws = true;
        }
        if (keyboard.WasKeyJustPressed(Keys.Up))
        {
            rotar = 0.0f;
            Disparar(-Vector2.UnitY);
        }
        if (keyboard.IsKeyDown(Keys.S))
        {
            _fum_posicion.Y = _fum_posicion.Y + 3;
            isws = true;
        }
        if (keyboard.WasKeyJustPressed(Keys.Down))
        {
            rotar = 3.14f;
            Disparar(Vector2.UnitY);
        }
        if (ChocaConParedEnemigo(_fum_posicion, _fumAncho, _fumAlto))
        {
            _fum_posicion.Y = posAnterior.Y;
            CambiarSector(_fum_posicion, "fumigador", 0);
        }
        posAnterior = _fum_posicion;
        if (keyboard.IsKeyDown(Keys.A))
        {
            _fum_posicion.X = _fum_posicion.X - 3;
            isad = true;
        }
        if (keyboard.WasKeyJustPressed(Keys.Left))
        {
            rotar = 3.14f * 1.5f;
            Disparar(-Vector2.UnitX);
        }
        if (keyboard.IsKeyDown(Keys.D))
        {
            _fum_posicion.X = _fum_posicion.X + 3;
            isad = true;
        }
        if (keyboard.WasKeyJustPressed(Keys.Right))
        {
            rotar = 3.14f * 0.5f;
            Disparar(Vector2.UnitX);
        }
        if (ChocaConParedEnemigo(_fum_posicion, _fumAncho, _fumAlto))
        {
            _fum_posicion.X = posAnterior.X;
            CambiarSector(_fum_posicion, "fumigador", 0);
        }
        CambiarSector(_fum_posicion, "fumigador", 0);
    }
    public override void Draw(GameTime gameTime)
    {
        Core.GraphicsDevice.Clear(Color.CornflowerBlue);
        _fum_origen = new Vector2(_fumigadorSprite.Width / 2.0f, _fumigadorSprite.Height / 2.0f);
        Core.SpriteBatch.Begin(
        samplerState: SamplerState.PointClamp, transformMatrix: ObtenerMatrizCamara()
        );
        _fumigadorSprite.Rotation = rotar;
        _fumigadorSprite.Origin = _fum_origen;
        _fumigadorSpritemovimientolateral.Rotation = rotar;
        _fumigadorSpritemovimientolateral.Origin = _fum_origen;
        _fumigadorSpritemovimiento.Rotation = rotar;
        _fumigadorSpritemovimiento.Origin = _fum_origen;
        alacranspritemovimento.CenterOrigin();
        rataSpritemovimiento.CenterOrigin();
        _piso.Draw(Core.SpriteBatch);
        _paredes.Draw(Core.SpriteBatch);
        foreach (Enemigo alacran in _alacranes)
        {
            alacranspritemovimento.Draw(Core.SpriteBatch, alacran.Position);
        }
        foreach (Enemigo rata in _ratas)
        {
            rataSpritemovimiento.Draw(Core.SpriteBatch, rata.Position);
        }
        foreach (Projectile proyectil in _proyectiles)
        {
            Core.SpriteBatch.Draw(_texturaProyectil, ObtenerHitboxProyectil(proyectil.Position), Color.White);
        }
        if (isws && (rotar == 3.14f * 1.5f || rotar == 3.14f * 0.5f))
        {
            _fumigadorSpritemovimientolateral.Draw(Core.SpriteBatch, _fum_posicion);
        }
        else if (isad && (rotar == 3.14f * 1.5f || rotar == 3.14f * 0.5f))
        {
            _fumigadorSpritemovimiento.Draw(Core.SpriteBatch, _fum_posicion);
        }
        else if (isad)
        {
            _fumigadorSpritemovimientolateral.Draw(Core.SpriteBatch, _fum_posicion);
        }
        else if (isws)
        {
            _fumigadorSpritemovimiento.Draw(Core.SpriteBatch, _fum_posicion);
        }
        else
        {
            _fumigadorSprite.Draw(Core.SpriteBatch, _fum_posicion);
        }
        Core.SpriteBatch.End();

        Core.SpriteBatch.Begin(samplerState: SamplerState.PointClamp);
        string textoOleadas = cantOleadas + "/20";
        Vector2 posOleadas = new Vector2(15, 15);
        float grosorBorde = 3f;

        Core.SpriteBatch.DrawString(font, textoOleadas, posOleadas + new Vector2(-grosorBorde, 0f), Color.Black, 0f, Vector2.Zero, 3.0f, SpriteEffects.None, 0f);
        Core.SpriteBatch.DrawString(font, textoOleadas, posOleadas + new Vector2(grosorBorde, 0f), Color.Black, 0f, Vector2.Zero, 3.0f, SpriteEffects.None, 0f);
        Core.SpriteBatch.DrawString(font, textoOleadas, posOleadas + new Vector2(0f, -grosorBorde), Color.Black, 0f, Vector2.Zero, 3.0f, SpriteEffects.None, 0f);
        Core.SpriteBatch.DrawString(font, textoOleadas, posOleadas + new Vector2(0f, grosorBorde), Color.Black, 0f, Vector2.Zero, 3.0f, SpriteEffects.None, 0f);

        // Texto principal blanco encima
        Core.SpriteBatch.DrawString(font, textoOleadas, posOleadas, Color.White, 0f, Vector2.Zero, 3.0f, SpriteEffects.None, 0f);
        Core.SpriteBatch.End();
        base.Draw(gameTime);

        GumService.Default.Draw();
    }
    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _pixelBlanco?.Dispose();
            _texturaProyectil?.Dispose();
        }
        base.Dispose(disposing);
    }
}