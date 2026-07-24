using System.Diagnostics;
using PgnSplitter.Domain.Model;
using PgnSplitter.Domain.Parsing;
using PgnSplitter.Domain.Serialization;
using PgnSplitter.Domain.Splitting;
using PgnSplitter.Exceptions;
using PgnSplitter.Interfaces;
using PgnSplitter.Models.Dto;

namespace PgnSplitter.Services;

/// <inheritdoc />
public sealed class PgnSplitService(IShuffleProvider shuffle, ILogger<PgnSplitService> logger) : IPgnSplitService
{
    private readonly IShuffleProvider _shuffle = shuffle ?? throw new ArgumentNullException(nameof(shuffle));
    private readonly ILogger<PgnSplitService> _logger = logger ?? throw new ArgumentNullException(nameof(logger));

    public SplitResultDTO Split(SplitRequestDTO request)
    {
        var stopwatch = Stopwatch.StartNew();

        var allLines = new List<ParsedLine>();
        var inputGames = 0;
        long inputChars = 0;

        foreach (var source in request.Sources)
        {
            inputChars += source.Pgn.Length;
            var games = new PgnParser(source.Pgn, source.Name).Parse();
            inputGames += games.Count;

            foreach (var game in games)
            {
                foreach (var moves in LineEnumerator.Enumerate(game))
                {
                    allLines.Add(new ParsedLine
                    {
                        Color = source.Color,
                        SourceName = source.Name,
                        Moves = moves,
                        SetupTags = game.SetupTags,
                        StartsWithWhite = game.StartsWithWhite,
                        StartMoveNumber = game.StartMoveNumber,
                    });
                }
            }
        }

        var extractedLines = allLines.Count;
        var dedup = LineDeduplicator.Deduplicate(allLines, request.Options.RemovePrefixLines);
        var lines = dedup.Lines.ToList();

        if (lines.Count == 0)
        {
            throw new BusinessValidationException(
                "Nie znaleziono żadnych linii do wygenerowania. Upewnij się, że pliki PGN zawierają ruchy.");
        }

        // Tasujemy całą pulę naraz — białe i czarne wymieszane, bez grupowania po kolorze.
        // Podział na paczki następuje DOPIERO po globalnym tasowaniu, więc każdy plik jest
        // fragmentem wymieszanej puli (wewnątrz też losowy co do kolejności i koloru).
        var seedUsed = _shuffle.Shuffle(lines, request.Options.Seed);

        var writeOptions = new PgnWriteOptions(request.Options.StripComments, request.Options.StripNags);
        var files = BuildFiles(lines, request.Options.MaxGamesPerFile, writeOptions);
        var zipBase64 = files.Count > 1 ? Convert.ToBase64String(ZipBuilder.Build(files)) : null;

        var stats = new SplitStatsDTO
        {
            InputFiles = request.Sources.Count,
            InputGames = inputGames,
            ExtractedLines = extractedLines,
            DuplicatesRemoved = dedup.DuplicatesRemoved,
            PrefixesRemoved = dedup.PrefixesRemoved,
            OutputLines = lines.Count,
            WhiteLines = lines.Count(l => l.Color == PieceColor.White),
            BlackLines = lines.Count(l => l.Color == PieceColor.Black),
            OutputFiles = files.Count,
            SeedUsed = seedUsed,
        };

        stopwatch.Stop();

        // Logujemy tylko metryki — nigdy treści PGN (prywatny repertuar użytkownika).
        _logger.LogInformation(
            "Rozbito {Files} plików ({Chars} znaków, {Games} gier) na {Output} linii w {OutFiles} plikach " +
            "(wyodrębniono {Extracted}, duplikaty {Duplicates}, prefiksy {Prefixes}) w {ElapsedMs} ms, seed {Seed}.",
            stats.InputFiles, inputChars, stats.InputGames, stats.OutputLines, stats.OutputFiles,
            stats.ExtractedLines, stats.DuplicatesRemoved, stats.PrefixesRemoved,
            stopwatch.ElapsedMilliseconds, seedUsed);

        return new SplitResultDTO { Files = files, ZipBase64 = zipBase64, Stats = stats };
    }

    /// <summary>
    /// Dzieli wymieszaną pulę na pliki po <paramref name="maxPerFile"/> linii (partii).
    /// Null / brak potrzeby dzielenia → jeden plik.
    /// </summary>
    private static IReadOnlyList<SplitFileDTO> BuildFiles(
        IReadOnlyList<ParsedLine> lines, int? maxPerFile, PgnWriteOptions options)
    {
        if (maxPerFile is not > 0 || lines.Count <= maxPerFile)
        {
            return
            [
                new SplitFileDTO
                {
                    Name = "repertuar-wymieszany.pgn",
                    Pgn = PgnWriter.Write(lines, options),
                    LineCount = lines.Count,
                },
            ];
        }

        var size = maxPerFile.Value;
        var fileCount = (lines.Count + size - 1) / size;
        var width = fileCount.ToString().Length;
        var files = new List<SplitFileDTO>(fileCount);

        for (var start = 0; start < lines.Count; start += size)
        {
            var chunk = lines.Skip(start).Take(size).ToList();
            var part = (start / size) + 1;
            files.Add(new SplitFileDTO
            {
                Name = $"repertuar-{part.ToString().PadLeft(width, '0')}.pgn",
                Pgn = PgnWriter.Write(chunk, options),
                LineCount = chunk.Count,
            });
        }

        return files;
    }
}
