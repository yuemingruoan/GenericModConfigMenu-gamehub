using System;
using System.Globalization;
using GameHub.ModRuntime;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using StardewValley;
using StardewValley.Menus;

namespace GameHub.Stardew.GenericModConfigMenu;

internal sealed class ModConfigMenu : IClickableMenu
{
    private const int RowHeight = 56;
    private const int Padding = 36;

    private readonly ModConfigEntry _entry;
    private readonly Action _onBack;
    private readonly Action _onCloseAll;

    private int _scrollIndex;
    private int _visibleRows;
    private string? _hoverTooltip;
    private int _capturingKeybindIndex = -1;
    private int _editingTextIndex = -1;

    private Rectangle _backButton;
    private Rectangle _resetButton;
    private Rectangle _saveButton;
    private Rectangle _scrollUpRect;
    private Rectangle _scrollDownRect;

    public ModConfigMenu(ModConfigEntry entry, Action onBack, Action onCloseAll)
        : base(0, 0, 0, 0, showUpperRightCloseButton: true)
    {
        _entry = entry;
        _onBack = onBack;
        _onCloseAll = onCloseAll;
        RecalculateLayout();
    }

    private void RecalculateLayout()
    {
        width = Math.Min(900, Math.Max(580, Game1.uiViewport.Width - 100));
        height = Math.Min(680, Math.Max(440, Game1.uiViewport.Height - 100));
        xPositionOnScreen = (Game1.uiViewport.Width - width) / 2;
        yPositionOnScreen = (Game1.uiViewport.Height - height) / 2;

        initializeUpperRightCloseButton();
        _visibleRows = Math.Max(1, (height - 200) / RowHeight);

        int btnY = yPositionOnScreen + height - 74;
        _backButton = new Rectangle(xPositionOnScreen + Padding, btnY, 130, 50);
        _resetButton = new Rectangle(xPositionOnScreen + (width - 210) / 2, btnY, 210, 50);
        _saveButton = new Rectangle(xPositionOnScreen + width - Padding - 190, btnY, 190, 50);

        _scrollUpRect = new Rectangle(xPositionOnScreen + width - 58, yPositionOnScreen + 96, 40, 44);
        _scrollDownRect = new Rectangle(xPositionOnScreen + width - 58, yPositionOnScreen + height - 134, 40, 44);
    }

    public override void gameWindowSizeChanged(Rectangle oldBounds, Rectangle newBounds)
    {
        base.gameWindowSizeChanged(oldBounds, newBounds);
        RecalculateLayout();
    }

    public override void receiveScrollWheelAction(int direction)
    {
        int maxScroll = Math.Max(0, _entry.Options.Count - _visibleRows);
        if (direction > 0 && _scrollIndex > 0)
        {
            _scrollIndex--;
            Game1.playSound("shiny4");
        }
        else if (direction < 0 && _scrollIndex < maxScroll)
        {
            _scrollIndex++;
            Game1.playSound("shiny4");
        }
    }

    public override void receiveKeyPress(Keys key)
    {
        if (_capturingKeybindIndex >= 0)
        {
            if (key == Keys.Escape)
            {
                _capturingKeybindIndex = -1;
                Game1.playSound("bigDeSelect");
                return;
            }

            if (TryMapKey(key, out GhButton btn))
            {
                _entry.Options[_capturingKeybindIndex].SetKeybind?.Invoke(btn);
                _capturingKeybindIndex = -1;
                Game1.playSound("coin");
            }
            return;
        }

        if (_editingTextIndex >= 0)
        {
            var opt = _entry.Options[_editingTextIndex];
            string cur = opt.GetText?.Invoke() ?? "";
            if (key == Keys.Escape || key == Keys.Enter)
            {
                _editingTextIndex = -1;
                Game1.playSound("smallSelect");
                return;
            }
            if (key == Keys.Back)
            {
                if (cur.Length > 0)
                    opt.SetText?.Invoke(cur.Substring(0, cur.Length - 1));
                return;
            }
            char? ch = KeyToPrintableChar(key);
            if (ch.HasValue)
            {
                opt.SetText?.Invoke(cur + ch.Value);
            }
            return;
        }

        if (key == Keys.Escape)
        {
            Game1.playSound("bigDeSelect");
            _onBack();
            return;
        }

        base.receiveKeyPress(key);
    }

