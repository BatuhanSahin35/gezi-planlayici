namespace GeziPlanlayici.Api.Services.Clustering;

// Bir günün içindeki mekanları (attraction ya da restoran, ayrı ayrı) bir ziyaret sırasına
// diziyor — amaç, Google Maps rota linkinin gereksiz ileri-geri gitmesini (zigzag) önlemek.
// Kümeleme (IDayClusterer) hangi mekanın hangi güne düştüğüne karar verir, bu arayüz ise aynı
// gün içindeki mekanların hangi sırayla gezileceğine karar verir — iki farklı sorumluluk
// kasıtlı olarak ayrı tutuldu (SRP).
public interface IRouteOrderer
{
    List<T> Order<T>(List<T> items) where T : IGeoLocated;
}
