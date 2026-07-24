import { Download, FileText } from 'lucide-react'
import { Button } from '@/shared/ui/button'
import { Card, CardContent, CardDescription, CardHeader, CardTitle } from '@/shared/ui/card'
import type { SplitFile, SplitResult } from '@/types/split'

interface StatsPanelProps {
  result: SplitResult
  onDownloadAll: () => void
  onDownloadFile: (file: SplitFile) => void
}

interface Stat {
  label: string
  value: number
}

export function StatsPanel({ result, onDownloadAll, onDownloadFile }: StatsPanelProps) {
  const { stats, files } = result
  const multiple = files.length > 1

  const tiles: Stat[] = [
    { label: 'Linie wyjściowe', value: stats.outputLines },
    { label: 'Białe', value: stats.whiteLines },
    { label: 'Czarne', value: stats.blackLines },
    { label: 'Pliki wyjściowe', value: stats.outputFiles },
    { label: 'Pliki wejściowe', value: stats.inputFiles },
    { label: 'Gry wejściowe', value: stats.inputGames },
    { label: 'Duplikaty usunięte', value: stats.duplicatesRemoved },
    { label: 'Prefiksy usunięte', value: stats.prefixesRemoved },
  ]

  const preview = files[0]?.pgn.slice(0, 1400) ?? ''
  const previewTruncated = (files[0]?.pgn.length ?? 0) > preview.length

  return (
    <Card>
      <CardHeader className="flex-row items-start justify-between gap-4">
        <div className="space-y-1">
          <CardTitle>Gotowe</CardTitle>
          <CardDescription>Seed: {stats.seedUsed} — podaj go ponownie, aby odtworzyć ten sam układ.</CardDescription>
        </div>
        <Button onClick={onDownloadAll}>
          <Download className="h-4 w-4" />
          {multiple ? 'Pobierz wszystkie (ZIP)' : 'Pobierz .pgn'}
        </Button>
      </CardHeader>
      <CardContent className="space-y-5">
        <div className="grid grid-cols-2 gap-3 sm:grid-cols-4">
          {tiles.map((tile) => (
            <div key={tile.label} className="rounded-lg border p-3">
              <p className="text-2xl font-semibold tabular-nums">{tile.value}</p>
              <p className="text-xs text-muted-foreground">{tile.label}</p>
            </div>
          ))}
        </div>

        {multiple && (
          <div className="space-y-2">
            <p className="text-sm font-medium">Pliki ({files.length}) — każdy do osobnego importu</p>
            <div className="max-h-56 space-y-1.5 overflow-auto rounded-md border p-2">
              {files.map((file) => (
                <div key={file.name} className="flex items-center gap-3 rounded-md px-2 py-1.5 hover:bg-accent">
                  <FileText className="h-4 w-4 shrink-0 text-muted-foreground" />
                  <span className="flex-1 truncate text-sm">{file.name}</span>
                  <span className="text-xs text-muted-foreground tabular-nums">{file.lineCount} partii</span>
                  <Button variant="ghost" size="sm" onClick={() => onDownloadFile(file)}>
                    Pobierz
                  </Button>
                </div>
              ))}
            </div>
          </div>
        )}

        <div className="space-y-1.5">
          <p className="text-sm font-medium">Podgląd{multiple ? ` (${files[0]?.name})` : ''}</p>
          <pre className="max-h-64 overflow-auto rounded-md border bg-muted/40 p-3 text-xs leading-relaxed">
            {preview}
            {previewTruncated ? '\n…' : ''}
          </pre>
        </div>
      </CardContent>
    </Card>
  )
}
