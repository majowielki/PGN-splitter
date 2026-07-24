import { describe, it, expect, vi } from 'vitest'
import { render, screen } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { ColorToggle } from './ColorToggle'

describe('ColorToggle', () => {
  it('marks the active color as pressed', () => {
    render(<ColorToggle value="White" onChange={() => {}} />)

    expect(screen.getByRole('button', { name: 'Białe' })).toHaveAttribute('aria-pressed', 'true')
    expect(screen.getByRole('button', { name: 'Czarne' })).toHaveAttribute('aria-pressed', 'false')
  })

  it('reports the selected color on click', async () => {
    const onChange = vi.fn()
    render(<ColorToggle value="White" onChange={onChange} />)

    await userEvent.click(screen.getByRole('button', { name: 'Czarne' }))

    expect(onChange).toHaveBeenCalledWith('Black')
  })
})
