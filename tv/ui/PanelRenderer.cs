using System;
using System.Collections.Generic;
using System.IO;
using Tizen.Applications;
using Tizen.NUI;
using Tizen.NUI.BaseComponents;
using Path = System.IO.Path;

namespace Panel
{
    /// <summary>Draws a PanelScene with Tizen NUI, changing only what differs from the last one.</summary>
    sealed class PanelRenderer
    {
        readonly Window window;
        readonly Dictionary<string, View> views = new Dictionary<string, View>();
        readonly Dictionary<string, Element> drawn = new Dictionary<string, Element>();
        List<string> order = new List<string>();
        Animation fade;

        public PanelRenderer(Window target)
        {
            window = target;
            window.BackgroundColor = Color.Black;
            try { FontClient.Instance.AddCustomFontDirectory(Path.Combine(Application.Current.DirectoryInfo.Resource, "fonts")); }
            catch (Exception ex) { Tizen.Log.Info("OverscanHDR", "Panel font unavailable: " + ex.GetType().Name); }
        }

        public void Render(List<Element> scene)
        {
            Size2D size = window.WindowSize;
            float scale = Math.Min(size.Width / 1920f, size.Height / 1080f);
            int left = (int)((size.Width - 1920 * scale) / 2), top = (int)((size.Height - 1080 * scale) / 2);
            var next = new List<string>();
            foreach (Element e in scene)
            {
                next.Add(e.Id);
                drawn.TryGetValue(e.Id, out Element old);
                if (!views.TryGetValue(e.Id, out View view)) { view = Create(e); views.Add(e.Id, view); window.Add(view); }
                if (!e.SameAs(old))
                {
                    view.Position2D = new Position2D(left + (int)(e.X * scale), top + (int)(e.Y * scale));
                    view.Size2D = new Size2D(Math.Max(1, (int)(e.W * scale)), Math.Max(1, (int)(e.H * scale)));
                    if (view is TextLabel label)
                    {
                        label.Text = e.Text;
                        label.PixelSize = e.Size * scale;
                        label.TextColor = Parse(e.Colour);
                    }
                    else if (e.Kind == Kind.Rect) view.BackgroundColor = Parse(e.Colour);
                }
                if (old == null) view.Opacity = e.Opacity;
                else if (old.Opacity != e.Opacity) Fade(view, e.Opacity);
                drawn[e.Id] = e;
            }
            foreach (string id in order)
                if (!next.Contains(id)) { window.Remove(views[id]); views[id].Dispose(); views.Remove(id); drawn.Remove(id); }
            // New elements land on top; restore the scene's paint order.
            bool moved = next.Count != order.Count;
            for (int i = 0; !moved && i < next.Count; i++) moved = next[i] != order[i];
            if (moved) foreach (string id in next) views[id].RaiseToTop();
            order = next;
        }

        static View Create(Element e)
        {
            View view;
            if (e.Kind == Kind.Image) view = new ImageView(Path.Combine(Application.Current.DirectoryInfo.Resource, "panel", e.Text));
            else if (e.Kind == Kind.Rect) view = new View();
            else
            {
                var label = new TextLabel("")
                {
                    MultiLine = e.Wrap, Ellipsis = true, FontFamily = "Instrument Sans",
                    VerticalAlignment = e.Wrap ? VerticalAlignment.Top : VerticalAlignment.Center,
                    HorizontalAlignment = e.Align == Align.Right ? HorizontalAlignment.End
                        : e.Align == Align.Center ? HorizontalAlignment.Center : HorizontalAlignment.Begin,
                };
                using (var style = new PropertyMap())
                {
                    style.Add("weight", new PropertyValue(e.Bold ? "demibold" : "medium"));
                    label.FontStyle = style;
                }
                view = label;
            }
            view.ParentOrigin = ParentOrigin.TopLeft;
            view.PivotPoint = PivotPoint.TopLeft;
            view.PositionUsesPivotPoint = true;
            return view;
        }

        // Only the lit edges change opacity: they come on and go off like the lights.
        void Fade(View view, float opacity)
        {
            try
            {
                fade?.Stop();
                fade?.Dispose();
                fade = new Animation(700) { EndAction = Animation.EndActions.StopFinal };
                fade.AnimateTo(view, "Opacity", opacity);
                fade.Play();
            }
            catch (Exception) { view.Opacity = opacity; }
        }

        static Color Parse(string hex) => new Color(Convert.ToInt32(hex.Substring(0, 2), 16) / 255f,
            Convert.ToInt32(hex.Substring(2, 2), 16) / 255f, Convert.ToInt32(hex.Substring(4, 2), 16) / 255f, 1);
    }
}
