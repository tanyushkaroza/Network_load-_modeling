using System;
namespace NetworkLoadModeling
{
    public static class Program
    {
        public static async Task Main()
        {
            // Сценарии для оценки производительности
            var scenarios = new[]
            {
            new {
                Name = "1: Минимальное количество клиенты и пропускная способность",
                Clients = 5, RequestRate = 0.5, Capacity = 2000, Queue = 5
            },
            new {
                Name = "2: Минимальное количество клиентов, увеличенная пропускная способность",
                Clients = 5, RequestRate = 0.5, Capacity = 5000, Queue = 5
            },
            new {
                Name = "3: Число клиентов увеличилось, минимальная пропускная способность",
                Clients = 10, RequestRate = 1.0, Capacity = 2000, Queue = 5
            },
            new {
                Name = "4: Число клиентов увеличилось, пропускная способность увеличилась",
                Clients = 10, RequestRate = 1.0, Capacity = 5000, Queue = 5
            },
            new {
                Name = "5: Сильная перегрузка, минимальная пропускная способность",
                Clients = 20, RequestRate = 2.0, Capacity = 2000, Queue = 5
            },
            new {
                Name = "6: Сильная перегрузка, пропускная способность увеличилась",
                Clients = 20, RequestRate = 2.0, Capacity = 5000, Queue = 5
            },
            new {
                Name = "7: Сильная перегрузка, высокая пропускная способность",
                Clients = 20, RequestRate = 2.0, Capacity = 10000, Queue = 5
            }
        };

            foreach (var scenario in scenarios)
            {
                await NetworkSimulator.RunScenarioAsync(
                    scenario.Name,
                    scenario.Clients,
                    scenario.RequestRate,
                    scenario.Capacity,
                    scenario.Queue,
                    durationSec: 10);
            }
        }
    }
}