    public override void performHoverAction(int x, int y)
    {
        base.performHoverAction(x, y);
        _hoverTooltip = null;

        int listX = xPositionOnScreen + Padding;
        int listY = yPositionOnScreen + 96;
        int listW = width - Padding * 2 - 44;

        for (int i = 0; i < _visibleRows; i++)
        {
            int idx = _scrollIndex + i;
            if (idx >= _entry.Options.Count) break;
            var rowRect = new Rectangle(listX, listY + i * RowHeight, listW, RowHeight - 6);
            if (rowRect.Contains(x, y))
            {
                _hoverTooltip = _entry.Options[idx].Tooltip?.Invoke();
                break;
            }
        }
    }

    public override void receiveLeftClick(int x, int y, bool playSound = true)
    {
        if (upperRightCloseButton != null && upperRightCloseButton.containsPoint(x, y))
        {
            Game1.playSound("bigDeSelect");
            _onCloseAll();
            return;
        }

        if (_backButton.Contains(x, y))
        {
            Game1.playSound("bigDeSelect");
            _onBack();
            return;
        }

        if (_resetButton.Contains(x, y))
        {
            _entry.Reset();
            Game1.playSound("drumkit6");
            return;
        }

        if (_saveButton.Contains(x, y))
        {
            _entry.Save();
            Game1.playSound("money");
            _onCloseAll();
            return;
        }

        int maxScroll = Math.Max(0, _entry.Options.Count - _visibleRows);
        if (_scrollUpRect.Contains(x, y) && _scrollIndex > 0)
        {
            _scrollIndex--;
            Game1.playSound("shwip");
            return;
        }
        if (_scrollDownRect.Contains(x, y) && _scrollIndex < maxScroll)
        {
            _scrollIndex++;
            Game1.playSound("shwip");
            return;
        }

        int listX = xPositionOnScreen + Padding;
        int listY = yPositionOnScreen + 96;
        int listW = width - Padding * 2 - 44;
        int ctrlX = listX + listW - 260;

        for (int i = 0; i < _visibleRows; i++)
        {
            int idx = _scrollIndex + i;
            if (idx >= _entry.Options.Count) break;

            var opt = _entry.Options[idx];
            int rowY = listY + i * RowHeight;
            var rowRect = new Rectangle(listX, rowY, listW, RowHeight - 6);
            if (!rowRect.Contains(x, y)) continue;

            _capturingKeybindIndex = -1;
            _editingTextIndex = -1;

            switch (opt.Kind)
            {
                case ConfigOptionKind.Bool:
                    bool current = opt.GetBool?.Invoke() ?? false;
                    opt.SetBool?.Invoke(!current);
                    Game1.playSound("drumkit6");
                    return;

                case ConfigOptionKind.Int:
                {
                    var minusRect = new Rectangle(ctrlX, rowY + 6, 44, 38);
                    var plusRect = new Rectangle(ctrlX + 216, rowY + 6, 44, 38);
                    int cur = opt.GetInt?.Invoke() ?? 0;
                    int step = Math.Max(1, opt.IntervalInt);
                    if (minusRect.Contains(x, y))
                    {
                        int next = cur - step;
                        if (opt.MinInt.HasValue) next = Math.Max(opt.MinInt.Value, next);
                        opt.SetInt?.Invoke(next);
                        Game1.playSound("drumkit6");
                    }
                    else if (plusRect.Contains(x, y))
                    {
                        int next = cur + step;
                        if (opt.MaxInt.HasValue) next = Math.Min(opt.MaxInt.Value, next);
                        opt.SetInt?.Invoke(next);
                        Game1.playSound("drumkit6");
                    }
                    return;
                }

                case ConfigOptionKind.Float:
                {
                    var minusRect = new Rectangle(ctrlX, rowY + 6, 44, 38);
                    var plusRect = new Rectangle(ctrlX + 216, rowY + 6, 44, 38);
                    float cur = opt.GetFloat?.Invoke() ?? 0f;
                    float step = opt.IntervalFloat > 0f ? opt.IntervalFloat : 0.1f;
                    if (minusRect.Contains(x, y))
                    {
                        float next = (float)Math.Round(cur - step, 3);
                        if (opt.MinFloat.HasValue) next = Math.Max(opt.MinFloat.Value, next);
                        opt.SetFloat?.Invoke(next);
                        Game1.playSound("drumkit6");
                    }
                    else if (plusRect.Contains(x, y))
                    {
                        float next = (float)Math.Round(cur + step, 3);
                        if (opt.MaxFloat.HasValue) next = Math.Min(opt.MaxFloat.Value, next);
                        opt.SetFloat?.Invoke(next);
                        Game1.playSound("drumkit6");
                    }
                    return;
                }

                case ConfigOptionKind.Text:
                {
                    if (opt.AllowedValues != null && opt.AllowedValues.Length > 0)
                    {
                        var prevRect = new Rectangle(ctrlX, rowY + 6, 44, 38);
                        var nextRect = new Rectangle(ctrlX + 216, rowY + 6, 44, 38);
                        string cur = opt.GetText?.Invoke() ?? "";
                        int pos = Array.FindIndex(opt.AllowedValues, v => string.Equals(v, cur, StringComparison.OrdinalIgnoreCase));
                        if (pos < 0) pos = 0;

                        if (prevRect.Contains(x, y))
                            pos = (pos - 1 + opt.AllowedValues.Length) % opt.AllowedValues.Length;
                        else if (nextRect.Contains(x, y) || new Rectangle(ctrlX, rowY, 260, 46).Contains(x, y))
                            pos = (pos + 1) % opt.AllowedValues.Length;

                        opt.SetText?.Invoke(opt.AllowedValues[pos]);
                        Game1.playSound("drumkit6");
                    }
                    else
                    {
                        _editingTextIndex = idx;
                        Game1.playSound("smallSelect");
                    }
                    return;
                }

                case ConfigOptionKind.Keybind:
                    _capturingKeybindIndex = idx;
                    Game1.playSound("breathin");
                    return;
            }
        }
    }

