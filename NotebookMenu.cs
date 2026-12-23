using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using StardewValley;
using StardewValley.Menus;

namespace StardewBlocNotas;

/// <summary>Ventana del bloc: editor de texto multilínea con páginas.</summary>
public sealed class NotebookMenu : IClickableMenu, IKeyboardSubscriber
{
    private const int MaxChars = 4000;
    private const int MaxPages = 99;
    private const int Pad = 40;
    private static readonly Keys[] NavigationKeys =
        { Keys.Left, Keys.Right, Keys.Up, Keys.Down, Keys.Home, Keys.End, Keys.Delete, Keys.PageUp, Keys.PageDown };

    private readonly NotebookData Data;
    private readonly Action Save;
    private readonly List<(int Start, int Length)> Lines = new();

    private Rectangle TextArea, PrevButton, NextButton, NewButton, DeleteButton;
    private string Display = "";
    private int Cursor;
    private int ScrollLine;
    private bool ConfirmDelete;
    private bool AcceptText;
    private double UnsavedMs = -1;
    private Keys HeldKey = Keys.None;
    private double RepeatMs;
    private double BlinkMs;

    public bool Selected { get; set; }

    private string Text
    {
        get => this.Data.Pages[this.Data.CurrentPage];
        set => this.Data.Pages[this.Data.CurrentPage] = value;
    }

    private static SpriteFont Font => Game1.smallFont;
    private static int LineHeight => Font.LineSpacing;
    private int VisibleLines => Math.Max(1, this.TextArea.Height / LineHeight);

    public NotebookMenu(NotebookData data, Action save)
    {
        this.Data = data;
        this.Save = save;
        this.PlaceWindow();
        this.GoToPage(data.CurrentPage);
        Game1.keyboardDispatcher.Subscriber = this;
    }

    /*** Diseño ***/

    private void PlaceWindow()
    {
        int w = Math.Min(800, Game1.uiViewport.Width - 64);
        int h = Math.Min(680, Game1.uiViewport.Height - 64);
        this.initialize((Game1.uiViewport.Width - w) / 2, (Game1.uiViewport.Height - h) / 2, w, h, true);

        int left = this.xPositionOnScreen + Pad;
        int right = this.xPositionOnScreen + w - Pad;
        int buttonsY = this.yPositionOnScreen + h - Pad - 48;
        this.PrevButton = new Rectangle(left, buttonsY, 48, 48);
        this.NextButton = new Rectangle(left + 160, buttonsY, 48, 48);
        this.DeleteButton = new Rectangle(right - 150, buttonsY, 150, 48);
        this.NewButton = new Rectangle(this.DeleteButton.X - 162, buttonsY, 150, 48);
        int top = this.yPositionOnScreen + Pad + 48;
        this.TextArea = new Rectangle(left, top, right - left, buttonsY - 20 - top);
    }

    public override void gameWindowSizeChanged(Rectangle oldBounds, Rectangle newBounds)
    {
        this.PlaceWindow();
        this.Reflow();
    }

    /// <summary>Recalcula los saltos de línea. Los índices de Display coinciden con los de Text.</summary>
    private void Reflow()
    {
        // Un carácter que la fuente no tenga haría fallar el dibujado.
        this.Display = new string(this.Text.Select(c => c == '\n' || Font.Characters.Contains(c) ? c : '?').ToArray());
        this.Lines.Clear();

        string text = this.Display;
        int start = 0;
        while (true)
        {
            int lastSpace = -1;
            int i = start;
            while (i < text.Length && text[i] != '\n' && this.Width(start, i + 1 - start) <= this.TextArea.Width - 4)
            {
                if (text[i] == ' ')
                    lastSpace = i;
                i++;
            }

            if (i >= text.Length)
            {
                this.Lines.Add((start, text.Length - start));
                break;
            }
            if (text[i] is '\n' or ' ')
            {
                this.Lines.Add((start, i - start));
                start = i + 1;
            }
            else if (lastSpace > start)
            {
                this.Lines.Add((start, lastSpace - start));
                start = lastSpace + 1;
            }
            else
            {
                int length = Math.Max(1, i - start);
                this.Lines.Add((start, length));
                start += length;
            }
        }
        this.ShowCursor();
    }

    private float Width(int start, int length) => length <= 0 ? 0 : Font.MeasureString(this.Display.Substring(start, length)).X;

    private int CursorLine() => Math.Max(0, this.Lines.FindLastIndex(line => line.Start <= this.Cursor));

    private void ShowCursor()
    {
        int line = this.CursorLine();
        this.ScrollLine = Math.Clamp(this.ScrollLine, Math.Max(0, line - this.VisibleLines + 1), line);
        this.BlinkMs = 0;
    }

