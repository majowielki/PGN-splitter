import { useMemo, useState } from 'react'
import { LoaderCircle, Shuffle, TriangleAlert } from 'lucide-react'
import { Alert, AlertDescription, AlertTitle } from '@/shared/ui/alert'
import { Button } from '@/shared/ui/button'
import { Card, CardContent, CardDescription, CardHeader, CardTitle } from '@/shared/ui/card'
import { config } from '@/shared/config'
import { downloadBase64File, downloadTextFile } from '@/shared/lib/download'
import { extractApiErrors } from '@/shared/lib/apiError'
import { formatBytes } from '@/shared/lib/format'
import { useSplitPgnMutation } from './splitApi'
import { SourceDropzone } from './components/SourceDropzone'
import { SourceRow } from './components/SourceRow'
import { PastePanel } from './components/PastePanel'
import { OptionsPanel } from './components/OptionsPanel'
import { StatsPanel } from './components/StatsPanel'
import type { UiSource } from './model'
import type { PieceColor, SplitFile, SplitOptions, SplitResult } from '@/types/split'

const DEFAULT_OPTIONS: SplitOptions = {
  removePrefixLines: true,
  stripComments: false,
  stripNags: false,
  maxGamesPerFile: 100, // domyślnie pod limit importu Chessable/Chessbook
  seed: null,
}

function newId(): string {
  return crypto.randomUUID()
}

export function SplitPage() {
  const [sources, setSources] = useState<UiSource[]>([])
  const [options, setOptions] = useState<SplitOptions>(DEFAULT_OPTIONS)
  const [result, setResult] = useState<SplitResult | null>(null)
  const [pasteCount, setPasteCount] = useState(0)

  const [splitPgn, { isLoading, error, reset }] = useSplitPgnMutation()

  const totalBytes = useMemo(() => sources.reduce((sum, source) => sum + source.size, 0), [sources])
  const overLimit = totalBytes > config.maxTotalBytes
  const canSubmit = sources.length > 0 && !overLimit && !isLoading

  const addFiles = async (files: File[]) => {
    const read = await Promise.all(
      files.map(async (file): Promise<UiSource> => ({
        id: newId(),
        name: file.name,
        pgn: await file.text(),
        size: file.size,
        color: 'White',
      })),
    )
    setSources((current) => [...current, ...read])
    setResult(null)
    reset()
  }

  const addPaste = (pgn: string, color: PieceColor) => {
    const next = pasteCount + 1
    setPasteCount(next)
    setSources((current) => [
      ...current,
      { id: newId(), name: `wklejony-${next}.pgn`, pgn, size: new Blob([pgn]).size, color },
    ])
    setResult(null)
    reset()
  }

  const updateColor = (id: string, color: PieceColor) =>
    setSources((current) => current.map((source) => (source.id === id ? { ...source, color } : source)))

  const removeSource = (id: string) =>
    setSources((current) => current.filter((source) => source.id !== id))

  const handleSubmit = async () => {
    setResult(null)
    try {
      const apiResponse = await splitPgn({
        sources: sources.map(({ name, pgn, color }) => ({ name, pgn, color })),
        options,
      }).unwrap()
      if (apiResponse.isSuccess && apiResponse.data) {
        setResult(apiResponse.data)
      }
    } catch {
      /* Błąd jest już w stanie `error` hooka i renderowany w alercie poniżej. */
    }
  }

  const handleDownloadAll = () => {
    if (!result) return
    if (result.files.length > 1 && result.zipBase64) {
      downloadBase64File(result.zipBase64, 'repertuar-wymieszany.zip')
    } else if (result.files[0]) {
      downloadTextFile(result.files[0].pgn, result.files[0].name)
    }
  }

  const handleDownloadFile = (file: SplitFile) => downloadTextFile(file.pgn, file.name)

  const errorMessages = error ? extractApiErrors(error) : []

  return (
    <div className="mx-auto max-w-3xl space-y-6 px-4 py-10">
      <header className="space-y-2">
        <h1 className="text-2xl font-semibold tracking-tight">PGN Splitter</h1>
        <p className="text-sm text-muted-foreground">
          Rozbij repertuary na pojedyncze, unikalne linie i wymieszaj je — losowo co do kolejności i koloru — pod wygodny
          trening w Chessable.
        </p>
      </header>

      <Card>
        <CardHeader>
          <CardTitle>1. Pliki PGN</CardTitle>
          <CardDescription>Dodaj repertuary i oznacz kolor każdego z nich.</CardDescription>
        </CardHeader>
        <CardContent className="space-y-4">
          <SourceDropzone onFiles={addFiles} disabled={isLoading} />
          {sources.length > 0 && (
            <div className="space-y-2">
              {sources.map((source) => (
                <SourceRow
                  key={source.id}
                  source={source}
                  onColorChange={(color) => updateColor(source.id, color)}
                  onRemove={() => removeSource(source.id)}
                  disabled={isLoading}
                />
              ))}
              <p className="text-right text-xs text-muted-foreground">
                Razem: {formatBytes(totalBytes)} / {formatBytes(config.maxTotalBytes)}
              </p>
            </div>
          )}
          <details className="rounded-md border p-3">
            <summary className="cursor-pointer text-sm font-medium">…albo wklej PGN ręcznie</summary>
            <div className="pt-3">
              <PastePanel onAdd={addPaste} disabled={isLoading} />
            </div>
          </details>
        </CardContent>
      </Card>

      <Card>
        <CardHeader>
          <CardTitle>2. Opcje</CardTitle>
        </CardHeader>
        <CardContent>
          <OptionsPanel options={options} onChange={setOptions} disabled={isLoading} />
        </CardContent>
      </Card>

      {overLimit && (
        <Alert variant="destructive">
          <TriangleAlert className="h-4 w-4" />
          <AlertTitle>Za duże pliki</AlertTitle>
          <AlertDescription>
            Łączny rozmiar ({formatBytes(totalBytes)}) przekracza limit {formatBytes(config.maxTotalBytes)}. Usuń część
            plików.
          </AlertDescription>
        </Alert>
      )}

      {errorMessages.length > 0 && (
        <Alert variant="destructive">
          <TriangleAlert className="h-4 w-4" />
          <AlertTitle>Nie udało się przetworzyć</AlertTitle>
          <AlertDescription>
            <ul className="list-disc pl-4">
              {errorMessages.map((message) => (
                <li key={message}>{message}</li>
              ))}
            </ul>
          </AlertDescription>
        </Alert>
      )}

      <Button size="lg" className="w-full" disabled={!canSubmit} onClick={handleSubmit}>
        {isLoading ? <LoaderCircle className="h-4 w-4 animate-spin" /> : <Shuffle className="h-4 w-4" />}
        {isLoading ? 'Przetwarzam…' : 'Rozbij i wylosuj'}
      </Button>

      {result && (
        <StatsPanel result={result} onDownloadAll={handleDownloadAll} onDownloadFile={handleDownloadFile} />
      )}
    </div>
  )
}
