using System;
using Gum.DataTypes;
using Gum.Forms.Controls;
using Gum.Wireframe;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using MonoGameGum;
using EternalPlague.UI;
using MonoGameLibrary;
using MonoGameLibrary.Scenes;

namespace EternalPlague.Scenes;

public class TitleScene : Scene
{
    private Texture2D _fondo;
    private Panel _titlePanel;
    private MenuButton _jugarButton;

    private static readonly Rectangle FondoVisible = new(0, 15, 320, 208);

    private static readonly Rectangle SliceJugar = new(0, 0, 95, 39);
    private static readonly Rectangle SliceSalir = new(0, 44, 95, 34);

    private const float BotonesX = 160f;
    private const float BotonesY = 77f;

    private Texture2D _botonesNormal;
    private Texture2D _botonesSeleccion;

    public override void Initialize()
    {
        base.Initialize();
        Core.ExitOnEscape = true;
        InitializeUI();
    }

    public override void LoadContent()
    {
        _fondo = Content.Load<Texture2D>("images/InicioInterfaz");
        _botonesNormal = Content.Load<Texture2D>("images/BotonesInicio");
        _botonesSeleccion = Content.Load<Texture2D>("images/BotonesInicioSelect");
    }

    private void InitializeUI()
    {
        GumService.Default.Root.Children.Clear();

        _titlePanel = new Panel();
        _titlePanel.Dock(Dock.Fill);
        _titlePanel.AddToRoot();

        _jugarButton = CrearBoton(SliceJugar, HandleJugarClicked);
        CrearBoton(SliceSalir, HandleSalirClicked);

        _jugarButton.IsFocused = true;
    }

    private MenuButton CrearBoton(Rectangle slice, EventHandler onClick)
    {

        MenuButton boton = new MenuButton(_botonesSeleccion, _botonesNormal, slice);

        boton.X = BotonesX;
        boton.Y = BotonesY + slice.Top; // conserva la separación entre las dos cajas
        boton.Click += onClick;
        _titlePanel.AddChild(boton);
        return boton;
    }

    private void HandleJugarClicked(object sender, EventArgs e)
    {
        Core.ChangeScene(new GameScene());
    }

    private void HandleSalirClicked(object sender, EventArgs e)
    {
        Core.Instance.Exit();
    }

    public override void Update(GameTime gameTime)
    {
        GumService.Default.Update(gameTime);
    }

    public override void Draw(GameTime gameTime)
    {
        Core.GraphicsDevice.Clear(Color.Black);

        Core.SpriteBatch.Begin(samplerState: SamplerState.PointClamp);
        Core.SpriteBatch.Draw(
            _fondo,
            new Rectangle(0, 0, Core.GraphicsDevice.Viewport.Width, Core.GraphicsDevice.Viewport.Height),
            FondoVisible,
            Color.White);
        Core.SpriteBatch.End();

        GumService.Default.Draw();

    }


}