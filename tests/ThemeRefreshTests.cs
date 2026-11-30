using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Reflection;
using System.Windows.Forms;

namespace RemoteDriverSwitch
{
    internal static class ThemeRefreshTests
    {
        internal static void Register(Action<string, Action> test)
        {
            test("repeated theme refresh keeps Chinese labels and list cells drawable", RepeatedRefresh);
        }

        private static void RepeatedRefresh()
        {
            Application.SetUnhandledExceptionMode(UnhandledExceptionMode.ThrowException, true);
            var platform = new FakePlatform();
            var store = new MemoryStore();
            var engine = new SwitchEngine(platform, store);
            engine.Protect();
            engine.Restore();
            using (var form = new MainForm(platform, store, "preview", true))
            using (var bitmap = new Bitmap(form.Width, form.Height))
            {
                form.RefreshData();
                var controls = Descendants(form).ToList();
                var list = controls.OfType<ListView>().Single();
                var labels = controls.OfType<Label>().Where(label => HasChinese(label.Text)).ToList();
                if (labels.Count == 0 || list.Items.Count == 0)
                    throw new InvalidOperationException("The preview did not populate its Chinese labels and component rows.");

                var method = typeof(MainForm).GetMethod("RefreshTheme", BindingFlags.Instance | BindingFlags.NonPublic);
                var refresh = (Action)Delegate.CreateDelegate(typeof(Action), form, method);
                for (int pass = 0; pass < 3; pass++)
                {
                    refresh();
                    using (var graphics = Graphics.FromImage(bitmap))
                    {
                        foreach (var label in labels)
                            Measure(graphics, label.Text, label.Font);
                        Measure(graphics, list.Columns[0].Text, list.Font);
                        foreach (ListViewItem row in list.Items)
                            foreach (ListViewItem.ListViewSubItem cell in row.SubItems)
                                Measure(graphics, cell.Text, cell.Font);
                    }
                    list.DrawToBitmap(bitmap, new Rectangle(Point.Empty, list.Size));
                    CheckFirstCellDrawing(bitmap, list);
                }
            }
        }

        private static void CheckFirstCellDrawing(Bitmap bitmap, ListView list)
        {
            var cell = list.Items[0].Bounds;
            cell.Width = list.Columns[0].Width;
            cell.Inflate(-3, -3);
            for (int y = cell.Top; y < cell.Bottom; y++)
            {
                var firstPixel = bitmap.GetPixel(cell.Left, y);
                for (int x = cell.Left + 1; x < cell.Right; x++)
                    if (bitmap.GetPixel(x, y) != firstPixel) return;
            }
            throw new InvalidOperationException("The component name was blank in the rendered list.");
        }

        private static bool HasChinese(string text)
        {
            return text.Any(c => c >= '\u4e00' && c <= '\u9fff');
        }

        private static void Measure(Graphics graphics, string text, Font font)
        {
            if (string.IsNullOrEmpty(text)) return;
            try
            {
                if (graphics.MeasureString(text, font).Width <= 0)
                    throw new InvalidOperationException("The measured text width was zero.");
            }
            catch (Exception error)
            {
                throw new InvalidOperationException("Cannot measure the displayed font for " + text, error);
            }
        }

        private static IEnumerable<Control> Descendants(Control parent)
        {
            foreach (Control child in parent.Controls)
            {
                yield return child;
                foreach (var nested in Descendants(child))
                    yield return nested;
            }
        }
    }
}
