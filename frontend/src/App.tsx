import { MapPin } from 'lucide-react'
import { TripProvider } from './context/TripContext'
import { useTripContext } from './context/useTripContext'
import { TripIntroFlow } from './components/TripIntroFlow'
import { TripWizard } from './components/TripWizard'

function App() {
  return (
    <TripProvider>
      <AppContent />
    </TripProvider>
  )
}

// tripInput henüz girilmediyse tam ekran, koyu temalı soru-cevap akışı (TripIntroFlow)
// gösterilir; girildikten sonra asıl (açık temalı) sihirbaza geçilir. İkisi kasıtlı olarak
// ayrı temalarda — bu yüzden ortak bir sayfa şablonu yerine burada dallanıyoruz.
function AppContent() {
  const { tripInput, setTripInput } = useTripContext()

  if (!tripInput) {
    return <TripIntroFlow onComplete={setTripInput} />
  }

  return (
    <div className="min-h-screen bg-gradient-to-b from-orange-50 via-stone-50 to-stone-50">
      <div className="mx-auto flex max-w-7xl flex-col items-center gap-10 px-4 py-12 sm:py-16">
        <header className="flex flex-col items-center gap-3 text-center">
          <span className="flex h-14 w-14 items-center justify-center rounded-2xl bg-orange-700 text-white shadow-lg shadow-orange-700/20">
            <MapPin className="h-7 w-7" aria-hidden="true" />
          </span>
          <h1 className="text-4xl font-bold tracking-tight text-stone-900">Gezi Planlayıcı</h1>
          <p className="max-w-md text-sm text-stone-500">
            Şehrini seç, favori mekanlarını işaretle; günlük gezi planın birkaç adımda hazır olsun.
          </p>
        </header>
        <TripWizard />
      </div>
    </div>
  )
}

export default App
