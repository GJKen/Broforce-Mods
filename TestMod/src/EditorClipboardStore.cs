using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Xml;
using System.Xml.Serialization;

namespace TestMod
{
    public sealed class EditorClipboardData
    {
        public int Version = 1;
        public string Name;
        public string Theme;
        public int Width;
        public int Height;
        // Row-major, starting at the bottom left of the selection.
        public int[] Foreground;
        public int[] Background;
        // Version 2: false cells are gaps between selected areas and are not pasted.
        // Version 1 has no mask and includes the entire rectangle.
        public bool[] SelectedCells;
        public List<EditorClipboardObject> Objects = new List<EditorClipboardObject>();
    }

    public sealed class EditorClipboardObject
    {
        public int Column;
        public int Row;
        public int Type;
        public int Variation;
        public string Tag;
        public bool OnlyInHardMode;
        public bool HasZiplineTarget;
        public int TargetColumn;
        public int TargetRow;
    }

    internal sealed class EditorClipboardStore
    {
        private static readonly XmlSerializer Serializer = new XmlSerializer(typeof(EditorClipboardData));
        internal readonly string DirectoryPath;

        internal EditorClipboardStore(string directory)
        {
            DirectoryPath = directory;
        }

        internal string[] ListFiles()
        {
            if (!Directory.Exists(DirectoryPath)) return new string[0];
            var files = Directory.GetFiles(DirectoryPath, "*.xml");
            Array.Sort(files, StringComparer.CurrentCultureIgnoreCase);
            return files;
        }

        internal void Save(string name, EditorClipboardData data)
        {
            name = name.Trim();
            if (name.Length == 0 || name.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0 ||
                name.EndsWith(".") || name == "." || name == "..")
                throw new ArgumentException("名称不能为空，也不能包含文件名禁用字符。 / Invalid clipboard name.");
            Validate(data);
            Directory.CreateDirectory(DirectoryPath);
            var path = Path.Combine(DirectoryPath, name + ".xml");
            if (File.Exists(path))
                throw new IOException("已有同名选区，请换一个名称。 / This name already exists.");
            data.Name = name;
            var temporary = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
            try
            {
                using (var stream = new FileStream(temporary, FileMode.CreateNew, FileAccess.Write))
                using (var writer = XmlWriter.Create(stream, new XmlWriterSettings {
                    Encoding = new UTF8Encoding(false), Indent = true }))
                    Serializer.Serialize(writer, data);
                File.Move(temporary, path);
            }
            finally
            {
                if (File.Exists(temporary)) File.Delete(temporary);
            }
        }

        internal EditorClipboardData Load(string path)
        {
            EditorClipboardData data;
            using (var reader = XmlReader.Create(path, new XmlReaderSettings {
                ProhibitDtd = true, XmlResolver = null }))
                data = (EditorClipboardData)Serializer.Deserialize(reader);
            Validate(data);
            return data;
        }

        internal string Rename(string path, string name)
        {
            name = name.Trim();
            if (Path.GetFileNameWithoutExtension(path) == name) return path;
            var data = Load(path);
            var destination = Path.Combine(DirectoryPath, name + ".xml");
            if (string.Equals(Path.GetFullPath(path), Path.GetFullPath(destination), StringComparison.OrdinalIgnoreCase))
            {
                // Windows treats case-only renames as the same filename. Keep the original until saving succeeds.
                var original = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
                File.Move(path, original);
                try { Save(name, data); }
                catch { File.Move(original, path); throw; }
                File.Delete(original);
            }
            else
            {
                Save(name, data);
                File.Delete(path);
            }
            return destination;
        }

        private static void Validate(EditorClipboardData data)
        {
            if (data == null || (data.Version != 1 && data.Version != 2) || data.Width <= 0 || data.Height <= 0 ||
                data.Foreground == null || data.Background == null || data.Objects == null ||
                (long)data.Width * data.Height != data.Foreground.Length ||
                data.Foreground.Length != data.Background.Length ||
                (data.Version == 1 && data.SelectedCells != null) ||
                (data.Version == 2 && (data.SelectedCells == null || data.SelectedCells.Length != data.Foreground.Length)))
                throw new InvalidDataException("选区文件版本或尺寸无效。 / Invalid clipboard version or dimensions.");
            foreach (var item in data.Objects)
                if (item == null || item.Column < 0 || item.Column >= data.Width ||
                    item.Row < 0 || item.Row >= data.Height ||
                    (data.SelectedCells != null && !data.SelectedCells[item.Row * data.Width + item.Column]) || (item.HasZiplineTarget &&
                    (item.TargetColumn < 0 || item.TargetColumn >= data.Width ||
                    item.TargetRow < 0 || item.TargetRow >= data.Height ||
                    (data.SelectedCells != null && !data.SelectedCells[item.TargetRow * data.Width + item.TargetColumn]))))
                    throw new InvalidDataException("选区文件中的物件坐标无效。 / Invalid object coordinates.");
        }
    }
}
