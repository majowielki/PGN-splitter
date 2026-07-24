import { describe, it, expect, vi } from 'vitest'
import { downloadBase64File, downloadTextFile } from './download'

describe('downloadTextFile', () => {
  it('creates an object URL, clicks a download link and revokes the URL', () => {
    const createObjectURL = vi.fn(() => 'blob:mock-url')
    const revokeObjectURL = vi.fn()
    globalThis.URL.createObjectURL = createObjectURL
    globalThis.URL.revokeObjectURL = revokeObjectURL
    const clickSpy = vi.spyOn(HTMLAnchorElement.prototype, 'click').mockImplementation(() => {})

    downloadTextFile('1. e4 *', 'repertuar.pgn')

    expect(createObjectURL).toHaveBeenCalledOnce()
    expect(clickSpy).toHaveBeenCalledOnce()
    expect(revokeObjectURL).toHaveBeenCalledWith('blob:mock-url')

    clickSpy.mockRestore()
  })

  it('decodes base64 and downloads a binary blob for ZIP', () => {
    const createObjectURL = vi.fn(() => 'blob:zip-url')
    const revokeObjectURL = vi.fn()
    globalThis.URL.createObjectURL = createObjectURL
    globalThis.URL.revokeObjectURL = revokeObjectURL
    const clickSpy = vi.spyOn(HTMLAnchorElement.prototype, 'click').mockImplementation(() => {})

    // "PK" (0x50 0x4b) — sygnatura ZIP — zakodowana w base64.
    downloadBase64File(btoa('PK\x03\x04'), 'repertuar.zip')

    expect(createObjectURL).toHaveBeenCalledOnce()
    expect(clickSpy).toHaveBeenCalledOnce()
    expect(revokeObjectURL).toHaveBeenCalledWith('blob:zip-url')

    clickSpy.mockRestore()
  })
})
