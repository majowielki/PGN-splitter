import { describe, it, expect } from 'vitest'
import { extractApiErrors } from './apiError'

describe('extractApiErrors', () => {
  it('returns the errors array from an ApiResponse body', () => {
    const error = { status: 400, data: { isSuccess: false, errors: ['Za mało źródeł.', 'Zły kolor.'] } }

    expect(extractApiErrors(error)).toEqual(['Za mało źródeł.', 'Zły kolor.'])
  })

  it('falls back to message when errors array is empty', () => {
    const error = { status: 400, data: { isSuccess: false, errors: [], message: 'Coś nie tak.' } }

    expect(extractApiErrors(error)).toEqual(['Coś nie tak.'])
  })

  it('returns a generic message for unknown error shapes', () => {
    expect(extractApiErrors(new Error('boom'))).toHaveLength(1)
  })
})
