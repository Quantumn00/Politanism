using System.Drawing;
using System.Text.RegularExpressions;
using System.Windows.Forms;

namespace Politanism.Core
{
    /// <summary>Cheap regex colouring for the editor. Good enough for script-sized files.</summary>
    public static class LuaHighlighter
    {
        private const int MaxLength = 200000;

        private static readonly Regex Token = new Regex(
            @"(?<comment>--\[\[[\s\S]*?\]\]|--[^\r\n]*)" +
            @"|(?<string>\[\[[\s\S]*?\]\]|""(?:\\.|[^""\\\r\n])*""|'(?:\\.|[^'\\\r\n])*')" +
            @"|(?<number>\b0[xX][0-9a-fA-F]+\b|\b\d+(?:\.\d+)?(?:[eE][+-]?\d+)?\b)" +
            @"|(?<keyword>\b(?:and|break|do|else|elseif|end|false|for|function|if|in|local|nil|not|or|repeat|return|then|true|until|while)\b)" +
            @"|(?<library>\b(?:game|workspace|script|shared|Instance|Enum|Vector2|Vector3|CFrame|Color3|UDim|UDim2|Ray|Region3|TweenInfo|NumberRange|NumberSequence|print|warn|error|assert|pcall|xpcall|pairs|ipairs|next|select|tonumber|tostring|type|typeof|require|task|wait|spawn|delay|tick|setmetatable|getmetatable|rawget|rawset|loadstring|string|table|math|os|coroutine|utf8)\b)" +
            @"|(?<self>\bself\b)" +
            @"|(?<method>(?<=[:.])[A-Za-z_]\w*)",
            RegexOptions.Compiled | RegexOptions.ExplicitCapture);

        private sealed class Palette
        {
            public Color Comment;
            public Color Text;
            public Color String;
            public Color Number;
            public Color Keyword;
            public Color Library;
            public Color Method;
            public Color Self;
        }

        private static Palette For(Theme theme)
        {
            Palette p = new Palette();
            p.Text = theme.Text;
            if (theme.IsDark)
            {
                p.Comment = Theme.Blend(theme.EditorBg, theme.Muted, 0.95);
                p.String = Color.FromArgb(154, 230, 180);
                p.Number = Color.FromArgb(255, 184, 108);
                p.Keyword = Theme.Blend(theme.Accent, Color.White, 0.35);
                p.Library = Color.FromArgb(125, 211, 252);
                p.Method = Color.FromArgb(255, 213, 128);
                p.Self = Color.FromArgb(226, 232, 240);
            }
            else
            {
                p.Comment = Color.FromArgb(138, 148, 166);
                p.String = Color.FromArgb(20, 122, 78);
                p.Number = Color.FromArgb(180, 83, 9);
                p.Keyword = Color.FromArgb(109, 40, 217);
                p.Library = Color.FromArgb(11, 107, 203);
                p.Method = Color.FromArgb(154, 78, 12);
                p.Self = Color.FromArgb(23, 26, 33);
            }
            return p;
        }

        public static void Apply(RichTextBox box, Theme theme)
        {
            if (box == null || theme == null || box.IsDisposed) return;

            string text = box.Text;
            if (text.Length == 0 || text.Length > MaxLength) return;

            Palette palette = For(theme);
            int selectionStart = box.SelectionStart;
            int selectionLength = box.SelectionLength;
            Native.POINT scroll = Native.GetScrollPos(box);

            Native.Suspend(box);
            box.SuspendLayout();
            try
            {
                box.SelectAll();
                box.SelectionColor = palette.Text;

                foreach (Match match in Token.Matches(text))
                {
                    Color color;
                    if (match.Groups["comment"].Success) color = palette.Comment;
                    else if (match.Groups["string"].Success) color = palette.String;
                    else if (match.Groups["number"].Success) color = palette.Number;
                    else if (match.Groups["keyword"].Success) color = palette.Keyword;
                    else if (match.Groups["library"].Success) color = palette.Library;
                    else if (match.Groups["method"].Success) color = palette.Method;
                    else if (match.Groups["self"].Success) color = palette.Self;
                    else continue;

                    box.Select(match.Index, match.Length);
                    box.SelectionColor = color;
                }
            }
            finally
            {
                box.Select(selectionStart, selectionLength);
                if (selectionLength == 0)
                {
                    box.SelectionColor = palette.Text;
                }
                Native.SetScrollPos(box, scroll);
                box.ResumeLayout();
                Native.Resume(box);
            }
        }
    }
}
