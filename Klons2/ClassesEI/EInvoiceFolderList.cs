using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;

namespace KlonsM.Classes
{
    /// <summary>
    /// One subfolder (at any depth) of the e-invoice folder, as listed in the folder combo boxes of
    /// Form_EInvoiceManager and Form_SelectFolder.
    /// </summary>
    public class EInvoiceFolderItem
    {
        public string RelativePath { get; init; }  // path below the e-invoice folder, e.g. "Ienākošie\2026\12"
        public string Name { get; init; }  // the folder's own name
        public int Level { get; init; }  // 0 for the direct subfolders of the e-invoice folder
        public int XmlCount { get; init; }  // XML files directly in the folder (not in its subfolders)

        public string CountText => $"({XmlCount})";

        /// <summary>
        /// The folder's name: an owner-drawn combo box uses it only for the type-ahead search.
        /// </summary>
        public override string ToString() => Name;
    }

    /// <summary>
    /// Reads the subfolder tree of the e-invoice folder and shows it in an owner-drawn combo box: the drop-down list
    /// shows the folder names indented by depth with their count of XML files, the closed combo box shows just the
    /// selected folder's path.
    /// </summary>
    public static class EInvoiceFolderList
    {
        const int MaxLevel = 32;  // guard against endless recursion
        const string XmlFilePattern = "*.xml";  // the same pattern the manager lists files with

        /// <summary>
        /// All subfolders of the base folder in tree order (a folder is followed by its subfolders), sorted by name
        /// within a folder. Unreadable folders are skipped; links (junctions) are listed but not walked into.
        /// </summary>
        public static List<EInvoiceFolderItem> ReadFolders(string basefolder)
        {
            var list = new List<EInvoiceFolderItem>();
            AddSubFolders(list, basefolder, "", 0);
            return list;
        }

        static void AddSubFolders(List<EInvoiceFolderItem> list, string folder, string relativepath, int level)
        {
            if (level > MaxLevel) return;
            string[] dirs;
            try
            {
                dirs = Directory.GetDirectories(folder);
            }
            catch (Exception)
            {
                return;
            }
            foreach (var dir in dirs.OrderBy(x => Path.GetFileName(x)))
            {
                var name = Path.GetFileName(dir);
                var rel = relativepath.Length == 0 ? name : Path.Combine(relativepath, name);
                list.Add(new EInvoiceFolderItem()
                {
                    RelativePath = rel,
                    Name = name,
                    Level = level,
                    XmlCount = CountXmlFiles(dir)
                });
                if (IsLink(dir)) continue;
                AddSubFolders(list, dir, rel, level + 1);
            }
        }

        static bool IsLink(string folder)
        {
            try
            {
                return (File.GetAttributes(folder) & FileAttributes.ReparsePoint) != 0;
            }
            catch (Exception)
            {
                return true;
            }
        }

        /// <summary>
        /// Count of XML files directly in a folder; 0 if it can't be read.
        /// </summary>
        public static int CountXmlFiles(string folder)
        {
            try
            {
                return Directory.GetFiles(folder, XmlFilePattern).Length;
            }
            catch (Exception)
            {
                return 0;
            }
        }

        /// <summary>
        /// True if both lists hold the same folders with the same file counts.
        /// </summary>
        public static bool SameLists(IList<EInvoiceFolderItem> list1, IList<EInvoiceFolderItem> list2)
        {
            if (list1.Count != list2.Count) return false;
            for (int i = 0; i < list1.Count; i++)
            {
                if (list1[i].RelativePath != list2[i].RelativePath) return false;
                if (list1[i].XmlCount != list2[i].XmlCount) return false;
            }
            return true;
        }

        public static List<EInvoiceFolderItem> GetItems(ComboBox cb)
        {
            return cb.Items.OfType<EInvoiceFolderItem>().ToList();
        }

        /// <summary>
        /// Index of the folder with this relative path, -1 if not listed.
        /// </summary>
        public static int IndexOf(ComboBox cb, string relativepath)
        {
            if (relativepath == null) return -1;
            for (int i = 0; i < cb.Items.Count; i++)
            {
                if (cb.Items[i] is EInvoiceFolderItem item &&
                    string.Equals(item.RelativePath, relativepath, StringComparison.OrdinalIgnoreCase))
                    return i;
            }
            return -1;
        }

        /// <summary>
        /// Makes a drop-down-list combo box draw EInvoiceFolderItem items. Call once, after the form's fonts are set.
        /// </summary>
        public static void SetupCombo(ComboBox cb)
        {
            cb.DrawMode = DrawMode.OwnerDrawFixed;
            cb.ItemHeight = GetItemHeight(cb);
            cb.DrawItem += Combo_DrawItem;
            cb.FontChanged += (sender, e) =>
            {
                cb.ItemHeight = GetItemHeight(cb);
                UpdateDropDownWidth(cb);
            };
        }

