import { useState, type KeyboardEvent } from 'react'
import { ArrowRight, Building2, CalendarDays, MapPin } from 'lucide-react'
import type { TripInput } from '../types/trip'

const SUGGESTED_CITIES = ['Roma', 'Barselona', 'İstanbul']

const STEP_KEYS = ['city', 'days', 'hotel'] as const
type StepKey = (typeof STEP_KEYS)[number]

interface TripIntroFlowProps {
  onComplete: (tripInput: TripInput) => void
}

const QUESTION_INPUT_CLASSES =
  'w-full border-b-2 border-stone-700 bg-transparent pb-3 text-center text-2xl font-medium text-white outline-none placeholder:text-stone-600 focus:border-amber-500 sm:text-3xl'

// Tek soruluk, tam ekran, koyu temalı giriş akışı: şehir → gün sayısı → otel. Klasik
// "typeform" tarzı akışta olduğu gibi her adımda tek bir şeye odaklanılıyor; TripWizard'ın
// (mekan/restoran/plan) adımlarından bilinçli olarak ayrı tutuluyor (bkz. App.tsx) çünkü bu
// akış tripInput henüz yokken, farklı bir temada gösteriliyor.
export function TripIntroFlow({ onComplete }: TripIntroFlowProps) {
  const [stepIndex, setStepIndex] = useState(0)
  const [city, setCity] = useState('')
  const [days, setDays] = useState('')
  const [hotel, setHotel] = useState('')
  const [error, setError] = useState<string | null>(null)

  const stepKey: StepKey = STEP_KEYS[stepIndex]
  const isLastStep = stepIndex === STEP_KEYS.length - 1

  function validateCurrentStep(): string | null {
    if (stepKey === 'city' && !city.trim()) {
      return 'Şehir zorunludur.'
    }

    if (stepKey === 'days') {
      const daysNumber = Number(days)
      if (!days.trim() || !Number.isInteger(daysNumber) || daysNumber < 1) {
        return 'Gün sayısı en az 1 olmalıdır.'
      }
    }

    if (stepKey === 'hotel' && !hotel.trim()) {
      return 'Otel / konaklama noktası zorunludur.'
    }

    return null
  }

  function goNext() {
    const validationError = validateCurrentStep()
    setError(validationError)
    if (validationError) {
      return
    }

    if (isLastStep) {
      onComplete({ city: city.trim(), days: Number(days), hotel: hotel.trim() })
      return
    }

    setStepIndex((index) => index + 1)
  }

  function goBack() {
    setError(null)
    setStepIndex((index) => Math.max(0, index - 1))
  }

  function handleKeyDown(event: KeyboardEvent<HTMLInputElement>) {
    if (event.key === 'Enter') {
      event.preventDefault()
      goNext()
    }
  }

  return (
    <div className="flex min-h-screen w-full flex-col items-center justify-center gap-10 bg-gradient-to-b from-stone-950 via-stone-900 to-stone-950 px-6 py-16 text-center">
      <div className="flex items-center gap-1.5">
        {STEP_KEYS.map((step, index) => (
          <span
            key={step}
            className={`h-1.5 rounded-full transition-all duration-300 ${
              index === stepIndex
                ? 'w-6 bg-amber-500'
                : index < stepIndex
                  ? 'w-1.5 bg-amber-800'
                  : 'w-1.5 bg-stone-700'
            }`}
          />
        ))}
      </div>

      {/* key={stepKey}: her adımda bileşeni yeniden mount ettirip step-in animasyonunu
          (bkz. index.css) baştan oynatmanın en basit yolu. */}
      <div key={stepKey} className="animate-step-in flex w-full max-w-xl flex-col items-center gap-6">
        {stepKey === 'city' && (
          <>
            <MapPin className="h-10 w-10 text-amber-500" aria-hidden="true" />
            <h2 className="text-2xl font-semibold text-white sm:text-4xl">Nereyi gezmek istiyorsun?</h2>
            <input
              autoFocus
              list="city-suggestions"
              value={city}
              onChange={(event) => {
                setCity(event.target.value)
                setError(null)
              }}
              onKeyDown={handleKeyDown}
              placeholder="Roma, Barselona, İstanbul…"
              className={QUESTION_INPUT_CLASSES}
            />
            <datalist id="city-suggestions">
              {SUGGESTED_CITIES.map((suggestion) => (
                <option key={suggestion} value={suggestion} />
              ))}
            </datalist>
          </>
        )}

        {stepKey === 'days' && (
          <>
            <CalendarDays className="h-10 w-10 text-amber-500" aria-hidden="true" />
            <h2 className="text-2xl font-semibold text-white sm:text-4xl">Kaç gün kalacaksın?</h2>
            <input
              autoFocus
              type="number"
              min={1}
              step={1}
              value={days}
              onChange={(event) => {
                setDays(event.target.value)
                setError(null)
              }}
              onKeyDown={handleKeyDown}
              placeholder="Örn: 4"
              className={QUESTION_INPUT_CLASSES}
            />
          </>
        )}

        {stepKey === 'hotel' && (
          <>
            <Building2 className="h-10 w-10 text-amber-500" aria-hidden="true" />
            <h2 className="text-2xl font-semibold text-white sm:text-4xl">Nerede kalıyorsun?</h2>
            <input
              autoFocus
              value={hotel}
              onChange={(event) => {
                setHotel(event.target.value)
                setError(null)
              }}
              onKeyDown={handleKeyDown}
              placeholder="Otel adı veya adresi"
              className={QUESTION_INPUT_CLASSES}
            />
          </>
        )}

        {error && <p className="text-sm text-red-400">{error}</p>}

        <div className="mt-4 flex items-center gap-3">
          {stepIndex > 0 && (
            <button
              type="button"
              onClick={goBack}
              className="rounded-xl border border-stone-700 px-4 py-2.5 text-sm font-medium text-stone-300 transition-colors hover:bg-stone-800"
            >
              Geri
            </button>
          )}
          <button
            type="button"
            onClick={goNext}
            className="flex items-center gap-2 rounded-xl bg-orange-700 px-6 py-2.5 font-medium text-white shadow-lg shadow-orange-700/30 transition-colors hover:bg-orange-600"
          >
            {isLastStep ? 'Planlamaya Başla' : 'Devam Et'}
            <ArrowRight className="h-4 w-4" aria-hidden="true" />
          </button>
        </div>
      </div>
    </div>
  )
}
