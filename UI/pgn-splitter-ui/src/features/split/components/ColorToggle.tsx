import { cn } from '@/shared/lib/utils'
import type { PieceColor } from '@/types/split'

const OPTIONS: { value: PieceColor; label: string }[] = [
  { value: 'White', label: 'Białe' },
  { value: 'Black', label: 'Czarne' },
]

interface ColorToggleProps {
  value: PieceColor
  onChange: (color: PieceColor) => void
  disabled?: boolean
}

export function ColorToggle({ value, onChange, disabled }: ColorToggleProps) {
  return (
    <div role="group" aria-label="Kolor repertuaru" className="inline-flex rounded-md border border-input p-0.5">
      {OPTIONS.map((option) => {
        const active = value === option.value
        return (
          <button
            key={option.value}
            type="button"
            disabled={disabled}
            aria-pressed={active}
            onClick={() => onChange(option.value)}
            className={cn(
              'rounded-[5px] px-3 py-1 text-xs font-medium transition-colors',
              active
                ? option.value === 'White'
                  ? 'bg-amber-100 text-amber-900'
                  : 'bg-slate-800 text-slate-50'
                : 'text-muted-foreground hover:text-foreground',
            )}
          >
            {option.label}
          </button>
        )
      })}
    </div>
  )
}
