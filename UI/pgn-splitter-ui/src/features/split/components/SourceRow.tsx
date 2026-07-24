import { FileText, X } from 'lucide-react'
import { Button } from '@/shared/ui/button'
import { formatBytes } from '@/shared/lib/format'
import { ColorToggle } from './ColorToggle'
import type { UiSource } from '../model'
import type { PieceColor } from '@/types/split'

interface SourceRowProps {
  source: UiSource
  onColorChange: (color: PieceColor) => void
  onRemove: () => void
  disabled?: boolean
}

export function SourceRow({ source, onColorChange, onRemove, disabled }: SourceRowProps) {
  return (
    <div className="flex items-center gap-3 rounded-md border p-3">
      <FileText className="h-4 w-4 shrink-0 text-muted-foreground" />
      <div className="min-w-0 flex-1">
        <p className="truncate text-sm font-medium">{source.name}</p>
        <p className="text-xs text-muted-foreground">{formatBytes(source.size)}</p>
      </div>
      <ColorToggle value={source.color} onChange={onColorChange} disabled={disabled} />
      <Button variant="ghost" size="icon" onClick={onRemove} disabled={disabled} aria-label={`Usuń ${source.name}`}>
        <X className="h-4 w-4" />
      </Button>
    </div>
  )
}
