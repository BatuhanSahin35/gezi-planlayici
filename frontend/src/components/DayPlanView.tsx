import { useEffect, useState } from 'react'
import { Loader2, MapPin, Share2 } from 'lucide-react'
import { planTrip } from '../lib/api'
import { buildGoogleMapsUrl } from '../lib/googleMaps'
import type { DayPlan, TripInput } from '../types/trip'

// Her günün mekan/restoran isimlerini ve o günün Google Maps linkini WhatsApp'ta
// paylaşılabilecek düz metne çevirir. Nokta hesaplama mantığı DayPlanCard'daki ile aynı.
function buildWhatsAppShareText(tripInput: TripInput, dayPlans: DayPlan[]): string {
  const daySections = dayPlans.map((day) => {
    const points = [
      ...day.attractions.map((attraction) => `${attraction.lat},${attraction.lng}`),
      ...day.restaurants.map((restaurant) => `${restaurant.lat},${restaurant.lng}`),
    ]
    const placeNames = [
      ...day.attractions.map((attraction) => attraction.name),
      ...day.restaurants.map((restaurant) => restaurant.name),
    ]

    const lines = [`Gün ${day.dayNumber}${day.areaFocus ? ` - ${day.areaFocus}` : ''}`]
    lines.push(placeNames.length > 0 ? placeNames.join(', ') : 'Bu güne henüz mekan atanmadı.')
    if (points.length > 0) {
      lines.push(`Harita: ${buildGoogleMapsUrl(tripInput.hotel, points)}`)
    }
    return lines.join('\n')
  })

  return `${tripInput.city} Gezi Planım\n\n${daySections.join('\n\n')}`
}

interface DayPlanViewProps {
  tripInput: TripInput
  selectedAttractionIds: string[]
  selectedRestaurantIds: string[]
}

export function DayPlanView({ tripInput, selectedAttractionIds, selectedRestaurantIds }: DayPlanViewProps) {
  const [dayPlans, setDayPlans] = useState<DayPlan[]>([])
  const [loading, setLoading] = useState(true)
  const [error, setError] = useState<string | null>(null)

  useEffect(() => {
    let cancelled = false
    setLoading(true)
    setError(null)

    planTrip({ trip: tripInput, selectedAttractionIds, selectedRestaurantIds })
      .then((data) => {
        if (!cancelled) {
          setDayPlans(data)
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
  }, [tripInput, selectedAttractionIds, selectedRestaurantIds])

  if (loading) {
    return (
      <div className="flex items-center gap-2 text-stone-500">
        <Loader2 className="h-4 w-4 animate-spin" aria-hidden="true" />
        Günlük plan oluşturuluyor…
      </div>
    )
  }

  if (error) {
    return <p className="text-sm text-red-600">Günlük plan oluşturulamadı: {error}</p>
  }

  function shareOnWhatsApp() {
    const text = buildWhatsAppShareText(tripInput, dayPlans)
    window.open(`https://wa.me/?text=${encodeURIComponent(text)}`, '_blank', 'noopener,noreferrer')
  }

  return (
    <div className="flex flex-col gap-4">
      {dayPlans.length > 0 && (
        <button
          type="button"
          onClick={shareOnWhatsApp}
          className="flex items-center justify-center gap-1.5 self-start rounded-xl bg-emerald-600 px-4 py-2 text-sm font-medium text-white transition-colors hover:bg-emerald-700"
        >
          <Share2 className="h-4 w-4" aria-hidden="true" />
          Planı WhatsApp'ta Paylaş
        </button>
      )}
      {dayPlans.map((day) => (
        <DayPlanCard key={day.dayNumber} day={day} hotel={tripInput.hotel} />
      ))}
    </div>
  )
}

function DayPlanCard({ day, hotel }: { day: DayPlan; hotel: string }) {
  const points = [
    ...day.attractions.map((attraction) => `${attraction.lat},${attraction.lng}`),
    ...day.restaurants.map((restaurant) => `${restaurant.lat},${restaurant.lng}`),
  ]
  const hasPoints = points.length > 0

  return (
    <div className="rounded-xl border border-stone-200 p-5">
      <div className="mb-4 flex flex-wrap items-center justify-between gap-3">
        <div>
          <h3 className="text-base font-semibold text-stone-900">Gün {day.dayNumber}</h3>
          {day.areaFocus && <p className="text-sm text-stone-500">{day.areaFocus}</p>}
        </div>
        {hasPoints && (
          <a
            href={buildGoogleMapsUrl(hotel, points)}
            target="_blank"
            rel="noopener noreferrer"
            className="flex shrink-0 items-center gap-1.5 rounded-xl bg-orange-700 px-3 py-1.5 text-sm font-medium text-white transition-colors hover:bg-orange-800"
          >
            <MapPin className="h-4 w-4" aria-hidden="true" />
            Günün Noktalarını Haritada Aç
          </a>
        )}
      </div>

      {!hasPoints && <p className="text-sm text-stone-400">Bu güne henüz mekan atanmadı.</p>}

      {day.attractions.length > 0 && (
        <div className="mb-3">
          <p className="mb-1.5 text-xs font-semibold tracking-wide text-stone-400 uppercase">
            Gezilecek Yerler Havuzu
          </p>
          <ul className="flex flex-col gap-1">
            {day.attractions.map((attraction) => (
              <li key={attraction.id} className="text-sm text-stone-700">
                {attraction.name} <span className="text-stone-400">· {attraction.neighborhood}</span>
              </li>
            ))}
          </ul>
        </div>
      )}

      {day.restaurants.length > 0 && (
        <div>
          <p className="mb-1.5 text-xs font-semibold tracking-wide text-stone-400 uppercase">
            Lezzet Durakları Havuzu
          </p>
          <ul className="flex flex-col gap-1">
            {day.restaurants.map((restaurant) => (
              <li key={restaurant.id} className="text-sm text-stone-700">
                {restaurant.name} <span className="text-stone-400">· {restaurant.neighborhood}</span>
              </li>
            ))}
          </ul>
        </div>
      )}
    </div>
  )
}
