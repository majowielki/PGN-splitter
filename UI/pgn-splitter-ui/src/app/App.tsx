import { createBrowserRouter, RouterProvider } from 'react-router-dom'
import { SplitPage } from '@/features/split/SplitPage'
import { ErrorElement } from '@/shared/components/ErrorElement'

// Jedna trasa — router zostaje dla spójności struktury i łatwej rozbudowy (plan, sekcja 3.2).
const router = createBrowserRouter([
  {
    path: '/',
    element: <SplitPage />,
    errorElement: <ErrorElement />,
  },
])

export function App() {
  return <RouterProvider router={router} />
}
