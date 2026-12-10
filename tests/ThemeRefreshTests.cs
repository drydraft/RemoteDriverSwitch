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
            test("selecting sidebar software filters components and activity logs cleanly", SoftwareFilter);
        }

        private static void SoftwareFilter()
        {
            var platform = new FakePlatform();
            var store = new MemoryStore();
            using (var form = new MainForm(platform, store, "preview", true))
            {
                form.RefreshData();
                var controls = Descendants(form).ToList();
                var list = controls.OfType<ListView>().Single();
                var logBox = controls.OfType<TextBox>().Single();
                var append = typeof(MainForm).GetMethod("Append", BindingFlags.Instance | BindingFlags.NonPublic);
                append.Invoke(form, new object[] { "禁用设备：UU远程 · 虚拟键鼠" });
                append.Invoke(form, new object[] { "禁用设备：ToDesk · 虚拟音频" });

                if (list.Items.Count != 7) throw new InvalidOperationException("Expected 7 unfiltered components.");

                form.ToggleProductFilter("uu");
                if (list.Items.Count != 3 || list.Items.Cast<ListViewItem>().Any(item => !item.Text.StartsWith("UU远程")))
                    throw new InvalidOperationException("UU filter did not restrict component rows to UU远程.");
                if (logBox.Text.IndexOf("UU远程", StringComparison.Ordinal) < 0 || logBox.Text.IndexOf("ToDesk", StringComparison.Ordinal) >= 0)
                    throw new InvalidOperationException("UU filter did not filter activity logs properly.");

                form.ToggleProductFilter("td");
                if (list.Items.Count != 1 || list.Items[0].Text != "ToDesk · 虚拟音频")
                    throw new InvalidOperationException("ToDesk filter did not restrict component rows to ToDesk.");
                if (logBox.Text.IndexOf("ToDesk", StringComparison.Ordinal) < 0 || logBox.Text.IndexOf("UU远程", StringComparison.Ordinal) >= 0)
                    throw new InvalidOperationException("ToDesk filter did not filter activity logs properly.");

                // Re-scanning preserves active filter
                form.RefreshData();
                if (list.Items.Count != 1 || list.Items[0].Text != "ToDesk · 虚拟音频")
                    throw new InvalidOperationException("RefreshData lost the active product filter.");

                // Clicking the selected software again clears the filter
                form.ToggleProductFilter("td");
                if (list.Items.Count != 7)
                    throw new InvalidOperationException("Toggling off software filter did not restore all components.");
                if (logBox.Text.IndexOf("UU远程", StringComparison.Ordinal) < 0 || logBox.Text.IndexOf("ToDesk", StringComparison.Ordinal) < 0)
                    throw new InvalidOperationException("Clearing software filter did not restore full activity logs.");
            }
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