    public override void draw(SpriteBatch b)
    {
        if (Game1.activeClickableMenu == this)
            b.Draw(Game1.fadeToBlackRect, new Rectangle(0, 0, Game1.uiViewport.Width, Game1.uiViewport.Height), Color.Black * 0.55f);

        drawTextureBox(b, Game1.menuTexture, new Rectangle(0, 256, 60, 60), xPositionOnScreen, yPositionOnScreen, width, height, Color.White);

        string title = ModI18n.LocalizeModName(_entry.ModId, _entry.ModName);
        Vector2 titleSize = Game1.dialogueFont.MeasureString(title);
        Utility.drawTextWithShadow(
            b, title, Game1.dialogueFont,
            new Vector2(xPositionOnScreen + (width - titleSize.X) / 2f, yPositionOnScreen + 24),
            Game1.textColor);

        int listX = xPositionOnScreen + Padding;
        int listY = yPositionOnScreen + 96;
        int listW = width - Padding * 2 - 44;
        int ctrlX = listX + listW - 260;

        for (int i = 0; i < _visibleRows; i++)
        {
            int idx = _scrollIndex + i;
            if (idx >= _entry.Options.Count) break;

            var opt = _entry.Options[idx];
            int rowY = listY + i * RowHeight;
            string label = opt.Name();

            switch (opt.Kind)
            {
                case ConfigOptionKind.SectionTitle:
                    Utility.drawTextWithShadow(b, label, Game1.dialogueFont, new Vector2(listX, rowY + 4), Color.DarkRed);
                    break;

                case ConfigOptionKind.Paragraph:
                    b.DrawString(Game1.smallFont, label, new Vector2(listX, rowY + 12), Color.SaddleBrown);
                    break;

                case ConfigOptionKind.Bool:
                {
                    bool val = opt.GetBool?.Invoke() ?? false;
                    Utility.drawTextWithShadow(
                        b,
                        label,
                        Game1.smallFont,
                        new Vector2(listX, rowY + 12),
                        val ? new Color(24, 110, 38) : Game1.textColor);
                    DrawBoolToggle(b, new Rectangle(ctrlX + 80, rowY + 8, 100, 34), val);
                    break;
                }

                case ConfigOptionKind.Int:
                {
                    Utility.drawTextWithShadow(b, label, Game1.smallFont, new Vector2(listX, rowY + 12), Game1.textColor);
                    int val = opt.GetInt?.Invoke() ?? 0;
                    string text = opt.FormatInt != null ? opt.FormatInt(val) : val.ToString(CultureInfo.InvariantCulture);
                    DrawStepper(b, ctrlX, rowY + 6, text);
                    break;
                }

                case ConfigOptionKind.Float:
                {
                    Utility.drawTextWithShadow(b, label, Game1.smallFont, new Vector2(listX, rowY + 12), Game1.textColor);
                    float val = opt.GetFloat?.Invoke() ?? 0f;
                    string text = opt.FormatFloat != null ? opt.FormatFloat(val) : val.ToString("0.##", CultureInfo.InvariantCulture);
                    DrawStepper(b, ctrlX, rowY + 6, text);
                    break;
                }

                case ConfigOptionKind.Text:
                {
                    Utility.drawTextWithShadow(b, label, Game1.smallFont, new Vector2(listX, rowY + 12), Game1.textColor);
                    string raw = opt.GetText?.Invoke() ?? "";
                    string display = opt.FormatAllowedValue != null ? opt.FormatAllowedValue(raw) : raw;
                    if (opt.AllowedValues != null && opt.AllowedValues.Length > 0)
                    {
                        DrawStepper(b, ctrlX, rowY + 6, display, "<", ">");
                    }
                    else
                    {
                        bool editing = _editingTextIndex == idx;
                        DrawPill(b, new Rectangle(ctrlX, rowY + 6, 260, 38), editing ? display + "_" : display, editing ? Color.LightGoldenrodYellow : Color.White);
                    }
                    break;
                }

                case ConfigOptionKind.Keybind:
                {
                    Utility.drawTextWithShadow(b, label, Game1.smallFont, new Vector2(listX, rowY + 12), Game1.textColor);
                    bool capturing = _capturingKeybindIndex == idx;
                    string text = capturing ? ModI18n.Get("config.press_key", "Press key...") : (opt.GetKeybind?.Invoke() ?? GhButton.None).ToString();
                    DrawPill(b, new Rectangle(ctrlX, rowY + 6, 260, 38), text, capturing ? Color.LightGoldenrodYellow : Color.White);
                    break;
                }
            }
        }

        if (_entry.Options.Count > _visibleRows)
        {
            if (_scrollIndex > 0)
                b.Draw(Game1.mouseCursors, _scrollUpRect, new Rectangle(421, 459, 11, 12), Color.White);
            if (_scrollIndex < _entry.Options.Count - _visibleRows)
                b.Draw(Game1.mouseCursors, _scrollDownRect, new Rectangle(421, 472, 11, 12), Color.White);
        }

        DrawButton(b, _backButton, ModI18n.Get("config.back", "Back"));
        DrawButton(b, _resetButton, ModI18n.Get("config.reset", "Reset Defaults"));
        DrawButton(b, _saveButton, ModI18n.Get("config.save", "Save & Close"));

        upperRightCloseButton?.draw(b);

        if (!string.IsNullOrWhiteSpace(_hoverTooltip))
            drawHoverText(b, _hoverTooltip, Game1.smallFont);

        drawMouse(b);
    }

