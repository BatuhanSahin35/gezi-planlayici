import type { Attraction, DayPlan, Restaurant, TripPlanRequest } from '../types/trip'

const API_BASE_URL = import.meta.env.VITE_API_BASE_URL ?? ''

// Backend zaten Services/RecommendationLimits.MaxResults ile sınırlıyor; burada aynı üst
// sınırı tekrar uyguluyoruz ki backend'den beklenenden fazla veri gelse bile arayüz hep en
// fazla bu kadar öneri göstersin. İki taraf senkron tutulmalı.
const MAX_RECOMMENDATIONS = 40

// Backend'in döndürdüğü göreli yolları (örn. attraction.photoUrl) mutlak bir <img src>'e
// çevirmek için: apiGet/apiPost'un yaptığı API_BASE_URL ön ekini buradan da uyguluyoruz —
// aksi halde prod'da (proxy yokken) görsel istekleri backend yerine frontend'in kendi
// origin'ine gider.
export function resolveApiUrl(path: string): string {
  return `${API_BASE_URL}${path}`
}

export async function apiGet<T>(path: string): Promise<T> {
  const response = await fetch(`${API_BASE_URL}${path}`)

  if (!response.ok) {
    throw new Error(`API request failed: ${response.status} ${response.statusText}`)
  }

  return response.json() as Promise<T>
}

export async function apiPost<T>(path: string, body: unknown): Promise<T> {
  const response = await fetch(`${API_BASE_URL}${path}`, {
    method: 'POST',
    headers: { 'Content-Type': 'application/json' },
    body: JSON.stringify(body),
  })

  if (!response.ok) {
    throw new Error(`API request failed: ${response.status} ${response.statusText}`)
  }

  return response.json() as Promise<T>
}

export async function getAttractions(city: string): Promise<Attraction[]> {
  const attractions = await apiGet<Attraction[]>(`/api/attractions?${new URLSearchParams({ city })}`)
  return attractions.slice(0, MAX_RECOMMENDATIONS)
}

export async function getRestaurants(city: string): Promise<Restaurant[]> {
  const restaurants = await apiGet<Restaurant[]>(`/api/restaurants?${new URLSearchParams({ city })}`)
  return restaurants.slice(0, MAX_RECOMMENDATIONS)
}

export function planTrip(request: TripPlanRequest): Promise<DayPlan[]> {
  return apiPost<DayPlan[]>('/api/trips/plan', request)
}
