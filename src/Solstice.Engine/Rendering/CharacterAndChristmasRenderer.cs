using SkiaSharp;
using Solstice.Core.Models;
using Solstice.Engine.Simulation;

namespace Solstice.Engine.Rendering;

/// <summary>
/// Renders all interactive desktop entities: Ember the Fox, Snowmen & Snowballs,
/// Santa & Reindeer Sleigh, Christmas Trees, Daily Gifts, Snowplough, Slingshot Mini-Game, and Collectibles.
/// </summary>
public sealed class CharacterAndChristmasRenderer : IDisposable
{
    private readonly SKPaint _fill = new() { IsAntialias = true, Style = SKPaintStyle.Fill };
    private readonly SKPaint _stroke = new() { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeCap = SKStrokeCap.Round };
    private readonly SKPaint _glow = new() { IsAntialias = true, Style = SKPaintStyle.Fill, MaskFilter = SKMaskFilter.CreateBlur(SKBlurStyle.Normal, 6f) };
    private readonly SKPaint _text = new() { IsAntialias = true, TextSize = 15f, Typeface = SKTypeface.FromFamilyName("Segoe UI", SKFontStyle.Bold) };
    private readonly SKPath _path = new();

    public void RenderAll(
        SKCanvas canvas,
        float monitorWidth,
        float groundY,
        AppSettings settings,
        WorldState world,
        DesktopFoxEntity fox,
        SnowmanSystem snowmen,
        ChristmasSystem christmas,
        SlingshotGame slingshot,
        CollectiblesSystem collectibles)
    {
        // 1. Christmas Trees (background desktop props)
        if (settings.Christmas.Enabled && settings.Christmas.ShowTrees)
        {
            foreach (var tree in world.ChristmasTrees)
                DrawChristmasTree(canvas, tree, monitorWidth, groundY, christmas.AnimTime);
        }

        // 2. Daily Christmas Gift
        if (settings.Christmas.Enabled && settings.Christmas.DailyGiftEnabled && !world.DailyGifts.IsOpenedToday(DateTime.Now))
        {
            DrawDailyGift(canvas, monitorWidth - 96f, groundY, christmas.AnimTime);
        }

        // 3. Snowmen & Snowball Build Piles
        foreach (var pile in snowmen.BuildPiles)
            DrawBuildPile(canvas, pile, groundY);

        foreach (var sm in world.Snowmen)
            DrawSnowman(canvas, sm, monitorWidth, groundY, snowmen.AnimTime);

        foreach (var sb in snowmen.Snowballs)
            DrawSnowball(canvas, sb);

        // 4. Desktop Fox (Ember)
        if (settings.Fox.Visible)
            DrawFox(canvas, fox, settings.Fox);

        // 5. Taskbar Snowplough
        if (settings.Christmas.Enabled && christmas.Plough.Active)
            DrawSnowplough(canvas, christmas.Plough, groundY);

        // 6. Santa & Reindeer Sleigh
        if (settings.Christmas.Enabled && christmas.Santa.Active)
            DrawSantaSleigh(canvas, christmas.Santa, christmas.AnimTime);

        // 7. Slingshot Mini-Game
        if (settings.ActiveMiniGame == MiniGameMode.Slingshot)
            DrawSlingshotGame(canvas, slingshot);

        // 8. Hidden Seasonal Collectible
        if (collectibles.ActiveItem is not null)
            DrawCollectible(canvas, collectibles.ActiveItem);
    }

