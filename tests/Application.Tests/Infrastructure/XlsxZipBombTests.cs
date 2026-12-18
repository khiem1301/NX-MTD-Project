using System.IO.Compression;
using FluentAssertions;
using NX_MTD.Infrastructure.Excel;

namespace Application.Tests;

/// <summary>NFR_G3_041: file .xlsx nén nhỏ nhưng giải nén rất lớn phải bị từ chối bằng 400 (InvalidDataException) trước khi nạp.</summary>
public class XlsxZipBombTests
{
    private static MemoryStream Bomb(int megabytes)
    {
        var ms = new MemoryStream();
        using (var zip = new ZipArchive(ms, ZipArchiveMode.Create, leaveOpen: true))
        {
            var entry = zip.CreateEntry("xl/worksheets/sheet1.xml", CompressionLevel.SmallestSize);
            using var s = entry.Open();
            var chunk = new byte[1024 * 1024];
            for (var i = 0; i < megabytes; i++) s.Write(chunk);
        }
        ms.Position = 0;
        return ms;
    }

    [Fact]
    public void ZipBomb_IsRejectedBeforeLoading()
    {
        using var bomb = Bomb(150);
        bomb.Length.Should().BeLessThan(1024 * 1024, "file nén phải nhỏ để mô phỏng zip-bomb");

        var act = () => new ClosedXmlEmployeeParser().Parse(bomb);

        act.Should().Throw<InvalidDataException>().WithMessage("*quá lớn*");
    }

    [Fact]
    public void NotAZip_StillReportsNotExcel()
    {
        using var junk = new MemoryStream(new byte[] { 1, 2, 3, 4, 5 });

        var act = () => new ClosedXmlEmployeeParser().Parse(junk);

        act.Should().Throw<InvalidDataException>().WithMessage("*Không đọc được file*");
    }
}
