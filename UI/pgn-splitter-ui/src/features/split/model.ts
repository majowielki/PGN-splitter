import type { PieceColor } from '@/types/split'

/** Źródło w stanie UI: treść pliku wczytana do pamięci wraz z wybranym kolorem. */
export interface UiSource {
  id: string
  name: string
  pgn: string
  size: number
  color: PieceColor
}
