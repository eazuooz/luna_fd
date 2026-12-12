using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

/// <summary>Small RFC 4180 reader: escaped quotes, commas, CRLF and quoted newlines.</summary>
public static class LunaCsv
{
    public static List<string[]> Read(string text)
    {
        if (text == null)
        {
            throw new ArgumentNullException(nameof(text));
        }

        var rows = new List<string[]>();
        var cells = new List<string>();
        var cell = new StringBuilder();
        bool bQuoted = false;
        bool bClosedQuote = false;
        bool bRowStarted = false;
        int start = text.Length > 0 && text[0] == '\uFEFF' ? 1 : 0;
        for (int i = start; i < text.Length; i++)
        {
            char character = text[i];
            if (bQuoted)
            {
                if (character == '"')
                {
                    if (i + 1 < text.Length && text[i + 1] == '"')
                    {
                        cell.Append('"');
                        i++;
                    }
                    else
                    {
                        bQuoted = false;
                        bClosedQuote = true;
                    }
                }
                else
                {
                    cell.Append(character);
                }

                continue;
            }
            if (character == ',' || character == '\r' || character == '\n')
            {
                cells.Add(cell.ToString());
                cell.Clear();
                bClosedQuote = false;
                if (character == ',')
                {
                    bRowStarted = true;
                    continue;
                }
                if (character == '\r' && i + 1 < text.Length && text[i + 1] == '\n')
                {
                    i++;
                }

                if (bRowStarted || cells.Count > 1 || cells[0].Length > 0)
                {
                    rows.Add(cells.ToArray());
                }

                cells.Clear();
                bRowStarted = false;
                continue;
            }
            if (bClosedQuote)
            {
                throw new InvalidDataException("Unexpected text after a closing CSV quote at character " + i + ".");
            }

            if (character == '"')
            {
                if (cell.Length != 0)
                {
                    throw new InvalidDataException("Quote inside an unquoted CSV field at character " + i + ".");
                }

                bQuoted = true;
            }
            else
            {
                cell.Append(character);
            }

            bRowStarted = true;
        }
        if (bQuoted)
        {
            throw new InvalidDataException("Unterminated quoted CSV field.");
        }

        if (bRowStarted || cells.Count > 0 || cell.Length > 0 || bClosedQuote)
        {
            cells.Add(cell.ToString());
            rows.Add(cells.ToArray());
        }
        return rows;
    }

    public static string WriteRow(IEnumerable<string> cells)
    {
        var result = new StringBuilder();
        bool bFirst = true;
        foreach (string cellValue in cells)
        {
            if (!bFirst)
            {
                result.Append(',');
            }

            bFirst = false;
            string cell = (((cellValue) is { } coalescedValue1) ? (string)coalescedValue1 : (string)(string.Empty));
            if (cell.IndexOfAny(new[] { ',', '"', '\r', '\n' }) >= 0)
            {
                result.Append('"').Append(cell.Replace("\"", "\"\"")).Append('"');
            }
            else
            {
                result.Append(cell);
            }
        }
        return result.ToString();
    }
}
