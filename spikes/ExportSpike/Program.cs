using System.Text;
using DocumentFormat.OpenXml;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Validation;
using DocumentFormat.OpenXml.Wordprocessing;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace ExportSpike;

public static class Program
{
    public static int Main()
    {
        var outDir = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "output"));
        Directory.CreateDirectory(outDir);

        var docxPath = Path.Combine(outDir, "export-spike.docx");
        var pdfPath = Path.Combine(outDir, "export-spike.pdf");

        CreateDocx(docxPath);
        int docxErrors = ValidateDocx(docxPath);
        Console.WriteLine($"DOCX created: {docxPath} (OpenXmlValidator errors: {docxErrors})");

        CreatePdf(pdfPath);
        var pdfHeader = Encoding.ASCII.GetString(File.ReadAllBytes(pdfPath).Take(4).ToArray());
        Console.WriteLine($"PDF created: {pdfPath} (starts with: {pdfHeader})");

        return docxErrors == 0 && pdfHeader == "%PDF" ? 0 : 1;
    }

    private static void CreateDocx(string path)
    {
        using var doc = WordprocessingDocument.Create(path, WordprocessingDocumentType.Document);
        var mainPart = doc.AddMainDocumentPart();
        mainPart.Document = new DocumentFormat.OpenXml.Wordprocessing.Document(new Body());

        var stylesPart = mainPart.AddNewPart<StyleDefinitionsPart>();
        stylesPart.Styles = new Styles(
            new Style(
                new StyleName { Val = "heading 1" },
                new BasedOn { Val = "Normal" },
                new NextParagraphStyle { Val = "Normal" },
                new StyleRunProperties(new Bold(), new FontSize { Val = "32" })
            )
            {
                Type = StyleValues.Paragraph,
                StyleId = "Heading1"
            }
        );

        var body = mainPart.Document.Body!;

        body.Append(new Paragraph(
            new ParagraphProperties(new ParagraphStyleId { Val = "Heading1" }),
            new Run(new Text("Chapter 1: The Arrival"))
        ));

        body.Append(new Paragraph(
            new Run(new Text("Normal text with ")),
            new Run(new RunProperties(new Bold()), new Text("bold")),
            new Run(new Text(", ")),
            new Run(new RunProperties(new Italic()), new Text("italic")),
            new Run(new Text(", and \u201Ccurly quotes\u201D \u2014 plus an em-dash."))
        ));
    }

    private static int ValidateDocx(string path)
    {
        using var doc = WordprocessingDocument.Open(path, false);
        var validator = new OpenXmlValidator();
        var errors = validator.Validate(doc).ToList();
        foreach (var err in errors)
            Console.WriteLine($"  Validation error: {err.Description} at {err.Path?.XPath}");
        return errors.Count;
    }

    private static void CreatePdf(string path)
    {
        QuestPDF.Settings.License = LicenseType.Community;

        QuestPDF.Fluent.Document.Create(container =>
        {
            container.Page(page =>
            {
                page.Size(PageSizes.A4);
                page.Margin(50);
                page.DefaultTextStyle(x => x.FontSize(12));

                page.Content().Column(col =>
                {
                    col.Spacing(12);
                    col.Item().Text("Chapter 1: The Arrival").FontSize(20).Bold();
                    col.Item().Text(text =>
                    {
                        text.Span("Normal text with ");
                        text.Span("bold").Bold();
                        text.Span(", ");
                        text.Span("italic").Italic();
                        text.Span(", and \u201Ccurly quotes\u201D \u2014 plus an em-dash.");
                    });
                });
            });
        }).GeneratePdf(path);
    }
}
