using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Threading.Tasks;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace EasyTranslator.Services
{
    public class MeaningGroup
    {
        public string PartOfSpeech { get; set; } = string.Empty;
        public List<string> Meanings { get; set; } = new();
    }

    public class WordMap
    {
        public string Source { get; set; } = string.Empty;
        public string Target { get; set; } = string.Empty;
    }

    public class TranslationResult
    {
        public string MainTranslation { get; set; } = string.Empty;
        public List<MeaningGroup> Definitions { get; set; } = new();
        public List<WordMap> WordMappings { get; set; } = new();
        public string DetectedLanguage { get; set; } = string.Empty;
        public TranslatorEngine UsedEngine { get; set; } = TranslatorEngine.Google;
    }

    public class TranslationService
    {
        private static readonly HttpClient _client = new HttpClient();

        // ─── Ana giriş noktası ────────────────────────────────────────────
        public async Task<TranslationResult> TranslateAsync(
            string text,
            string targetLanguage = "tr",
            TranslatorEngine? engine = null)
        {
            var selectedEngine = engine ?? SettingsService.Current.SelectedEngine;

            if (selectedEngine == TranslatorEngine.Gemini)
                return await TranslateWithGeminiAsync(text, targetLanguage);
            else if (selectedEngine == TranslatorEngine.DeepL)
                return await TranslateWithDeepLAsync(text, targetLanguage);
            else
                return await TranslateWithGoogleAsync(text, targetLanguage);
        }

        // ─── Google Translate (ücretsiz, API key gerektirmez) ─────────────
        private async Task<TranslationResult> TranslateWithGoogleAsync(string text, string targetLanguage)
        {
            var result = new TranslationResult { UsedEngine = TranslatorEngine.Google };

            try
            {
                string url = $"https://translate.googleapis.com/translate_a/single" +
                             $"?client=gtx&sl=auto&tl={targetLanguage}&dt=t&dt=bd&dt=at" +
                             $"&q={Uri.EscapeDataString(text)}";

                HttpResponseMessage response = await _client.GetAsync(url);
                response.EnsureSuccessStatusCode();

                string body = await response.Content.ReadAsStringAsync();
                JArray json = JArray.Parse(body);

                // [0] → Ana çeviri parçaları
                if (json[0] is JArray mainParts)
                {
                    var parts = new List<string>();
                    foreach (var part in mainParts)
                    {
                        if (part[0]?.Type == JTokenType.String)
                            parts.Add(part[0]!.ToString());
                    }
                    result.MainTranslation = string.Join("", parts);
                }

                // [1] → Sözlük tanımları (sadece tek kelime sorgularında gelir)
                if (json.Count > 1 && json[1] is JArray dictGroups && dictGroups.Count > 0)
                {
                    foreach (var group in dictGroups)
                    {
                        if (group is not JArray g || g.Count < 2) continue;

                        string pos = g[0]?.ToString() ?? string.Empty;
                        var meanings = new List<string>();

                        if (g[1] is JArray wordList)
                        {
                            foreach (var word in wordList)
                            {
                                string? w = word?.ToString();
                                if (!string.IsNullOrWhiteSpace(w) &&
                                    w != result.MainTranslation &&
                                    meanings.Count < 5)
                                {
                                    meanings.Add(w);
                                }
                            }
                        }

                        if (meanings.Count > 0)
                        {
                            result.Definitions.Add(new MeaningGroup
                            {
                                PartOfSpeech = TranslatePos(pos),
                                Meanings = meanings
                            });
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                result.MainTranslation = $"Hata: {ex.Message}";
            }

            return result;
        }

        // ─── DeepL API ────────────────────────────────────────────────────
        private async Task<TranslationResult> TranslateWithDeepLAsync(string text, string targetLanguage)
        {
            var result = new TranslationResult { UsedEngine = TranslatorEngine.DeepL };
            string apiKey = SettingsService.Current.DeepLApiKey;

            if (string.IsNullOrWhiteSpace(apiKey))
            {
                result.MainTranslation = "⚠ DeepL API anahtarı girilmemiş. Ayarlar'dan ekleyin.";
                return result;
            }

            try
            {
                // DeepL ücretsiz plan: api-free.deepl.com | Ücretli plan: api.deepl.com
                bool isFreeKey = apiKey.EndsWith(":fx", StringComparison.OrdinalIgnoreCase);
                string baseUrl = isFreeKey
                    ? "https://api-free.deepl.com/v2/translate"
                    : "https://api.deepl.com/v2/translate";

                // DeepL dil kodu formatı: TR, EN, DE ... (büyük harf)
                string deepLLang = MapToDeepLLanguage(targetLanguage);

                var requestBody = new
                {
                    text = new[] { text },
                    target_lang = deepLLang
                };

                string jsonBody = JsonConvert.SerializeObject(requestBody);

                var request = new HttpRequestMessage(HttpMethod.Post, baseUrl)
                {
                    Content = new StringContent(jsonBody, Encoding.UTF8, "application/json")
                };
                request.Headers.Authorization = new AuthenticationHeaderValue("DeepL-Auth-Key", apiKey);

                HttpResponseMessage response = await _client.SendAsync(request);

                if (!response.IsSuccessStatusCode)
                {
                    string errorBody = await response.Content.ReadAsStringAsync();
                    result.MainTranslation = $"⚠ DeepL Hata {(int)response.StatusCode}: API anahtarını kontrol edin.";
                    return result;
                }

                string body = await response.Content.ReadAsStringAsync();
                JObject json = JObject.Parse(body);

                var translations = json["translations"];
                if (translations is JArray arr && arr.Count > 0)
                {
                    result.MainTranslation = arr[0]["text"]?.ToString() ?? string.Empty;
                    result.DetectedLanguage = arr[0]["detected_source_language"]?.ToString() ?? string.Empty;
                }

                // DeepL temel çeviriyi döndürür, sözlük anlamları sunmaz
                // Kelime ise Google'dan alternatif anlamları çek
                bool isSingleWord = !text.Trim().Contains(' ');
                if (isSingleWord && !string.IsNullOrEmpty(result.MainTranslation))
                {
                    try
                    {
                        var googleResult = await TranslateWithGoogleAsync(text, targetLanguage);
                        result.Definitions = googleResult.Definitions; // sadece alternatif anlamları al
                    }
                    catch { /* Sessizce geç, ana çeviri zaten mevcut */ }
                }
            }
            catch (Exception ex)
            {
                result.MainTranslation = $"Hata: {ex.Message}";
            }

            return result;
        }

        // ─── Gemini API ───────────────────────────────────────────────────
        private async Task<TranslationResult> TranslateWithGeminiAsync(string text, string targetLanguage)
        {
            var result = new TranslationResult { UsedEngine = TranslatorEngine.Gemini };
            string apiKey = SettingsService.Current.GeminiApiKey;

            if (string.IsNullOrWhiteSpace(apiKey))
            {
                result.MainTranslation = "⚠ Gemini API anahtarı girilmemiş. Ayarlar'dan ekleyin.";
                return result;
            }

            try
            {
                // Gemini-2.5-flash model endpoint (Google AI Studio)
                string url = $"https://generativelanguage.googleapis.com/v1beta/models/gemini-2.5-flash:generateContent?key={apiKey}";

                // Prompt to get JSON with alignment
                string prompt = $@"Translate the following text to {targetLanguage}. Then provide a word-by-word or phrase-by-phrase mapping of the original text to the translated text to help a language learner understand which word maps to which.
Output MUST be strictly valid JSON without any markdown block formatting or extra text.
Format:
{{
  ""translation"": ""Translated sentence here"",
  ""mapping"": [
    {{ ""source"": ""word1"", ""target"": ""translation1"" }},
    {{ ""source"": ""word2"", ""target"": ""translation2"" }}
  ]
}}

Text to translate:
""{text}""";

                var requestBody = new
                {
                    contents = new[]
                    {
                        new { parts = new[] { new { text = prompt } } }
                    },
                    generationConfig = new
                    {
                        response_mime_type = "application/json"
                    }
                };

                string jsonBody = JsonConvert.SerializeObject(requestBody);
                var request = new HttpRequestMessage(HttpMethod.Post, url)
                {
                    Content = new StringContent(jsonBody, Encoding.UTF8, "application/json")
                };

                HttpResponseMessage response = await _client.SendAsync(request);

                if (!response.IsSuccessStatusCode)
                {
                    result.MainTranslation = $"⚠ Gemini Hata {(int)response.StatusCode}: API anahtarını kontrol edin.";
                    return result;
                }

                string body = await response.Content.ReadAsStringAsync();
                JObject jsonResponse = JObject.Parse(body);
                
                string contentText = jsonResponse["candidates"]?[0]?["content"]?["parts"]?[0]?["text"]?.ToString() ?? string.Empty;

                if (!string.IsNullOrWhiteSpace(contentText))
                {
                    // Clean up potential markdown formatting that Gemini sometimes includes despite instructions
                    contentText = contentText.Trim();
                    if (contentText.StartsWith("```json")) contentText = contentText.Substring(7);
                    if (contentText.StartsWith("```")) contentText = contentText.Substring(3);
                    if (contentText.EndsWith("```")) contentText = contentText.Substring(0, contentText.Length - 3);

                    var parsedResult = JObject.Parse(contentText);
                    result.MainTranslation = parsedResult["translation"]?.ToString() ?? string.Empty;

                    var mappingsArray = parsedResult["mapping"] as JArray;
                    if (mappingsArray != null)
                    {
                        foreach (var item in mappingsArray)
                        {
                            result.WordMappings.Add(new WordMap
                            {
                                Source = item["source"]?.ToString() ?? string.Empty,
                                Target = item["target"]?.ToString() ?? string.Empty
                            });
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                result.MainTranslation = $"Hata: {ex.Message}";
            }

            return result;
        }

        // ─── Yardımcı metodlar ───────────────────────────────────────────

        private static string MapToDeepLLanguage(string langCode) => langCode.ToUpper() switch
        {
            "TR" => "TR",
            "EN" => "EN-US",
            "DE" => "DE",
            "FR" => "FR",
            "ES" => "ES",
            "IT" => "IT",
            "PT" => "PT-BR",
            "RU" => "RU",
            "JA" => "JA",
            "ZH" => "ZH",
            "AR" => "AR",
            "NL" => "NL",
            "PL" => "PL",
            "SV" => "SV",
            "DA" => "DA",
            "FI" => "FI",
            "KO" => "KO",
            _ => langCode.ToUpper()
        };

        private static string TranslatePos(string pos) => pos.ToLower() switch
        {
            "noun"         => "isim",
            "verb"         => "fiil",
            "adjective"    => "sıfat",
            "adverb"       => "zarf",
            "pronoun"      => "zamir",
            "preposition"  => "edat",
            "conjunction"  => "bağlaç",
            "exclamation"  => "ünlem",
            "interjection" => "ünlem",
            _              => pos
        };
    }
}
