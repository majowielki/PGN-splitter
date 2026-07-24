/** Typy lustrzane do DTO backendu (Models/Dto). Trzymane ręcznie w synchronizacji. */

export type PieceColor = 'White' | 'Black'

export interface PgnSource {
  name: string
  pgn: string
  color: PieceColor
}

export interface SplitOptions {
  removePrefixLines: boolean
  stripComments: boolean
  stripNags: boolean
  /** Maks. partii (linii) na plik. null = jeden plik. Ustaw np. 100 pod limit importu. */
  maxGamesPerFile: number | null
  seed: number | null
}

export interface SplitRequest {
  sources: PgnSource[]
  options: SplitOptions
}

export interface SplitStats {
  inputFiles: number
  inputGames: number
  extractedLines: number
  duplicatesRemoved: number
  prefixesRemoved: number
  outputLines: number
  whiteLines: number
  blackLines: number
  outputFiles: number
  seedUsed: number
}

export interface SplitFile {
  name: string
  pgn: string
  lineCount: number
}

export interface SplitResult {
  files: SplitFile[]
  /** Archiwum ZIP wszystkich plików (base64). null, gdy plik jest tylko jeden. */
  zipBase64: string | null
  stats: SplitStats
}
