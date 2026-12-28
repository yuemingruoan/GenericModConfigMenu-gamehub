using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using StardewValley;
using StardewValley.Menus;

namespace GameHub.Stardew.GenericModConfigMenu;

internal sealed class ModListMenu : IClickableMenu
{
    private const int RowHeight = 84;
    private const int Padding = 36;
    private const int ListTopOffset = 114;

    private readonly ConfigRegistry _registry;
    private readonly bool _isTitleScreen;
    private readonly Action _onClose;
    private readonly List<ModConfigEntry> _mods;

    private int _scrollIndex;
    private int _visibleRows;
    private Rectangle _scrollUpRect;
    private Rectangle _scrollDownRect;
    private int _hoveredIndex = -1;

    public ModListMenu(ConfigRegistry registry, bool isTitleScreen, Action onClose)
        : base(0, 0, 0, 0, showUpperRightCloseButton: true)
    {
        _registry = registry;
        _isTitleScreen = isTitleScreen;
        _onClose = onClose;
        _mods = registry.GetAllOrdered(isTitleScreen);
        RecalculateLayout();
    }

    private void RecalculateLayout()
    {
        width = Math.Min(820, Math.Max(520, Game1.uiViewport.Width - 120));
        height = Math.Min(640, Math.Max(400, Game1.uiViewport.Height - 120));
        xPositionOnScreen = (Game1.uiViewport.Width - width) / 2;
        yPositionOnScreen = (Game1.uiViewport.Height - height) / 2;

        initializeUpperRightCloseButton();
        _visibleRows = Math.Max(1, (height - ListTopOffset - 36) / RowHeight);
        _scrollUpRect = new Rectangle(xPositionOnScreen + width - 64, yPositionOnScreen + ListTopOffset, 44, 48);
        _scrollDownRect = new Rectangle(xPositionOnScreen + width - 64, yPositionOnScreen + height - 88, 44, 48);
    }

    public override void gameWindowSizeChanged(Rectangle oldBounds, Rectangle newBounds)
    {
        base.gameWindowSizeChanged(oldBounds, newBounds);
        RecalculateLayout();
    }

    public override void receiveScrollWheelAction(int direction)
    {
        base.receiveScrollWheelAction(direction);
        int maxScroll = Math.Max(0, _mods.Count - _visibleRows);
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
        if (key == Keys.Escape)
        {
            CloseMenu();
            return;
        }
        base.receiveKeyPress(key);
    }

    public override void performHoverAction(int x, int y)
    {
        base.performHoverAction(x, y);
        _hoveredIndex = GetRowIndexAt(x, y);
    }

    public override void receiveLeftClick(int x, int y, bool playSound = true)
    {
        if (upperRightCloseButton != null && upperRightCloseButton.containsPoint(x, y))
        {
            CloseMenu();
            return;
        }

        int maxScroll = Math.Max(0, _mods.Count - _visibleRows);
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

        int clicked = GetRowIndexAt(x, y);
        if (clicked >= 0 && clicked < _mods.Count)
        {
            Game1.playSound("bigSelect");
            var target = _mods[clicked];
            OpenChild(new ModConfigMenu(target, () => OpenChild(new ModListMenu(_registry, _isTitleScreen, _onClose)), _onClose));
        }
    }

    private void OpenChild(IClickableMenu child)
    {
        if (_isTitleScreen)
            TitleMenu.subMenu = child;
        else
            Game1.activeClickableMenu = child;
    }

    private void CloseMenu()
    {
        Game1.playSound("bigDeSelect");
        _onClose();
    }

    private int GetRowIndexAt(int x, int y)
    {
        int listX = xPositionOnScreen + Padding;
        int listY = yPositionOnScreen + ListTopOffset;
        int listW = width - Padding * 2 - 48;

        for (int i = 0; i < _visibleRows; i++)
        {
            int idx = _scrollIndex + i;
            if (idx >= _mods.Count) break;
            var rowRect = new Rectangle(listX, listY + i * RowHeight, listW, RowHeight - 8);
            if (rowRect.Contains(x, y))
                return idx;
        }
        return -1;
    }

