using System.Diagnostics;
using System.IO;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Markup;
using System.Windows.Media;

namespace DocFormat;

public record DocContent(int SchemaVersion, List<DocBlock> Blocks);

[JsonPolymorphic(TypeDiscriminatorPropertyName = "$type")]
[JsonDerivedType(typeof(DocParagraph), "paragraph")]
[JsonDerivedType(typeof(DocHeading), "heading")]
[JsonDerivedType(typeof(DocList), "list")]
public abstract record DocBlock;

public record DocParagraph(List<DocRun> Runs) : DocBlock;
public record DocHeading(int Level, List<DocRun> Runs) : DocBlock;
public record DocList(bool Ordered, List<DocListItem> Items) : DocBlock;

public record DocListItem(List<DocRun> Runs, DocList? Children = null);
public record DocRun(string Text, bool Bold = false, bool Italic = false);

public static class DocSerializer
{
    private static readonly JsonSerializerOptions Options = new()
    {
        WriteIndented = false,
        MaxDepth = 64
    };

    public static string ToJson(DocContent content) =>
        JsonSerializer.Serialize(content, Options);

    public static DocContent FromJson(string json)
    {
        var doc = JsonSerializer.Deserialize<DocContent>(json, Options)
            ?? throw new InvalidDataException("Null document.");
        if (doc.SchemaVersion != 1)
            throw new InvalidDataException($"Unsupported schema version: {doc.SchemaVersion}");
        return doc;
    }

    public static DocContent Normalize(DocContent content) =>
        new(content.SchemaVersion, content.Blocks.Select(NormalizeBlock).ToList());

    private static DocBlock NormalizeBlock(DocBlock block) => block switch
    {
        DocParagraph p => new DocParagraph(NormalizeRuns(p.Runs)),
        DocHeading h => new DocHeading(h.Level, NormalizeRuns(h.Runs)),
        DocList l => new DocList(l.Ordered, l.Items.Select(NormalizeItem).ToList()),
        _ => throw new NotSupportedException()
    };

    private static DocListItem NormalizeItem(DocListItem item) =>
        new(NormalizeRuns(item.Runs), item.Children is null ? null : (DocList)NormalizeBlock(item.Children));

    private static List<DocRun> NormalizeRuns(List<DocRun> runs)
    {
        var result = new List<DocRun>();
        foreach (var r in runs)
        {
            if (string.IsNullOrEmpty(r.Text)) continue;
            if (result.Count > 0 && result[^1].Bold == r.Bold && result[^1].Italic == r.Italic)
            {
                result[^1] = result[^1] with { Text = result[^1].Text + r.Text };
            }
            else
            {
                result.Add(r);
            }
        }
        return result;
    }

    public static string ToPlainText(DocContent content)
    {
        var sb = new StringBuilder();
        foreach (var block in content.Blocks)
        {
            switch (block)
            {
                case DocParagraph p:
                    sb.AppendLine(string.Concat(p.Runs.Select(r => r.Text)));
                    break;
                case DocHeading h:
                    sb.AppendLine(string.Concat(h.Runs.Select(r => r.Text)));
                    break;
                case DocList l:
                    AppendListText(l, sb);
                    break;
            }
        }
        return sb.ToString();
    }

    private static void AppendListText(DocList list, StringBuilder sb)
    {
        foreach (var item in list.Items)
        {
            sb.AppendLine(string.Concat(item.Runs.Select(r => r.Text)));
            if (item.Children is not null)
                AppendListText(item.Children, sb);
        }
    }
}

public static class FlowDocMapper
{
    public static FlowDocument ToFlowDocument(DocContent content)
    {
        var fd = new FlowDocument();
        foreach (var block in content.Blocks)
        {
            fd.Blocks.Add(block switch
            {
                DocParagraph p => CreateParagraph(p.Runs),
                DocHeading h => CreateHeading(h.Level, h.Runs),
                DocList l => CreateList(l),
                _ => throw new NotSupportedException()
            });
        }
        return fd;
    }

    private static Paragraph CreateParagraph(List<DocRun> runs)
    {
        var p = new Paragraph();
        foreach (var r in runs)
            p.Inlines.Add(CreateInline(r));
        return p;
    }

    private static Paragraph CreateHeading(int level, List<DocRun> runs)
    {
        var p = new Paragraph
        {
            Tag = level switch { 1 => "h1", 2 => "h2", 3 => "h3", _ => throw new ArgumentOutOfRangeException(nameof(level)) },
            FontSize = level switch { 1 => 24, 2 => 18, 3 => 14, _ => 12 },
            FontWeight = FontWeights.Bold
        };
        foreach (var r in runs)
            p.Inlines.Add(CreateInline(r));
        return p;
    }

    private static Inline CreateInline(DocRun r)
    {
        var run = new Run(r.Text);
        if (r.Bold) run.FontWeight = FontWeights.Bold;
        if (r.Italic) run.FontStyle = FontStyles.Italic;
        return run;
    }