    private void DrawFox(SKCanvas canvas, DesktopFoxEntity fox, FoxConfig cfg)
    {
        float s = Math.Clamp(cfg.Scale, 0.6f, 1.8f);
        canvas.Save();
        canvas.Translate(fox.X, fox.Y);
        canvas.Scale(fox.FacingRight ? s : -s, s);

        bool walking = fox.State is FoxBehaviorState.Walking or FoxBehaviorState.FollowingMouse or FoxBehaviorState.InspectingSnowman;
        bool sleeping = fox.State == FoxBehaviorState.Sleeping;
        bool sitting = fox.State is FoxBehaviorState.Sitting or FoxBehaviorState.LookingAround or FoxBehaviorState.HappyPetted;
        bool stretching = fox.State == FoxBehaviorState.Stretching;

        float bob = walking ? MathF.Abs(MathF.Sin(fox.AnimTime * 9f)) * 2.5f : 0f;
        float legSwing = walking ? MathF.Sin(fox.AnimTime * 9f) * 7f : 0f;
        float tailWag = MathF.Sin(fox.TailWagPhase) * (fox.State == FoxBehaviorState.HappyPetted ? 16f : 7f);

        // Soft ground shadow
        _fill.Color = new SKColor(0, 0, 0, 50);
        canvas.DrawOval(0, -1f, 26f, 4.5f, _fill);

        var furOrange = new SKColor(232, 108, 42);
        var furDark = new SKColor(186, 74, 24);
        var cream = new SKColor(255, 244, 232);
        var pawDark = new SKColor(58, 36, 28);

        if (sleeping)
        {
            // Curled-up sleeping fox
            _fill.Color = furOrange;
            canvas.DrawOval(0, -14f, 24f, 13f, _fill);
            // Fluffy tail wrapped around nose
            _fill.Color = furDark;
            canvas.DrawOval(-4f, -9f, 22f, 7f, _fill);
            _fill.Color = cream;
            canvas.DrawOval(12f, -8f, 8f, 5f, _fill);
            // Head tucked
            _fill.Color = furOrange;
            canvas.DrawCircle(12f, -18f, 11f, _fill);
            // Ears
            DrawTriangle(canvas, 6f, -26f, 12f, -35f, 16f, -25f, furOrange);
            // Closed peaceful eye
            _stroke.Color = pawDark;
            _stroke.StrokeWidth = 1.6f;
            canvas.DrawArc(new SKRect(12f, -20f, 19f, -15f), 15, 150, false, _stroke);
            canvas.Restore();
            return;
        }

        // Bushy wagging tail
        canvas.Save();
        canvas.Translate(-18f, -16f - bob);
        canvas.RotateDegrees(-18f + tailWag);
        _fill.Color = furOrange;
        canvas.DrawOval(-12f, -4f, 16f, 7.5f, _fill);
        _fill.Color = cream;
        canvas.DrawOval(-24f, -5f, 7f, 5.5f, _fill);
        canvas.Restore();

        // Legs
        _stroke.Color = pawDark;
        _stroke.StrokeWidth = 4.2f;
        if (sitting)
        {
            canvas.DrawLine(8f, -14f, 10f, -2f, _stroke);
            canvas.DrawLine(-6f, -11f, -2f, -2f, _stroke);
        }
        else
        {
            canvas.DrawLine(-12f, -14f, -12f - legSwing, -2f, _stroke);
            canvas.DrawLine(-5f, -14f, -5f + legSwing, -2f, _stroke);
            canvas.DrawLine(9f, -14f, 9f + legSwing, -2f, _stroke);
            canvas.DrawLine(15f, -14f, 15f - legSwing, -2f, _stroke);
        }

        // Torso
        float bodyY = sitting ? -18f : (stretching ? -15f : -19f - bob);
        float bodyRx = stretching ? 24f : (sitting ? 15f : 19f);
        float bodyRy = sitting ? 13f : 10.5f;
        _fill.Color = furOrange;
        canvas.DrawOval(0, bodyY, bodyRx, bodyRy, _fill);

        // Cream chest
        _fill.Color = cream;
        canvas.DrawOval(10f, bodyY + 2f, 9f, 7f, _fill);

        // Head
        float headX = sitting ? 12f : (stretching ? 22f : 17f);
        float headY = sitting ? -33f : (stretching ? -24f : -28f - bob);
        _fill.Color = furOrange;
        canvas.DrawCircle(headX, headY, 12.5f, _fill);

        // Snout & cream cheeks
        _fill.Color = cream;
        canvas.DrawOval(headX + 6f, headY + 3f, 8.5f, 5.2f, _fill);
        _fill.Color = pawDark;
        canvas.DrawCircle(headX + 13.5f, headY + 1.5f, 2.5f, _fill);

        // Pointed ears
        DrawTriangle(canvas, headX - 9f, headY - 7f, headX - 5f, headY - 22f, headX + 1f, headY - 10f, furOrange);
        DrawTriangle(canvas, headX + 1f, headY - 9f, headX + 7f, headY - 22f, headX + 10f, headY - 8f, furOrange);
        DrawTriangle(canvas, headX - 6f, headY - 9f, headX - 4f, headY - 17f, headX - 1f, headY - 10f, cream);

        // Expressive Eyes
        if (fox.IsBlinking || fox.State == FoxBehaviorState.HappyPetted)
        {
            _stroke.Color = pawDark;
            _stroke.StrokeWidth = 1.8f;
            canvas.DrawArc(new SKRect(headX + 1f, headY - 4f, headX + 8f, headY + 2f), 200, 140, false, _stroke);
        }
        else
        {
            _fill.Color = pawDark;
            canvas.DrawCircle(headX + 4.5f, headY - 2f, 2.4f, _fill);
            _fill.Color = SKColors.White;
            canvas.DrawCircle(headX + 5.2f, headY - 2.8f, 0.9f, _fill);
        }

        // Seasonal Accessory
        switch (cfg.Accessory)
        {
            case FoxAccessory.Scarf:
                _fill.Color = new SKColor(220, 48, 65);
                canvas.DrawRoundRect(new SKRect(headX - 10f, headY + 8f, headX + 8f, headY + 14f), 3f, 3f, _fill);
                canvas.DrawRoundRect(new SKRect(headX - 8f, headY + 12f, headX - 2f, headY + 23f), 2.5f, 2.5f, _fill);
                break;
            case FoxAccessory.SantaHat:
                DrawTriangle(canvas, headX - 8f, headY - 11f, headX + 8f, headY - 11f, headX - 4f, headY - 27f, new SKColor(214, 38, 48));
                _fill.Color = SKColors.White;
                canvas.DrawRoundRect(new SKRect(headX - 10f, headY - 13f, headX + 10f, headY - 8f), 3f, 3f, _fill);
                canvas.DrawCircle(headX - 4f, headY - 27f, 3.5f, _fill);
                break;
            case FoxAccessory.FlowerCrown:
                SKColor[] fl = { new(255, 165, 195), new(255, 224, 110), new(255, 255, 255) };
                for (int i = 0; i < 3; i++)
                {
                    _fill.Color = fl[i];
                    canvas.DrawCircle(headX - 5f + i * 5f, headY - 11f, 3.3f, _fill);
                }
                break;
            case FoxAccessory.AutumnLeaf:
                _fill.Color = new SKColor(235, 110, 25);
                canvas.DrawOval(headX, headY - 13f, 6f, 3.5f, _fill);
                break;
        }

        canvas.Restore();
    }

