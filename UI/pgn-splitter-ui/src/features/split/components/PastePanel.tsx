import { useState } from 'react'
import { Plus } from 'lucide-react'
import { Button } from '@/shared/ui/button'
import { Textarea } from '@/shared/ui/textarea'
import { ColorToggle } from './ColorToggle'
import type { PieceColor } from '@/types/split'

interface PastePanelProps {
  onAdd: (pgn: string, color: PieceColor) => void
  disabled?: boolean
}

export function PastePanel({ onAdd, disabled }: PastePanelProps) {
  const [pgn, setPgn] = useState('')
  const [color, setColor] = useState<PieceColor>('White')
  const canAdd = pgn.trim().length > 0

  return (
    <div className="space-y-3">
      <Textarea
        value={pgn}
        onChange={(event) => setPgn(event.target.value)}
        placeholder="Wklej treść PGN…"
        disabled={disabled}
        rows={6}
      />
      <div className="flex items-center justify-between gap-3">
        <ColorToggle value={color} onChange={setColor} disabled={disabled} />
        <Button
          variant="secondary"
          disabled={disabled || !canAdd}
          onClick={() => {
            onAdd(pgn, color)
            setPgn('')
          }}
        >
          <Plus className="h-4 w-4" />
          Dodaj wklejony PGN
        </Button>
      </div>
    </div>
  )
}
