import { useRouteError } from 'react-router-dom'

/** Fallback pokazywany przez router, gdy trasa rzuci błąd (best practices, pkt 20 — obsługa błędów). */
export function ErrorElement() {
  const error = useRouteError()
  const message = error instanceof Error ? error.message : 'Nieoczekiwany błąd aplikacji.'

  return (
    <div className="mx-auto max-w-md space-y-2 px-4 py-20 text-center">
      <h1 className="text-lg font-semibold">Coś poszło nie tak</h1>
      <p className="text-sm text-muted-foreground">{message}</p>
    </div>
  )
}
