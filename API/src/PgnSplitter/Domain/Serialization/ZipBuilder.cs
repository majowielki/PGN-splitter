using System.IO.Compression;
using System.Text;
using PgnSplitter.Models.Dto;

namespace PgnSplitter.Domain.Serialization;

/// <summary>Pakuje pliki wynikowe do jednego archiwum ZIP (w pamięci) do pobrania.</summary>
public static class ZipBuilder
{
    public static byte[] Build(IReadOnlyList<SplitFileDTO> files)
    {
        using var memory = new MemoryStream();
        using (var archive = new ZipArchive(memory, ZipArchiveMode.Create, leaveOpen: true))
        {
            foreach (var file in files)
            {
                var entry = archive.CreateEntry(file.Name, CompressionLevel.Optimal);
                using var stream = entry.Open();
                var bytes = Encoding.UTF8.GetBytes(file.Pgn);
                stream.Write(bytes, 0, bytes.Length);
            }
        }

        return memory.ToArray();
    }
}
