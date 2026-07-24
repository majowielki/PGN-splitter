/**
 * Cała konfiguracja środowiskowa w jednym miejscu (best practices, pkt 22).
 * apiUrl puste = ścieżki względne → w dev proxowane przez Vite do backendu.
 */
const apiUrl: string = import.meta.env.VITE_API_URL ?? ''

export const config = {
  apiUrl,
  maxTotalBytes: 20 * 1024 * 1024, // 20 MB — łączny limit wszystkich plików
} as const

export const ENDPOINTS = {
  split: '/api/v1/pgn/split',
} as const
