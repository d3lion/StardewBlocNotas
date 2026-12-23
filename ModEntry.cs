using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewModdingAPI;
using StardewModdingAPI.Events;
using StardewValley;
using StardewValley.Locations;

namespace StardewBlocNotas;

public sealed class ModEntry : Mod
{
    private const int IconSize = 48;

    // 12x12: # borde, r tapa, w papel, - renglón, . transparente
    private static readonly string[] IconPixels =
    {
        ".##########.",
        "#rrrrrrrrrr#",
        "#rrrrrrrrrr#",
        "#wwwwwwwwww#",
        "#w--------w#",
        "#wwwwwwwwww#",
        "#w--------w#",
        "#wwwwwwwwww#",
        "#w-----wwww#",
        "#wwwwwwwwww#",
        "#wwwwwwwwww#",
        ".##########.",
    };

    private ModConfig Config = new();
    private NotebookData Data = new();
    private Texture2D? Icon;

    public override void Entry(IModHelper helper)
    {
        this.Config = helper.ReadConfig<ModConfig>();
        helper.Events.GameLoop.SaveLoaded += this.OnSaveLoaded;
        helper.Events.Input.ButtonPressed += this.OnButtonPressed;
        helper.Events.Display.RenderedHud += this.OnRenderedHud;
        helper.Events.Display.MenuChanged += this.OnMenuChanged;
    }

    // Una clave por partida y jugador. Se guarda fuera de la carpeta del mod: actualizarlo no borra las notas.
    private static string DataKey => $"notas-{Game1.uniqueIDForThisGame}-{Game1.player.UniqueMultiplayerID}";

    private void OnSaveLoaded(object? sender, SaveLoadedEventArgs e)
    {
        this.Data = this.Helper.Data.ReadGlobalData<NotebookData>(DataKey) ?? new NotebookData();
        this.Data.Normalize();
    }

    private void SaveNotes()
    {
        try
        {
            this.Helper.Data.WriteGlobalData(DataKey, this.Data);
        }
        catch (Exception ex)
        {
            this.Monitor.Log($"No se han podido guardar las notas: {ex}", LogLevel.Error);
        }
    }

    private void OnMenuChanged(object? sender, MenuChangedEventArgs e)
    {
        if (e.OldMenu is not NotebookMenu old)
            return;
        if (ReferenceEquals(Game1.keyboardDispatcher.Subscriber, old))
            Game1.keyboardDispatcher.Subscriber = null;
        if (Context.IsWorldReady)
            this.SaveNotes();
    }

    private void OnButtonPressed(object? sender, ButtonPressedEventArgs e)
    {
        if (!Context.IsWorldReady)
            return;

        if (Game1.activeClickableMenu is NotebookMenu open)
        {
            if (e.Button == SButton.Escape)
            {
                this.Helper.Input.Suppress(e.Button);
                open.exitThisMenu();
            }
            return;
        }

        // Con otro menú, un evento o el chat abiertos no se hace nada.
        if (!Context.IsPlayerFree || Game1.keyboardDispatcher.Subscriber != null)
            return;

        bool clickedIcon = e.Button == SButton.MouseLeft
            && this.IconVisible()
            && this.IconBounds().Contains(Game1.getMouseX(true), Game1.getMouseY(true));

        if (clickedIcon || this.Config.AbrirBloc.JustPressed())
        {
            this.Helper.Input.Suppress(e.Button);
            Game1.playSound("bigSelect");
            Game1.activeClickableMenu = new NotebookMenu(this.Data, this.SaveNotes);
        }
    }

    private bool IconVisible() => this.Config.MostrarIcono && Game1.displayHUD && !Game1.eventUp;

    private Rectangle IconBounds()
    {
        // En las minas y el volcán el juego dibuja el número de nivel en esa esquina.
        int shift = Game1.currentLocation is MineShaft or VolcanoDungeon ? 88 : 0;
        return new Rectangle(this.Config.IconoX, this.Config.IconoY + shift, IconSize, IconSize);
    }

    private void OnRenderedHud(object? sender, RenderedHudEventArgs e)
    {
        if (!Context.IsWorldReady || Game1.activeClickableMenu != null || !this.IconVisible())
            return;

        this.Icon ??= CreateIcon();
        Rectangle bounds = this.IconBounds();
        bool hover = bounds.Contains(Game1.getMouseX(true), Game1.getMouseY(true));
        if (hover)
            bounds.Inflate(3, 3);
        e.SpriteBatch.Draw(this.Icon, bounds, Color.White);
        if (hover)
        {
            StardewValley.Menus.IClickableMenu.drawHoverText(e.SpriteBatch, $"Bloc de notas ({this.Config.AbrirBloc})", Game1.smallFont);
            Game1.mouseCursorTransparency = 1f;
        }
    }

    private static Texture2D CreateIcon()
    {
        int size = IconPixels.Length;
        var pixels = new Color[size * size];
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                pixels[y * size + x] = IconPixels[y][x] switch
                {
                    '#' => new Color(91, 43, 42),
                    'r' => new Color(200, 70, 50),
                    'w' => new Color(255, 236, 190),
                    '-' => new Color(177, 122, 80),
                    _ => Color.Transparent,
                };
            }
        }
        var texture = new Texture2D(Game1.graphics.GraphicsDevice, size, size);
        texture.SetData(pixels);
        return texture;
    }
}
