using Godot;

namespace Graduate.GraduateCode.Research;

internal static class ResearchFeedback
{
    public static void Attach(Label meter, Lab lab)
    {
        const Control.MouseFilterEnum ignore = Control.MouseFilterEnum.Ignore;
        var track = new ColorRect { Color = new Color("071921"), MouseFilter = ignore };
        meter.AddChild(track);
        track.SetAnchorsPreset(Control.LayoutPreset.BottomWide);
        track.OffsetLeft = 12;
        track.OffsetRight = -12;
        track.OffsetTop = -6;
        track.OffsetBottom = -3;
        var fill = new ColorRect { Name = "ResearchFill", Color = new Color("67dfc5"), MouseFilter = ignore };
        track.AddChild(fill);
        fill.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        float Fraction() => (float)lab.Record.Progress / Journal.Threshold;
        fill.Scale = new Vector2(Fraction(), 1);

        var label = new Label
        {
            Name = "ProgressGain", Visible = false, ZIndex = 45, MouseFilter = ignore,
            HorizontalAlignment = HorizontalAlignment.Center
        };
        var background = ReportStyle.Panel(10);
        background.BorderWidthLeft = background.BorderWidthRight = 1;
        background.BorderWidthTop = background.BorderWidthBottom = 1;
        label.AddThemeStyleboxOverride("normal", background);
        ReportStyle.Type(label, 18, "9ff7df");
        meter.AddChild(label);

        Tween? pulse = null;
        ulong lastGain = 0;
        int total = 0, extra = 0, drafts = 0;
        void Show(int gain, int bonus, int written)
        {
            // Fold rapid multi-action cards into one readable notice without delaying play.
            ulong now = Time.GetTicksMsec();
            if (now - lastGain > 420) total = extra = drafts = 0;
            lastGain = now;
            total += gain;
            extra += bonus;
            drafts += written;
            if (pulse?.IsValid() == true) pulse.Kill();
            label.Text = $"科研 +{total}" + (extra > 0 ? $"（含加成 +{extra}）" : "") +
                (drafts > 0 ? $"  ·  初稿 ×{drafts}" : "");
            var accent = new Color(drafts > 0 ? "ffda91" : "9ff7df");
            label.AddThemeColorOverride("font_color", accent);
            background.BorderColor = accent;
            label.Show();
            label.ResetSize();
            float x = meter.Size.X + 10;
            float room = meter.GetViewportRect().Size.X - meter.GetGlobalRect().End.X - 36;
            float scale = Math.Clamp(room / label.Size.X, 0.5f, 1f);
            label.Scale = Vector2.One * scale;
            label.Position = new Vector2(x + 16, (meter.Size.Y - label.Size.Y * scale) * 0.5f);
            label.Modulate = Colors.White;
            fill.Color = written > 0 ? new Color("ffca69") : new Color("e0fff3");
            pulse = meter.CreateTween();
            pulse.SetTrans(Tween.TransitionType.Cubic).SetEase(Tween.EaseType.Out);
            pulse.TweenProperty(label, "position:x", x, 0.22);
            pulse.Parallel().TweenProperty(fill, "scale:x", written > 0 ? 1f : Fraction(), 0.22);
            if (written > 0)
            {
                pulse.TweenInterval(0.12);
                pulse.TweenProperty(fill, "scale:x", Fraction(), 0.18).From(0f);
            }
            pulse.TweenProperty(fill, "color", new Color("67dfc5"), 0.25);
            pulse.TweenProperty(label, "modulate:a", 0f, 0.32).SetDelay(0.42);
            pulse.Parallel().TweenProperty(label, "position:y", label.Position.Y - 10, 0.32).SetDelay(0.42);
            pulse.TweenCallback(Callable.From(label.Hide));
        }

        lab.ProgressGained += Show;
        meter.TreeExiting += () => lab.ProgressGained -= Show;
    }
}
