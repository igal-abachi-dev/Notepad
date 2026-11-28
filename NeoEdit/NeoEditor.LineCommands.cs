using System;
using System.Text;

namespace Notepad.NeoEdit;

public sealed partial class NeoEditor
{
    internal void DuplicateSelectionOrLine()
    {
        if (IsReadOnly || HasColumnSelection) return;
        if (!HasTextSelection)
        {
            ChangeLines(1, copy: true);
            return;
        }

        int end = SelectionStart + SelectionLength;
        string copy = GetSelectedText();
        ReplaceRange(end, 0, copy, EditKind.Independent,
            selection: _anchorOffset < _caretOffset ? new Selection(end, end + copy.Length) : new Selection(end + copy.Length, end));
    }

    internal enum WhitespaceEdit { TrimTrailing, ExpandTabs, UseTabs }

    internal void EditWhitespace(WhitespaceEdit operation)
    {
        if (IsReadOnly || HasColumnSelection) return;
        var (first, last) = HasTextSelection ? GetSelectedLines() : (0, LineCount - 1);
        int start = GetLineStartOffset(first);
        int end = GetLineStartOffset(last + 1);
        string text = _doc.GetTextInRange(start, end - start);
        var output = new StringBuilder(text.Length);
        int anchor = _anchorOffset;
        int caret = _caretOffset;
        for (int position = 0; position < text.Length;)
        {
            var line = text.AsSpan(position);
            int length = line.IndexOfAny('\r', '\n');
            if (length < 0) length = line.Length;
            int delimiter = length == line.Length ? 0 :
                line[length..].StartsWith("\r\n", StringComparison.Ordinal) ? 2 : 1;
            var content = line[..length];
            if (operation == WhitespaceEdit.TrimTrailing)
            {
                int keep = content.TrimEnd(" \t").Length;
                // Keep the separator between a standalone CR and LF if trimming would join them.
                int boundary = start + position;
                if (keep == 0 && delimiter == 1 && line[length] == '\n' && boundary > 0 &&
                    (position == 0 ? _doc.GetTextInRange(boundary - 1, 1)[0] : text[position - 1]) == '\r')
                    keep = length;
                Translate(position + keep, length - keep, 0, output.Length + keep);
                output.Append(content[..keep]);
            }
            else
            {
                int indent = GetIndentationLength(content);
                int width = 0;
                foreach (char c in content[..indent]) width += c == '\t' ? TabSize - width % TabSize : 1;
                int tabs = operation == WhitespaceEdit.UseTabs ? width / TabSize : 0;
                int spaces = width - tabs * TabSize;
                Translate(position, indent, tabs + spaces, output.Length);
                output.Append('\t', tabs).Append(' ', spaces).Append(content[indent..]);
            }
            output.Append(line.Slice(length, delimiter));
            position += length + delimiter;
        }
        ReplaceRange(start, end - start, output.ToString(), EditKind.Independent, selection: new Selection(anchor, caret));

        void Translate(int offset, int removed, int inserted, int outputOffset)
        {
            TranslateEndpoint(_anchorOffset, ref anchor);
            TranslateEndpoint(_caretOffset, ref caret);

            void TranslateEndpoint(int original, ref int translated)
            {
                int relative = original - start - offset;
                if (relative < 0) return;
                translated = relative >= removed
                    ? original + outputOffset - offset + inserted - removed
                    : start + outputOffset + Math.Min(relative, inserted);
            }
        }
    }

    private string GetIndentationAt(int offset)
    {
        var (line, column) = _doc.GetLineColumnFromOffset(offset);
        string text = _doc.GetLineContent(line) ?? "";
        return text[..GetIndentationLength(text.AsSpan(0, Math.Min(column, text.Length)))];
    }

    private static int GetIndentationLength(ReadOnlySpan<char> text)
    {
        int content = text.IndexOfAnyExcept(' ', '\t');
        return content < 0 ? text.Length : content;
    }

    private void AppendLineDelimiter(StringBuilder output, string delimiter, int replaceStart)
    {
        if (delimiter.Length == 0) return;
        if (delimiter[0] == '\n' && (output.Length > 0 ? output[^1] == '\r' :
            replaceStart > 0 && _doc.GetTextInRange(replaceStart - 1, 1) == "\r")) output.Append('\r');
        output.Append(delimiter);
    }

