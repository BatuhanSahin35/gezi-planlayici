import { useEffect, useState } from 'react'
import { Loader2, Star } from 'lucide-react'
import { getRestaurants, resolveApiUrl } from '../lib/api'
import type { Restaurant } from '../types/trip'
import { useTripContext } from '../context/useTripContext'
import { SelectableCard } from './SelectableCard'

interface RestaurantListProps {
  city: string
}

export function RestaurantList({ city }: RestaurantListProps) {
  const { selectedRestaurantIds, toggleRestaurant } = useTripContext()
  const [restaurants, setRestaurants] = useState<Restaurant[]>([])
  const [loading, setLoading] = useState(true)
  const [error, setError] = useState<string | null>(null)

  useEffect(() => {
    let cancelled = false
    setLoading(true)
    setError(null)

    getRestaurants(city)
      .then((data) => {
        if (!cancelled) {
          setRestaurants(data)
          setLoading(false)
        }
      })
      .catch((err: unknown) => {
        if (!cancelled) {
          setError(err instanceof Error ? err.message : 'Bilinmeyen hata')
          setLoading(false)
        }
      })

    return () => {
      cancelled = true
    }
  }, [city])

  if (loading) {
    return (
      <div className="flex items-center gap-2 text-stone-500">
        <Loader2 className="h-4 w-4 animate-spin" aria-hidden="true" />
        Lezzet durakları yükleniyor…
      </div>
    )
  }

  if (error) {
    return <p className="text-sm text-red-600">Lezzet durakları yüklenemedi: {error}</p>
  }

  if (restaurants.length === 0) {
    return (
      <p className="text-sm text-stone-500">
        {city} için henüz restoran verisi bulunmuyor. Şu an sadece Roma, Barselona ve İstanbul
        için örnek veri mevcut.
      </p>
    )
  }

  return (
    <div className="grid w-full grid-cols-1 gap-4 sm:grid-cols-2 lg:grid-cols-4">
      {restaurants.map((restaurant) => (
        <SelectableCard
          key={restaurant.id}
          name={restaurant.name}
          neighborhood={restaurant.neighborhood}
          description={restaurant.description}
          photoUrl={restaurant.photoUrl ? resolveApiUrl(restaurant.photoUrl) : null}
          city={city}
          selected={selectedRestaurantIds.includes(restaurant.id)}
          onToggle={() => toggleRestaurant(restaurant.id)}
        >
          <p className="flex items-center gap-1 text-xs font-medium text-amber-400">
            <Star className="h-3.5 w-3.5 shrink-0 fill-amber-400 text-amber-400" aria-hidden="true" />
            {restaurant.rating.toFixed(1)} · {restaurant.reviewCount}+ yorum
          </p>
        </SelectableCard>
      ))}
    </div>
  )
}
