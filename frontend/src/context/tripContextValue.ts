import { createContext } from 'react'
import type { TripInput } from '../types/trip'

export interface TripContextValue {
  tripInput: TripInput | null
  setTripInput: (tripInput: TripInput) => void
  clearTripInput: () => void
  selectedAttractionIds: string[]
  toggleAttraction: (id: string) => void
  selectedRestaurantIds: string[]
  toggleRestaurant: (id: string) => void
  clearSelectedRestaurants: () => void
}

export const TripContext = createContext<TripContextValue | undefined>(undefined)