    private void DrawBuildPile(SKCanvas canvas, SnowmanBuildPile pile, float groundY)
    {
        _fill.Color = new SKColor(246, 251, 255);
        _stroke.Color = new SKColor(195, 220, 240);
        _stroke.StrokeWidth = 1.5f;
        canvas.DrawCircle(pile.X, groundY - 18f, 20f, _fill);
        canvas.DrawCircle(pile.X, groundY - 18f, 20f, _stroke);
        if (pile.StackedCount >= 2)
        {
            canvas.DrawCircle(pile.X, groundY - 46f, 15f, _fill);
            canvas.DrawCircle(pile.X, groundY - 46f, 15f, _stroke);
        }
    }

    private void DrawSnowball(SKCanvas canvas, ActiveSnowball sb)
    {
        _fill.Color = new SKColor(248, 252, 255);
        canvas.DrawCircle(sb.X, sb.Y, sb.Radius, _fill);
        _stroke.Color = new SKColor(195, 222, 245);
        _stroke.StrokeWidth = 1.4f;
        canvas.DrawCircle(sb.X, sb.Y, sb.Radius, _stroke);
    }

    private void DrawSnowman(SKCanvas canvas, SnowmanState sm, float monitorWidth, float groundY, float time)
    {
        float cx = sm.XRatio * monitorWidth;
        float s = sm.Scale;
        float sway = MathF.Sin(time * 1.8f + cx * 0.01f) * 2.5f;

        canvas.Save();
        canvas.Translate(cx, groundY);
        canvas.Scale(s, s);
        canvas.RotateDegrees(sway);

        // Shadow
        _fill.Color = new SKColor(0, 0, 0, 45);
        canvas.DrawOval(0, -1f, 28f, 5f, _fill);

        // 3 stacked snowballs
        var snowFill = new SKColor(248, 252, 255);
        var snowOutline = new SKColor(198, 224, 246);
        _stroke.StrokeWidth = 1.5f;
        _stroke.Color = snowOutline;
        _fill.Color = snowFill;

        canvas.DrawCircle(0, -22f, 24f, _fill); canvas.DrawCircle(0, -22f, 24f, _stroke);
        canvas.DrawCircle(0, -54f, 18f, _fill); canvas.DrawCircle(0, -54f, 18f, _stroke);
        canvas.DrawCircle(0, -80f, 13f, _fill); canvas.DrawCircle(0, -80f, 13f, _stroke);

        // Twig arms (gentle wave)
        float wave = MathF.Sin(time * 3.2f) * 8f;
        _stroke.Color = new SKColor(110, 72, 42);
        _stroke.StrokeWidth = 2.6f;
        canvas.DrawLine(-16f, -55f, -34f, -66f + wave, _stroke);
        canvas.DrawLine(16f, -55f, 34f, -68f - wave, _stroke);

        // Buttons
        _fill.Color = ParseHex(sm.ButtonColorHex, new SKColor(43, 45, 66));
        canvas.DrawCircle(0, -60f, 2.5f, _fill);
        canvas.DrawCircle(0, -51f, 2.5f, _fill);
        canvas.DrawCircle(0, -42f, 2.5f, _fill);

        // Scarf
        var scarfColor = ParseHex(sm.ScarfColorHex, new SKColor(230, 57, 70));
        _fill.Color = scarfColor;
        canvas.DrawRoundRect(new SKRect(-14f, -70f, 14f, -63f), 3f, 3f, _fill);
        canvas.DrawRoundRect(new SKRect(5f, -65f, 12f, -49f), 2.5f, 2.5f, _fill);

        // Coal eyes & smile
        _fill.Color = new SKColor(30, 34, 46);
        canvas.DrawCircle(-4.5f, -83f, 2.0f, _fill);
        canvas.DrawCircle(4.5f, -83f, 2.0f, _fill);
        for (int i = -2; i <= 2; i++)
            canvas.DrawCircle(i * 2.4f, -75f - (2 - Math.Abs(i)) * -0.7f, 1.1f, _fill);

        // Carrot nose
        if (sm.HasCarrotNose)
        {
            DrawTriangle(canvas, 0, -80f, 0, -76f, 13f, -78f, new SKColor(248, 124, 34));
        }

        // Hat
        switch (sm.HatStyle)
        {
            case SnowmanHatStyle.TopHat:
                _fill.Color = new SKColor(36, 40, 52);
                canvas.DrawRoundRect(new SKRect(-16f, -94f, 16f, -89f), 2f, 2f, _fill);
                canvas.DrawRoundRect(new SKRect(-10f, -110f, 10f, -92f), 2f, 2f, _fill);
                _fill.Color = scarfColor;
                canvas.DrawRect(-10f, -96f, 20f, 3.5f, _fill);
                break;
            case SnowmanHatStyle.Beanie:
                _fill.Color = scarfColor;
                canvas.DrawArc(new SKRect(-13f, -104f, 13f, -80f), 180, 180, true, _fill);
                _fill.Color = SKColors.White;
                canvas.DrawCircle(0, -105f, 4f, _fill);
                break;
            case SnowmanHatStyle.SantaHat:
                DrawTriangle(canvas, -12f, -90f, 12f, -90f, 6f, -110f, new SKColor(214, 38, 48));
                _fill.Color = SKColors.White;
                canvas.DrawRoundRect(new SKRect(-13f, -93f, 13f, -88f), 2.5f, 2.5f, _fill);
                canvas.DrawCircle(6f, -110f, 3.5f, _fill);
                break;
        }

        canvas.Restore();
    }

