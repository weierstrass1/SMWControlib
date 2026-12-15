using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using Microsoft.VisualBasic.FileIO;

namespace SMWControlibBackend;

public static class Language
{
    private static readonly string preference = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Dyxen", "TooltipLanguage.txt");
    private static readonly Dictionary<string, int> columns = new(StringComparer.OrdinalIgnoreCase);
    private static readonly Dictionary<string, string[]> rows = new();
    private static readonly Dictionary<string, string> captions = new();
    public static IEnumerable<string> Names => columns.Keys;
    public static string Current { get; private set; }

    static Language()
    {
        try
        {
            using var csv = new TextFieldParser(Path.Combine(AppContext.BaseDirectory, "Tooltips.csv"), Encoding.UTF8);
            csv.SetDelimiters(";");
            var header = csv.ReadFields() ?? [];
            for (int i = 1; i < header.Length; i++)
                if (!string.IsNullOrWhiteSpace(header[i])) columns.TryAdd(header[i].Trim(), i);
            while (!csv.EndOfData)
            {
                string[] row;
                try { row = csv.ReadFields(); }
                catch (MalformedLineException) { continue; }
                if (row is not { Length: > 0 }) continue;
                rows[row[0]] = row;
                if (columns.TryGetValue("English", out int index) && index < row.Length &&
                    row[0].StartsWith("UI.", StringComparison.Ordinal))
                {
                    captions[row[index]] = row[0];
                    if (row[index] == "OK") captions["Ok"] = row[0];
                }
            }
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            System.Diagnostics.Trace.WriteLine(e);
        }
        if (columns.Count == 0) columns.Add("English", 1);
        Current = Names.FirstOrDefault(n => n.Equals("English", StringComparison.OrdinalIgnoreCase)) ?? Names.First();
        try
        {
            if (!File.Exists(preference)) return;
            string saved = File.ReadAllText(preference).Trim();
            if (saved == "es") saved = "Spanish";
            if (saved == "en") saved = "English";
            Current = Names.FirstOrDefault(n => n.Equals(saved, StringComparison.OrdinalIgnoreCase)) ?? Current;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            System.Diagnostics.Trace.WriteLine(e);
        }
    }

    public static void Select(string name)
    {
        if (!columns.ContainsKey(name)) throw new ArgumentException(nameof(name));
        Directory.CreateDirectory(Path.GetDirectoryName(preference));
        File.WriteAllText(preference, name);
        Current = name;
    }

    public static string Get(string id)
    {
        if (!rows.TryGetValue(id, out var row)) return "";
        int index = columns[Current];
        if (index < row.Length && !string.IsNullOrWhiteSpace(row[index])) return row[index];
        if (columns.TryGetValue("English", out int english) && english < row.Length &&
            !string.IsNullOrWhiteSpace(row[english])) return row[english];
        return row.Skip(1).FirstOrDefault(s => !string.IsNullOrWhiteSpace(s)) ?? "";
    }

    public static bool HasCaption(string source) => captions.ContainsKey(source.Trim());

    public static string Ui(string source) =>
        captions.TryGetValue(source.Trim(), out var id) ? Get(id) : source;

    public static string Ui(string source, params object[] values)
    {
        try { return string.Format(Ui(source), values); }
        catch (FormatException) { return string.Format(source, values); }
    }
}
