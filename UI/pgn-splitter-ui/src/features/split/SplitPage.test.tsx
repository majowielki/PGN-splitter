import { describe, it, expect } from 'vitest'
import { configureStore } from '@reduxjs/toolkit'
import { Provider } from 'react-redux'
import { render, screen } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import type { ReactElement } from 'react'
import { splitApi } from './splitApi'
import { SplitPage } from './SplitPage'

function renderWithStore(ui: ReactElement) {
  const store = configureStore({
    reducer: { [splitApi.reducerPath]: splitApi.reducer },
    middleware: (getDefaultMiddleware) => getDefaultMiddleware().concat(splitApi.middleware),
  })
  return render(<Provider store={store}>{ui}</Provider>)
}

describe('SplitPage', () => {
  it('renders the heading and disables the action until a source is added', () => {
    renderWithStore(<SplitPage />)

    expect(screen.getByRole('heading', { name: /PGN Splitter/i })).toBeInTheDocument()
    expect(screen.getByRole('button', { name: /Rozbij i wylosuj/i })).toBeDisabled()
  })

  it('enables the action after adding a pasted source', async () => {
    const user = userEvent.setup()
    renderWithStore(<SplitPage />)

    await user.type(screen.getByPlaceholderText(/Wklej treść PGN/i), '1. e4 e5 *')
    await user.click(screen.getByRole('button', { name: /Dodaj wklejony PGN/i }))

    expect(screen.getByText('wklejony-1.pgn')).toBeInTheDocument()
    expect(screen.getByRole('button', { name: /Rozbij i wylosuj/i })).toBeEnabled()
  })
})
