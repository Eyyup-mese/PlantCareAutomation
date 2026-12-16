using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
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
            Timeout = TimeSpan.FromSeconds(35)
        };

        private readonly string _apiKey;

        public GeminiService(string? apiKey = null)
        {
            _apiKey = !string.IsNullOrWhiteSpace(apiKey)
                ? apiKey.Trim()
                : AppSettingsService.LoadApiKey();
        }

        public async Task<string> DiagnoseAndAdviseAsync(Plant plant, string symptomDescription, string? imagePath = null)
        {
            bool hasImage = !string.IsNullOrWhiteSpace(imagePath) && File.Exists(imagePath);
            string prompt = BuildPrompt(plant, symptomDescription, hasImage);

            if (string.IsNullOrWhiteSpace(_apiKey))
            {
                return BuildOfflineFallbackAdvice(plant, symptomDescription, hasImage ? Path.GetFileName(imagePath) : null);
            }

            try
            {
                // Önce anahtarın erişebildiği aktif modelleri sorgula, yoksa standart listeyi dene
                var candidateModels = await GetAvailableModelsAsync();
                if (candidateModels.Count == 0)
                {
                    candidateModels = new List<string> { "gemini-2.5-flash", "gemini-2.0-flash", "gemini-flash-latest" };
                }

                var parts = new List<object>
                {
                    new { text = prompt }
                };

                if (hasImage && imagePath != null)
                {
                    byte[] imageBytes = await File.ReadAllBytesAsync(imagePath);
                    string base64Data = Convert.ToBase64String(imageBytes);
                    string mimeType = GetMimeType(imagePath);

                    parts.Add(new
                    {
                        inline_data = new
                        {
                            mime_type = mimeType,
                            data = base64Data
                        }
                    });
                }

                var requestBody = new
                {
                    contents = new[]
                    {
                        new { parts = parts.ToArray() }
                    }
                };

                string jsonPayload = JsonSerializer.Serialize(requestBody);
                string lastErrorStatus = string.Empty;
                string lastErrorMessage = string.Empty;

                foreach (string model in candidateModels)
                {
                    string cleanModel = model.StartsWith("models/") ? model.Substring(7) : model;
                    string endpoint = $"https://generativelanguage.googleapis.com/v1beta/models/{cleanModel}:generateContent?key={_apiKey}";

                    using var content = new StringContent(jsonPayload, Encoding.UTF8, "application/json");
                    using var response = await _httpClient.PostAsync(endpoint, content);

                    if (response.IsSuccessStatusCode)
                    {
                        string responseJson = await response.Content.ReadAsStringAsync();
                        using JsonDocument doc = JsonDocument.Parse(responseJson);

                        string? aiText = doc.RootElement
                            .GetProperty("candidates")[0]
                            .GetProperty("content")
                            .GetProperty("parts")[0]
                            .GetProperty("text")
                            .GetString();

                        return string.IsNullOrWhiteSpace(aiText)
                            ? BuildOfflineFallbackAdvice(plant, symptomDescription, hasImage ? Path.GetFileName(imagePath) : null)
                            : $"[Canlı Analiz - {cleanModel}]\r\n\r\n" + aiText.Trim().Replace("\n", "\r\n");
                    }

                    lastErrorStatus = $"{(int)response.StatusCode} ({response.StatusCode})";
                    lastErrorMessage = await ExtractApiErrorMessageAsync(response);

                    if (response.StatusCode != HttpStatusCode.NotFound)
                        break;
                }

                return $"[Gemini API Uyarı - {lastErrorStatus}]\r\n" +
                       $"API Yanıtı: {lastErrorMessage}\r\n" +
                       $"Yerel uzman önerisi gösteriliyor:\r\n\r\n" +
                       BuildOfflineFallbackAdvice(plant, symptomDescription, hasImage ? Path.GetFileName(imagePath) : null);
            }
            catch (Exception ex)
            {
                return $"[Bağlantı Hatası: {ex.Message}]\r\nÇevrimdışı teşhis motoru devreye alındı:\r\n\r\n" +
                       BuildOfflineFallbackAdvice(plant, symptomDescription, hasImage ? Path.GetFileName(imagePath) : null);
            }
        }

        private async Task<List<string>> GetAvailableModelsAsync()
        {
            var result = new List<string>();
            try
            {
                string listUrl = $"https://generativelanguage.googleapis.com/v1beta/models?key={_apiKey}";
                using var response = await _httpClient.GetAsync(listUrl);
                if (!response.IsSuccessStatusCode) return result;

                string json = await response.Content.ReadAsStringAsync();
                using JsonDocument doc = JsonDocument.Parse(json);

                if (doc.RootElement.TryGetProperty("models", out var modelsArr))
                {
                    foreach (var m in modelsArr.EnumerateArray())
                    {
                        string name = m.GetProperty("name").GetString() ?? string.Empty;
                        bool isExcluded = name.Contains("tts", StringComparison.OrdinalIgnoreCase) ||
                                          name.Contains("audio", StringComparison.OrdinalIgnoreCase) ||
                                          name.Contains("embedding", StringComparison.OrdinalIgnoreCase) ||
                                          name.Contains("image", StringComparison.OrdinalIgnoreCase);

                        if (!isExcluded &&
                            name.Contains("flash", StringComparison.OrdinalIgnoreCase) &&
                            m.TryGetProperty("supportedGenerationMethods", out var methods) &&
                            methods.EnumerateArray().Any(x => x.GetString() == "generateContent"))
                        {
                            result.Add(name);
                        }
                    }
                }
            }
            catch
            {
                // Liste alınamazsa fallback listesine geç
            }
            return result;
        }

        private static async Task<string> ExtractApiErrorMessageAsync(HttpResponseMessage response)
        {
            try
            {
                string raw = await response.Content.ReadAsStringAsync();
                using JsonDocument doc = JsonDocument.Parse(raw);
                if (doc.RootElement.TryGetProperty("error", out var errObj) &&
                    errObj.TryGetProperty("message", out var msgObj))
                {
                    return msgObj.GetString() ?? raw;
                }
                return raw;
            }
            catch
            {
                return "API yanıt detayı okunamadı.";
            }
        }

        private static string GetMimeType(string filePath)
        {
            return Path.GetExtension(filePath).ToLowerInvariant() switch
            {
                ".png" => "image/png",
                ".webp" => "image/webp",
                ".gif" => "image/gif",
                _ => "image/jpeg"
            };
        }

        private static string BuildPrompt(Plant plant, string symptomDescription, bool hasImage)
        {
            string symptomPart = string.IsNullOrWhiteSpace(symptomDescription)
                ? "Belirgin bir metin şikayeti girilmedi; genel mevsimsel bakım ve sağlık koruma reçetesi hazırla."
                : $"Gözlemlenen Belirti / Şikayet: {symptomDescription}";

            string imageInstruction = hasImage
                ? "Ekte bitkinin güncel fotoğrafı da yer almaktadır. Fotoğraftaki yaprak rengi, lekeler, kuruma, zararlı belirtileri ve genel formu dikkatlice inceleyerek görsel bulgularını teşhise mutlaka dahil et.\n\n"
                : string.Empty;

            return
                "Sen uzman bir ziraat mühendisi ve bitki doktorusun. Aşağıdaki bitki kaydını analiz et ve Türkçe olarak " +
                "1) Görsel & Biyolojik Teşhis, 2) Acil Müdahale Adımları, 3) Önleyici Bakım Önerisi başlıkları altında net, madde işaretli ve uygulanabilir bir reçete yaz.\n\n" +
                imageInstruction +
                $"Bitki Adı: {plant.Name}\n" +
                $"Botanik Türü: {plant.Species}\n" +
                $"Konum: {plant.Location}\n" +
                $"Kategori Özellikleri: {plant.GetCareSummary()}\n" +
                $"Son Sulama Tarihi: {plant.LastWateredDate:dd.MM.yyyy}\n" +
                $"Temel Sulama Aralığı: {plant.BaseWateringIntervalDays} gün\n" +
                $"Mevcut Sağlık Durumu: {plant.HealthStatus}\n" +
                $"{symptomPart}";
        }

        private static string BuildOfflineFallbackAdvice(Plant plant, string symptomDescription, string? imageFileName)
        {
            var sb = new StringBuilder();
            sb.AppendLine($"=== BİTKİ DOKTORU ÖN ANALİZ RAPORU ({plant.Name}) ===");
            sb.AppendLine($"• Tür & Profil: {plant.Species} ({plant.GetCareSummary()})");
            sb.AppendLine($"• Son Sulama: {plant.LastWateredDate:dd.MM.yyyy} (Periyot: {plant.BaseWateringIntervalDays} gün)");
            if (!string.IsNullOrEmpty(imageFileName))
            {
                sb.AppendLine($"• Eklenen Görsel: {imageFileName} (Görsel piksel analizi için geçerli bir Gemini API Key gereklidir)");
            }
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
            sb.AppendLine("Not: Canlı Gemini ve fotoğraflı yaprak analizi için üst kutuya geçerli Gemini API anahtarınızı girip 'AI Teşhis & Öneri Al' butonuna basabilirsiniz.");
            return sb.ToString();
        }
    }
}