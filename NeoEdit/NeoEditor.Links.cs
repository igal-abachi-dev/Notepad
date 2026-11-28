using Avalonia;
using Avalonia.Input;
using Avalonia.Media;
using System;
using System.Diagnostics;

namespace Notepad.NeoEdit;

public sealed partial class NeoEditor
{
    public event EventHandler<Uri>? WebLinkRequested;
    internal Func<int, (int Start, int Length)?>? DefinitionLinkAt { get; set; }
    internal Func<int, bool>? DefinitionLinkRequested { get; set; }

    internal readonly record struct WebLinkRange(int Start, int Length, Uri Uri);
    private (int Start, int Length)? _hoveredLink;
    private WebLinkRange? _hoveredWebLink;
    private Point? _lastLinkPoint;
    private bool _linkModifierDown;
    private long _linkDrawingFailure = -1;
    private Cursor? _linkCursor;
    private Cursor? _cursorBeforeLink;
    private static KeyModifiers LinkModifier => OperatingSystem.IsMacOS() ? KeyModifiers.Meta : KeyModifiers.Control;

    internal Uri? GetWebLinkAt(int offset) => GetWebLinkRangeAt(offset)?.Uri;

    internal WebLinkRange? GetWebLinkRangeAt(int offset)
    {
        if (offset < 0 || offset >= _doc.Length) return null;
        const int maxLength = 2048;
        int windowStart = Math.Max(0, offset - maxLength);
        int windowEnd = offset + Math.Min(_doc.Length - offset, maxLength + 1);
        string text = _doc.GetTextInRange(windowStart, windowEnd - windowStart);
        int hit = offset - windowStart;
        int start = hit;
        while (start > 0 && !IsLinkDelimiter(text[start - 1])) start--;

        for (int search = start; search <= hit;)
        {
            int next = text.IndexOf("http", search, StringComparison.OrdinalIgnoreCase);
            if (next < 0 || next > hit) return null;
            search = next + 4;
            var rest = text.AsSpan(next);
            if (!rest.StartsWith("https://", StringComparison.OrdinalIgnoreCase) &&
                !rest.StartsWith("http://", StringComparison.OrdinalIgnoreCase)) continue;
            if (next > 0 && (char.IsLetterOrDigit(text[next - 1]) || text[next - 1] is '_' or '+')) continue;

            int end = next, parentheses = 0, brackets = 0;
            for (; end < text.Length && !IsLinkDelimiter(text[end]); end++)
            {
                switch (text[end])
                {
                    case '(':
                        parentheses++;
                        break;
                    case ')':
                        if (parentheses-- == 0) goto EndOfLink;
                        break;
                    case '[':
                        brackets++;
                        break;
                    case ']':
                        if (brackets-- == 0) goto EndOfLink;
                        break;
                }
            }
            EndOfLink:
            if (end == text.Length && windowEnd < _doc.Length || end - next > maxLength) continue;
            bool markdown = next >= 2 && text.AsSpan(next - 2, 2).SequenceEqual("](");
            var candidate = text.AsSpan(next, end - next);
            if (!markdown) candidate = candidate.TrimEnd(".,;!?");
            if (hit < next + candidate.Length && Uri.TryCreate(candidate.ToString(), UriKind.Absolute, out var uri) && uri.Host.Length > 0)
                return new(windowStart + next, candidate.Length, uri);
        }
        return null;
    }

    private int HitLinkOffset(Point point)
    {
        if (point.X < TextLeft || point.Y < 0 || point.Y >= Bounds.Height) return -1;
        int offset = GetOffsetAt(point.X - TextLeft + Offset.X, point.Y + Offset.Y, out _, out bool insideText, linkHit: true);
        return insideText ? offset : -1;
    }

