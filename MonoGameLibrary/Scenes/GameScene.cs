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
    public class Enemigo
    {
        public Vector2 Position { get; set; }
        public int Vida { get; set; }
        public float Velocidad { get; set; }
        public Enemigo(Vector2 position, int vida, float velocidad)
        {
            Position = position;
            Vida = vida;
            Velocidad = velocidad;
        }
    }
    private const int s_tamanoProyectil = 8;
    private int s_cantidadenemigos = 2, cantOleadas = 0, _fumAncho = 24, _fumAlto = 24, _rataAncho = 29, _rataAlto = 49, _alacranAncho = 28, _alacranAlto = 30;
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
    private bool ChocaConPared(Vector2 posicion) //fija al jugador si choca con la pared
    {
        Rectangle jugador = new Rectangle(
            (int)posicion.X - _fumAncho / 2,
            (int)posicion.Y - _fumAlto / 2, _fumAncho, _fumAlto
            );

        foreach (Rectangle pared in _colisiones)
        {
            if (jugador.Intersects(pared))
                return true;
        }

        return false;
    }

    private SpriteFont font;
    public override void Initialize()
    {
        // TODO: Add your initialization logic here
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
        _posicionesspawnx[6, 1] = 896;
        _posicionesspawny[0, 0] = 128;
        _posicionesspawny[0, 1] = 288;
        _posicionesspawny[1, 0] = 128;
        _posicionesspawny[1, 1] = 768;
        _posicionesspawny[2, 0] = 320;
        _posicionesspawny[2, 1] = 544;
        _posicionesspawny[3, 0] = 576;
        _posicionesspawny[3, 1] = 768;
        _posicionesspawny[4, 0] = 544;
        _posicionesspawny[4, 1] = 768;
        base.Initialize();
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

        TextureRegion vacio = _paredes.GetTile(0, 0);   // la celda (0,0) es un 120 o sea null, palabras simples piso.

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
        _alacranes.AddRange(GenerarPosicionesAlacranes("alacran", s_cantidadenemigos));
        // TODO: use this.Content to load your game content here
    }
    public override void Update(GameTime gameTime)
    {
        CheckKeyboardInput();
        _fumigadorSprite.Update(gameTime);
        _fumigadorSpritemovimientolateral.Update(gameTime);
        _fumigadorSpritemovimiento.Update(gameTime);
        ActualizarProyectiles(gameTime);
        for (int i = 0; i < _alacranes.Count; i++)
        {
            Vector2 direccion = _fum_posicion - _alacranes[i].Position;
            if (direccion != Vector2.Zero)
            {
                direccion.Normalize();
            }

            Vector2 posicionAnterior = _alacranes[i].Position;
            Vector2 movimiento = direccion * _alacranes[i].Velocidad * (float)gameTime.ElapsedGameTime.TotalSeconds * 60f;

            Vector2 nuevaPosicion = new(posicionAnterior.X + movimiento.X, posicionAnterior.Y);
            if (!ChocaConParedEnemigo(nuevaPosicion, _alacranAncho, _alacranAlto))
            {
                _alacranes[i].Position = nuevaPosicion;
            }

            nuevaPosicion = new(_alacranes[i].Position.X, posicionAnterior.Y + movimiento.Y);
            if (!ChocaConParedEnemigo(nuevaPosicion, _alacranAncho, _alacranAlto))
            {
                _alacranes[i].Position = nuevaPosicion;
            }

            if (ChocaConenemigo(_fum_posicion, _alacranes[i].Position))
            {
                _fum_posicion = s_posicionInicial;
                Core.ChangeScene(new GameOverScene());
            }
        }
        for (int i = 0; i < _ratas.Count; i++)
        {
            Vector2 direccion = _fum_posicion - _ratas[i].Position;
            if (direccion != Vector2.Zero)
            {
                direccion.Normalize();
            }

            Vector2 posicionAnterior = _ratas[i].Position;
            Vector2 movimiento = direccion * _ratas[i].Velocidad * (float)gameTime.ElapsedGameTime.TotalSeconds * 60f;

            Vector2 nuevaPosicion = new(posicionAnterior.X + movimiento.X, posicionAnterior.Y);
            if (!ChocaConParedEnemigo(nuevaPosicion,_rataAncho,_rataAlto))
            {
                _ratas[i].Position = nuevaPosicion;
            }

            nuevaPosicion = new(_ratas[i].Position.X, posicionAnterior.Y + movimiento.Y);
            if (!ChocaConParedEnemigo(nuevaPosicion,_rataAncho,_rataAlto))
            {
                _ratas[i].Position = nuevaPosicion;
            }

            if (ChocaConenemigo(_fum_posicion, _ratas[i].Position))
            {
                _fum_posicion = s_posicionInicial;
                Core.ChangeScene(new GameOverScene());
            }
        }

        if (_alacranes.Count == 0 && _ratas.Count == 0)
        {
            int cantalacranes= s_cantidadenemigos-new Random().Next(1, s_cantidadenemigos+1);
            int cantidadrestante = s_cantidadenemigos-cantalacranes;
            int cantRatas = cantidadrestante-new Random().Next(1, cantidadrestante+1);
            if(cantOleadas > 5)
            {
                if(cantOleadas > 10)
                {
                    cantidadrestante = s_cantidadenemigos-cantRatas;
                    _alacranes.AddRange(GenerarPosicionesAlacranes("alacran", cantalacranes));
                    _ratas.AddRange(GenerarPosicionesAlacranes("rata", cantRatas));
                }
            _alacranes.AddRange(GenerarPosicionesAlacranes("alacran", cantalacranes));  
            _ratas.AddRange(GenerarPosicionesAlacranes("rata", cantidadrestante));  
            }
            else
            {
            _alacranes.AddRange(GenerarPosicionesAlacranes("alacran", s_cantidadenemigos));
            if (cantOleadas < 5)
            {
                velocidad += 0.2f;
            }
            }
            cantOleadas++;
            s_cantidadenemigos =s_cantidadenemigos + cantOleadas;   
        }
        rataSpritemovimiento.Update(gameTime);
        alacranspritemovimento.Update(gameTime);

        base.Update(gameTime);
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
            for(int j = _ratas.Count - 1; j >= 0; j--)
            {
                if(hitboxProyectil.Intersects(ObtenerHitboxRata(_ratas[j].Position)))
                {
                    _ratas[j].Vida--;
                    if(_ratas[j].Vida <= 0){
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
    private List<Enemigo> GenerarPosicionesAlacranes(string tipoEnemigo, int cantidad)
    {
        List<Enemigo> enemigo = new();
        int contador = 0;

        if (tipoEnemigo == "alacran")
        {
           
            for (int i = 0; i < s_cantidadenemigos; i++)
            {
                int maxX = _posicionesspawnx[i, 1] - 28;
                int minX = _posicionesspawnx[i, 0] + 28;
                if (i < 2)
                {
                    int maxY = _posicionesspawny[0, 1] - 28;
                    int minY = _posicionesspawny[0, 0] + 28;
                    int x = Random.Shared.Next(minX, maxX + 1);
                    int y = Random.Shared.Next(minY, maxY + 1);
                    if (Vector2.Distance(new Vector2(x, y), _fum_posicion) < 96)
                    {
                        i--;
                        continue;
                    }
                    enemigo.Add(new Enemigo(new Vector2(x, y), 1, velocidad));
                }
                else
                {
                    int maxY = _posicionesspawny[i-2, 1] - 28;
                    int minY = _posicionesspawny[i-2, 0] + 28;
                    int x = Random.Shared.Next(minX, maxX + 1);
                    int y = Random.Shared.Next(minY, maxY + 1);
                    if (Vector2.Distance(new Vector2(x, y), _fum_posicion) < 96)
                    {
                        i--;
                        continue;
                    }
                    enemigo.Add(new Enemigo(new Vector2(x, y), 1, velocidad));
                }
                if(s_cantidadenemigos > 7 && i == 6)
                {
                    i=0;
                }
                contador++;
                if(contador == cantidad)
                {
                    break;
                }
            }
        }
        else if (tipoEnemigo == "rata")
        {
            for (int i = 0; i < s_cantidadenemigos; i++)
            {
                int maxX = _posicionesspawnx[i, 1] - 29;
                int minX = _posicionesspawnx[i, 0] + 29;
                if (i < 2)
                {
                    int maxY = _posicionesspawny[0, 1] - 49;
                    int minY = _posicionesspawny[0, 0] + 49;
                    int x = Random.Shared.Next(minX, maxX + 1);
                    int y = Random.Shared.Next(minY, maxY + 1);
                    if (Vector2.Distance(new Vector2(x, y), _fum_posicion) < 96)
                    {
                        i--;
                        continue;
                    }
                    enemigo.Add(new Enemigo(new Vector2(x, y), 3, velocidad));
                }
                else
                {
                    int maxY = _posicionesspawny[i-2, 1] - 49;
                    int minY = _posicionesspawny[i-2, 0] + 49;
                    int x = Random.Shared.Next(minX, maxX + 1);
                    int y = Random.Shared.Next(minY, maxY + 1);
                    if (Vector2.Distance(new Vector2(x, y), _fum_posicion) < 96)
                    {
                        i--;
                        continue;
                    }
                    enemigo.Add(new Enemigo(new Vector2(x, y), 3, velocidad));
                }
                if(s_cantidadenemigos > 7 && i == 6)
                {
                    i=0;
                }
                contador++;
                if(contador == cantidad)
                {
                    break;
                }

            }
        }
        List<Enemigo> posicionesElegidas = new();
        foreach (Enemigo enemigos in enemigo)
        {
            posicionesElegidas.Add(enemigos);
            if (posicionesElegidas.Count == cantidad)
            {
                return posicionesElegidas;
            }
        }

        throw new InvalidOperationException(
            $"No hay suficientes posiciones libres para colocar {s_cantidadenemigos} enemigos."
        );
    }
    private bool ChocaConParedEnemigo(Vector2 posicion, int ancho , int alto )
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
    private void CheckKeyboardInput()
    {
        Vector2 posAnterior = _fum_posicion;
        KeyboardInfo keyboard = Core.Input.Keyboard;
        isws = false;
        isad = false;

        if (Core.Input.Keyboard.WasKeyJustPressed(Keys.Escape))
        {
            Core.ChangeScene(new TitleScene());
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
            _fum_posicion.Y = posAnterior.Y;

        if (ChocaConParedEnemigo(_fum_posicion, _fumAncho, _fumAlto))
            _fum_posicion.X = posAnterior.X;
    }
    public override void Draw(GameTime gameTime)
    {
        Core.GraphicsDevice.Clear(Color.CornflowerBlue);
        _fum_origen = new Vector2(_fumigadorSprite.Width / 2.0f, _fumigadorSprite.Height / 2.0f);
        Core.SpriteBatch.Begin(
            samplerState: SamplerState.PointClamp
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
        Core.SpriteBatch.DrawString(
        font,
        "Casa de Prueba",
        new Vector2(15, 15),
        Color.Black,
          0f,
           Vector2.Zero, 2.0f,
         SpriteEffects.None, 0f
        );
        Core.SpriteBatch.End();
        base.Draw(gameTime);
    }
    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _texturaProyectil?.Dispose();
        }

        base.Dispose(disposing);
    }
}