    private void DrawChristmasTree(SKCanvas canvas, ChristmasTreeState tree, float monitorWidth, float groundY, float time)
    {
        float cx = tree.XRatio * monitorWidth;
        float s = tree.Scale;

        canvas.Save();
        canvas.Translate(cx, groundY);
        canvas.Scale(s, s);

        // Shadow & Trunk
        _fill.Color = new SKColor(0, 0, 0, 55);
        canvas.DrawOval(0, -1f, 44f, 6f, _fill);
        _fill.Color = new SKColor(102, 62, 34);
        canvas.DrawRect(-9f, -24f, 18f, 24f, _fill);

        var (c1, c2, c3) = tree.Style switch
        {
            TreeStyle.FrostedSpruce => (new SKColor(46, 118, 108), new SKColor(72, 152, 142), new SKColor(190, 232, 236)),
            TreeStyle.GoldenCedar => (new SKColor(42, 108, 66), new SKColor(66, 142, 82), new SKColor(168, 198, 92)),
            _ => (new SKColor(22, 92, 52), new SKColor(32, 122, 68), new SKColor(46, 148, 82))
        };

        // 3 layered evergreen tiers
        DrawTriangle(canvas, -46f, -22f, 46f, -22f, 0, -76f, c1);
        DrawTriangle(canvas, -38f, -56f, 38f, -56f, 0, -108f, c2);
        DrawTriangle(canvas, -28f, -88f, 28f, -88f, 0, -138f, c3);

        // Garland
        if (tree.HasGarland)
        {
            _stroke.Color = new SKColor(255, 215, 95, 220);
            _stroke.StrokeWidth = 2.6f;
            canvas.DrawArc(new SKRect(-30f, -52f, 30f, -30f), 15, 150, false, _stroke);
            canvas.DrawArc(new SKRect(-22f, -82f, 22f, -64f), 15, 150, false, _stroke);
            canvas.DrawArc(new SKRect(-14f, -108f, 14f, -94f), 15, 150, false, _stroke);
        }

        // Baubles
        if (tree.HasBaubles)
        {
            (float x, float y, SKColor col)[] baubles =
            {
                (-22, -34, new(230, 57, 70)), (18, -38, new(69, 123, 157)), (0, -48, new(255, 202, 58)),
                (-16, -68, new(199, 125, 255)), (14, -72, new(230, 57, 70)), (-8, -98, new(255, 202, 58)), (10, -104, new(76, 201, 240))
            };
            foreach (var b in baubles)
            {
                _fill.Color = b.col;
                canvas.DrawCircle(b.x, b.y, 4.6f, _fill);
                _fill.Color = new SKColor(255, 255, 255, 165);
                canvas.DrawCircle(b.x - 1.4f, b.y - 1.4f, 1.4f, _fill);
            }
        }

        // Golden Bells
        if (tree.HasBells)
        {
            DrawMiniBell(canvas, -12f, -55f);
            DrawMiniBell(canvas, 16f, -58f);
            DrawMiniBell(canvas, 2f, -86f);
        }

        // Animated Blinking Christmas Lights
        if (tree.HasLights)
        {
            (float x, float y, SKColor col)[] lights =
            {
                (-32, -28, new(255, 90, 95)), (-8, -32, new(255, 230, 100)), (26, -29, new(90, 210, 255)),
                (-24, -62, new(120, 245, 140)), (4, -66, new(255, 140, 220)), (22, -62, new(255, 220, 90)),
                (-14, -92, new(90, 210, 255)), (12, -94, new(255, 90, 95)), (0, -118, new(255, 240, 140))
            };
            for (int i = 0; i < lights.Length; i++)
            {
                float pulse = 0.45f + 0.55f * MathF.Sin(time * 4.2f + i * 0.9f);
                var l = lights[i];
                _glow.Color = l.col.WithAlpha((byte)(pulse * 190));
                canvas.DrawCircle(l.x, l.y, 5.5f, _glow);
                _fill.Color = l.col.WithAlpha((byte)(120 + pulse * 135));
                canvas.DrawCircle(l.x, l.y, 2.7f, _fill);
            }
        }

        // Star Topper
        if (tree.HasStar)
        {
            _glow.Color = new SKColor(255, 228, 105, 180);
            canvas.DrawCircle(0, -142f, 12f, _glow);
            DrawStar(canvas, 0, -142f, 10f, 4.5f, new SKColor(255, 224, 92));
        }

        canvas.Restore();
    }

