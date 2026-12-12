using System;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using PlantCareAutomation.Entities;

namespace PlantCareAutomation.Business
{
    public class GeminiService
    {
        private static readonly HttpClient _httpClient = new HttpClient
        {
            Timeout = TimeSpan.FromSeconds(25)
        };

        // API anahtarını Ortam Değişkeninden (GEMINI_API_KEY) veya UI üzerinden girilen değerden alır
        private readonly string _apiKey;

        public GeminiService(string? apiKey = null)
        {
            _apiKey = !string.IsNullOrWhiteSpace(apiKey)
                ? apiKey.Trim()
                : Environment.GetEnvironmentVariable("GEMINI_API_KEY") ?? string.Empty;
        }

        public async Task<string> DiagnoseAndAdviseAsync(Plant plant, string symptomDescription)
        {
            string prompt = BuildPrompt(plant, symptomDescription);

            // API anahtarı tanımlı değilse çevrimdışı uzman kural motorunu çalıştır
            if (string.IsNullOrWhiteSpace(_apiKey))
            {
                return BuildOfflineFallbackAdvice(plant, symptomDescription);
            }

            try
            {
                string endpoint = $"https://generativelanguage.googleapis.com/v1beta/models/gemini-2.5-flash:generateContent?key={_apiKey}";

                var requestBody = new
                {
                    contents = new[]
                    {
                        new
                        {
                            parts = new[]
                            {
                                new { text = prompt }
                            }
                        }
                    }
                };

                string jsonPayload = JsonSerializer.Serialize(requestBody);
                using var content = new StringContent(jsonPayload, Encoding.UTF8, "application/json");
                using var response = await _httpClient.PostAsync(endpoint, content);

                if (!response.IsSuccessStatusCode)
                {
                    string errorDetail = await response.Content.ReadAsStringAsync();
                    return $"[Gemini API Uyarı - {(int)response.StatusCode}]\nBağlantı sağlanamadı, yerel uzman önerisi gösteriliyor:\n\n" +
                           BuildOfflineFallbackAdvice(plant, symptomDescription);
                }

                string responseJson = await response.Content.ReadAsStringAsync();
                using JsonDocument doc = JsonDocument.Parse(responseJson);

                string? aiText = doc.RootElement
                    .GetProperty("candidates")[0]
                    .GetProperty("content")
                    .GetProperty("parts")[0]
                    .GetProperty("text")
                    .GetString();

                return string.IsNullOrWhiteSpace(aiText)
                    ? BuildOfflineFallbackAdvice(plant, symptomDescription)
                    : aiText.Trim();
            }
            catch (Exception ex)
            {
                return $"[Bağlantı Hatası: {ex.Message}]\nÇevrimdışı teşhis motoru devreye alındı:\n\n" +
                       BuildOfflineFallbackAdvice(plant, symptomDescription);
            }
        }

        private static string BuildPrompt(Plant plant, string symptomDescription)
        {
            string symptomPart = string.IsNullOrWhiteSpace(symptomDescription)
                ? "Belirgin bir hastalık şikayeti girilmedi; genel mevsimsel bakım ve sağlık koruma reçetesi hazırla."
                : $"Gözlemlenen Belirti / Şikayet: {symptomDescription}";

            return
                "Sen uzman bir ziraat mühendisi ve bitki doktorusun. Aşağıdaki bitki kaydını analiz et ve Türkçe olarak " +
                "1) Olası Sebep / Teşhis, 2) Acil Müdahale Adımları, 3) Önleyici Bakım Önerisi başlıkları altında kısa, net ve uygulanabilir bir reçete yaz.\n\n" +
                $"Bitki Adı: {plant.Name}\n" +
                $"Botanik Türü: {plant.Species}\n" +
                $"Konum: {plant.Location}\n" +
                $"Kategori Özellikleri: {plant.GetCareSummary()}\n" +
                $"Son Sulama Tarihi: {plant.LastWateredDate:dd.MM.yyyy}\n" +
                $"Temel Sulama Aralığı: {plant.BaseWateringIntervalDays} gün\n" +
                $"Mevcut Sağlık Durumu: {plant.HealthStatus}\n" +
                $"{symptomPart}";
        }

        private static string BuildOfflineFallbackAdvice(Plant plant, string symptomDescription)
        {
            var sb = new StringBuilder();
            sb.AppendLine($"=== BİTKİ DOKTORU ÖN ANALİZ RAPORU ({plant.Name}) ===");
            sb.AppendLine($"• Tür & Profil: {plant.Species} ({plant.GetCareSummary()})");
            sb.AppendLine($"• Son Sulama: {plant.LastWateredDate:dd.MM.yyyy} (Periyot: {plant.BaseWateringIntervalDays} gün)");
            sb.AppendLine();

            string lowerSymptom = (symptomDescription ?? string.Empty).ToLowerInvariant();

            if (lowerSymptom.Contains("sarı") || lowerSymptom.Contains("sarar") || lowerSymptom.Contains("çürü"))
            {
                sb.AppendLine("1. Olası Teşhis: Aşırı sulama kaynaklı kök oksijensizliği veya azot eksikliği.");
                sb.AppendLine("2. Acil Müdahale: Toprağın üst 3-4 cm'lik kısmı tamamen kuruyana kadar sulamayı durdurun; saksı altındaki drenaj deliklerini kontrol edin.");
            }
            else if (lowerSymptom.Contains("kuru") || lowerSymptom.Contains("kahve") || lowerSymptom.Contains("büzüş"))
            {
                sb.AppendLine("1. Olası Teşhis: Düşük ortam nemi, yetersiz sulama veya doğrudan yakıcı güneş ışığı.");
                sb.AppendLine("2. Acil Müdahale: Oda sıcaklığında dinlendirilmiş su ile kök bölgesini iyice sulayın ve bitkiyi doğrudan öğle güneşinden uzaklaştırın.");
            }
            else if (lowerSymptom.Contains("leke") || lowerSymptom.Contains("böcek") || lowerSymptom.Contains("yapış"))
            {
                sb.AppendLine("1. Olası Teşhis: Yaprak biti / unlu bit zararlısı veya mantari yaprak lekesi.");
                sb.AppendLine("2. Acil Müdahale: Bitkiyi diğer bitkilerden izole edin, yaprak altlarını nemli bezle silin ve hava sirkülasyonunu artırın.");
            }
            else
            {
                sb.AppendLine("1. Genel Durum Değerlendirmesi: Rutin bakım takibine uygun; yaprak turgoru ve toprak nemi düzenli kontrol edilmeli.");
                sb.AppendLine("2. Bakım Önerisi: Sulama öncesi parmak testi ile toprak nemini kontrol edin ve ayda bir dengeli sıvı bitki besini uygulayın.");
            }

            sb.AppendLine();
            sb.AppendLine("Not: Canlı Gemini AI analizini kullanmak için arayüzdeki 'Gemini API Key' alanına anahtarınızı girebilirsiniz.");
            return sb.ToString();
        }
    }
}
