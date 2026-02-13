using System;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Collections.Generic;
using System.Threading.Tasks;

class Program
{
    static async Task Main()
    {
        Console.WriteLine("Введите описание бага или задачи:");
        string userInput = Console.ReadLine() ?? "";

        var aiTask = await RunOllamaAsync(userInput);
        var checklist = new List<string>(aiTask.Checklist);

        Console.WriteLine($"\n=== AI Сформировал задачу ===");
        Console.WriteLine($"Заголовок: {aiTask.Title}\n");
        Console.WriteLine($"Описание: {aiTask.Description}\n");

        while (true)
        {
            DisplayChecklist(checklist);
            Console.WriteLine("\nКоманды: [a] Добавить  [e] Редактировать  [d] Удалить  [q] Готово");
            Console.Write("Выберите команду: ");
            string? command = Console.ReadLine()?.ToLower();

            if (command == "q") break;

            switch (command)
            {
                case "a":
                    Console.Write("Новый шаг: ");
                    string? newStep = Console.ReadLine();
                    if (!string.IsNullOrWhiteSpace(newStep)) checklist.Add(newStep);
                    break;

                case "e":
                    Console.Write("Номер шага для редактирования: ");
                    if (int.TryParse(Console.ReadLine(), out int editIndex) &&
                        editIndex > 0 && editIndex <= checklist.Count)
                    {
                        Console.Write("Новый текст шага: ");
                        string? edited = Console.ReadLine();
                        if (!string.IsNullOrWhiteSpace(edited))
                            checklist[editIndex - 1] = edited;
                    }
                    else
                    {
                        Console.WriteLine("Некорректный номер шага.");
                    }
                    break;

                case "d":
                    Console.Write("Номер шага для удаления: ");
                    if (int.TryParse(Console.ReadLine(), out int delIndex) &&
                        delIndex > 0 && delIndex <= checklist.Count)
                    {
                        checklist.RemoveAt(delIndex - 1);
                    }
                    else
                    {
                        Console.WriteLine("Некорректный номер шага.");
                    }
                    break;

                default:
                    Console.WriteLine("Неизвестная команда.");
                    break;
            }
        }

        Console.WriteLine("\n=== Финальный чек-лист ===");
        DisplayChecklist(checklist);
    }

    static void DisplayChecklist(List<string> checklist)
    {
        Console.WriteLine("\nТекущий чек-лист:");
        for (int i = 0; i < checklist.Count; i++)
        {
            Console.WriteLine($"{i + 1}. [ ] {checklist[i]}");
        }
    }

    static async Task<AITask> RunOllamaAsync(string prompt)
    {
        using var client = new HttpClient();
        // Используем стандартный локальный адрес и нативный API Ollama
        string apiUrl = "http://localhost:11434/api/generate";

        var requestBody = new
        {
            model = "llama3.2:3b",
            prompt = $@"
Ты AI для разработчиков. На основе описания сформируй:
1. Заголовок задачи
2. Краткое описание
3. Чек-лист шагов
Выводи строго в формате JSON:
{{
  ""title"": ""..."",
  ""description"": ""..."",
  ""checklist"": [""...""] 
}}
Описание: {prompt}",
            stream = false // Чтобы получить полный ответ сразу
        };

        string jsonBody = JsonSerializer.Serialize(requestBody);
        var content = new StringContent(jsonBody, Encoding.UTF8, "application/json");

        var response = await client.PostAsync(apiUrl, content);
        response.EnsureSuccessStatusCode(); // Проверка на ошибки HTTP

        string responseString = await response.Content.ReadAsStringAsync();

        using JsonDocument doc = JsonDocument.Parse(responseString);
        // В нативном API Ollama текст ответа лежит в поле "response"
        string jsonText = doc.RootElement
            .GetProperty("response")
            .GetString() ?? "{}";

        // Иногда AI может добавить лишний текст до или после JSON, очистим его
        int firstBrace = jsonText.IndexOf('{');
        int lastBrace = jsonText.LastIndexOf('}');
        if (firstBrace != -1 && lastBrace != -1)
        {
            jsonText = jsonText.Substring(firstBrace, lastBrace - firstBrace + 1);
        }

        return JsonSerializer.Deserialize<AITask>(jsonText, new JsonSerializerOptions { PropertyNameCaseInsensitive = true }) ?? new AITask();
    }
}

class AITask
{
    public string Title { get; set; } = "";
    public string Description { get; set; } = "";
    public string[] Checklist { get; set; } = Array.Empty<string>();
}