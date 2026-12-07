import { useContext } from 'react'
import { TripContext, type TripContextValue } from './tripContextValue'

export function useTripContext(): TripContextValue {
  const context = useContext(TripContext)

  if (!context) {
    throw new Error('useTripContext, bir <TripProvider> içinde kullanılmalıdır.')
  }

  return context
}
