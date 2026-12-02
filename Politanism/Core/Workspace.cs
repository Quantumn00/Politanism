using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace Politanism.Core
{
    /// <summary>A single Lua file held in memory. Text is synced with the editor on every keystroke.</summary>
    public sealed class ScriptDocument
    {
        private static int _counter;

        public string FilePath;
        public string Text = string.Empty;
        public string SavedText = string.Empty;

        private readonly string _untitled;

        public ScriptDocument()
        {
            _counter++;
            _untitled = "untitled-" + _counter + ".lua";
        }

        public string Title
        {
            get
            {
                if (string.IsNullOrEmpty(FilePath)) return _untitled;
                string name = Path.GetFileName(FilePath);
                return string.IsNullOrEmpty(name) ? _untitled : name;
            }
        }

        public bool Dirty
        {
            get { return !string.Equals(Text, SavedText, StringComparison.Ordinal); }
        }

        public void MarkSaved()
        {
            SavedText = Text;
        }
    }

    /// <summary>The open scripts, and everything that touches disk.</summary>
    public sealed class Workspace
    {
        private const string WelcomeScript =
            "-- welcome.lua\n" +
            "-- Politanism is your script workspace: write here, tweak the theme in Settings,\n" +
            "-- and the layout follows you. Ctrl+Enter runs what is in the editor.\n" +
            "\n" +
            "local app = \"Politanism\"\n" +
            "local version = \"1.0.0\"\n" +
            "\n" +
            "print(\"Hello from \" .. app .. \" \" .. version)\n" +
            "\n" +
            "local tabs = { \"home\", \"editor\", \"console\", \"settings\" }\n" +
            "for i, tab in ipairs(tabs) do\n" +
            "    print(string.format(\"%d. %s\", i, tab))\n" +
            "end\n";

        public readonly List<ScriptDocument> Documents = new List<ScriptDocument>();

        /// <summary>Raised whenever the document list changes (open, close, new, save).</summary>
        public event EventHandler Changed;

        public ScriptDocument Active { get; set; }

        public void RaiseChanged()
        {
            EventHandler handler = Changed;
            if (handler != null) handler(this, EventArgs.Empty);
        }

        public void LoadFolder()
        {
            try
            {
                string folder = Settings.ScriptsFolder;
                string[] files = Directory.GetFiles(folder, "*.lua");
                Array.Sort(files, StringComparer.OrdinalIgnoreCase);

                if (files.Length == 0)
                {
                    string welcome = Path.Combine(folder, "welcome.lua");
                    File.WriteAllText(welcome, WelcomeScript, new UTF8Encoding(false));
                    files = new[] { welcome };
                }

                foreach (string file in files)
                {
                    try
                    {
                        ScriptDocument doc = new ScriptDocument();
                        doc.FilePath = file;
                        doc.Text = File.ReadAllText(file);
                        doc.MarkSaved();
                        Documents.Add(doc);
                    }
                    catch (IOException)
                    {
                    }
                    catch (UnauthorizedAccessException)
                    {
                    }
                }
            }
            catch (IOException)
            {
            }
            catch (UnauthorizedAccessException)
            {
            }

            if (Documents.Count == 0)
            {
                ScriptDocument doc = New(true);
                doc.Text = WelcomeScript;
                doc.MarkSaved();
            }

            Active = Documents[0];
            RaiseChanged();
        }

        public ScriptDocument New(bool silent = false)
        {
            ScriptDocument doc = new ScriptDocument();
            doc.Text = "-- " + (doc.Title) + "\n\n";
            doc.SavedText = string.Empty;
            Documents.Add(doc);
            if (!silent)
            {
                Active = doc;
                RaiseChanged();
            }
            return doc;
        }

        public ScriptDocument OpenFile(string path)
        {
            if (string.IsNullOrEmpty(path)) return null;

            foreach (ScriptDocument existing in Documents)
            {
                if (!string.IsNullOrEmpty(existing.FilePath) &&
                    string.Equals(Path.GetFullPath(existing.FilePath), Path.GetFullPath(path), StringComparison.OrdinalIgnoreCase))
                {
                    Active = existing;
                    RaiseChanged();
                    return existing;
                }
            }

            try
            {
                ScriptDocument doc = new ScriptDocument();
                doc.FilePath = path;
                doc.Text = File.ReadAllText(path);
                doc.MarkSaved();
                Documents.Add(doc);
                Active = doc;
                RaiseChanged();
                return doc;
            }
            catch (IOException ex)
            {
                Log.Error("Could not open " + Path.GetFileName(path) + ": " + ex.Message);
                return null;
            }
            catch (UnauthorizedAccessException ex)
            {
                Log.Error("Could not open " + Path.GetFileName(path) + ": " + ex.Message);
                return null;
            }
        }

        /// <summary>Saves to the document's own path, or to <paramref name="path"/> when given.</summary>
        public bool Save(ScriptDocument doc, string path = null)
        {
            if (doc == null) return false;
            string target = path ?? doc.FilePath;
            if (string.IsNullOrEmpty(target)) return false;

            try
            {
                string folder = Path.GetDirectoryName(target);
                if (!string.IsNullOrEmpty(folder)) Directory.CreateDirectory(folder);
                File.WriteAllText(target, doc.Text, new UTF8Encoding(false));
                doc.FilePath = target;
                doc.MarkSaved();
                DocSaved(doc);
                RaiseChanged();
                return true;
            }
            catch (IOException ex)
            {
                Log.Error("Save failed: " + ex.Message);
                return false;
            }
            catch (UnauthorizedAccessException ex)
            {
                Log.Error("Save failed: " + ex.Message);
                return false;
            }
        }

        private static void DocSaved(ScriptDocument doc)
        {
            Log.Success("Saved " + doc.Title);
        }

        public string SuggestedPath(ScriptDocument doc)
        {
            if (doc == null) return Settings.ScriptsFolder;
            if (!string.IsNullOrEmpty(doc.FilePath)) return doc.FilePath;
            return Path.Combine(Settings.ScriptsFolder, doc.Title);
        }

        public void Close(ScriptDocument doc)
        {
            if (doc == null) return;
            int index = Documents.IndexOf(doc);
            if (index < 0) return;

            Documents.RemoveAt(index);

            if (Documents.Count == 0)
            {
                ScriptDocument fresh = New(true);
                Documents.Add(fresh);
                Active = fresh;
            }
            else if (Active == doc)
            {
                Active = Documents[Math.Min(index, Documents.Count - 1)];
            }

            RaiseChanged();
        }
    }
}
