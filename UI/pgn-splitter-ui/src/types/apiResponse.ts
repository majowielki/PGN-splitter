/** Kontrakt odpowiedzi API — lustro backendowego ApiResponse<T>. */
export interface ApiResponse<T> {
  isSuccess: boolean
  data: T | null
  message: string | null
  errors: string[]
  statusCode: number
  correlationId: string | null
  timestamp: string
}