    private static void DrawBoolToggle(SpriteBatch b, Rectangle rect, bool value)
    {
        Color fill = value ? new Color(46, 139, 64) : new Color(138, 118, 96);
        Color border = value ? new Color(24, 86, 36) : new Color(92, 74, 58);

        if (Game1.staminaRect != null)
        {
            b.Draw(Game1.staminaRect, new Rectangle(rect.X - 2, rect.Y - 2, rect.Width + 4, rect.Height + 4), border);
            b.Draw(Game1.staminaRect, rect, fill);
        }

        string text = value ? ModI18n.Get("toggle.on", "ON") : ModI18n.Get("toggle.off", "OFF");
        Vector2 size = Game1.smallFont.MeasureString(text);
        Vector2 pos = new Vector2(
            rect.X + (rect.Width - size.X) / 2f,
            rect.Y + (rect.Height - size.Y) / 2f + 1f);
        b.DrawString(Game1.smallFont, text, pos + new Vector2(1, 1), Color.Black * 0.45f);
        b.DrawString(Game1.smallFont, text, pos, Color.White);
    }

    private static void DrawStepper(SpriteBatch b, int x, int y, string valueText, string leftLabel = "-", string rightLabel = "+")
    {
        DrawPill(b, new Rectangle(x, y, 44, 38), leftLabel, Color.White);
        DrawPill(b, new Rectangle(x + 48, y, 164, 38), valueText, Color.White);
        DrawPill(b, new Rectangle(x + 216, y, 44, 38), rightLabel, Color.White);
    }

