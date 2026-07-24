/** Zapisuje tekst jako plik do pobrania (Blob + tymczasowy link). */
export function downloadTextFile(content: string, fileName: string, mimeType = 'application/x-chess-pgn'): void {
  downloadBlob(new Blob([content], { type: `${mimeType};charset=utf-8` }), fileName)
}

/** Dekoduje base64 (np. archiwum ZIP z backendu) i zapisuje jako plik binarny. */
export function downloadBase64File(base64: string, fileName: string, mimeType = 'application/zip'): void {
  const binary = atob(base64)
  const bytes = new Uint8Array(binary.length)
  for (let i = 0; i < binary.length; i++) {
    bytes[i] = binary.charCodeAt(i)
  }
  downloadBlob(new Blob([bytes], { type: mimeType }), fileName)
}

function downloadBlob(blob: Blob, fileName: string): void {
  const url = URL.createObjectURL(blob)
  const anchor = document.createElement('a')
  anchor.href = url
  anchor.download = fileName
  document.body.appendChild(anchor)
  anchor.click()
  anchor.remove()
  URL.revokeObjectURL(url)
}
