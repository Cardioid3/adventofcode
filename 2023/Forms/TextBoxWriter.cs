using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace AOC2023.Forms
{
    public class TextBoxWriter(RichTextBox box) : TextWriter
    {
        private readonly RichTextBox box = box;

        public override Encoding Encoding => Encoding.Default;

        public void SetColor(Color color)
        {
            box.SelectionStart = box.TextLength;
            box.SelectionLength = 0;
            box.SelectionColor = color;
        }

        public void ResetColor()
        {
            SetColor(box.ForeColor);
        }

        public override void Write(char text)
        {
            box.Invoke(() => box.AppendText(text.ToString()));
            box.BeginInvoke(box.ScrollToCaret);
        }

        public override void Write(string? text)
        {
            if (text != null)
            {
                box.Invoke(() => box.AppendText(text));
                box.BeginInvoke(box.ScrollToCaret);
            }
        }

        public override void WriteLine(string? text)
        {
            if (text != null)
            {
                Write(text);
            }
            WriteLine();
        }

        public override void WriteLine()
        {
            Write("\n");
        }

        public void Write(Color color, string text)
        {
            SetColor(color);
            Write(text);
            ResetColor();
        }

        public void WriteLine(Color color, string text)
        {
            SetColor(color);
            WriteLine(text);
            ResetColor();
        }

        public Progress<T> ProgressBar<T>(string text, T total)
        {
            int startPos = box.TextLength;
            int length = 0;
            return new Progress<T>(t => {
                string prog = $"{text} {t}/{total}";
                box.Invoke(() =>
                {
                    box.SelectionStart = startPos;
                    box.SelectionLength = length;
                    box.SelectedText = prog;
                });
                length = prog.Length;
            });
        }
    }
}