    internal void UpdateFollowedText(string text)
    {
        string previous = GetText();
        if (text == previous) return;
        if (text.StartsWith(previous, StringComparison.Ordinal))
        {
            ApplyChange(previous.Length, 0, text[previous.Length..]);
            _snapshot = text;
            Revision = _savedRevision = ++_nextRevision;
            _undo.Clear();
            _undoCharacters = 0;
            _redo.Clear();
            _continueGroup = false;
            _columns = null;
            _anchorOffset = _caretOffset = TextLength;
            PublishChange();
        }
        else
        {
            LoadDocument(text);
            CaretOffset = TextLength;
        }
    }

    private void InsertBlankLineBelow()
    {
        int line = _doc.GetLineColumnFromOffset(_caretOffset).Item1;
        int next = GetLineStartOffset(line + 1);
        if (line + 1 == LineCount)
            ReplaceRange(next, 0, NewLine, EditKind.Independent);
        else
        {
            string ending = SafeLineInsertion(next, NewLine);
            ReplaceRange(next, 0, ending, EditKind.Independent, endCaret: next);
        }
    }

    private string SafeLineInsertion(int offset, string ending)
    {
        // A lone CR followed immediately by LF (or vice versa at the previous
        // boundary) would fuse with an existing separator instead of adding a line.
        if (ending == "\r" && offset < TextLength && _doc.GetTextInRange(offset, 1) == "\n") return "\r\n";
        if (ending == "\n" && offset > 0 && _doc.GetTextInRange(offset - 1, 1) == "\r") return "\r\n";
        return ending;
    }

    private void ChangeLines(int direction, bool copy)
    {
        var (first, last) = GetSelectedLines();
        if (!copy && (direction < 0 && first == 0 || direction > 0 && last == LineCount - 1)) return;

        int startLine = copy || direction > 0 ? first : first - 1;
        int endLine = copy || direction < 0 ? last : last + 1;
        int start = GetLineStartOffset(startLine);
        int end = GetLineStartOffset(endLine + 1);
        int count = endLine - startLine + 1;
        var offsets = new int[count + (copy ? last - first + 2 : 1)];
        var output = new StringBuilder(end - start);
        int selectedCount = last - first + 1;
        int positionCount = copy ? count + selectedCount : count;
        int newFirst = copy ? (direction < 0 ? 0 : count) : (direction < 0 ? 0 : 1);
        for (int slot = 0; slot < positionCount; slot++)
        {
            offsets[slot] = start + output.Length;
            int sourceLine = copy ? first + slot % selectedCount :
                direction < 0 ? (slot == count - 1 ? startLine : first + slot) : (slot == 0 ? endLine : first + slot - 1);
            int source = GetLineStartOffset(sourceLine);
            output.Append(_doc.GetTextInRange(source, _doc.GetLineContentLength(sourceLine)));

            int delimiterLine = copy ? first + slot % selectedCount : startLine + slot;
            int delimiterStart = GetLineStartOffset(delimiterLine) + _doc.GetLineContentLength(delimiterLine);
            int delimiterLength = GetLineStartOffset(delimiterLine + 1) - delimiterStart;
            if (delimiterLength != 0) AppendLineDelimiter(output, _doc.GetTextInRange(delimiterStart, delimiterLength), start);
            else if (slot + 1 < positionCount) AppendLineDelimiter(output, NewLine, start);
        }
        offsets[positionCount] = start + output.Length;
        var selected = new Selection(Translate(_anchorOffset), Translate(_caretOffset));
        ReplaceRange(start, end - start, output.ToString(), EditKind.Independent, selection: selected);

        int Translate(int offset)
        {
            var (line, column) = _doc.GetLineColumnFromOffset(offset);
            return offsets[newFirst + line - first] + column;
        }

    }

    private (int First, int Last) GetSelectedLines()
    {
        int first = _doc.GetLineColumnFromOffset(SelectionStart).Item1;
        var (last, column) = _doc.GetLineColumnFromOffset(SelectionStart + SelectionLength);
        return (first, last > first && column == 0 ? last - 1 : last);
    }
}
