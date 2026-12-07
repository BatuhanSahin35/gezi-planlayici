import { ArrowUpRight, MapPin } from 'lucide-react'
import type { KeyboardEvent, MouseEvent, ReactNode } from 'react'

interface SelectableCardProps {
  name: string
  neighborhood: string
  description: string
  photoUrl: string | null
  city: string
  selected: boolean
  onToggle: () => void
  children?: ReactNode
}

export function SelectableCard({
  name,
  neighborhood,
  description,
  photoUrl,
  city,
  selected,
  onToggle,
  children,
}: SelectableCardProps) {
  const googleSearchUrl = `https://www.google.com/search?q=${encodeURIComponent(`${name} ${city}`)}`

  const handleKeyDown = (event: KeyboardEvent<HTMLDivElement>) => {
    if (event.key === 'Enter' || event.key === ' ') {
      event.preventDefault()
      onToggle()
    }
  }

  // Yönlendirme linki kartın geri kalanıyla aynı tıklanabilir alanın içinde durduğundan,
  // tıklamanın karta yayılıp seçim durumunu da değiştirmesini önlüyoruz.
  const handleLinkClick = (event: MouseEvent<HTMLAnchorElement>) => {
    event.stopPropagation()
  }

  return (
    <div
      role="button"
      tabIndex={0}
      onClick={onToggle}
      onKeyDown={handleKeyDown}
      aria-pressed={selected}
      className={`group relative flex aspect-[3/4] w-full cursor-pointer flex-col overflow-hidden rounded-2xl text-left shadow-sm transition-all duration-300 ease-out hover:-translate-y-1 hover:scale-[1.03] hover:shadow-xl ${
        selected ? 'ring-4 ring-amber-600' : 'ring-1 ring-stone-200 hover:ring-stone-300'
      }`}
    >
      {photoUrl ? (
        <img
          src={photoUrl}
          alt=""
          loading="lazy"
          className="absolute inset-0 h-full w-full object-cover transition-transform duration-300 ease-out group-hover:scale-110"
        />
      ) : (
        <div className="absolute inset-0 flex items-center justify-center bg-gradient-to-br from-orange-600 via-amber-500 to-stone-600">
          <MapPin className="h-16 w-16 text-white/30" aria-hidden="true" />
        </div>
      )}

      {/* Metnin görsel üzerinde okunabilir kalması için karartma katmanı */}
      <div className="absolute inset-0 bg-gradient-to-t from-black/85 via-black/20 to-transparent" />

      <a
        href={googleSearchUrl}
        target="_blank"
        rel="noopener noreferrer"
        onClick={handleLinkClick}
        aria-label={`${name} hakkında Google'da ara (yeni sekmede açılır)`}
        title="Google'da ara"
        className="absolute right-3 top-3 flex items-center justify-center rounded-full bg-black/30 p-1.5 text-white backdrop-blur-sm transition-colors hover:bg-black/50"
      >
        <ArrowUpRight className="h-4 w-4" aria-hidden="true" />
      </a>

      <div className="relative mt-auto flex flex-col items-end gap-1.5 p-4 text-right">
        <span className="text-base font-semibold leading-tight text-white drop-shadow-sm">
          {name}
        </span>
        {neighborhood && (
          <span className="w-fit rounded-full bg-white/15 px-2 py-0.5 text-xs font-medium text-white backdrop-blur-sm">
            {neighborhood}
          </span>
        )}
        {description && (
          <p className="line-clamp-2 text-xs text-white/75">{description}</p>
        )}
        {children}
      </div>
    </div>
  )
}
