using System;
using System.IO;
using System.Text;
using TestMod;

internal static class EditorClipboardStoreTests
{
    private static void Assert(bool condition, string message)
    {
        if (!condition) throw new Exception(message);
    }

    private static void Reject<T>(Action action) where T : Exception
    {
        try { action(); }
        catch (T) { return; }
        throw new Exception("Expected " + typeof(T).Name);
    }

    private static void Main(string[] args)
    {
        var directory = Path.Combine(args[0], "data");
        var store = new EditorClipboardStore(directory);
        try
        {
            Assert(store.ListFiles().Length == 0, "A new library must be empty.");
            var data = new EditorClipboardData { Width = 2, Height = 2, Theme = "Jungle",
                Foreground = new[] { 1, 0, 3, 4 }, Background = new[] { 0, 5, 0, 6 } };
            data.Objects.Add(new EditorClipboardObject { Column = 1, Row = 0, Type = 5,
                Variation = -1, OnlyInHardMode = true, Tag = "中文路牌 <桥> & 标记\n第二行" });
            data.Objects.Add(new EditorClipboardObject { Column = 0, Row = 1, Type = 6,
                Variation = 2, HasZiplineTarget = true, TargetColumn = 1, TargetRow = 0 });
            store.Save(" 房屋样本 ", data);
            var path = Path.Combine(directory, "房屋样本.xml");
            Assert(File.Exists(path), "The trimmed Chinese filename was not preserved.");
            var original = File.ReadAllText(path, Encoding.UTF8);
            var copy = new EditorClipboardStore(directory).Load(path);
            Assert(copy.Name == "房屋样本" && copy.Width == 2 && copy.Height == 2 &&
                copy.Foreground[2] == 3 && copy.Background[3] == 6, "Grid layout changed after restart.");
            Assert(copy.Objects[0].Tag == data.Objects[0].Tag && copy.Objects[0].OnlyInHardMode &&
                copy.Objects[0].Variation == -1 && copy.Objects[1].Tag == null &&
                copy.Objects[1].HasZiplineTarget && copy.Objects[1].TargetColumn == 1,
                "Object properties did not survive XML serialization.");
            Reject<IOException>(delegate { store.Save("房屋样本", data); });
            Assert(File.ReadAllText(path, Encoding.UTF8) == original, "Duplicate save replaced existing data.");
            Reject<ArgumentException>(delegate { store.Save("..\\outside", data); });
            Reject<ArgumentException>(delegate { store.Save(" ", data); });
            var renamedPath = store.Rename(path, " 改名后的房屋 ");
            var renamed = store.Load(renamedPath);
            Assert(!File.Exists(path) && renamed.Name == "改名后的房屋" && renamed.Foreground[2] == 3 &&
                renamed.Objects[0].Tag == data.Objects[0].Tag, "Rename lost the grid or object data.");
            store.Save("已有收藏", copy);
            var beforeRenameFailure = File.ReadAllText(renamedPath, Encoding.UTF8);
            var existingPath = Path.Combine(directory, "已有收藏.xml");
            var existing = File.ReadAllText(existingPath, Encoding.UTF8);
            Reject<IOException>(delegate { store.Rename(renamedPath, "已有收藏"); });
            Reject<ArgumentException>(delegate { store.Rename(renamedPath, "..\\outside"); });
            Reject<ArgumentException>(delegate { store.Rename(renamedPath, " "); });
            Assert(File.ReadAllText(renamedPath, Encoding.UTF8) == beforeRenameFailure &&
                File.ReadAllText(existingPath, Encoding.UTF8) == existing, "Rejected rename changed existing files.");
            Assert(store.Rename(renamedPath, "改名后的房屋") == renamedPath, "An unchanged name should be accepted.");
            renamedPath = store.Rename(renamedPath, "House");
            renamedPath = store.Rename(renamedPath, "house");
            Assert(store.Load(renamedPath).Name == "house" &&
                Array.IndexOf(store.ListFiles(), renamedPath) >= 0, "Case-only rename did not update the XML and filename.");
            path = store.Rename(renamedPath, "房屋样本");
            var multi = new EditorClipboardData { Version = 2, Width = 3, Height = 1,
                Foreground = new[] { 1, 0, 2 }, Background = new[] { 3, 0, 4 },
                SelectedCells = new[] { true, false, true } };
            store.Save("多区域", multi);
            var multiPath = Path.Combine(directory, "多区域.xml");
            var loadedMulti = store.Load(multiPath);
            Assert(loadedMulti.Version == 2 && loadedMulti.SelectedCells[0] &&
                !loadedMulti.SelectedCells[1] && loadedMulti.SelectedCells[2], "Unselected gaps were lost.");
            multi.Objects.Add(new EditorClipboardObject { Column = 1, Row = 0 });
            Reject<InvalidDataException>(delegate { store.Save("无效空隙物件", multi); });
            multi.Objects.Clear();
            multi.SelectedCells = new[] { true };
            Reject<InvalidDataException>(delegate { store.Save("无效范围", multi); });
            File.WriteAllText(path, original.Replace("<Width>2</Width>", "<Width>3</Width>"), Encoding.UTF8);
            Reject<InvalidDataException>(delegate { store.Load(path); });
            File.WriteAllText(path, original.Replace("<Version>1</Version>", "<Version>2</Version>"), Encoding.UTF8);
            Reject<InvalidDataException>(delegate { store.Load(path); });
            File.WriteAllText(path, original.Replace("<Column>1</Column>", "<Column>-1</Column>"), Encoding.UTF8);
            Reject<InvalidDataException>(delegate { store.Load(path); });
            File.WriteAllText(path, "<broken>", Encoding.UTF8);
            Reject<InvalidOperationException>(delegate { store.Load(path); });
            File.WriteAllText(path, "<!DOCTYPE EditorClipboardData [<!ENTITY x SYSTEM 'file:///missing'>]><EditorClipboardData/>", Encoding.UTF8);
            Reject<InvalidOperationException>(delegate { store.Load(path); });
            Console.WriteLine("PASS: legacy XML, multi-area masks and gaps, UTF-8 round trip, restart, object properties, rename persistence and conflict preservation, duplicate preservation, names, dimensions, version, coordinates, malformed XML and DTD rejection.");
        }
        finally
        {
            if (Directory.Exists(directory))
            {
                foreach (var file in Directory.GetFiles(directory)) File.Delete(file);
                Directory.Delete(directory);
            }
        }
    }
}
