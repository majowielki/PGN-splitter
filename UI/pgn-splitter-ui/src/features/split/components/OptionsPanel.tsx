import { Checkbox } from '@/shared/ui/checkbox'
import { Label } from '@/shared/ui/label'
import { Input } from '@/shared/ui/input'
import type { SplitOptions } from '@/types/split'

interface OptionsPanelProps {
  options: SplitOptions
  onChange: (options: SplitOptions) => void
  disabled?: boolean
}

const DEFAULT_MAX_GAMES = 100

const TOGGLES: { key: 'removePrefixLines' | 'stripComments' | 'stripNags'; label: string; hint: string }[] = [
  { key: 'removePrefixLines', label: 'Usuń linie-prefiksy', hint: 'Odrzuć linię, która jest początkiem dłuższej linii tego samego koloru.' },
  { key: 'stripComments', label: 'Usuń komentarze', hint: 'Domyślnie zachowane — Chessable importuje je jako notatki.' },
  { key: 'stripNags', label: 'Usuń NAG-i', hint: 'Glify adnotacji ($1, $2, …).' },
]

export function OptionsPanel({ options, onChange, disabled }: OptionsPanelProps) {
  const splitIntoFiles = options.maxGamesPerFile !== null

  return (
    <div className="space-y-4">
      {TOGGLES.map((toggle) => (
        <div key={toggle.key} className="flex items-start gap-3">
          <Checkbox
            id={toggle.key}
            checked={options[toggle.key]}
            disabled={disabled}
            onCheckedChange={(checked) => onChange({ ...options, [toggle.key]: checked === true })}
            className="mt-0.5"
          />
          <div className="space-y-0.5">
            <Label htmlFor={toggle.key}>{toggle.label}</Label>
            <p className="text-xs text-muted-foreground">{toggle.hint}</p>
          </div>
        </div>
      ))}

      <div className="flex items-start gap-3">
        <Checkbox
          id="splitIntoFiles"
          checked={splitIntoFiles}
          disabled={disabled}
          onCheckedChange={(checked) =>
            onChange({ ...options, maxGamesPerFile: checked === true ? (options.maxGamesPerFile ?? DEFAULT_MAX_GAMES) : null })
          }
          className="mt-0.5"
        />
        <div className="flex-1 space-y-1.5">
          <Label htmlFor="splitIntoFiles">Podziel na pliki po N partii</Label>
          <p className="text-xs text-muted-foreground">
            Chessable i Chessbook przyjmują maks. 100 partii na import. Losowanie i tak jest globalne — dopiero potem
            wynik dzielony jest na paczki.
          </p>
          {splitIntoFiles && (
            <Input
              type="number"
              min={1}
              aria-label="Liczba partii na plik"
              value={options.maxGamesPerFile ?? DEFAULT_MAX_GAMES}
              disabled={disabled}
              className="w-32"
              onChange={(event) =>
                onChange({ ...options, maxGamesPerFile: event.target.value === '' ? null : Math.max(1, Number(event.target.value)) })
              }
            />
          )}
        </div>
      </div>

      <div className="space-y-1.5">
        <Label htmlFor="seed">Seed (opcjonalny)</Label>
        <Input
          id="seed"
          type="number"
          value={options.seed ?? ''}
          disabled={disabled}
          placeholder="losowy"
          onChange={(event) =>
            onChange({ ...options, seed: event.target.value === '' ? null : Number(event.target.value) })
          }
        />
        <p className="text-xs text-muted-foreground">Ten sam seed odtwarza identyczny wynik.</p>
      </div>
    </div>
  )
}