    private static void DrawPill(SpriteBatch b, Rectangle rect, string text, Color tint)
    {
        drawTextureBox(b, Game1.menuTexture, new Rectangle(0, 256, 60, 60), rect.X, rect.Y, rect.Width, rect.Height, tint, 0.75f, drawShadow: false);
        Vector2 size = Game1.smallFont.MeasureString(text);
        b.DrawString(
            Game1.smallFont,
            text,
            new Vector2(rect.X + (rect.Width - size.X) / 2f, rect.Y + (rect.Height - size.Y) / 2f + 1),
            Game1.textColor);
    }

    private static void DrawButton(SpriteBatch b, Rectangle rect, string text)
    {
        bool hovered = rect.Contains(Game1.getMouseX(true), Game1.getMouseY(true));
        drawTextureBox(b, Game1.menuTexture, new Rectangle(0, 256, 60, 60), rect.X, rect.Y, rect.Width, rect.Height, hovered ? Color.Wheat : Color.White, 1f, drawShadow: false);
        Vector2 size = Game1.smallFont.MeasureString(text);
        Utility.drawTextWithShadow(
            b, text, Game1.smallFont,
            new Vector2(rect.X + (rect.Width - size.X) / 2f, rect.Y + (rect.Height - size.Y) / 2f + 2),
            Game1.textColor);
    }

    private static bool TryMapKey(Keys key, out GhButton button)
    {
        if (key == Keys.Back) { button = GhButton.Backspace; return true; }
        return Enum.TryParse(key.ToString(), ignoreCase: true, out button);
    }

    private static char? KeyToPrintableChar(Keys key)
    {
        if (key >= Keys.A && key <= Keys.Z) return (char)('a' + (key - Keys.A));
        if (key >= Keys.D0 && key <= Keys.D9) return (char)('0' + (key - Keys.D0));
        return key switch
        {
            Keys.Space => ' ',
            Keys.OemMinus => '-',
            Keys.OemPeriod => '.',
            Keys.OemComma => ',',
            _ => null
        };
    }
}
