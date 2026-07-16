using UglyToad.PdfPig;

namespace RagPipeline.Core;

public static class PdfTextExtractor
{
    public static string ExtractText(string pdfPath)
    {
        using var document = PdfDocument.Open(pdfPath);
        return string.Join("\n", document.GetPages().Select(page => page.Text));
    }
}