    private static List CreateList(DocList docList)
    {
        var list = new List
        {
            MarkerStyle = docList.Ordered ? TextMarkerStyle.Decimal : TextMarkerStyle.Disc
        };
        foreach (var item in docList.Items)
        {
            var li = new ListItem();
            li.Blocks.Add(CreateParagraph(item.Runs));
            if (item.Children is not null)
                li.Blocks.Add(CreateList(item.Children));
            list.ListItems.Add(li);
        }
        return list;
    }

    public static DocContent FromFlowDocument(FlowDocument fd)
    {
        var blocks = new List<DocBlock>();
        foreach (var block in fd.Blocks)
        {
            switch (block)
            {
                case Paragraph p:
                    var runs = ExtractRuns(p.Inlines, bold: false, italic: false);
                    if (p.Tag is string tag && tag is "h1" or "h2" or "h3")
                    {
                        int level = tag[1] - '0';
                        blocks.Add(new DocHeading(level, runs));
                    }
                    else
                    {
                        blocks.Add(new DocParagraph(runs));
                    }
                    break;
                case List l:
                    blocks.Add(ExtractList(l));
                    break;
            }
        }
        return new DocContent(1, blocks);
    }

    private static DocList ExtractList(List list)
    {
        bool ordered = list.MarkerStyle is TextMarkerStyle.Decimal
            or TextMarkerStyle.LowerLatin or TextMarkerStyle.UpperLatin
            or TextMarkerStyle.LowerRoman or TextMarkerStyle.UpperRoman;

        var items = new List<DocListItem>();
        foreach (var li in list.ListItems)
        {
            var runs = new List<DocRun>();
            DocList? children = null;
            foreach (var b in li.Blocks)
            {
                if (b is Paragraph p)
                    runs.AddRange(ExtractRuns(p.Inlines, bold: false, italic: false));
                else if (b is List nested)
                    children = ExtractList(nested);
            }
            items.Add(new DocListItem(runs, children));
        }
        return new DocList(ordered, items);
    }

    private static List<DocRun> ExtractRuns(InlineCollection inlines, bool bold, bool italic)
    {
        var result = new List<DocRun>();
        foreach (var inline in inlines)
        {
            bool isBold = bold || inline is Bold || HasLocalBold(inline);
            bool isItalic = italic || inline is Italic || HasLocalItalic(inline);

            switch (inline)
            {
                case Run r:
                    result.Add(new DocRun(r.Text, isBold, isItalic));
                    break;
                case Span s:
                    result.AddRange(ExtractRuns(s.Inlines, isBold, isItalic));
                    break;
            }
        }
        return result;
    }

    private static bool HasLocalBold(DependencyObject d) =>
        d.ReadLocalValue(TextElement.FontWeightProperty) is FontWeight fw && fw >= FontWeights.Bold;

    private static bool HasLocalItalic(DependencyObject d) =>
        d.ReadLocalValue(TextElement.FontStyleProperty) is FontStyle fs && fs == FontStyles.Italic;
}

