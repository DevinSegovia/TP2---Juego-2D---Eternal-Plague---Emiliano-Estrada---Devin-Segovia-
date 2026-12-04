using System;
using Gum.DataTypes;
using Gum.DataTypes.Variables;
using Gum.Forms.Controls;
using Gum.Forms.DefaultVisuals.V3;
using Gum.Graphics.Animation;
using Gum.Managers;
using Microsoft.Xna.Framework.Input;
using MonoGameGum.GueDeriving;
using MonoGameLibrary.Graphics;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;


namespace EternalPlague.UI;

/// <summary>
/// Botón de Gum que muestra una porción de una textura (una fila de ContenidoMenu)
/// y cambia de brillo cuando tiene el foco.
/// </summary>
public class MenuButton : Button
{
    public MenuButton(Texture2D texture, Rectangle source, float scale = 1f)
    {
        ButtonVisual buttonVisual = (ButtonVisual)Visual;
        buttonVisual.Width = source.Width * scale;
        buttonVisual.WidthUnits = DimensionUnitType.Absolute;
        buttonVisual.Height = source.Height * scale;
        buttonVisual.HeightUnits = DimensionUnitType.Absolute;

        // Ocultamos el fondo y el texto por defecto del botón
        buttonVisual.Background.Visible = false;
        buttonVisual.TextInstance.Visible = false;

        // La imagen: un Sprite que se estira para llenar el botón
        SpriteRuntime image = new SpriteRuntime();
        image.Texture = texture;
        image.TextureAddress = TextureAddress.Custom;
        image.TextureLeft = source.Left;
        image.TextureTop = source.Top;
        image.TextureWidth = source.Width;
        image.TextureHeight = source.Height;
        image.Dock(Gum.Wireframe.Dock.Fill);
        buttonVisual.AddChild(image);

        buttonVisual.ButtonCategory.ResetAllStates();

        Color seleccionado = new Color(120, 120, 120);

        StateSave enabled = buttonVisual.States.Enabled;
        enabled.Apply = () => image.Color = Color.White;

        StateSave focused = buttonVisual.States.Focused;
        focused.Apply = () => image.Color = seleccionado;

        buttonVisual.States.HighlightedFocused.Apply = focused.Apply;
        buttonVisual.States.Highlighted.Apply = enabled.Apply;

        buttonVisual.RollOn += HandleRollOn;
    }

    private void HandleRollOn(object sender, EventArgs e)
    {
        IsFocused = true;
    }


    public MenuButton(Texture2D normal, Texture2D seleccion, Rectangle source)
    {
        ButtonVisual buttonVisual = (ButtonVisual)Visual;
        buttonVisual.Width = source.Width;
        buttonVisual.WidthUnits = DimensionUnitType.Absolute;
        buttonVisual.Height = source.Height;
        buttonVisual.HeightUnits = DimensionUnitType.Absolute;

        buttonVisual.Background.Visible = false;
        buttonVisual.TextInstance.Visible = false;

        // Dos imágenes encimadas: se muestra una u otra según el estado
        SpriteRuntime imagenNormal = CrearImagen(normal, source);
        SpriteRuntime imagenSeleccion = CrearImagen(seleccion, source);
        buttonVisual.AddChild(imagenNormal);
        buttonVisual.AddChild(imagenSeleccion);
        imagenSeleccion.Visible = false;

        buttonVisual.ButtonCategory.ResetAllStates();

        StateSave enabled = buttonVisual.States.Enabled;
        enabled.Apply = () =>
        {
            imagenNormal.Visible = true;
            imagenSeleccion.Visible = false;
        };

        StateSave focused = buttonVisual.States.Focused;
        focused.Apply = () =>
        {
            imagenNormal.Visible = false;
            imagenSeleccion.Visible = true;
        };

        buttonVisual.States.HighlightedFocused.Apply = focused.Apply;
        buttonVisual.States.Highlighted.Apply = enabled.Apply;

        buttonVisual.RollOn += HandleRollOn;
    }

    private static SpriteRuntime CrearImagen(Texture2D texture, Rectangle source)
    {
        SpriteRuntime image = new SpriteRuntime();
        image.Texture = texture;
        image.TextureAddress = TextureAddress.Custom;
        image.TextureLeft = source.Left;
        image.TextureTop = source.Top;
        image.TextureWidth = source.Width;
        image.TextureHeight = source.Height;
        image.Dock(Gum.Wireframe.Dock.Fill);
        return image;
    }
}