    public override void draw(SpriteBatch b)
    {
        if (!_isTitleScreen)
            b.Draw(Game1.fadeToBlackRect, new Rectangle(0, 0, Game1.uiViewport.Width, Game1.uiViewport.Height), Color.Black * 0.55f);

        drawTextureBox(b, Game1.menuTexture, new Rectangle(0, 256, 60, 60), xPositionOnScreen, yPositionOnScreen, width, height, Color.White);

        string title = ModI18n.Format("list.title", "GameHub Mod Configuration ({0})", _mods.Count);
        Vector2 titleSize = Game1.dialogueFont.MeasureString(title);
        Utility.drawTextWithShadow(
            b, title, Game1.dialogueFont,
            new Vector2(xPositionOnScreen + (width - titleSize.X) / 2f, yPositionOnScreen + 22),
            Game1.textColor);

        string subtitle = ModI18n.Get("list.subtitle", "Showing mods registered with Generic Mod Config Menu");
        Vector2 subtitleSize = Game1.smallFont.MeasureString(subtitle);
        b.DrawString(
            Game1.smallFont,
            subtitle,
            new Vector2(xPositionOnScreen + (width - subtitleSize.X) / 2f, yPositionOnScreen + 74),
            Color.SaddleBrown * 0.85f);

        int listX = xPositionOnScreen + Padding;
        int listY = yPositionOnScreen + ListTopOffset;
        int listW = width - Padding * 2 - 48;

        if (_mods.Count == 0)
        {
            Utility.drawTextWithShadow(
                b,
                ModI18n.Get("list.empty", "No configurable GameHub mods registered yet."),
                Game1.smallFont,
                new Vector2(listX + 12, listY + 20),
                Game1.textColor);
        }
        else
        {
            for (int i = 0; i < _visibleRows; i++)
            {
                int idx = _scrollIndex + i;
                if (idx >= _mods.Count) break;

                ModConfigEntry entry = _mods[idx];
                var rowRect = new Rectangle(listX, listY + i * RowHeight, listW, RowHeight - 8);
                Color tint = idx == _hoveredIndex ? Color.Wheat : Color.White;

                drawTextureBox(b, Game1.menuTexture, new Rectangle(0, 256, 60, 60), rowRect.X, rowRect.Y, rowRect.Width, rowRect.Height, tint, 1f, drawShadow: false);

                string countLabel = entry.Options.Count == 1
                    ? ModI18n.Format("list.option_single", "{0} option", entry.Options.Count)
                    : ModI18n.Format("list.option_plural", "{0} options", entry.Options.Count);
                Vector2 countSize = Game1.smallFont.MeasureString(countLabel);
                float maxNameWidth = Math.Max(120f, rowRect.Width - countSize.X - 56f);
                string localizedModName = ModI18n.LocalizeModName(entry.ModId, entry.ModName);
                string displayName = TruncateToWidth(localizedModName, Game1.smallFont, maxNameWidth);

                Utility.drawTextWithShadow(
                    b,
                    displayName,
                    Game1.smallFont,
                    new Vector2(rowRect.X + 20, rowRect.Y + 11),
                    Game1.textColor);

                b.DrawString(
                    Game1.smallFont,
                    countLabel,
                    new Vector2(rowRect.Right - countSize.X - 20, rowRect.Y + 12),
                    Color.SaddleBrown * 0.9f);

                string modIdLine = TruncateToWidth(entry.ModId, Game1.smallFont, Math.Max(120f, rowRect.Width - 40f));
                b.DrawString(
                    Game1.smallFont,
                    modIdLine,
                    new Vector2(rowRect.X + 20, rowRect.Y + 42),
                    Color.SaddleBrown * 0.78f);
            }
        }

        if (_mods.Count > _visibleRows)
        {
            if (_scrollIndex > 0)
                b.Draw(Game1.mouseCursors, _scrollUpRect, new Rectangle(421, 459, 11, 12), Color.White);
            if (_scrollIndex < _mods.Count - _visibleRows)
                b.Draw(Game1.mouseCursors, _scrollDownRect, new Rectangle(421, 472, 11, 12), Color.White);
        }

        upperRightCloseButton?.draw(b);
        drawMouse(b);
    }

    private static string TruncateToWidth(string text, SpriteFont font, float maxWidth)
    {
        if (string.IsNullOrEmpty(text) || font.MeasureString(text).X <= maxWidth)
            return text;

        const string ellipsis = "...";
        int len = text.Length;
        while (len > 1 && font.MeasureString(text.Substring(0, len) + ellipsis).X > maxWidth)
            len--;

        return text.Substring(0, len) + ellipsis;
    }
}
