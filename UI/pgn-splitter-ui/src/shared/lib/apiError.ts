import type { ApiResponse } from '@/types/apiResponse'

/** Wyciąga czytelne komunikaty błędu z odpowiedzi RTK Query (ciało błędu = ApiResponse). */
export function extractApiErrors(error: unknown): string[] {
  if (error && typeof error === 'object' && 'data' in error) {
    const data = (error as { data?: unknown }).data
    if (data && typeof data === 'object') {
      const response = data as Partial<ApiResponse<unknown>>
      if (Array.isArray(response.errors) && response.errors.length > 0) {
        return response.errors
      }
      if (response.message) {
        return [response.message]
      }
    }
  }
  return ['Nie udało się przetworzyć plików. Sprawdź, czy backend działa, i spróbuj ponownie.']
}
