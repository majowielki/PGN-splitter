import { useRef, useState } from 'react'
import { Upload } from 'lucide-react'
import { cn } from '@/shared/lib/utils'

interface SourceDropzoneProps {
  onFiles: (files: File[]) => void
  disabled?: boolean
}

export function SourceDropzone({ onFiles, disabled }: SourceDropzoneProps) {
  const inputRef = useRef<HTMLInputElement>(null)
  const [dragging, setDragging] = useState(false)

  return (
    <div
      onDragOver={(event) => {
        event.preventDefault()
        if (!disabled) setDragging(true)
      }}
      onDragLeave={() => setDragging(false)}
      onDrop={(event) => {
        event.preventDefault()
        setDragging(false)
        if (!disabled && event.dataTransfer.files.length > 0) {
          onFiles(Array.from(event.dataTransfer.files))
        }
      }}
      onClick={() => !disabled && inputRef.current?.click()}
      className={cn(
        'flex cursor-pointer flex-col items-center justify-center gap-2 rounded-lg border-2 border-dashed p-8 text-center transition-colors',
        dragging ? 'border-primary bg-accent' : 'border-input hover:border-primary/50',
        disabled && 'pointer-events-none opacity-50',
      )}
    >
      <Upload className="h-6 w-6 text-muted-foreground" />
      <p className="text-sm font-medium">Przeciągnij pliki .pgn albo kliknij, aby wybrać</p>
      <p className="text-xs text-muted-foreground">Możesz dodać wiele plików. Limit łączny 20 MB.</p>
      <input
        ref={inputRef}
        type="file"
        accept=".pgn,application/x-chess-pgn,text/plain"
        multiple
        className="hidden"
        onChange={(event) => {
          if (event.target.files?.length) {
            onFiles(Array.from(event.target.files))
          }
          event.target.value = ''
        }}
      />
    </div>
  )
}
