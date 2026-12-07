import { useEffect, useState } from 'react'
import { Clock, Loader2 } from 'lucide-react'
import { getAttractions, resolveApiUrl } from '../lib/api'
import type { Attraction } from '../types/trip'
import { useTripContext } from '../context/useTripContext'
import { SelectableCard } from './SelectableCard'

interface AttractionListProps {
  city: string
}

export function AttractionList({ city }: AttractionListProps) {
  const { selectedAttractionIds, toggleAttraction } = useTripContext()
  const [attractions, setAttractions] = useState<Attraction[]>([])
  const [loading, setLoading] = useState(true)
  const [error, setError] = useState<string | null>(null)

  useEffect(() => {
    let cancelled = false
    setLoading(true)
    setError(null)

    getAttractions(city)
      .then((data) => {
        if (!cancelled) {
          setAttractions(data)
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
        Gezilecek yerler yükleniyor…
      </div>
    )
  }

  if (error) {
    return <p className="text-sm text-red-600">Gezilecek yerler yüklenemedi: {error}</p>
  }

  if (attractions.length === 0) {
    return (
      <p className="text-sm text-stone-500">
        {city} için henüz gezilecek yer verisi bulunmuyor. Şu an sadece Roma, Barselona ve
        İstanbul için örnek veri mevcut.
      </p>
    )
  }

  return (
    <div className="grid w-full grid-cols-1 gap-4 sm:grid-cols-2 lg:grid-cols-4">
      {attractions.map((attraction) => (
        <SelectableCard
          key={attraction.id}
          name={attraction.name}
          neighborhood={attraction.neighborhood}
          description={attraction.description}
          photoUrl={attraction.photoUrl ? resolveApiUrl(attraction.photoUrl) : null}
          city={city}
          selected={selectedAttractionIds.includes(attraction.id)}
          onToggle={() => toggleAttraction(attraction.id)}
        >
          <p className="flex items-center gap-1.5 text-xs text-white/75">
            <Clock className="h-3.5 w-3.5 shrink-0" aria-hidden="true" />
            {attraction.openInfo}
          </p>
        </SelectableCard>
      ))}
    </div>
  )
}