    /// <summary>Posición del texto más cercana a una coordenada horizontal de una línea.</summary>
    private int IndexAt(int line, float x)
    {
        (int start, int length) = this.Lines[Math.Clamp(line, 0, this.Lines.Count - 1)];
        for (int i = 0; i < length; i++)
        {
            if (x < (this.Width(start, i) + this.Width(start, i + 1)) / 2)
                return start + i;
        }
        return start + length;
    }

    /*** Edición ***/

    private void Insert(string raw)
    {
        this.ConfirmDelete = false;
        string clean = new(raw.Replace("\r\n", "\n").Replace('\r', '\n').Replace('\t', ' ')
            .Where(c => c == '\n' || Font.Characters.Contains(c)).ToArray());
        clean = clean[..Math.Min(clean.Length, Math.Max(0, MaxChars - this.Text.Length))];
        if (clean.Length == 0)
            return;
        this.Text = this.Text.Insert(this.Cursor, clean);
        this.Cursor += clean.Length;
        this.Changed();
    }

    private void Remove(int index)
    {
        if (index < 0 || index >= this.Text.Length)
            return;
        this.Text = this.Text.Remove(index, 1);
        this.Cursor = index;
        this.Changed();
    }

    private void Changed()
    {
        this.UnsavedMs = 0;
        this.Reflow();
    }

    private void SaveNow()
    {
        this.UnsavedMs = -1;
        this.Save();
    }

    public void RecieveTextInput(char inputChar)
    {
        if (this.AcceptText)
            this.Insert(inputChar.ToString());
    }

    public void RecieveTextInput(string text)
    {
        if (this.AcceptText)
            this.Insert(text);
    }

    public void RecieveCommandInput(char command)
    {
        if (!this.AcceptText)
            return;
        if (command == '\b')
            this.Remove(this.Cursor - 1);
        else if (command == '\r')
            this.Insert("\n");
    }

    public void RecieveSpecialInput(Keys key) { }

    // Vacío a propósito: las letras se escriben, no deben activar los atajos del juego (p. ej. E cierra menús).
    public override void receiveKeyPress(Keys key) { }

    private void Navigate(Keys key)
    {
        int line = this.CursorLine();
        (int start, int length) = this.Lines[line];
        switch (key)
        {
            case Keys.Left: this.Cursor = Math.Max(0, this.Cursor - 1); break;
            case Keys.Right: this.Cursor = Math.Min(this.Text.Length, this.Cursor + 1); break;
            case Keys.Home: this.Cursor = start; break;
            case Keys.End: this.Cursor = start + length; break;
            case Keys.Up when line > 0: this.Cursor = this.IndexAt(line - 1, this.Width(start, this.Cursor - start)); break;
            case Keys.Down when line < this.Lines.Count - 1: this.Cursor = this.IndexAt(line + 1, this.Width(start, this.Cursor - start)); break;
            case Keys.Delete: this.Remove(this.Cursor); break;
            case Keys.PageUp: this.TurnPage(-1); return;
            case Keys.PageDown: this.TurnPage(1); return;
        }
        this.ShowCursor();
    }

    /*** Páginas ***/

    private void GoToPage(int page)
    {
        this.Data.CurrentPage = page;
        this.Cursor = this.Text.Length;
        this.ScrollLine = 0;
        this.ConfirmDelete = false;
        this.Reflow();
    }

    private void TurnPage(int step)
    {
        int page = this.Data.CurrentPage + step;
        if (page < 0 || page >= this.Data.Pages.Count)
            return;
        Game1.playSound("shwip");
        this.GoToPage(page);
        this.SaveNow();
    }

    private void NewPage()
    {
        if (this.Data.Pages.Count >= MaxPages)
        {
            Game1.playSound("cancel");
            return;
        }
        this.Data.Pages.Insert(this.Data.CurrentPage + 1, "");
        this.TurnPage(1);
    }

    private void DeletePage()
    {
        // Una página con texto pide un segundo clic.
        if (this.Text.Length > 0 && !this.ConfirmDelete)
        {
            this.ConfirmDelete = true;
            Game1.playSound("smallSelect");
            return;
        }
        this.Data.Pages.RemoveAt(this.Data.CurrentPage);
        this.Data.Normalize();
        Game1.playSound("trashcan");
        this.GoToPage(this.Data.CurrentPage);
        this.SaveNow();
    }

    /*** Entrada y actualización ***/

    public override void receiveLeftClick(int x, int y, bool playSound = true)
    {
        base.receiveLeftClick(x, y, playSound);
        if (this.DeleteButton.Contains(x, y))
        {
            this.DeletePage();
            return;
        }
        this.ConfirmDelete = false;
        if (this.PrevButton.Contains(x, y))
            this.TurnPage(-1);
        else if (this.NextButton.Contains(x, y))
            this.TurnPage(1);
        else if (this.NewButton.Contains(x, y))
            this.NewPage();
        else if (this.TextArea.Contains(x, y))
        {
            this.Cursor = this.IndexAt(this.ScrollLine + (y - this.TextArea.Y) / LineHeight, x - this.TextArea.X);
            this.ShowCursor();
        }
    }