public class Program
{
    [STAThread]
    public static void Main()
    {
        var sample = CreateSampleDocument();
        var expectedJson = DocSerializer.ToJson(DocSerializer.Normalize(sample));

        // Test A: model -> JSON -> model
        var roundTripA = DocSerializer.Normalize(DocSerializer.FromJson(DocSerializer.ToJson(sample)));
        var jsonA = DocSerializer.ToJson(roundTripA);
        Console.WriteLine($"Test A (JSON round-trip): {(expectedJson == jsonA ? "PASS" : "FAIL")}");

        // Test B: model -> FlowDocument -> model
        var fd = FlowDocMapper.ToFlowDocument(sample);
        var roundTripB = DocSerializer.Normalize(FlowDocMapper.FromFlowDocument(fd));
        var jsonB = DocSerializer.ToJson(roundTripB);
        Console.WriteLine($"Test B (FlowDocument round-trip): {(expectedJson == jsonB ? "PASS" : "FAIL")}");

        // Test C: model -> FlowDocument -> XamlWriter.Save -> XamlReader.Parse -> model
        var xaml = XamlWriter.Save(fd);
        var parsedFd = (FlowDocument)XamlReader.Parse(xaml);
        var roundTripC = DocSerializer.Normalize(FlowDocMapper.FromFlowDocument(parsedFd));
        var jsonC = DocSerializer.ToJson(roundTripC);
        Console.WriteLine($"Test C (XAML round-trip): {(expectedJson == jsonC ? "PASS" : "FAIL")}");

        // Test D: split a heading with TextPointer.InsertParagraphBreak()
        var headingFd = FlowDocMapper.ToFlowDocument(new DocContent(1, [
            new DocHeading(1, [new DocRun("First Half Second Half")])
        ]));
        var firstPara = (Paragraph)headingFd.Blocks.FirstBlock;
        var midPtr = firstPara.ContentStart.GetPositionAtOffset(11);
        midPtr?.InsertParagraphBreak();
        var tags = headingFd.Blocks.OfType<Paragraph>().Select(p => p.Tag?.ToString() ?? "<null>").ToList();
        Console.WriteLine($"Test D (Heading split tags): [{string.Join(", ", tags)}]");

        // Test E: safety
        var harmlessButton = XamlReader.Parse("<Button xmlns=\"http://schemas.microsoft.com/winfx/2006/xaml/presentation\">OK</Button>");
        Console.WriteLine($"Test E1 (XamlReader.Parse Button): {harmlessButton.GetType().FullName}");

        Console.WriteLine($"Test E2 (Unknown block type): {Rejects(() => DocSerializer.FromJson("{\"SchemaVersion\":1,\"Blocks\":[{\"$type\":\"unknown\"}]}"))}");
        Console.WriteLine($"Test E3 (Unknown schema version): {Rejects(() => DocSerializer.FromJson("{\"SchemaVersion\":99,\"Blocks\":[]}"))}");

        var deepJson = BuildDeepListJson(80);
        Console.WriteLine($"Test E4 (Deep nesting > 64): {Rejects(() => DocSerializer.FromJson(deepJson))}");

        // Test F: 100,000-word benchmark
        var bigDoc = CreateBigDocument(100_000);
        var outDir = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "output"));
        Directory.CreateDirectory(outDir);

        var sw = Stopwatch.StartNew();
        var bigJson = DocSerializer.ToJson(bigDoc);
        var jsonPath = Path.Combine(outDir, "big-doc.json");
        File.WriteAllText(jsonPath, bigJson);
        sw.Stop();
        var jsonSaveMs = sw.ElapsedMilliseconds;

        sw.Restart();
        _ = DocSerializer.FromJson(File.ReadAllText(jsonPath));
        sw.Stop();
        var jsonLoadMs = sw.ElapsedMilliseconds;

        sw.Restart();
        var bigFd = FlowDocMapper.ToFlowDocument(bigDoc);
        var bigXaml = XamlWriter.Save(bigFd);
        var xamlPath = Path.Combine(outDir, "big-doc.xaml");
        File.WriteAllText(xamlPath, bigXaml);
        sw.Stop();
        var xamlSaveMs = sw.ElapsedMilliseconds;

        sw.Restart();
        _ = (FlowDocument)XamlReader.Parse(File.ReadAllText(xamlPath));
        sw.Stop();
        var xamlLoadMs = sw.ElapsedMilliseconds;

        Console.WriteLine($"Test F JSON: save={jsonSaveMs}ms, load={jsonLoadMs}ms, size={new FileInfo(jsonPath).Length:N0} bytes");
        Console.WriteLine($"Test F XAML: save={xamlSaveMs}ms, load={xamlLoadMs}ms, size={new FileInfo(xamlPath).Length:N0} bytes");

        // Plain text compilation check
        var plain = DocSerializer.ToPlainText(sample);
        Console.WriteLine($"Plain text length (no WPF needed): {plain.Length} chars");
    }

    private static string Rejects(Action action)
    {
        try
        {
            action();
            return "FAIL (accepted)";
        }
        catch (Exception ex)
        {
            return $"PASS (rejected: {ex.GetType().Name})";
        }
    }

    private static string BuildDeepListJson(int depth)
    {
        var sb = new StringBuilder("{\"SchemaVersion\":1,\"Blocks\":[");
        for (int i = 0; i < depth; i++)
            sb.Append("{\"$type\":\"list\",\"Ordered\":false,\"Items\":[{\"Runs\":[],\"Children\":");
        sb.Append("null");
        for (int i = 0; i < depth; i++)
            sb.Append("}]}");
        sb.Append("]}");
        return sb.ToString();
    }

    private static DocContent CreateSampleDocument() => new(1,
    [
        new DocHeading(1, [new DocRun("Heading 1")]),
        new DocHeading(2, [new DocRun("Heading 2")]),
        new DocHeading(3, [new DocRun("Heading 3")]),
        new DocParagraph([
            new DocRun("Plain "),
            new DocRun("Bold", Bold: true),
            new DocRun(" "),
            new DocRun("Italic", Italic: true),
            new DocRun(" "),
            new DocRun("BoldItalic", Bold: true, Italic: true)
        ]),
        new DocParagraph([]),
        new DocParagraph([new DocRun("  leading,  double, trailing  \t tab")]),
        new DocParagraph([new DocRun("“Curly quotes” — ellipsis… 🚀 こんにちは世界")]),
        new DocParagraph([new DocRun("Literals: < & {")]),
        new DocList(false, [
            new DocListItem([new DocRun("Bullet 1")]),
            new DocListItem([new DocRun("Bullet 2")], new DocList(true, [
                new DocListItem([new DocRun("Nested 1")]),
                new DocListItem([new DocRun("Nested 2")])
            ]))
        ])
    ]);

    private static DocContent CreateBigDocument(int targetWords)
    {
        var blocks = new List<DocBlock>();
        const string tenWords = "one two three four five six seven eight nine ten ";
        int words = 0;
        while (words < targetWords)
        {
            var sb = new StringBuilder();
            for (int i = 0; i < 10 && words < targetWords; i++)
            {
                sb.Append(tenWords);
                words += 10;
            }
            blocks.Add(new DocParagraph([new DocRun(sb.ToString())]));
        }
        return new DocContent(1, blocks);
    }
}