    private bool ActivateLink(Point point)
    {
        if (WebLinkRequested == null && DefinitionLinkRequested == null) return false;
        try
        {
            int offset = HitLinkOffset(point);
            if (offset < 0) return false;
            if (WebLinkRequested is { } request && FindWebLink(offset) is { } web)
            {
                request(this, web.Uri);
                return true;
            }
            return DefinitionLinkRequested?.Invoke(offset) == true;
        }
        catch (Exception ex) when (ex is not OutOfMemoryException)
        {
            Trace.TraceWarning("Editor link activation failed: {0}", ex.GetType().Name);
            return false;
        }
    }

    internal void RefreshLinkHover()
    {
        try
        {
            if (!_linkModifierDown || _selectionPointer != null || _lastLinkPoint is not { } point ||
                (WebLinkRequested == null && DefinitionLinkAt == null) || HitLinkOffset(point) is not (>= 0 and var offset))
            {
                SetHoveredLink(null);
                return;
            }
            if (WebLinkRequested != null && FindWebLink(offset) is { } web)
            {
                SetHoveredLink((web.Start, web.Length));
                _hoveredWebLink = web;
            }
            else
            {
                _hoveredWebLink = null;
                SetHoveredLink(DefinitionLinkAt?.Invoke(offset));
            }
        }
        catch (Exception ex) when (ex is not OutOfMemoryException)
        {
            Trace.TraceWarning("Editor link hover failed: {0}", ex.GetType().Name);
            SetHoveredLink(null);
        }
    }

    private WebLinkRange? FindWebLink(int offset) =>
        _hoveredWebLink is { } web && offset >= web.Start && offset - web.Start < web.Length
            ? web : GetWebLinkRangeAt(offset);

    private void SetHoveredLink((int Start, int Length)? link)
    {
        if (!link.HasValue) _hoveredWebLink = null;
        if (_hoveredLink == link) return;
        bool wasHovered = _hoveredLink.HasValue;
        _hoveredLink = link;
        try
        {
            if (link.HasValue && !wasHovered)
            {
                _cursorBeforeLink = Cursor;
                Cursor = _linkCursor ??= new Cursor(StandardCursorType.Hand);
            }
            else if (!link.HasValue)
            {
                var cursor = _cursorBeforeLink;
                _cursorBeforeLink = null;
                Cursor = cursor;
            }
        }
        catch (Exception ex) when (ex is not OutOfMemoryException)
        {
            Trace.TraceWarning("Editor link cursor failed: {0}", ex.GetType().Name);
        }
        InvalidateVisual();
    }

    private void DrawHoveredLink(DrawingContext context, LineLayout row, Point origin, int start)
    {
        if (_linkDrawingFailure == DocumentVersion || _hoveredLink is not { } link ||
            link.Start < start || link.Start >= start + row.Length || link.Length <= 0) return;
        try
        {
            int from = row.ToVisual(link.Start - start);
            int to = row.ToVisual(link.Start - start + Math.Min(link.Length, start + row.Length - link.Start));
            var pen = new Pen(Foreground, 1);
            foreach (var segment in row.Layout.HitTestTextRange(from, to - from))
            {
                double y = origin.Y + segment.Bottom - 1;
                context.DrawLine(pen, new Point(origin.X + segment.X, y), new Point(origin.X + segment.Right, y));
            }
        }
        catch (Exception ex) when (ex is not OutOfMemoryException)
        {
            _linkDrawingFailure = DocumentVersion;
            Trace.TraceWarning("Editor link underline failed: {0}", ex.GetType().Name);
        }
    }

    protected override void OnPointerExited(PointerEventArgs e)
    {
        base.OnPointerExited(e);
        _lastLinkPoint = null;
        SetHoveredLink(null);
    }

    protected override void OnKeyUp(KeyEventArgs e)
    {
        base.OnKeyUp(e);
        _linkModifierDown = e.KeyModifiers == LinkModifier;
        if (!_linkModifierDown) SetHoveredLink(null);
    }

    private static bool IsLinkDelimiter(char character) =>
        char.IsWhiteSpace(character) || char.IsControl(character) || character is '<' or '>' or '"' or '\'' or '\u0060';
}