    public override void receiveScrollWheelAction(int direction)
    {
        this.ScrollLine = Math.Clamp(this.ScrollLine - Math.Sign(direction), 0, Math.Max(0, this.Lines.Count - this.VisibleLines));
    }

    public override void update(GameTime time)
    {
        base.update(time);
        double elapsed = time.ElapsedGameTime.TotalMilliseconds;
        this.BlinkMs += elapsed;

        // Guardado automático dos segundos después del último cambio.
        if (this.UnsavedMs >= 0 && (this.UnsavedMs += elapsed) > 2000)
            this.SaveNow();

        KeyboardState keyboard = Game1.input.GetKeyboardState();
        // Evita que la tecla con la que se abre el bloc se escriba dentro.
        if (!this.AcceptText && keyboard.GetPressedKeys().Length == 0)
            this.AcceptText = true;

        Keys pressed = NavigationKeys.FirstOrDefault(keyboard.IsKeyDown, Keys.None);
        if (pressed != this.HeldKey)
        {
            this.HeldKey = pressed;
            this.RepeatMs = 400;
            if (pressed != Keys.None)
                this.Navigate(pressed);
        }
        else if (pressed != Keys.None && (this.RepeatMs -= elapsed) <= 0)
        {
            this.RepeatMs = 40;
            this.Navigate(pressed);
        }
    }

    /*** Dibujo ***/

    public override void draw(SpriteBatch b)
    {
        b.Draw(Game1.fadeToBlackRect, new Rectangle(0, 0, Game1.uiViewport.Width, Game1.uiViewport.Height), Color.Black * 0.5f);
        drawTextureBox(b, this.xPositionOnScreen, this.yPositionOnScreen, this.width, this.height, Color.White);
        Utility.drawTextWithShadow(b, "Bloc de notas", Game1.dialogueFont, new Vector2(this.TextArea.X, this.yPositionOnScreen + 28), Game1.textColor);

        int last = Math.Min(this.Lines.Count, this.ScrollLine + this.VisibleLines);
        for (int row = 0; row < this.VisibleLines; row++)
            b.Draw(Game1.staminaRect, new Rectangle(this.TextArea.X, this.TextArea.Y + (row + 1) * LineHeight - 2, this.TextArea.Width, 2), Game1.textColor * 0.15f);
        for (int i = this.ScrollLine; i < last; i++)
        {
            (int start, int length) = this.Lines[i];
            b.DrawString(Font, this.Display.Substring(start, length), new Vector2(this.TextArea.X, this.TextArea.Y + (i - this.ScrollLine) * LineHeight), Game1.textColor);
        }

        int cursorLine = this.CursorLine();
        if (this.BlinkMs % 1000 < 500 && cursorLine >= this.ScrollLine && cursorLine < last)
        {
            (int start, int length) = this.Lines[cursorLine];
            int x = this.TextArea.X + (int)this.Width(start, Math.Min(length, this.Cursor - start));
            b.Draw(Game1.staminaRect, new Rectangle(x, this.TextArea.Y + (cursorLine - this.ScrollLine) * LineHeight, 3, LineHeight - 4), Game1.textColor);
        }

        DrawButton(b, this.PrevButton, "<", this.Data.CurrentPage > 0);
        DrawButton(b, this.NextButton, ">", this.Data.CurrentPage < this.Data.Pages.Count - 1);
        DrawCentered(b, $"{this.Data.CurrentPage + 1} / {this.Data.Pages.Count}",
            new Rectangle(this.PrevButton.Right, this.PrevButton.Y, this.NextButton.X - this.PrevButton.Right, 48), 1f);
        DrawButton(b, this.NewButton, "Nueva", this.Data.Pages.Count < MaxPages);
        DrawButton(b, this.DeleteButton, this.ConfirmDelete ? "Seguro?" : "Borrar", true);

        base.draw(b);
        this.drawMouse(b);
    }

    private static void DrawButton(SpriteBatch b, Rectangle area, string label, bool enabled)
    {
        bool hover = enabled && area.Contains(Game1.getMouseX(true), Game1.getMouseY(true));
        drawTextureBox(b, Game1.mouseCursors, new Rectangle(432, 439, 9, 9), area.X, area.Y, area.Width, area.Height,
            hover ? Color.Wheat : Color.White * (enabled ? 1f : 0.5f), 4f, false);
        DrawCentered(b, label, area, enabled ? 1f : 0.4f);
    }

    private static void DrawCentered(SpriteBatch b, string label, Rectangle area, float alpha)
    {
        Vector2 size = Font.MeasureString(label);
        b.DrawString(Font, label, new Vector2((int)(area.Center.X - size.X / 2), (int)(area.Center.Y - size.Y / 2) + 2), Game1.textColor * alpha);
    }
}
