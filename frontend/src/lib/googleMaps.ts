// spec.md'de tarif edilen Google Maps rota URL'i backend'de değil burada (frontend'de)
// oluşturuluyor. Türkçe karakter/boşluk içeren adres ve mekan isimleri encodeURIComponent
// ile kodlanmalı, aksi halde URL bozulur.
//
// Not: "optimize:true" öneki BİLEREK kullanılmıyor — bu tarayıcıya açılan tüketici Maps
// URL'inde (google.com/maps/dir/?api=1&...) desteklenmiyor; sadece API key gerektiren sunucu
// taraflı Directions Web Service'in bir parametresi. Denendi: Google bu metni gerçek bir yer
// adı sanıp aramaya çalıştı ve rotaya alakasız bir durak ekledi. Ziyaret sırası artık
// TripPlannerService'te (backend) hesaplanıyor — points buraya zaten o sırayla geliyor.
export function buildGoogleMapsUrl(hotel: string, points: string[]): string {
  const origin = encodeURIComponent(hotel)
  const waypoints = points.map(encodeURIComponent).join('|')
  return `https://www.google.com/maps/dir/?api=1&origin=${origin}&destination=${origin}&waypoints=${waypoints}&travelmode=walking`
}