    private void DrawDailyGift(SKCanvas canvas, float cx, float groundY, float time)
    {
        float bounce = MathF.Abs(MathF.Sin(time * 3.2f)) * 5f;
        canvas.Save();
        canvas.Translate(cx, groundY - bounce);

        _glow.Color = new SKColor(255, 220, 120, 120);
        canvas.DrawCircle(0, -20f, 26f, _glow);

        // Box
        _fill.Color = new SKColor(214, 40, 57);
        canvas.DrawRoundRect(new SKRect(-20f, -34f, 20f, 0), 4f, 4f, _fill);
        // Lid
        _fill.Color = new SKColor(235, 58, 72);
        canvas.DrawRoundRect(new SKRect(-23f, -40f, 23f, -31f), 3f, 3f, _fill);
        // Gold ribbon
        _fill.Color = new SKColor(255, 209, 102);
        canvas.DrawRect(-4f, -40f, 8f, 40f, _fill);
        canvas.DrawRect(-20f, -20f, 40f, 7f, _fill);
        // Bow
        canvas.DrawOval(-7f, -43f, 7f, 4f, _fill);
        canvas.DrawOval(7f, -43f, 7f, 4f, _fill);

        canvas.Restore();
    }

    private void DrawSnowplough(SKCanvas canvas, SnowploughState plough, float groundY)
    {
        canvas.Save();
        canvas.Translate(plough.X, groundY);
        if (!plough.MovingRight) canvas.Scale(-1f, 1f);

        // Plow Blade
        _fill.Color = new SKColor(244, 186, 46);
        _path.Reset();
        _path.MoveTo(28f, -2f);
        _path.LineTo(46f, -2f);
        _path.QuadTo(38f, -18f, 30f, -24f);
        _path.LineTo(24f, -14f);
        _path.Close();
        canvas.DrawPath(_path, _fill);

        // Chassis & Cab
        _fill.Color = new SKColor(212, 48, 48);
        canvas.DrawRoundRect(new SKRect(-32f, -22f, 26f, -6f), 4f, 4f, _fill);
        canvas.DrawRoundRect(new SKRect(-12f, -38f, 14f, -20f), 4f, 4f, _fill);

        // Window
        _fill.Color = new SKColor(186, 230, 253);
        canvas.DrawRoundRect(new SKRect(-7f, -34f, 10f, -23f), 2f, 2f, _fill);

        // Flashing amber beacon
        float flash = 0.4f + 0.6f * MathF.Abs(MathF.Sin(plough.BeaconPhase));
        _glow.Color = new SKColor(255, 196, 30, (byte)(flash * 210));
        canvas.DrawCircle(2f, -42f, 8f, _glow);
        _fill.Color = new SKColor(255, 200, 40);
        canvas.DrawCircle(2f, -42f, 3.5f, _fill);

        // Wheels
        DrawWheel(canvas, -18f, -7f, 8f, plough.WheelAngle);
        DrawWheel(canvas, 14f, -7f, 8f, plough.WheelAngle);

        canvas.Restore();
    }

