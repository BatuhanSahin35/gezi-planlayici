import { useMemo, useState, type ReactNode } from 'react'
import type { TripInput } from '../types/trip'
import { TripContext } from './tripContextValue'

function toggleId(ids: string[], id: string): string[] {
  return ids.includes(id) ? ids.filter((existing) => existing !== id) : [...ids, id]
}

// Sihirbazın adımları (mekan/restoran seçimi, günlük plan) arasında TripInput ve seçimleri
// paylaşmak için — prop drilling yerine tek bir yerden okunup yazılıyor.
export function TripProvider({ children }: { children: ReactNode }) {
  const [tripInput, setTripInput] = useState<TripInput | null>(null)
  const [selectedAttractionIds, setSelectedAttractionIds] = useState<string[]>([])
  const [selectedRestaurantIds, setSelectedRestaurantIds] = useState<string[]>([])

  const value = useMemo(
    () => ({
      tripInput,
      setTripInput,
      clearTripInput: () => {
        // Seçimler, o ana kadar çekilmiş şehrin mekanlarına aitti — şehir/gün/otel bilgisi
        // sıfırlanınca artık geçerliliğini yitiriyor, onları da temizliyoruz.
        setTripInput(null)
        setSelectedAttractionIds([])
        setSelectedRestaurantIds([])
      },
      selectedAttractionIds,
      toggleAttraction: (id: string) => setSelectedAttractionIds((ids) => toggleId(ids, id)),
      selectedRestaurantIds,
      toggleRestaurant: (id: string) => setSelectedRestaurantIds((ids) => toggleId(ids, id)),
      clearSelectedRestaurants: () => setSelectedRestaurantIds([]),
    }),
    [tripInput, selectedAttractionIds, selectedRestaurantIds],
  )

  return <TripContext.Provider value={value}>{children}</TripContext.Provider>
}
