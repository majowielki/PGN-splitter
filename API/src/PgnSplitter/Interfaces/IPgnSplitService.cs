using PgnSplitter.Models.Dto;

namespace PgnSplitter.Interfaces;

/// <summary>
/// Orkiestruje pełny przepływ: parsowanie wielu źródeł → wspólna pula linii → deduplikacja
/// i filtr prefiksów → tasowanie (kolejność i kolor) → serializacja do PGN.
/// </summary>
public interface IPgnSplitService
{
    /// <summary>Operacja jest czysto obliczeniowa (brak I/O), więc synchroniczna — bez fake-async.</summary>
    SplitResultDTO Split(SplitRequestDTO request);
}