    private void DrawWheel(SKCanvas canvas, float cx, float cy, float r, float angle)
    {
        _fill.Color = new SKColor(38, 42, 48);
        canvas.DrawCircle(cx, cy, r, _fill);
        _fill.Color = new SKColor(210, 215, 224);
        canvas.DrawCircle(cx, cy, r * 0.45f, _fill);
        _stroke.Color = new SKColor(70, 76, 86);
        _stroke.StrokeWidth = 1.5f;
        canvas.DrawLine(cx - MathF.Cos(angle) * r * 0.7f, cy - MathF.Sin(angle) * r * 0.7f,
                        cx + MathF.Cos(angle) * r * 0.7f, cy + MathF.Sin(angle) * r * 0.7f, _stroke);
    }

    private void DrawSantaSleigh(SKCanvas canvas, SantaSleighState santa, float time)
    {
        canvas.Save();
        canvas.Translate(santa.X, santa.Y);
        if (!santa.MovingRight) canvas.Scale(-1f, 1f);

        // Reins
        _stroke.Color = new SKColor(255, 215, 120, 190);
        _stroke.StrokeWidth = 1.4f;
        canvas.DrawLine(-10f, -14f, 138f, -12f, _stroke);

        // Sleigh runners & body
        _stroke.Color = new SKColor(255, 208, 86);
        _stroke.StrokeWidth = 3f;
        canvas.DrawLine(-68f, 6f, 2f, 6f, _stroke);
        canvas.DrawArc(new SKRect(-4f, -8f, 14f, 6f), 0, 120, false, _stroke);

        _fill.Color = new SKColor(198, 28, 42);
        canvas.DrawRoundRect(new SKRect(-64f, -18f, -4f, 3f), 8f, 8f, _fill);
        // Gift sack
        _fill.Color = new SKColor(145, 92, 46);
        canvas.DrawCircle(-48f, -22f, 13f, _fill);

        // Santa
        _fill.Color = new SKColor(214, 38, 48);
        canvas.DrawCircle(-22f, -22f, 11f, _fill);
        _fill.Color = new SKColor(255, 224, 196);
        canvas.DrawCircle(-20f, -35f, 7.5f, _fill);
        _fill.Color = SKColors.White;
        canvas.DrawOval(-16f, -31f, 7f, 5f, _fill); // Beard
        DrawTriangle(canvas, -27f, -40f, -13f, -40f, -26f, -52f, new SKColor(214, 38, 48));
        canvas.DrawCircle(-26f, -52f, 2.8f, _fill);

        // 3 Galloping Reindeer
        for (int i = 0; i < 3; i++)
        {
            float rx = 44f + i * 44f;
            float gallop = MathF.Sin(time * 10f + i * 1.1f) * 5f;
            bool isLead = i == 2;
            DrawReindeer(canvas, rx, -8f + gallop * 0.4f, gallop, isLead);
        }

        canvas.Restore();
    }

