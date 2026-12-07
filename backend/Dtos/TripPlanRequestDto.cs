namespace GeziPlanlayici.Api.Dtos;

// spec.md yalnızca DayPlanDto'yu (yanıt) tanımlıyor; bu istek gövdesi, kullanıcı akışının
// Adım 4'ünde tarif edilen "seçilen ID'ler + gün sayısı" girdisini karşılamak için eklendi.
public record TripPlanRequestDto(
    TripInput Trip,
    List<string> SelectedAttractionIds,
    List<string> SelectedRestaurantIds);