        /// <summary>
        /// Replaces the items of the combo box (the selection is lost) and widens the drop-down list to fit them.
        /// </summary>
        public static void FillCombo(ComboBox cb, IEnumerable<EInvoiceFolderItem> items)
        {
            cb.BeginUpdate();
            try
            {
                cb.Items.Clear();
                cb.Items.AddRange(items.ToArray());
            }
            finally
            {
                cb.EndUpdate();
            }
            UpdateDropDownWidth(cb);
        }

        /// <summary>
        /// Re-reads the subfolders of the base folder and, if the folders or their file counts differ from the items
        /// shown, refills the combo box, keeping the selected folder selected (SelectedIndex becomes -1 if it is
        /// gone). Returns true if the items were replaced; the caller must expect SelectedIndexChanged then.
        /// </summary>
        public static bool RefreshCombo(ComboBox cb, string basefolder)
        {
            var folders = ReadFolders(basefolder);
            if (SameLists(GetItems(cb), folders)) return false;
            var selectedpath = (cb.SelectedItem as EInvoiceFolderItem)?.RelativePath;
            FillCombo(cb, folders);
            cb.SelectedIndex = IndexOf(cb, selectedpath);
            return true;
        }

        const TextFormatFlags TextFlags = TextFormatFlags.Left | TextFormatFlags.VerticalCenter |
            TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding;
        const int TextMargin = 2;

        static int GetItemHeight(ComboBox cb) => cb.Font.Height + 1;

        static int GetIndentWidth(ComboBox cb) => cb.Font.Height;

        static string GetCountText(EInvoiceFolderItem item) => "  " + item.CountText;

        static int MeasureWidth(IDeviceContext dc, string text, Font font)
        {
            var maxsize = new Size(int.MaxValue, int.MaxValue);
            return dc == null ?
                TextRenderer.MeasureText(text, font, maxsize, TextFlags).Width :
                TextRenderer.MeasureText(dc, text, font, maxsize, TextFlags).Width;
        }

        static void UpdateDropDownWidth(ComboBox cb)
        {
            int width = cb.Width;
            int indent = GetIndentWidth(cb);
            foreach (var item in cb.Items.OfType<EInvoiceFolderItem>())
            {
                int w = item.Level * indent +
                    MeasureWidth(null, item.Name + GetCountText(item), cb.Font) +
                    2 * TextMargin + SystemInformation.VerticalScrollBarWidth + 4;
                if (w > width) width = w;
            }
            int maxwidth = Screen.FromControl(cb).WorkingArea.Width / 2;
            cb.DropDownWidth = Math.Max(cb.Width, Math.Min(width, maxwidth));
        }

        /// <summary>
        /// Draws an item. In the drop-down list: the folder's name, indented by its depth. In the closed combo box
        /// (DrawItemState.ComboBoxEdit): the path of the selected folder, shortened in the middle when too long.
        /// In the list the file count follows the name; the closed combo box shows no count.
        /// </summary>
        static void Combo_DrawItem(object sender, DrawItemEventArgs e)
        {
            var cb = (ComboBox)sender;
            e.DrawBackground();
            if (e.Index < 0 || e.Index >= cb.Items.Count) return;
            if (cb.Items[e.Index] is not EInvoiceFolderItem item) return;

            bool inedit = (e.State & DrawItemState.ComboBoxEdit) != 0;
            bool selected = (e.State & DrawItemState.Selected) != 0;
            bool disabled = (e.State & DrawItemState.Disabled) != 0 || !cb.Enabled;

            var textcolor = disabled ? SystemColors.GrayText : e.ForeColor;
            var countcolor = selected ? textcolor : SystemColors.GrayText;

            string text = inedit ? item.RelativePath : item.Name;
            string counttext = inedit ? "" : GetCountText(item);
            int indent = inedit ? 0 : item.Level * GetIndentWidth(cb);

            var rect = new Rectangle(
                e.Bounds.X + TextMargin + indent, e.Bounds.Y,
                e.Bounds.Width - 2 * TextMargin - indent, e.Bounds.Height);
            if (rect.Width <= 0) return;

            int countwidth = inedit ? 0 : MeasureWidth(e.Graphics, counttext, e.Font);
            int textwidth = MeasureWidth(e.Graphics, text, e.Font);
            int maxtextwidth = Math.Max(0, rect.Width - countwidth);
            var textflags = TextFlags;
            if (textwidth > maxtextwidth)
            {
                textwidth = maxtextwidth;
                textflags |= inedit ? TextFormatFlags.PathEllipsis : TextFormatFlags.EndEllipsis;
            }

            var textrect = new Rectangle(rect.X, rect.Y, textwidth, rect.Height);
            var countrect = new Rectangle(rect.X + textwidth, rect.Y, rect.Width - textwidth, rect.Height);
            if (textwidth > 0)
                TextRenderer.DrawText(e.Graphics, text, e.Font, textrect, textcolor, textflags);
            if (!inedit)
                TextRenderer.DrawText(e.Graphics, counttext, e.Font, countrect, countcolor, TextFlags);

            e.DrawFocusRectangle();
        }
    }
}