    private void DrawReindeer(SKCanvas canvas, float x, float y, float gallop, bool redNose)
    {
        var brown = new SKColor(146, 94, 54);
        _stroke.Color = brown;
        _stroke.StrokeWidth = 2.6f;
        canvas.DrawLine(x - 8f, y, x - 12f - gallop, y + 12f, _stroke);
        canvas.DrawLine(x + 8f, y, x + 12f + gallop, y + 12f, _stroke);

        _fill.Color = brown;
        canvas.DrawOval(x, y - 4f, 13f, 6.5f, _fill);
        canvas.DrawCircle(x + 13f, y - 12f, 5.5f, _fill);

        // Antlers
        _stroke.Color = new SKColor(212, 184, 148);
        _stroke.StrokeWidth = 1.6f;
        canvas.DrawLine(x + 12f, y - 17f, x + 8f, y - 26f, _stroke);
        canvas.DrawLine(x + 14f, y - 17f, x + 18f, y - 25f, _stroke);

        if (redNose)
        {
            _glow.Color = new SKColor(255, 50, 60, 200);
            canvas.DrawCircle(x + 19f, y - 12f, 5.5f, _glow);
            _fill.Color = new SKColor(255, 60, 70);
            canvas.DrawCircle(x + 19f, y - 12f, 2.5f, _fill);
        }
    }

