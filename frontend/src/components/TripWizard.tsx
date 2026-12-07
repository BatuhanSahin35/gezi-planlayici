import { useState } from 'react'
import { ArrowLeft, ArrowRight, MapPin, Pencil, SkipForward } from 'lucide-react'
import { useTripContext } from '../context/useTripContext'
import { AttractionList } from './AttractionList'
import { RestaurantList } from './RestaurantList'
import { DayPlanView } from './DayPlanView'

const TOTAL_STEPS = 3

// Adım başlıkları, hem içerikteki <h2>'lerle hem de header'daki adım listesiyle senkron —
// kullanıcı "Adım 1/3" gibi soyut bir sayaç yerine sırada tam olarak ne olduğunu görsün.
const STEP_LABELS = ['Gezilecek Yerler', 'Lezzet Durakları', 'Günlük Plan'] as const

// Restoran adımını atlamak isteyenler için: seçili restoran listesini boşaltıp doğrudan
// plan adımına geçer. Adımın hem üstünde hem altında gösterildiğinden ayrı bileşene alındı.
function SkipRestaurantsButton({ onSkip }: { onSkip: () => void }) {
  return (
    <button
      type="button"
      onClick={onSkip}
      className="flex w-full items-center justify-center gap-1.5 rounded-xl border-2 border-dashed border-stone-300 px-4 py-2.5 text-sm font-medium text-stone-500 transition-colors hover:border-amber-400 hover:text-amber-700"
    >
      Yemek eklemek istemiyorum, sonraki adıma geç
      <SkipForward className="h-4 w-4" aria-hidden="true" />
    </button>
  )
}

// Geri/Devam Et çifti hem içeriğin üstünde hem altında gösterildiğinden ayrı bileşene alındı
// (aşağı kaydırmadan da adım değiştirilebilsin diye).
function StepNavigation({
  currentStep,
  onBack,
  onNext,
}: {
  currentStep: number
  onBack: () => void
  onNext: () => void
}) {
  return (
    <div className="flex justify-between">
      <button
        type="button"
        disabled={currentStep === 1}
        onClick={onBack}
        className="flex items-center gap-1.5 rounded-xl border border-stone-300 px-4 py-2 text-sm font-medium text-stone-700 transition-colors hover:bg-stone-100 disabled:cursor-not-allowed disabled:opacity-0"
      >
        <ArrowLeft className="h-4 w-4" aria-hidden="true" />
        Geri
      </button>
      {currentStep < TOTAL_STEPS && (
        <button
          type="button"
          onClick={onNext}
          className="flex items-center gap-1.5 rounded-xl bg-orange-700 px-4 py-2 text-sm font-medium text-white transition-colors hover:bg-orange-800"
        >
          Devam Et
          <ArrowRight className="h-4 w-4" aria-hidden="true" />
        </button>
      )}
    </div>
  )
}

// Şehir/gün/otel bilgisi artık TripIntroFlow'da (bkz. App.tsx) toplandığından, bu bileşen
// yalnızca tripInput hazır olduğunda render edilir — 1: mekanlar, 2: restoranlar, 3: plan.
export function TripWizard() {
  const {
    tripInput,
    clearTripInput,
    selectedAttractionIds,
    selectedRestaurantIds,
    clearSelectedRestaurants,
  } = useTripContext()
  const [currentStep, setCurrentStep] = useState(1)

  if (!tripInput) {
    return null
  }

  function skipRestaurants() {
    clearSelectedRestaurants()
    setCurrentStep(3)
  }

  function goBack() {
    setCurrentStep((step) => step - 1)
  }

  function goNext() {
    setCurrentStep((step) => step + 1)
  }

  return (
    <div className="flex w-full flex-col items-center gap-6">
      <div className="flex flex-col items-center gap-2">
        <div className="flex items-center gap-1.5">
          {Array.from({ length: TOTAL_STEPS }, (_, index) => index + 1).map((step) => (
            <span
              key={step}
              className={`h-1.5 rounded-full transition-all duration-300 ${
                step === currentStep
                  ? 'w-6 bg-orange-700'
                  : step < currentStep
                    ? 'w-1.5 bg-orange-300'
                    : 'w-1.5 bg-stone-200'
              }`}
            />
          ))}
        </div>
        <p className="text-xs font-medium tracking-wide text-stone-400 uppercase">
          Adım {currentStep} / {TOTAL_STEPS}
        </p>
        <div className="flex items-center gap-1.5 text-xs font-medium">
          {STEP_LABELS.map((label, index) => {
            const step = index + 1
            return (
              <span key={label} className="flex items-center gap-1.5">
                {index > 0 && (
                  <span className="text-stone-300" aria-hidden="true">
                    ›
                  </span>
                )}
                <span
                  className={
                    step === currentStep
                      ? 'text-orange-700'
                      : step < currentStep
                        ? 'text-orange-400'
                        : 'text-stone-400'
                  }
                >
                  {label}
                </span>
              </span>
            )
          })}
        </div>
      </div>

      <div className="flex w-full max-w-7xl flex-col gap-6">
        <div className="flex items-start justify-between gap-3 rounded-xl border border-stone-200 p-4">
          <div className="flex items-start gap-2">
            <MapPin className="mt-0.5 h-5 w-5 shrink-0 text-orange-700" aria-hidden="true" />
            <div>
              <p className="font-semibold text-stone-900">{tripInput.city}</p>
              <p className="text-sm text-stone-500">
                {tripInput.days} gün · {tripInput.hotel}
              </p>
            </div>
          </div>
          <button
            type="button"
            onClick={clearTripInput}
            className="flex shrink-0 items-center gap-1.5 text-sm font-medium text-orange-700 hover:text-orange-800"
          >
            <Pencil className="h-3.5 w-3.5" aria-hidden="true" />
            Bilgileri düzenle
          </button>
        </div>

        <StepNavigation currentStep={currentStep} onBack={goBack} onNext={goNext} />

        {currentStep === 1 && (
          <section className="flex flex-col gap-3">
            <h2 className="text-lg font-semibold text-stone-900">Gezilecek Yerler</h2>
            <AttractionList city={tripInput.city} />
          </section>
        )}

        {currentStep === 2 && (
          <section className="flex flex-col gap-3">
            <h2 className="text-lg font-semibold text-stone-900">Lezzet Durakları</h2>
            <SkipRestaurantsButton onSkip={skipRestaurants} />
            <RestaurantList city={tripInput.city} />
            <SkipRestaurantsButton onSkip={skipRestaurants} />
          </section>
        )}

        {currentStep === 3 && (
          <section className="flex flex-col gap-3">
            <h2 className="text-lg font-semibold text-stone-900">Günlük Plan</h2>
            <DayPlanView
              tripInput={tripInput}
              selectedAttractionIds={selectedAttractionIds}
              selectedRestaurantIds={selectedRestaurantIds}
            />
          </section>
        )}

        <StepNavigation currentStep={currentStep} onBack={goBack} onNext={goNext} />
      </div>
    </div>
  )
}
