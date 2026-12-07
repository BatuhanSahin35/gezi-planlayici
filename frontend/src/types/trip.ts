export interface TripInput {
  city: string
  days: number
  hotel: string
}

export interface Attraction {
  id: string
  name: string
  neighborhood: string
  description: string
  openInfo: string // Google Places opening_hours verisinden
  lat: number
  lng: number
  photoUrl: string | null // dolu ise backend'in /api/photos proxy yolu (bkz. lib/api.ts)
}

export interface Restaurant {
  id: string
  name: string
  neighborhood: string
  rating: number // Google Places rating verisinden
  reviewCount: string // Google Places user_ratings_total verisinden
  description: string
  lat: number
  lng: number
  photoUrl: string | null // dolu ise backend'in /api/photos proxy yolu (bkz. lib/api.ts)
}

export interface DayPlan {
  dayNumber: number
  areaFocus: string
  attractions: Attraction[]
  restaurants: Restaurant[]
  googleMapsUrl: string
}

export interface TripPlanRequest {
  trip: TripInput
  selectedAttractionIds: string[]
  selectedRestaurantIds: string[]
}