    private void DrawSlingshotGame(SKCanvas canvas, SlingshotGame game)
    {
        // Festive Bell Targets
        foreach (var t in game.Targets)
        {
            if (t.HitFlash > 0.05f)
            {
                _glow.Color = new SKColor(255, 240, 120, (byte)(t.HitFlash * 220));
                canvas.DrawCircle(t.X, t.Y, t.Radius * 1.6f, _glow);
            }

            _fill.Color = new SKColor(246, 194, 56);
            canvas.DrawArc(new SKRect(t.X - 16f, t.Y - 18f, t.X + 16f, t.Y + 14f), 180, 180, true, _fill);
            canvas.DrawRoundRect(new SKRect(t.X - 18f, t.Y - 2f, t.X + 18f, t.Y + 6f), 4f, 4f, _fill);
            _fill.Color = new SKColor(214, 48, 58);
            canvas.DrawCircle(t.X, t.Y - 18f, 4.5f, _fill);
            _fill.Color = new SKColor(186, 126, 20);
            canvas.DrawCircle(t.X, t.Y + 8f, 4.5f, _fill);
        }

        // Slingshot Wooden Y-Fork
        float ax = game.AnchorX;
        float ay = game.AnchorY;
        _stroke.Color = new SKColor(138, 86, 46);
        _stroke.StrokeWidth = 7f;
        canvas.DrawLine(ax, ay + 64f, ax, ay + 16f, _stroke);
        canvas.DrawLine(ax, ay + 16f, ax - 18f, ay - 14f, _stroke);
        canvas.DrawLine(ax, ay + 16f, ax + 18f, ay - 14f, _stroke);

        // Elastic bands & aiming trajectory
        float px = game.IsAiming ? game.PullX : ax;
        float py = game.IsAiming ? game.PullY : ay - 6f;
        _stroke.Color = new SKColor(235, 80, 90);
        _stroke.StrokeWidth = 3f;
        canvas.DrawLine(ax - 18f, ay - 14f, px, py, _stroke);
        canvas.DrawLine(ax + 18f, ay - 14f, px, py, _stroke);

        // Projectile in pouch
        _fill.Color = new SKColor(240, 250, 255);
        canvas.DrawCircle(px, py, 9f, _fill);

        if (game.IsAiming)
        {
            // Dotted trajectory preview
            float vx = (ax - px) * 9.5f;
            float vy = (ay - py) * 9.5f;
            _fill.Color = new SKColor(255, 255, 255, 175);
            for (int step = 1; step <= 10; step++)
            {
                float t = step * 0.06f;
                float tx = px + vx * t;
                float ty = py + vy * t + 0.5f * 640f * t * t;
                canvas.DrawCircle(tx, ty, 3f, _fill);
            }
        }

        // Flying projectiles
        foreach (var p in game.Projectiles)
        {
            _fill.Color = new SKColor(255, 248, 225);
            canvas.DrawCircle(p.X, p.Y, p.Radius, _fill);
        }

        // Compact floating score pill near slingshot
        _fill.Color = new SKColor(20, 24, 34, 195);
        canvas.DrawRoundRect(new SKRect(ax - 54f, ay + 42f, ax + 88f, ay + 70f), 10f, 10f, _fill);
        _text.Color = SKColors.White;
        _text.TextSize = 13f;
        canvas.DrawText($"Score: {game.CurrentScore}", ax - 42f, ay + 61f, _text);

        if (game.BannerTimer > 0f)
        {
            _text.Color = new SKColor(255, 228, 95);
            _text.TextSize = 18f;
            canvas.DrawText(game.LastHitBanner, ax - 30f, ay - 40f, _text);
        }
    }

    private void DrawCollectible(SKCanvas canvas, CollectibleItem item)
    {
        float pulse = 0.7f + 0.3f * MathF.Sin(item.Phase * 2.5f);
        _glow.Color = item.Color.WithAlpha((byte)(pulse * 210));
        canvas.DrawCircle(item.X, item.Y, 18f * pulse, _glow);
        DrawStar(canvas, item.X, item.Y, 13f, 5.5f, item.Color);
        _fill.Color = SKColors.White;
        canvas.DrawCircle(item.X, item.Y, 3.5f, _fill);
    }

    private void DrawMiniBell(SKCanvas canvas, float x, float y)
    {
        _fill.Color = new SKColor(246, 198, 66);
        canvas.DrawCircle(x, y, 4.2f, _fill);
        canvas.DrawRect(x - 4.5f, y, 9f, 3.5f, _fill);
    }

    private void DrawTriangle(SKCanvas canvas, float x1, float y1, float x2, float y2, float x3, float y3, SKColor color)
    {
        _fill.Color = color;
        _path.Reset();
        _path.MoveTo(x1, y1);
        _path.LineTo(x2, y2);
        _path.LineTo(x3, y3);
        _path.Close();
        canvas.DrawPath(_path, _fill);
    }

    private void DrawStar(SKCanvas canvas, float cx, float cy, float outerR, float innerR, SKColor color)
    {
        _fill.Color = color;
        _path.Reset();
        for (int i = 0; i < 10; i++)
        {
            float r = (i % 2 == 0) ? outerR : innerR;
            float angle = -MathF.PI / 2f + i * (MathF.PI / 5f);
            float x = cx + MathF.Cos(angle) * r;
            float y = cy + MathF.Sin(angle) * r;
            if (i == 0) _path.MoveTo(x, y);
            else _path.LineTo(x, y);
        }
        _path.Close();
        canvas.DrawPath(_path, _fill);
    }

    private static SKColor ParseHex(string hex, SKColor fallback) =>
        SKColor.TryParse(hex, out var c) ? c : fallback;

    public void Dispose()
    {
        _fill.Dispose();
        _stroke.Dispose();
        _glow.Dispose();
        _text.Dispose();
        _path.Dispose();
    }
}
